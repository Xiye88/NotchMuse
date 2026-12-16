"""Search public QQ Music and NetEase Cloud Music lyric endpoints."""

import base64
from concurrent.futures import ThreadPoolExecutor
from html import unescape
import json
import math
import re
import unicodedata
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen


_QQ = "https://c.y.qq.com"
_NETEASE = "https://music.163.com"
_MAX_JSON_BYTES = 1024 * 1024
_TIMESTAMP = re.compile(r"^\[\d{1,3}:\d{2}(?:\.\d{1,3})?\]")
_METADATA = re.compile(r"^\[(?:ti|ar|al|by|offset|id):[^\]]*\]$", re.I)
_NO_LYRICS = {"暂无歌词", "暫無歌詞"}
_INSTRUMENTAL = {
    "纯音乐请欣赏",
    "純音樂請欣賞",
    "此歌曲为没有填词的纯音乐",
    "此歌曲為沒有填詞的純音樂",
}


def _json(url, referer, *, data=None):
    request = Request(
        url,
        data=data,
        headers={"Referer": referer, "User-Agent": "Mozilla/5.0"},
    )
    try:
        with urlopen(request, timeout=4) as response:
            body = response.read(_MAX_JSON_BYTES + 1)
    except HTTPError as error:
        error.close()
        raise
    if len(body) > _MAX_JSON_BYTES:
        raise ValueError("Upstream JSON response is too large")
    return json.loads(body)


def _normalized(text):
    return " ".join(
        re.findall(r"[^\W_]+", unicodedata.normalize("NFKC", text).casefold())
    )


def _lyric_fields(lyric):
    lyric = unescape(lyric).replace("\r\n", "\n").replace("\r", "\n")
    lyric = lyric.lstrip("\ufeff").strip()
    lines = []
    synced = False
    for line in lyric.split("\n"):
        line = line.strip()
        while match := _TIMESTAMP.match(line):
            synced = True
            line = line[match.end():].lstrip()
        if line and not _METADATA.fullmatch(line):
            lines.append(line)

    markers = {_normalized(line).replace(" ", "") for line in lines}
    if markers and markers <= _NO_LYRICS:
        return None
    if not markers or markers <= _INSTRUMENTAL | _NO_LYRICS:
        return {"instrumental": True, "syncedLyrics": None, "plainLyrics": None}
    return {
        "instrumental": False,
        "syncedLyrics": lyric if synced else None,
        "plainLyrics": "\n".join(lines),
    }


def _available(futures):
    for future in futures:
        try:
            result = future.result()
        except Exception:
            continue
        if result is not None:
            yield result


def _fetch_lyrics(fetch, songs):
    if not songs:
        return []
    with ThreadPoolExecutor(max_workers=len(songs)) as pool:
        futures = [pool.submit(fetch, song) for song in songs]
        return list(_available(futures))


def _qq_lyric(song):
    mid = song["mid"]
    params = urlencode({
        "songmid": mid,
        "format": "json",
        "inCharset": "utf8",
        "outCharset": "utf8",
        "platform": "yqq",
    })
    payload = _json(f"{_QQ}/lyric/fcgi-bin/fcg_query_lyric_new.fcg?{params}", f"{_QQ}/")
    encoded = payload.get("lyric")
    if not isinstance(encoded, str) or not encoded.strip():
        return None
    lyric = base64.b64decode(encoded).decode("utf-8", errors="replace")
    fields = _lyric_fields(lyric)
    if fields is not None:
        return {
            "id": f"qq:{mid}",
            "trackName": song["name"],
            "artistName": song["singer"],
            "albumName": "",
            "duration": None,
            "source": "qq",
            **fields,
        }


def _search_qq(query, limit=3):
    params = urlencode({"key": query, "format": "json"})
    url = f"{_QQ}/splcloud/fcgi-bin/smartbox_new.fcg?{params}"
    payload = _json(url, "https://y.qq.com/")
    return _fetch_lyrics(_qq_lyric, payload["data"]["song"]["itemlist"][:limit])


def _netease_lyric(song):
    song_id = song["id"]
    params = urlencode({"id": song_id, "lv": -1})
    payload = _json(f"{_NETEASE}/api/song/lyric?{params}", f"{_NETEASE}/")
    fields = _lyric_fields(payload["lrc"]["lyric"])
    if fields is not None:
        duration = song.get("duration")
        return {
            "id": f"ne:{song_id}",
            "trackName": song["name"],
            "artistName": ", ".join(artist["name"] for artist in song["artists"]),
            "albumName": (song.get("album") or {}).get("name") or "",
            "duration": (
                duration / 1000
                if isinstance(duration, (int, float)) and math.isfinite(duration)
                else None
            ),
            "source": "netease",
            **fields,
        }


def _search_netease(query, limit=3):
    data = urlencode({"s": query, "type": 1, "limit": limit, "offset": 0})
    payload = _json(
        f"{_NETEASE}/api/search/get", f"{_NETEASE}/", data=data.encode("ascii")
    )
    return _fetch_lyrics(_netease_lyric, payload["result"]["songs"][:limit])


def _priority(row):
    return row["instrumental"], not bool(row["syncedLyrics"])


def search_cn_lyrics(query, *, limit=6):
    """Return up to three candidates per provider, with QQ winning ties."""
    if not isinstance(query, str) or not query.strip() or limit <= 0:
        return []

    by_song = {}
    with ThreadPoolExecutor(max_workers=2) as pool:
        searches = [
            pool.submit(search, query, min(limit, 3))
            for search in (_search_qq, _search_netease)
        ]
        for rows in _available(searches):
            for row in rows:
                title, artist = row["trackName"], row["artistName"]
                if not isinstance(title, str) or not isinstance(artist, str):
                    continue
                key = _normalized(title), _normalized(artist)
                previous = by_song.get(key)
                if previous is None or _priority(row) < _priority(previous):
                    by_song[key] = row

    return sorted(by_song.values(), key=_priority)[:limit]
