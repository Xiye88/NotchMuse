from collections import OrderedDict, deque
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from http.client import HTTPException
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import hashlib
import json
import os
import re
import sqlite3
import sys
import threading
import time
import unicodedata
import urllib.error
import urllib.request
from urllib.parse import parse_qs, urlencode, urlsplit

from cn_lyrics_fallback import search_cn_lyrics
import lyrics_correction_store as corrections
from crash_ingest import CrashError, admit_crash, crash_ingest
from feedback_ingest import FeedbackError, feedback_ingest, start_delivery_worker
from llm_tools import Catalog, LLMTools, ToolError

RELEASE_DIR = os.environ.get("NOTCHMUSE_RELEASE_DIR", "/opt/notchmuse-site/current")
DOWNLOADS_DIR = os.environ.get("NOTCHMUSE_DOWNLOADS_DIR", "/var/lib/notchmuse/downloads")
PORT = int(os.environ.get("NOTCHMUSE_PORT", "8789"))
BIND = os.environ.get("NOTCHMUSE_BIND", "127.0.0.1")
DAU_LOG_PATH = "/var/log/notchmuse-active.jsonl"
APP_EVENT_LOG_PATH = "/var/log/notchmuse-app-events.jsonl"
SALT_PATH = "/opt/notchmuse-site/.dau_salt"
POSTHOG_API = "https://us.i.posthog.com"
POSTHOG_ASSETS = "https://us-assets.i.posthog.com"

try:
    with open(SALT_PATH, "r", encoding="utf-8") as f:
        DAU_SALT = f.read().strip()
except Exception:
    DAU_SALT = "notchmuse-fallback-salt"

_LOG_LOCK = threading.Lock()

TOOLS_PREFIX = "/api/tools/"
CORRECTION_PATH = "/api/v1/lyrics-corrections"
MAPPING_PATH = "/api/v1/lyrics-mappings"
CRASH_PATHS = ("/t/crash", "/t/crash/")
MAX_CRASH_BYTES = 32 * 1024
USER_AGENT = "NotchMuse-WebTools/1.0 (+https://notchmuse.com)"
LRCLIB = "https://lrclib.net/api"
ITUNES = "https://itunes.apple.com/search"
ARTWORK_HOST = re.compile(r"is[1-5]-ssl\.mzstatic\.com")
MAX_IMAGE_BYTES = 2 * 1024 * 1024
TOOL_ASSET_PATHS = ("/tools/", "/lrc-tools/", "/lrc-to-srt/", "/srt-to-lrc/", "/lyrics-to-pdf/",
                    "/lrc-generator/", "/lyrics-to-lrc/", "/lrc-editor/", "/lrc-player/",
                    "/lrc-to-vtt/", "/vtt-to-lrc/", "/lrc-validator/",
                    "/romanized-lyrics/", "/korean-lyrics-romanization/",
                    "/lrc-to-ass/", "/album-collage-maker/",
                    "/lyrics-downloader/", "/lyrics-card-generator/",
                    "/lyrics-translator/", "/song-finder-by-lyrics/")
TOOL_ASSET_PREFIXES = TOOL_ASSET_PATHS + tuple("/zh" + path for path in TOOL_ASSET_PATHS)
DOWNLOAD_VERSION = r"v[0-9]+\.[0-9]+\.[0-9]+"
DOWNLOAD_FILENAME = r"[A-Za-z0-9._-]+"
DOWNLOAD_CACHE_CONTROL = "public, max-age=31536000, immutable"
LEGACY_LATEST_ALIASES = {"NotchMuse-Windows-win-x64-portable.exe": "NotchMuse-Windows-Setup.exe"}
DOWNLOAD_ATTACHMENTS = {
    ".dmg": "application/x-apple-diskimage",
    ".exe": "application/vnd.microsoft.portable-executable",
    ".zip": "application/zip",
}

_rate_lock = threading.Lock()
_requests = {}
_next_rate_cleanup = 0
_cache_lock = threading.Lock()
_cache = OrderedDict()
_llm_lock = threading.Lock()
_llm_tools = None


def client_ip(headers, remote):
    return (
        (headers.get("CF-Connecting-IP") or "").strip()
        or headers.get("X-Forwarded-For", "").split(",")[0].strip()
        or remote
        or "unknown"
    )


def rate_allowed(ip):
    global _next_rate_cleanup
    with _rate_lock:
        now = time.monotonic()
        cutoff = now - 60
        if now >= _next_rate_cleanup:
            for stale in [key for key, hits in _requests.items() if hits[-1] <= cutoff]:
                del _requests[stale]
            _next_rate_cleanup = now + 60
        hits = _requests.setdefault(ip, deque())
        while hits and hits[0] <= cutoff:
            hits.popleft()
        if len(hits) >= 30:
            return False
        hits.append(now)
        return True


def cached(key, ttl, loader, empty_ttl=None):
    with _cache_lock:
        entry = _cache.pop(key, None)
        if entry and entry[0] > time.monotonic():
            _cache[key] = entry
            return entry[1]
    value = loader()
    expires_in = empty_ttl if empty_ttl is not None and not value else ttl
    with _cache_lock:
        now = time.monotonic()
        for expired in [name for name, (expires, _) in _cache.items() if expires <= now]:
            del _cache[expired]
        _cache[key] = (now + expires_in, value)
        _cache.move_to_end(key)
        while len(_cache) > 200:
            _cache.popitem(last=False)
    return value


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


# Artwork redirects are disallowed, even when the initial hostname is trusted.
_artwork_opener = urllib.request.build_opener(NoRedirect())


def is_artwork_url(url):
    if not isinstance(url, str) or not url or re.search(r"[\s\x00-\x1f\x7f\\]", url):
        return False
    try:
        parts = urlsplit(url)
        return (
            parts.scheme == "https"
            and ARTWORK_HOST.fullmatch(parts.hostname or "") is not None
            and parts.username is None
            and parts.port in (None, 443)
            and not parts.fragment
        )
    except ValueError:
        return False


def upstream_json(url):
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": "application/json"})
    with urllib.request.urlopen(request, timeout=10) as response:
        return json.loads(response.read(4 * 1024 * 1024 + 1))


def lrclib_search(**params):
    return upstream_json(f"{LRCLIB}/search?{urlencode(params)}")


def music_results(query, country=None):
    params = {"media": "music", "entity": "song", "limit": 8, "term": query}
    if country:
        params["country"] = country
    results = upstream_json(f"{ITUNES}?{urlencode(params)}")["results"]
    return [
        {
            "trackName": row.get("trackName") or "",
            "artistName": row.get("artistName") or "",
            "albumName": row.get("collectionName") or "",
            "artworkUrl": art.replace("100x100bb", "600x600bb") if art else None,
            "artworkThumb": art,
            "duration": (
                row["trackTimeMillis"] / 1000
                if isinstance(row.get("trackTimeMillis"), (float, int))
                else None
            ),
            # A numeric Apple Music permalink keeps titles out of click analytics.
            "appleMusicUrl": (
                f"https://music.apple.com/us/song/{row['trackId']}"
                if isinstance(row.get("trackId"), int)
                else None
            ),
        }
        for row in results[:8]
        if isinstance(row, dict) and row.get("trackName") and row.get("artistName")
        for art in [
            row.get("artworkUrl100")
            if is_artwork_url(row.get("artworkUrl100"))
            else None
        ]
    ]


ARTWORK_SEARCH_ALIASES = {
    "周杰伦": ("jay chou",),
    "jay chou": ("周杰伦",),
    "孙燕姿": ("stefanie sun",),
    "stefanie sun": ("孙燕姿",),
    "陈奕迅": ("eason chan",),
    "eason chan": ("陈奕迅",),
    "林俊杰": ("jj lin",),
    "jj lin": ("林俊杰",),
    "邓紫棋": ("g.e.m.",),
    "g.e.m.": ("邓紫棋",),
    "王菲": ("faye wong",),
    "faye wong": ("王菲",),
    "五月天": ("mayday",),
    "mayday": ("五月天",),
    "陶喆": ("david tao",),
    "david tao": ("陶喆",),
    "张学友": ("jacky cheung",),
    "jacky cheung": ("张学友",),
}


def artwork_search(query, country=None):
    rows = music_search(query, country=country) if country else music_search(query)
    return [row for row in rows if row["artworkUrl"]]


def artwork_search_enriched(query):
    if not re.search(r"[\u3400-\u9fff\u3040-\u30ff\uac00-\ud7af]", query):
        return artwork_search(query)

    def unique_artwork(items):
        result = []
        seen = set()
        for row in items:
            artwork_url = row.get("artworkUrl")
            if artwork_url and artwork_url not in seen:
                seen.add(artwork_url)
                result.append(row)
                if len(result) == 8:
                    break
        return result

    rows = []
    for search_country in ("CN", "TW", None):
        try:
            rows.extend(
                music_search(query, country=search_country)
                if search_country
                else music_search(query)
            )
        except Exception:
            continue

    artwork = unique_artwork(rows)
    if artwork:
        return artwork

    parts = [part for part in re.split(r"\s+", query.strip()) if part]
    if len(parts) > 1:
        targets = set()
        for part in parts[1:]:
            target = part.casefold()
            targets.add(target)
            targets.update(alias.casefold() for alias in ARTWORK_SEARCH_ALIASES.get(target, ()))

        first_word_rows = []
        for search_country in ("CN", "TW"):
            try:
                first_word_rows.extend(music_search(parts[0], country=search_country))
            except Exception:
                continue

        def match_score(row):
            text = f"{row.get('artistName', '')} {row.get('trackName', '')}".casefold()
            return sum(target in text for target in targets)

        ranked_rows = sorted(first_word_rows, key=match_score, reverse=True)
        artwork = unique_artwork(ranked_rows)
        if artwork:
            return artwork

        try:
            return unique_artwork(music_search(parts[-1], country="CN"))
        except Exception:
            return []

    return []


def music_search(query, country=None):
    return cached(
        ("music", query.casefold(), country or ""),
        1800,
        lambda: music_results(query, country=country) if country else music_results(query),
    )


def llm_tools():
    global _llm_tools
    with _llm_lock:
        if _llm_tools is None:
            _llm_tools = LLMTools(
                Catalog(lrclib_search, music_search), catalog_admit=rate_allowed
            )
        return _llm_tools


def normalized(text):
    return " ".join(
        re.findall(r"[^\W_]+", unicodedata.normalize("NFKC", text or "").casefold())
    )


_SPAM_META_RE = re.compile(
    r"(正版数字专辑|访问|https?://|www\.|\.(?:com|cn|net|org|cc|xyz)\b|"
    r"qq群|公众号|微信|免费下载|无损下载|音乐网|歌词网)",
    re.IGNORECASE,
)
_FILE_EXT_RE = re.compile(r"\.(?:flac|mp3|wav|ape|m4a|aac|ogg|wma|alac|dsf)\b", re.IGNORECASE)


def _dirty_score(row):
    metadata = (row.get("trackName") or "", row.get("albumName") or "")
    has_spam = any(_SPAM_META_RE.search(text) for text in metadata)
    has_file_ext = any(_FILE_EXT_RE.search(text) for text in metadata)
    return 2 * has_spam + has_file_ext


def _clean_dedup_key(row):
    title = _FILE_EXT_RE.sub("", row.get("trackName") or "")
    return normalized(title), normalized(row.get("artistName"))


def dedup_and_demote_rows(rows):
    def positive_duration(row):
        duration = row.get("duration")
        return duration if type(duration) in (int, float) and duration > 0 else 0

    def lyrics_prefix(row):
        return (row.get("syncedLyrics") or row.get("plainLyrics") or "").strip()[:80]

    def preference(row):
        dirty = _dirty_score(row)
        return bool(row.get("syncedLyrics")), -dirty, bool(row.get("albumName") and dirty == 0)

    kept = []
    positions_by_key = {}
    for row in rows:
        key = _clean_dedup_key(row)
        if not all(key):
            kept.append(row)
            continue

        positions = positions_by_key.setdefault(key, [])
        duration = positive_duration(row)
        prefix = lyrics_prefix(row)
        for position in positions:
            previous = kept[position]
            previous_duration = positive_duration(previous)
            close_duration = (
                duration > 0 and previous_duration > 0
                and abs(duration - previous_duration) <= 2.0
            )
            if close_duration or (prefix and prefix == lyrics_prefix(previous)):
                if preference(row) > preference(previous):
                    kept[position] = row
                break
        else:
            positions.append(len(kept))
            kept.append(row)

    return sorted(kept, key=_dirty_score)


def lyric_result(row, artwork=()):
    title, artist, album = (
        row.get(key) or "" for key in ("trackName", "artistName", "albumName")
    )
    title_key, artist_key = normalized(title), normalized(artist)
    title_matches = [
        candidate for candidate in artwork
        if normalized(candidate["trackName"]) == title_key
    ]
    matches = [
        candidate for candidate in title_matches
        if normalized(candidate["artistName"]) == artist_key
    ]
    if not matches and artist_key:
        for candidate in title_matches:
            candidate_artist = normalized(candidate["artistName"])
            if candidate_artist and (candidate_artist in artist_key or artist_key in candidate_artist):
                matches.append(candidate)
    exact_album = next(
        (
            candidate for candidate in matches
            if normalized(candidate["albumName"]) == normalized(album)
        ),
        None,
    )
    cover = exact_album or (matches[0] if matches else {})
    synced = row.get("syncedLyrics")
    plain = row.get("plainLyrics")
    return {
        "id": row["id"], "trackName": title, "artistName": artist,
        "albumName": (
            (exact_album or {}).get("albumName") or album
            or cover.get("albumName") or ""
        ),
        "duration": row.get("duration"), "instrumental": bool(row.get("instrumental")),
        "hasSynced": bool(synced), "hasPlain": bool(plain),
        "syncedLyrics": synced, "plainLyrics": plain,
        "source": row.get("source") or "lrclib",
        "artworkUrl": cover.get("artworkUrl"), "appleMusicUrl": cover.get("appleMusicUrl"),
    }


CJK_QUERY_RE = re.compile(r"[\u3400-\u9fff\u3040-\u30ff\uac00-\ud7af]")
INSTRUMENTAL_TITLE_RE = re.compile(
    r"(?:\binst(?:rumental)?\b|\boff[\s_-]*vocal\b|\bkaraoke\b|伴奏|カラオケ|纯音乐|純音樂)",
    re.IGNORECASE,
)


def _optional_search(search, *args, **kwargs):
    try:
        return search(*args, **kwargs)
    except urllib.error.HTTPError as error:
        error.close()
        return []
    except Exception:
        return []


def _has_cjk(text):
    return any("\u4e00" <= ch <= "\u9fff" for ch in (text or ""))


def lyrics_search_payload(q, track, artist, country="", more=False):
    return {
        "ok": True,
        "source": "LRCLIB + iTunes",
        "results": lyrics_search(q, track, artist, country=country, more=more),
        "hasMoreSources": (not more),
    }


def lyrics_search(q, track, artist, country="", more=False):
    wanted = normalized(artist)
    includes_artist = wanted and f" {wanted} " in f" {normalized(q)} "
    best_query = " ".join(
        part for part in (q or track, "" if includes_artist else artist) if part
    )
    is_cjk = bool(CJK_QUERY_RE.search(best_query))
    wants_instrumental = bool(INSTRUMENTAL_TITLE_RE.search(best_query))

    def is_instrumental(row):
        return bool(row.get("instrumental")) or bool(
            INSTRUMENTAL_TITLE_RE.search(row.get("trackName") or "")
        )

    params = {"q": best_query} if q else {"track_name": track}
    if artist and not q:
        params["artist_name"] = artist

    with ThreadPoolExecutor(max_workers=2) as pool:
        lyrics = pool.submit(lrclib_search, **params)
        covers = pool.submit(artwork_search, best_query)
        rows = lyrics.result()
        try:
            artwork = covers.result()
        except (OSError, HTTPException, ValueError, KeyError, TypeError):
            artwork = []

    if more or (country == "CN" and _has_cjk(best_query) and not wants_instrumental):
        if not best_query:
            best_query = " ".join(part for part in (track, artist) if part)
        cn_rows = _optional_search(search_cn_lyrics, best_query)
        by_id = {}
        for row in cn_rows + rows:
            by_id.setdefault(row["id"], row)
        rows = list(by_id.values())
        if wanted:
            rows.sort(key=lambda row: wanted not in normalized(row.get("artistName", "")))
        limit = 30 if more else 20
        return [lyric_result(row, artwork) for row in dedup_and_demote_rows(rows)[:limit]]

    if not is_cjk:
        query_norm = normalized(track or q)
        query_tokens = set(query_norm.split())

        def has_strong_match(row):
            if not wants_instrumental and is_instrumental(row):
                return False

            row_title = normalized(row.get("trackName"))
            row_artist = normalized(row.get("artistName"))
            if not query_norm or not row_title:
                return False
            if row_title == query_norm or query_norm in row_title:
                return True
            if row_title in query_norm and row_artist:
                artist_tokens = set(row_artist.split())
                if artist_tokens and artist_tokens & query_tokens:
                    return True
            return False

        if not artist:
            if not wants_instrumental and not any(has_strong_match(row) for row in rows) and query_norm:
                cn_rows = _optional_search(search_cn_lyrics, best_query)
                merged = []
                seen = set()
                for row in cn_rows + rows:
                    if row["id"] not in seen:
                        seen.add(row["id"])
                        merged.append(row)
                rows = sorted(
                    merged,
                    key=lambda row: (
                        not has_strong_match(row),
                        not wants_instrumental and is_instrumental(row),
                        not bool(row.get("syncedLyrics")),
                    ),
                )
            elif not wants_instrumental:
                rows = sorted(rows, key=is_instrumental)
            return [lyric_result(row, artwork) for row in dedup_and_demote_rows(rows)[:20]]

        if not wants_instrumental:
            rows = sorted(rows, key=is_instrumental)
        wanted_rows = [
            row for row in rows
            if wanted
            and f" {wanted} " in f" {normalized(row.get('artistName'))} "
        ]
        if wanted_rows:
            return [lyric_result(row, artwork) for row in dedup_and_demote_rows(wanted_rows)[:20]]

    tw_results = _optional_search(music_search, best_query, country="tw")
    tw_track = tw_results[0]["trackName"] if tw_results else ""
    title = normalized(tw_track or (artwork[0]["trackName"] if artwork else ""))
    candidates = {}
    # Try the top TW result first, then look for alternate names for that title.
    for entry in tw_results[:1] + artwork + tw_results[1:]:
        track_name, artist_name = entry["trackName"], entry["artistName"]
        artist_key = normalized(artist_name)
        if normalized(track_name) == title and title and artist_key:
            candidates.setdefault(artist_key, (track_name, artist_name))
        if len(candidates) == 3:
            break

    artwork = artwork + [row for row in tw_results if row.get("artworkUrl")]
    artist_aliases = {wanted} if wanted else set()
    for _, artist_name in candidates.values():
        artist_aliases.add(normalized(artist_name))
        artist_aliases.update(
            alias for part in re.split(r"[()（）]", artist_name)
            if (alias := normalized(part))
        )
    # Some LRCLIB entries reverse the order of an English artist's names.
    alias_words = [
        set(alias.split()) for alias in artist_aliases
        if alias.isascii() and " " in alias
    ]

    by_id = {}
    for row in rows:
        by_id.setdefault(row["id"], row)

    if candidates:
        with ThreadPoolExecutor(max_workers=len(candidates)) as pool:
            searches = [
                pool.submit(
                    _optional_search, lrclib_search,
                    track_name=track_name, artist_name=artist_name,
                )
                for track_name, artist_name in candidates.values()
            ]
            for search in searches:
                for row in search.result():
                    by_id.setdefault(row["id"], row)

    if tw_track and len(by_id) < 3:
        for row in _optional_search(lrclib_search, track_name=tw_track):
            by_id.setdefault(row["id"], row)
    if q and artist and not by_id:
        for row in _optional_search(lrclib_search, q=q):
            by_id.setdefault(row["id"], row)

    if is_cjk and not any(
        not is_instrumental(row)
        and (
            (row.get("syncedLyrics") or "").strip()
            or (row.get("plainLyrics") or "").strip()
        )
        for row in by_id.values()
    ):
        for row in _optional_search(search_cn_lyrics, best_query):
            by_id.setdefault(row["id"], row)
    elif (
        not is_cjk
        and artist
        and not any(has_strong_match(row) for row in by_id.values())
    ):
        for row in _optional_search(search_cn_lyrics, best_query):
            by_id.setdefault(row["id"], row)

    def sort_key(row):
        name = normalized(row.get("artistName"))
        words = set(name.split())
        matches = (
            any(alias in name for alias in artist_aliases)
            or any(parts <= words for parts in alias_words)
        )
        return (
            not wants_instrumental and is_instrumental(row),
            not matches,
            not bool(row.get("syncedLyrics")),
        )

    # Python's stable sort preserves upstream order for ties.
    rows = sorted(by_id.values(), key=sort_key)
    return [lyric_result(row, artwork) for row in dedup_and_demote_rows(rows)[:20]]


HOP_BY_HOP = {
    "connection", "keep-alive", "proxy-authenticate", "proxy-authorization",
    "te", "trailers", "transfer-encoding", "upgrade", "host", "content-length"
}
APP_EVENTS = {
    "app_launched", "app_active_heartbeat", "player_active", "lyrics_match_result",
    "display_mode_changed", "feature_used", "update_checked", "announcement_opened",
    "support_window_opened",
}


def record_anonymous_active(path, headers, client_ip_value):
    if path not in ("/appcast.xml", "/announcements.json"):
        return
    now = datetime.now(timezone.utc)
    day = now.strftime("%Y-%m-%d")
    iso_year, iso_week, _ = now.isocalendar()
    real_ip = client_ip(headers, client_ip_value)
    uid = hashlib.sha256(f"{day}:{DAU_SALT}:{real_ip}".encode("utf-8")).hexdigest()[:12]
    country = (headers.get("CF-IPCountry") or "XX")[:8]
    ua = (headers.get("User-Agent") or "")[:200]
    entry = {
        "ts": now.strftime("%Y-%m-%dT%H:%M:%SZ"),
        "date": day,
        "path": path,
        "country": country,
        "uid": uid,
        "wuid": hashlib.sha256(f"{iso_year}-W{iso_week:02d}:{DAU_SALT}:{real_ip}".encode("utf-8")).hexdigest()[:12],
        "ua": ua,
    }
    line = json.dumps(entry, ensure_ascii=False) + "\n"
    try:
        with _LOG_LOCK:
            with open(DAU_LOG_PATH, "a", encoding="utf-8") as f:
                f.write(line)
    except Exception:
        pass


def record_app_event(rel, headers, body, now: datetime | None = None):
    if not body or rel.partition("?")[0].rstrip("/") != "/capture":
        return
    country = "XX"
    for key, value in headers.items():
        key = key.lower()
        if key == "content-encoding" and "gzip" in (value or "").lower():
            return
        if key == "cf-ipcountry":
            country = value or "XX"
    try:
        payload = json.loads(body.decode("utf-8"))
    except (ValueError, RecursionError):
        return
    if not isinstance(payload, dict):
        return
    distinct_id = payload.get("distinct_id")
    event = payload.get("event")
    properties = payload.get("properties")
    if not isinstance(distinct_id, str) or not distinct_id.startswith(("mac_", "win_")):
        return
    if not isinstance(event, str) or event not in APP_EVENTS:
        return
    if properties is not None and not isinstance(properties, dict):
        return
    properties = properties or {}
    if properties.get("is_preview") is True:
        return

    now = now if now is not None else datetime.now(timezone.utc)
    entry = {
        "ts": now.strftime("%Y-%m-%dT%H:%M:%SZ"),
        "date": now.strftime("%Y-%m-%d"),
        "did": hashlib.sha256(f"{DAU_SALT}:{distinct_id}".encode("utf-8")).hexdigest()[:12],
        "event": event,
        "platform": "macOS" if distinct_id.startswith("mac_") else "Windows",
        "version": str(properties.get("app_version") or "unknown")[:32],
        "country": country[:8],
    }
    if event == "app_launched":
        entry["first"] = bool(properties.get("is_first_launch"))
    with _LOG_LOCK, open(APP_EVENT_LOG_PATH, "a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def _resolve_download_file(directory, filename):
    filepath = os.path.realpath(os.path.join(directory, filename))
    if filepath.startswith(directory + os.sep) and os.path.isfile(filepath):
        return filepath


class SiteServer(ThreadingHTTPServer):
    def handle_error(self, request, client_address):
        if not isinstance(sys.exc_info()[1], (BrokenPipeError, ConnectionResetError)):
            super().handle_error(request, client_address)


class SiteHandler(SimpleHTTPRequestHandler):
    def _is_download_host(self):
        return (self.headers.get("Host") or "").split(":")[0].strip().lower() == "dl.notchmuse.com"

    def parse_request(self):
        if not super().parse_request():
            return False
        if self.path.partition("?")[0] in CRASH_PATHS and self.command != "POST":
            self.close_connection = True
            self._crash_response(405, error="method_not_allowed")
            return False
        if self._is_download_host() and self.command not in ("GET", "HEAD"):
            self._download_empty(405, (("Allow", "GET, HEAD"),))
            return False
        return True

    def _download_empty(self, status, headers=()):
        self.send_response(status)
        self.send_header("Content-Length", "0")
        if status >= 400:
            self.send_header("Cache-Control", "no-store")
        for name, value in headers:
            self.send_header(name, value)
        self.end_headers()

    def _latest_download_version(self):
        try:
            with open(os.path.join(DOWNLOADS_DIR, "latest.txt"), encoding="utf-8") as source:
                version = source.read().strip()
        except (OSError, UnicodeError):
            return None
        return version if re.fullmatch(DOWNLOAD_VERSION, version) else None

    def _serve_download(self):
        path = self.path.partition("?")[0]
        if path == "/health":
            return self._send_json(200, {"ok": True, "latest": self._latest_download_version()},
                                   cache_control="no-store")

        match = re.fullmatch(rf"/(latest|{DOWNLOAD_VERSION})/({DOWNLOAD_FILENAME})", path)
        if not match:
            return self._download_empty(404)
        version, filename = match.groups()
        if filename == "." or ".." in filename:
            return self._download_empty(404)
        root = os.path.realpath(DOWNLOADS_DIR)
        if version == "latest":
            version = self._latest_download_version()
            if version is None:
                return self._send_json(503, {"ok": False, "error": "download_version_unavailable"},
                                       cache_control="no-store")
            directory = os.path.join(root, version)
            filepath = _resolve_download_file(directory, filename)
            if filepath is None and filename in LEGACY_LATEST_ALIASES:
                filename = LEGACY_LATEST_ALIASES[filename]
                filepath = _resolve_download_file(directory, filename)
            if filepath is None:
                return self._download_empty(404)
            return self._download_empty(302, (("Location", f"/{version}/{filename}"),
                                              ("Cache-Control", "public, max-age=300")))

        filepath = _resolve_download_file(root, os.path.join(version, filename))
        if filepath is None:
            return self._download_empty(404)

        try:
            source = open(filepath, "rb")
        except OSError:
            return self._download_empty(404)
        with source:
            self._serve_download_file(filename, source)

    def _serve_download_file(self, filename, source):
        st = os.fstat(source.fileno())
        total = st.st_size
        etag = f'"{total}-{st.st_mtime_ns}"'
        if_none_match = ",".join(self.headers.get_all("If-None-Match", ())).strip()
        if if_none_match == "*" or any(tag.strip().removeprefix("W/") == etag for tag in if_none_match.split(",")):
            self.send_response(304)
            self.send_header("ETag", etag)
            self.send_header("Cache-Control", DOWNLOAD_CACHE_CONTROL)
            self.end_headers()
            return

        range_headers = self.headers.get_all("Range")
        start, end = 0, total - 1
        if range_headers is not None:
            try:
                start, end = self._download_range(",".join(range_headers), total)
            except ValueError:
                return self._download_empty(416, (("Content-Range", f"bytes */{total}"),))

        length = end - start + 1
        self.send_response(206 if range_headers is not None else 200)
        if range_headers is not None:
            self.send_header("Content-Range", f"bytes {start}-{end}/{total}")
        self.send_header("Content-Length", str(length))
        self.send_header("Accept-Ranges", "bytes")
        self.send_header("ETag", etag)
        self.send_header("Cache-Control", DOWNLOAD_CACHE_CONTROL)
        self.send_header("X-Content-Type-Options", "nosniff")
        ext = os.path.splitext(filename)[1].lower()
        content_type = DOWNLOAD_ATTACHMENTS.get(ext, "application/octet-stream")
        if ext == ".txt":
            content_type = "text/plain; charset=utf-8"
        self.send_header("Content-Type", content_type)
        if ext in DOWNLOAD_ATTACHMENTS:
            self.send_header("Content-Disposition", f'attachment; filename="{filename}"')
        try:
            self.end_headers()
            if self.command == "GET":
                source.seek(start)
                while length and (chunk := source.read(min(length, 65536))):
                    self.wfile.write(chunk)
                    length -= len(chunk)
        except (BrokenPipeError, ConnectionResetError):
            return

    @staticmethod
    def _download_range(value, total):
        match = re.fullmatch(r"bytes=([0-9]*)-([0-9]*)", value)
        if total == 0 or not match:
            raise ValueError
        first, last = match.groups()
        if not first:
            suffix = int(last)
            if suffix <= 0:
                raise ValueError
            return max(0, total - suffix), total - 1
        start = int(first)
        end = min(int(last), total - 1) if last else total - 1
        if start > end:
            raise ValueError
        return start, end

    def _proxy_posthog(self, method):
        rel = self.path[2:]  # strip "/t"
        if not rel.startswith("/"):
            rel = "/" + rel
        base = POSTHOG_ASSETS if rel.startswith("/static/") else POSTHOG_API
        upstream_url = base + rel

        body = None
        if method == "POST":
            length = int(self.headers.get("Content-Length") or 0)
            if length > 2 * 1024 * 1024:
                self.send_error(413, "Payload Too Large")
                return
            body = self.rfile.read(length) if length > 0 else b""
            if rel.partition("?")[0].rstrip("/") == "/capture":
                try:
                    record_app_event(rel, self.headers, body)
                except Exception:
                    pass

        fwd_headers = {}
        for k, v in self.headers.items():
            kl = k.lower()
            if kl in HOP_BY_HOP or kl.startswith("cf-"):
                continue
            fwd_headers[k] = v
        real_ip = self.headers.get("CF-Connecting-IP") or self.client_address[0]
        fwd_headers["X-Forwarded-For"] = real_ip

        req = urllib.request.Request(upstream_url, data=body, headers=fwd_headers, method=method)
        try:
            with urllib.request.urlopen(req, timeout=12) as resp:
                data = resp.read()
                self.send_response(resp.status)
                for k, v in resp.getheaders():
                    if k.lower() in HOP_BY_HOP:
                        continue
                    self.send_header(k, v)
                self.send_header("Content-Length", str(len(data)))
                self.end_headers()
                if method != "HEAD":
                    self.wfile.write(data)
        except urllib.error.HTTPError as e:
            data = e.read()
            self.send_response(e.code)
            self.send_header("Content-Type", e.headers.get("Content-Type", "application/json"))
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            if method != "HEAD":
                self.wfile.write(data)
        except Exception:
            self.send_response(502)
            self.send_header("Content-Length", "0")
            self.end_headers()

    def do_OPTIONS(self):
        if self.path.startswith("/t/"):
            self.send_response(204)
            origin = self.headers.get("Origin", "*")
            self.send_header("Access-Control-Allow-Origin", origin)
            self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
            self.send_header("Access-Control-Allow-Headers", "Content-Type, Authorization")
            self.send_header("Access-Control-Max-Age", "86400")
            self.end_headers()
            return
        self.send_error(405)

    def do_POST(self):
        path = self.path.partition("?")[0]
        if path == CORRECTION_PATH:
            return self._lyrics_correction()
        if path in CRASH_PATHS:
            return self._serve_crash()
        if path == TOOLS_PREFIX + "feedback":
            return self._serve_feedback()
        if self.path.startswith("/t/"):
            self._proxy_posthog("POST")
            return
        if path in (TOOLS_PREFIX + "lyrics-translate", TOOLS_PREFIX + "song-finder"):
            return self._serve_llm_tool(path)
        if path.startswith(TOOLS_PREFIX):
            return self._tool_error(405, "method_not_allowed")
        self.send_error(405)

    def _lyrics_correction(self):
        self.close_connection = True
        def respond(status):
            self._send_json(status, {"ok": status == 202}, cache_control="no-store")

        def unique(pairs):
            result = dict(pairs)
            if len(result) != len(pairs):
                raise ValueError()
            return result

        ip = client_ip(self.headers, self.client_address[0])
        device = self.headers.get("X-Device-Hash", "")
        if device and not re.fullmatch("[0-9a-f]{64}", device):
            return respond(400)
        if not corrections.admit(ip, device):
            return respond(429)
        lengths = self.headers.get_all("Content-Length", ())
        if (self.path != CORRECTION_PATH or self.headers.get_content_type() != "application/json"
                or "Transfer-Encoding" in self.headers or "Content-Encoding" in self.headers
                or len(lengths) != 1 or not re.fullmatch("[0-9]{1,9}", lengths[0])):
            return respond(400)
        length = int(lengths[0])
        if length > corrections.MAX_BYTES:
            return respond(413)
        try:
            self.connection.settimeout(5)
            data = self.rfile.read(length)
            if len(data) != length:
                return respond(400)
            corrections.submit(json.loads(data.decode(), object_pairs_hook=unique), [DAU_SALT, device or ip])
        except (ValueError, RecursionError, OverflowError):
            return respond(400)
        except (OSError, sqlite3.Error):
            return respond(503)
        return respond(202)

    def _crash_response(self, status, **fields):
        self._send_json(status, {"ok": status == 202, **fields}, cache_control="no-store")

    def _serve_crash(self):
        # A rejected request can leave unread bytes on the connection.
        self.close_connection = True
        try:
            admit_crash(client_ip(self.headers, self.client_address[0]))
            lengths = self.headers.get_all("Content-Length", ())
            if (len(lengths) != 1 or not re.fullmatch(r"[0-9]+", lengths[0])
                    or self.headers.get("Transfer-Encoding") is not None):
                raise CrashError(400, "invalid_crash_payload")
            digits = lengths[0].lstrip("0") or "0"
            if len(digits) > 5 or int(digits) > MAX_CRASH_BYTES:
                raise CrashError(413, "input_too_large")
            length = int(digits)
            if not length or self.headers.get_content_type() != "application/json":
                raise CrashError(400, "invalid_crash_payload")
            raw = self.rfile.read(length)
            if len(raw) != length:
                raise ValueError
            body = json.loads(raw.decode("utf-8"))
            # Reject lone surrogate escapes before forwarding or hashing input.
            json.dumps(body, ensure_ascii=False).encode("utf-8")
            fingerprint = crash_ingest(body)
        except CrashError as error:
            return self._crash_response(error.status, error=error.code)
        except (ValueError, RecursionError):
            return self._crash_response(400, error="invalid_crash_payload")
        except (BrokenPipeError, ConnectionResetError):
            return
        except (OSError, sqlite3.Error):
            return self._crash_response(503, error="crash_ingest_unavailable")
        return self._crash_response(202, fingerprint=fingerprint)

    def _serve_feedback(self):
        self.close_connection = True

        origin = self.headers.get("Origin")
        if origin:
            allowed = (
                origin == "https://notchmuse.com"
                or re.fullmatch(r"http://127\.0\.0\.1(?::[0-9]{1,5})?", origin)
                or re.fullmatch(r"http://localhost(?::[0-9]{1,5})?", origin)
            )
            if not allowed:
                return self._tool_error(403, "forbidden_origin")

        try:
            lengths = self.headers.get_all("Content-Length", ())
            if (
                len(lengths) != 1
                or not re.fullmatch(r"[0-9]+", lengths[0])
                or self.headers.get("Transfer-Encoding") is not None
            ):
                raise FeedbackError(400, "invalid_feedback")

            digits = lengths[0].lstrip("0") or "0"
            if len(digits) > 4 or int(digits) > 8192:
                raise FeedbackError(413, "input_too_large")

            length = int(digits)
            if not length or self.headers.get_content_type() != "application/json":
                raise FeedbackError(400, "invalid_feedback")

            raw = self.rfile.read(length)
            if len(raw) != length:
                raise FeedbackError(400, "invalid_feedback")

            body = json.loads(raw.decode("utf-8"))
            if not isinstance(body, dict):
                raise FeedbackError(400, "invalid_feedback")

            # Reject lone surrogate escapes before validation or hashing.
            json.dumps(body, ensure_ascii=False).encode("utf-8")

            result = feedback_ingest(
                body,
                client_ip(self.headers, self.client_address[0]),
                DAU_SALT,
            )
        except FeedbackError as error:
            return self._tool_error(error.status, error.code)
        except (ValueError, UnicodeError, RecursionError):
            return self._tool_error(400, "invalid_feedback")
        except (BrokenPipeError, ConnectionResetError):
            return
        except (OSError, sqlite3.Error):
            return self._tool_error(503, "feedback_unavailable")

        if result.get("honeypot"):
            return self._send_json(
                200,
                {"ok": True, "deduplicated": False},
                cache_control="no-store",
            )

        status = 200 if result.get("deduplicated") else 201
        return self._send_json(
            status,
            {
                "ok": True,
                "id": result.get("id"),
                "deduplicated": bool(result.get("deduplicated")),
            },
            cache_control="no-store",
        )

    def _serve_llm_tool(self, path):
        try:
            length = int(self.headers.get("Content-Length") or 0)
        except ValueError:
            length = 0
        if length > 32 * 1024:
            return self._tool_error(413, "input_too_large")
        if length < 1 or self.headers.get_content_type() != "application/json":
            return self._tool_error(400, "invalid_input")
        try:
            body = json.loads(self.rfile.read(length).decode("utf-8"))
            if not isinstance(body, dict):
                raise ValueError
            # Reject lone surrogate escapes before forwarding or hashing input.
            json.dumps(body, ensure_ascii=False).encode("utf-8")
        except (ValueError, RecursionError):
            return self._tool_error(400, "invalid_input")
        ip = client_ip(self.headers, self.client_address[0])
        try:
            service = llm_tools()
            action = service.translate_lyrics if path.endswith("/lyrics-translate") else service.find_song_by_lyrics
            return self._send_json(200, action(body, ip))
        except ToolError as error:
            return self._tool_error(error.status, error.code, error.detail)
        except (BrokenPipeError, ConnectionResetError):
            return
        except (OSError, sqlite3.Error, ValueError, TypeError, KeyError, AttributeError, OverflowError):
            return self._tool_error(503, "llm_unavailable")

    def log_error(self, _format, *_args):
        # BaseHTTPRequestHandler can otherwise echo malformed request lines and query strings.
        sys.stderr.write("HTTP request error\n")

    def log_request(self, code="-", size="-"):
        if getattr(self, "path", "").partition("?")[0] in (CORRECTION_PATH, MAPPING_PATH):
            return
        if getattr(self, "path", "").partition("?")[0] in CRASH_PATHS:
            sys.stderr.write(f"crash API {code} {size}\n")
            return
        if self.path.startswith(TOOLS_PREFIX):
            # Never put query strings or returned lyrics into the access log.
            sys.stderr.write(f"tools API {code} {size}\n")
            return
        super().log_request(code, size)

    def _send_json(self, status, payload, *, cache_control=None):
        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(data)))
        if cache_control is not None:
            self.send_header("Cache-Control", cache_control)
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(data)

    def _tool_error(self, status, error, detail=None):
        payload = {"ok": False, "error": error}
        if detail is not None:
            payload["detail"] = detail
        self._send_json(status, payload)

    def _artwork_image(self, url):
        if not is_artwork_url(url):
            return self._tool_error(403, "forbidden_host")
        request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": "image/*"})
        with _artwork_opener.open(request, timeout=10) as response:
            content_type = response.headers.get_content_type()
            if not content_type.startswith("image/"):
                return self._tool_error(502, "invalid_image")
            length = response.headers.get("Content-Length")
            if length and int(length) > MAX_IMAGE_BYTES:
                return self._tool_error(413, "image_too_large")
            # Bound the read before committing headers, including chunked upstream responses.
            data = response.read(MAX_IMAGE_BYTES + 1)
            if len(data) > MAX_IMAGE_BYTES:
                return self._tool_error(413, "image_too_large")
            if not data:
                return self._tool_error(502, "invalid_image")
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "public, max-age=86400")
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Security-Policy", "sandbox; default-src 'none'")
        self.end_headers()
        self.wfile.write(data)

    def _serve_tool(self, path, query):
        if not rate_allowed(client_ip(self.headers, self.client_address[0])):
            return self._tool_error(429, "rate_limited")
        if len(query) > 4096:
            return self._tool_error(400, "invalid_query")
        params = parse_qs(query)
        q, track, artist = (params.get(key, [""])[0].strip() for key in ("q", "track", "artist"))
        if max(len(q), len(track), len(artist)) > 200:
            return self._tool_error(400, "invalid_query")
        try:
            if path == TOOLS_PREFIX + "lyrics-search":
                if not (q or track):
                    return self._tool_error(400, "invalid_query")
                country = (params.get("country", [""])[0] or self.headers.get("CF-IPCountry") or "").strip().upper()[:8]
                more = (params.get("more", ["0"])[0] or "").strip().lower() in ("1", "true", "yes")
                region = "CN" if country == "CN" else "INTL"
                key = ("lyrics-search", q.casefold(), track.casefold(), artist.casefold(), region, more)
                payload = cached(
                    key, 600,
                    lambda: lyrics_search_payload(q, track, artist, country=region, more=more),
                    empty_ttl=30,
                )
                return self._send_json(200, payload)
            if path == TOOLS_PREFIX + "lyrics-get":
                track_id = params.get("id", [""])[0]
                if not re.fullmatch(r"[0-9]{1,16}", track_id) or int(track_id) == 0:
                    return self._tool_error(400, "invalid_id")
                track_id = int(track_id)
                result = cached(("lyrics-get", track_id), 600,
                                lambda: lyric_result(upstream_json(f"{LRCLIB}/get/{track_id}")))
                return self._send_json(200, {"ok": True, "track": result})
            if path == TOOLS_PREFIX + "artwork-search":
                if not q:
                    return self._tool_error(400, "invalid_query")
                return self._send_json(200, {"ok": True, "results": artwork_search_enriched(q)})
            if path == TOOLS_PREFIX + "artwork-img":
                return self._artwork_image(params.get("url", [""])[0])
            return self._tool_error(404, "not_found")
        except (BrokenPipeError, ConnectionResetError):
            return
        except urllib.error.HTTPError as error:
            error.close()
            if error.code == 404 and path == TOOLS_PREFIX + "lyrics-get":
                return self._tool_error(404, "not_found")
            self._tool_error(502, "upstream_unavailable")
        except (OSError, HTTPException, ValueError, KeyError, TypeError):
            self._tool_error(502, "upstream_unavailable")

    def do_GET(self):
        if self._is_download_host():
            return self._serve_download()
        if self.path.startswith("/t/"):
            return self._proxy_posthog("GET")
        path, _, query = self.path.partition("?")
        if path == CORRECTION_PATH:
            return self._tool_error(405, "method_not_allowed")
        if path == MAPPING_PATH:
            try:
                catalog = corrections.export_public()
            except (OSError, sqlite3.Error, ValueError):
                return self._tool_error(503, "catalog_unavailable")
            return self._send_json(200, catalog, cache_control="no-store")
        if path.startswith(TOOLS_PREFIX):
            return self._serve_tool(path, query)
        record_anonymous_active(path, self.headers, self.client_address[0])
        super().do_GET()

    def do_HEAD(self):
        if self._is_download_host():
            return self._serve_download()
        if self.path.startswith("/t/"):
            return self._proxy_posthog("HEAD")
        if self.path.startswith(TOOLS_PREFIX):
            return self._tool_error(405, "method_not_allowed")
        super().do_HEAD()

    def send_response(self, code, message=None):
        self._response_status = code
        super().send_response(code, message)

    def guess_type(self, path):
        lower = str(path).lower()
        if lower.endswith(".md"):
            return "text/markdown; charset=utf-8"
        if lower.endswith(".json"):
            return "application/json; charset=utf-8"
        if lower.endswith((".txt", ".sh", ".ps1")):
            return "text/plain; charset=utf-8"
        return super().guess_type(path)

    def end_headers(self):
        if hasattr(self, "headers") and self._is_download_host():
            self.send_header("X-Robots-Tag", "noindex")
            return super().end_headers()
        path, _, query = self.path.partition("?")
        if not path.startswith("/t/"):
            if path.startswith(TOOLS_PREFIX):
                if path != TOOLS_PREFIX + "artwork-img" or getattr(self, "_response_status", None) != 200:
                    self.send_header("Cache-Control", "no-store")
            else:
                lower_path = path.lower()
                static_extensions = (
                    ".css", ".js", ".png", ".webp", ".jpg",
                    ".jpeg", ".svg", ".woff2", ".ico",
                )
                metadata_paths = {
                    "/sitemap.xml", "/robots.txt", "/ads.txt",
                    "/llms.txt", "/llms-full.txt", "/release.json",
                    "/.well-known/agent-skills/index.json",
                    "/appcast.xml", "/announcements.json",
                }
                has_version = bool(re.search(r"(?:^|&)v=[^&]+(?:&|$)", query))
                if lower_path in metadata_paths or lower_path.endswith(".md"):
                    self.send_header("Cache-Control", "no-cache, max-age=0, must-revalidate")
                elif lower_path.endswith((".css", ".js")) and has_version:
                    self.send_header("Cache-Control", "public, max-age=31536000, immutable")
                elif lower_path.endswith(static_extensions):
                    self.send_header("Cache-Control", "public, max-age=86400, s-maxage=604800, stale-while-revalidate=86400")
                elif path.endswith("/") or lower_path.endswith(".html"):
                    self.send_header("Cache-Control", "public, max-age=300, s-maxage=3600, stale-while-revalidate=86400")
                elif path.startswith(("/releases/", "/skills/")):
                    self.send_header("Cache-Control", "no-cache, max-age=0, must-revalidate")
            self.send_header("Content-Security-Policy", "script-src 'self' https://www.googletagmanager.com https://www.pvuv.ai https://pagead2.googlesyndication.com https://ep2.adtrafficquality.google https://fundingchoicesmessages.google.com https://googleads.g.doubleclick.net https://tpc.googlesyndication.com")
        super().end_headers()


if __name__ == "__main__":
    os.chdir(RELEASE_DIR)
    start_delivery_worker()
    SiteServer((BIND, PORT), SiteHandler).serve_forever()
