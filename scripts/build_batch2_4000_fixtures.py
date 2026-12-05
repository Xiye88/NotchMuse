#!/usr/bin/env python3
"""Build Batch 2 using frozen search responses and strict Batch 1 exclusions."""
import argparse
import csv
import fcntl
import hashlib
import json
import re
import time
from http.client import IncompleteRead
from collections import Counter
from itertools import chain
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlencode, urlsplit
from urllib.request import Request, urlopen

from build_4000_fixtures import FIELDS, atomic, profiles, write_rows
from build_800_fixtures import key

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / ".build/lyrics-batch2"
FIXTURES = ROOT / "scripts/fixtures"
BATCH1 = FIXTURES / "benchmark_partial_catalog.tsv"
CATALOG = FIXTURES / "batch2_4000_catalog.tsv"
VARIANTS = FIXTURES / "batch2_4000_profiles.tsv"

# Quotas are by seed cohort. A market or artist seed is not proof of the sung language.
# For version and guard strata the supplied recording metadata must also match the pattern.
GROUPS = [
    ("chinese_viral", "zh-Hans", "CN TW HK", "medley", 100, "流行歌曲串烧|抖音串烧|華語串燒|粵語串燒|熱門歌曲串燒|經典金曲串燒|情歌聯唱|流行聯唱|國語串燒|网络歌曲串烧"),
    ("chinese_viral", "zh-Hans", "CN TW HK", "dj", 240, "抖音DJ|DJ版|DJ混音|车载DJ|流行舞曲DJ|國語DJ|粵語DJ|慢搖DJ|DJ Remix|热门DJ|DJ抖音热歌|国风DJ"),
    ("chinese_viral", "zh-Hans", "CN TW HK", "cover", 190, "抖音翻唱|热门翻唱|網絡翻唱|女声翻唱|男声翻唱|热门翻唱版|翻唱合輯|女聲翻唱|國語翻唱|廣東歌翻唱|翻唱版|抖音神曲翻唱|經典情歌翻唱|国语经典翻唱|華語翻唱|粤语翻唱版|钢琴翻唱"),
    ("chinese_viral", "zh-Hans", "CN TW HK", "slowed", 140, "降调|0.8倍速|0.8x|慢速版|降調版|慢放版|慢速混响|加速版|升调版|Slowed 國語|Sped Up 国语|抖音加速"),
    ("chinese_viral", "zh-Hans", "CN TW HK", "soundtrack", 270, "短剧主题曲|网剧片尾曲|电视剧插曲|影视金曲|電視劇主題曲|微短劇主題曲|網劇插曲|短劇原聲|電視劇原聲|港劇主題曲|電影主題曲|短剧插曲"),
    ("chinese_viral", "zh-Hans", "CN TW HK", "chart", 60, ""),
    ("overseas_priority", "id", "ID", "regional", 300, "Tiara Andini|Bernadya|Maliq & D'Essentials|Hindia|Nadin Amizah|Fiersa Besari|Virgoun|Last Child|Kotak|Geisha|Peterpan|Afgan|Ungu|Repvblik|Gigi|Padi|For Revenge|Juicy Luicy|D'Masiv|Guyon Waton|Nella Kharisma"),
    ("overseas_priority", "ms", "MY", "regional", 200, "Aina Abdul|Ernie Zakri|Haqiem Rusli|Akim & The Majistret|Exists|Slam|Spoon|Iklim|U.K's|Wings|Spider|Masdo|Amir Jahari|Naim Daniel|Insomniacks|Sufian Suhaimi|Alyah|KRU|Najwa Latif|Misha Omar"),
    ("overseas_priority", "ja", "JP", "anime", 140, "アニメ 主題歌|アニソン OP|アニソン ED|アニメ オープニング|アニメ エンディング|アニメソング|特撮 主題歌|劇場版 アニメ 主題歌|アニメ 挿入歌|アニメ 主題歌 コレクション"),
    ("overseas_priority", "ja", "JP", "tv_size", 100, "アニメ TV Size|TVサイズ|アニソン TV Ver|テレビサイズ|TV Size anime|TVアニメ TV size|TV SIZE オープニング|テレビアニメ TVサイズ|TV edit アニメ|TV Size Ending|主題歌 テレビサイズ|仮面ライダー TV size|スーパー戦隊 TVサイズ|進撃の巨人 TV Size|機動戦士ガンダム TV size|ラブライブ TVサイズ|アイドルマスター TVサイズ|ポケモン TV Size|NARUTO TV Size|ONE PIECE TV Size|プリキュア TVサイズ|名探偵コナン TVサイズ|涼宮ハルヒ TVサイズ|デジモン TVサイズ"),
    ("overseas_priority", "ja", "JP", "vocaloid", 100, "初音ミク ボーカロイド|鏡音リン Vocaloid|巡音ルカ Vocaloid|GUMI Vocaloid|ボーカロイド|可不 Vocaloid|初音ミク|鏡音レン|v flower"),
    ("overseas_priority", "ja", "JP", "bilingual", 60, "アニメ anime bilingual|J Pop Anime Theme|ボカロ 海外|Vocaloid Japanese|アニメ Japanese version|アニメ English title|ゲーム Vocal Japanese|アニメ TV Size|Japanese anime opening romaji|Anime OST Japanese titles|ANISON アニソン|ONE PIECE 主題歌|ナルト 主題歌 Naruto Soundtrack|NARUTO original soundtrack|Vocaloid GUMI"),
    ("overseas_priority", "ko", "KR US", "indie", 100, "10cm|혁오 HYUKOH|검정치마 The Black Skirts|잔나비|새소년|실리카겔|wave to earth|92914|치즈 CHEEZE|Oohyo|옥상달빛|ADOY"),
    ("overseas_priority", "ko", "KR US", "hiphop", 100, "BewhY|Dynamic Duo|Epik High|Zico|Changmo|Leellamarz|pH-1|Justhis|Simon Dominic|Kid Milli|B.I|Giriboy|Beenzino"),
    ("overseas_priority", "ko", "KR US", "ost", 100, "드라마 OST|한국 드라마 OST|tvN OST|웹툰 OST|드라마 Original Soundtrack|한국 영화 OST|Korean drama OST|드라마 삽입곡"),
    ("global_long_tail", "th", "TH", "regional", 90, "Bodyslam|Tilly Birds|Three Man Down|Lipta|Scrubb|Slot Machine|Palmy|Getsunova|PiXXiE|TaitosmitH"),
    ("global_long_tail", "vi", "VN", "regional", 90, "Sơn Tùng M-TP|Mỹ Tâm|Đen Vâu|Vũ.|Bích Phương|Hoàng Thuỳ Linh|Hà Anh Tuấn|Hòa Minzy|Quang Hùng MasterD|Phương Mỹ Chi"),
    ("global_long_tail", "tl", "PH", "regional", 90, "Ben&Ben|Eraserheads|Parokya ni Edgar|December Avenue|Moira Dela Torre|Silent Sanctuary|Sponge Cola|Yeng Constantino|Kamikazee|Rivermaya|Hale"),
    ("global_long_tail", "pt", "BR", "regional", 90, "Marília Mendonça|Anavitória|Jorge e Mateus|Liniker|Djavan|Ludmilla|Emicida|Gilsons|BaianaSystem|Ana Castela"),
    ("global_long_tail", "es-419", "MX CO", "regional", 90, "Mon Laferte|Natalia Lafourcade|Carla Morrison|Café Tacvba|Los Bunkers|Morat|Juanes|Carlos Vives|Bomba Estéreo|Lila Downs"),
    ("global_long_tail", "en", "US GB", "indie_rap", 230, "Big Thief|Adrianne Lenker|Japanese Breakfast|Alvvays|Hop Along|Pinegrove|Soccer Mommy|Snail Mail|Sufjan Stevens|Little Simz|Denzel Curry|Vince Staples|Noname|Earl Sweatshirt|Aesop Rock|Open Mike Eagle|Sampha"),
    ("global_long_tail", "en", "US GB", "speed_edit", 120, "Sped Up|Slowed Reverb|Slow and Reverb|Sped Up version|Slowed + Reverb Remix|Nightcore Sped Up|Super Slowed|Hyper Speed|Slowed Edit|Sped Up Edit"),
    ("dirty_quality", "zh-Hans", "TW CN HK", "bilibili_long", 200, "哔哩哔哩|Bilibili|古風 歌曲|國風 合唱|古风 同人|虚拟歌手|洛天依|乐正绫|古风剧情歌|国风 原创 OST|动漫 插曲|广播剧 主题曲|双语 歌曲|合唱 古风|剧情版"),
    ("dirty_quality", "en", "US GB", "independent_release", 200, "lofi indie demo|indie bedroom pop demo|Bandcamp indie compilation|Soundcloud phonk|Soundcloud rap|Indie artist acoustic demo|Bedroom Pop Acoustic|Mt. Joy|The Microphones|Car Seat Headrest|Alex G|Horse Jumper of Love|duster|Weatherday|Crywank|Teen Suicide"),
    ("dirty_quality", "ja", "JP", "complex_title", 100, "東方 Vocal|ゲーム オリジナルサウンドトラック vocal|同人 音楽 Vocal|歌ってみた Vocaloid|アニメ キャラクターソング|ゲーム主題歌|同人 アレンジ"),
    ("dirty_quality", "ko", "KR US", "complex_title", 100, "드라마 OST Part|OST Korean Version|한국 OST Various Artists|드라마 Soundtrack Part|Korean English Version|Feat Korean rapper"),
    ("guard", "none", "JP US", "score", 100, "Joe Hisaishi Ghibli Soundtrack|Ryuichi Sakamoto BTTB|Hildur Guðnadóttir Chernobyl|Gustavo Santaolalla The Last of Us|Jeremy Soule Skyrim|ConcernedApe Stardew Valley|Austin Wintory Journey|Christopher Larkin Hollow Knight|C418 Minecraft Volume Alpha|Yoko Shimomura Kingdom Hearts Piano"),
    ("guard", "none", "US", "lofi", 80, "lofi instrumental beats|Lo-Fi Study Beats|Lofi Instrumental|Chillhop Instrumentals|lofi beat without vocals|lofi piano beats|Sleepy Fish Chillhop|Jinsang Instrumentals"),
    ("guard", "none", "US", "noise_asmr", 70, "brown noise|pink noise|white noise sleep|rain sounds asmr|fan noise|ambient white noise|ASMR tapping no talking|ocean sounds sleep|rain sounds no music"),
    ("guard", "none", "US", "backing", 75, "Ameritz Karaoke|Karaoke Version|Karaoke backing track|Off Vocal Instrumental|Piano Accompaniment|Guitar backing track|Backing Tracks in all keys"),
    ("guard", "none", "US GB", "podcast", 75, "NPR News Now|Up First|The Indicator from Planet Money|BBC Global News Podcast|BBC 6 Minute English|TED Talks Daily|The Daily Show Ears Edition|Conan O’Brien Needs A Friend|Wait Wait Don't Tell Me|The Journal|The Daily Stoic|NPR Short Wave"),
]
PATTERNS = {
    "medley": r"串[烧燒]|[联聯]唱|\bmedley\b",
    "dj": r"\bdj\b|混音|remix",
    "cover": r"翻唱|\bcover(?:ed)?\b",
    "slowed": r"0[.．]8\s*[x倍]?|[降升][调調]|慢[速放]|加速|slowed|sped[ -]?up",
    "soundtrack": r"短[剧劇]|[影電电][视視影]|片[头頭尾]曲|主[题題]曲|插曲|原[声聲]|\bost\b",
    "anime": r"アニメ|アニソン|特撮|アニメーション|\banime\b|\bopening\b|\bending\b",
    "tv_size": r"TV[\s.\-]*(?:size|ver(?:sion)?|edit|cut)|テレビサイズ|TVアニメサイズ",
    "vocaloid": r"ボカロ|ボーカロイド|vocaloid|初音ミク|鏡音[リンレン]+|巡音ルカ|gumi|可不|flower",
    "bilingual": r"[ぁ-ゖァ-ヺ一-龯].*(?:[-–—/／:：]|[（(]).*[A-Z]{3}|[A-Z]{3}.*(?:[-–—/／:：]|[（(]).*[ぁ-ゖァ-ヺ一-龯]",
    "ost": r"\bost\b|soundtrack|드라마",
    "speed_edit": r"sped[ -]?up|slowed|nightcore|speed[ -]?up",
    "complex_title": r"[（(\[【][^）)\]】]{3,}[）)\]】]|\s[–—|/]\s",
    "score": r"skyrim|hollow knight|stardew valley|minecraft|chernobyl|the last of us|ghibli|kingdom hearts piano|bttb|journey",
    "lofi": r"\blo[ -]?fi\b|\bchillhop\b",
    "noise_asmr": r"white noise|pink noise|brown noise|fan noise|rain sounds|ocean sounds|asmr",
    "backing": r"karaoke|backing track|off[ -]?vocal|accompaniment|instrumental|伴奏",
}
INDIE_ARTIST_GROUPS = {"regional", "indie", "hiphop", "indie_rap"}

def identities(row):
    title, artist = key(row["title"]), key(row["artist"])
    return frozenset((row["id"], (title, artist)))


def batch1_keys():
    with BATCH1.open(encoding="utf-8", newline="") as handle:
        rows = list(csv.DictReader(handle, delimiter="\t"))
    if len(rows) != 3600 or len({row["id"] for row in rows}) != 3600:
        raise ValueError("Batch 1 exclusions require exactly 3,600 existing IDs")
    return set().union(*(identities(row) for row in rows))


class Archive:
    def __init__(self, offline):
        self.directory = WORK / "metadata"
        self.directory.mkdir(parents=True, exist_ok=True)
        self.offline = offline
        self.ready = {}
        self.empties = Counter()
        self.transport_failures = Counter()

    def fetch(self, endpoint, params, *, post=False):
        encoded = urlencode(params, quote_via=quote)
        url, data = (endpoint, encoded.encode()) if post else (endpoint + ("?" + encoded if encoded else ""), None)
        digest = hashlib.sha256((endpoint + "\n" + encoded + ("\nPOST" if post else "")).encode()).hexdigest()
        saved = self.directory / (digest + ".json")
        if saved.exists():
            return json.loads(saved.read_bytes())
        host = urlsplit(url).hostname
        if self.offline or self.empties[host] >= 5 or self.transport_failures[host] >= 3:
            return {}
        headers = {"User-Agent": "NotchMuseBenchmark/2.0", "Accept": "application/json"}
        if host == "music.163.com":
            headers.update(Referer="https://music.163.com/", **{"Content-Type": "application/x-www-form-urlencoded"})
        for attempt in range(3):
            time.sleep(max(0, self.ready.get(host, 0) - time.monotonic()))
            self.ready[host] = time.monotonic() + (3.4 if host == "itunes.apple.com" else 1.2)
            status, fields, body, final, error = None, [], b"", url, None
            try:
                try:
                    response = urlopen(Request(url, headers=headers, data=data), timeout=16)
                except HTTPError as http_error:
                    response = http_error
                with response:
                    status, fields, final = response.status, list(response.headers.items()), response.url
                    body = response.read()
            except IncompleteRead as exc:
                body, error = exc.partial, "incomplete_response_body"
            except (URLError, OSError) as exc:
                error = str(exc)
            receipt = self.directory / f"{digest}-{time.time_ns()}.attempt"
            atomic(receipt.with_suffix(".body"), body)
            atomic(receipt, json.dumps(dict(url=url, method="POST" if post else "GET", form=encoded if post else None,
                                           status=status, headers=fields, final_url=final, error=error,
                                           body_file=receipt.with_suffix(".body").name)).encode())
            self.transport_failures[host] = self.transport_failures[host] + 1 if error else 0
            if status == 429 or (status is not None and status >= 500):
                raise RuntimeError(f"{host} returned HTTP {status}; stopped to preserve the quota gate ({receipt.name})")
            if status == 200 and not body and not error:
                self.empties[host] += 1
                return {}
            self.empties[host] = 0
            if status == 200 and not error:
                try:
                    result = json.loads(body)
                    if isinstance(result, dict):
                        atomic(saved, body)
                        return result
                except ValueError:
                    pass
            if self.transport_failures[host] >= 3 or (not error and status not in (None, 408)):
                break
            self.ready[host] = max(self.ready[host], time.monotonic() + 4 * 2 ** attempt)
        return {}


def search(archive, source, market, term, artist_query, specialty):
    if source == "itunes":
        params = dict(term=term, country=market, media="music", entity="song", limit=160)
        if artist_query:
            params["attribute"] = "artistTerm"
        if specialty == "podcast":
            shows = archive.fetch("https://itunes.apple.com/search",
                                  dict(term=term, country=market, media="podcast", entity="podcast", limit=8))
            candidates = [show for show in shows.get("results", []) if show.get("collectionId")]
            matching = [show for show in candidates if key(term) in key(show.get("collectionName", ""))]
            feed = (matching or candidates)[:1]
            return list(chain.from_iterable(archive.fetch("https://itunes.apple.com/lookup",
                        dict(id=show["collectionId"], country=market, entity="podcastEpisode", limit=45)).get("results", [])
                        for show in feed))
        return archive.fetch("https://itunes.apple.com/search", params).get("results", [])
    if source == "netease":
        payload = archive.fetch("https://music.163.com/api/search/get",
                                dict(s=term, type=1, limit=80, offset=0), post=True)
        return (payload.get("result") or {}).get("songs", [])
    payload = archive.fetch("http://mobilecdn.kugou.com/api/v3/search/song",
                            dict(keyword=term, page=1, pagesize=60, format="json"))
    return (payload.get("data") or {}).get("info", [])


def chart(archive, market):
    if market == "CN":
        for identifier in (3778678, 19723756, 3779629, 2884035):
            data = archive.fetch("https://music.163.com/api/playlist/detail", dict(id=identifier))
            tracks = (data.get("result") or data.get("playlist") or {}).get("tracks", [])
            for item in tracks:
                if re.search(r"[一-龯]", item.get("name") or ""):
                    yield "netease", item
    else:
        endpoint = f"https://itunes.apple.com/{market.lower()}/rss/topsongs/limit=100/json"
        items = (archive.fetch(endpoint, {}).get("feed") or {}).get("entry", [])
        ids = [item.get("id", {}).get("attributes", {}).get("im:id") for item in items
               if re.search(r"[一-龯]", item.get("im:name", {}).get("label", ""))]
        ids = [identifier for identifier in ids if identifier]
        lookup = {}
        for start in range(0, len(ids), 40):
            payload = archive.fetch("https://itunes.apple.com/lookup",
                                    dict(id=",".join(ids[start:start + 40]), country=market, entity="song"))
            lookup.update((str(item["trackId"]), item) for item in payload.get("results", []) if item.get("trackId"))
        for identifier in ids:
            if identifier in lookup:
                yield "itunes", lookup[identifier]


def record(item, source, market, bucket, language, specialty):
    if source == "itunes":
        if specialty == "podcast" and item.get("kind") not in ("podcast-episode", "podcastEpisode"):
            return None
        identifier = item.get("trackId")
        title, artist, album = (item.get(k) for k in ("trackName", "artistName", "collectionName"))
        if specialty == "podcast":
            artist = artist or album
        milliseconds = item.get("trackTimeMillis")
    elif source == "netease":
        identifier, title = item.get("id"), item.get("name")
        artist = ", ".join(a.get("name", "") for a in (item.get("artists") or item.get("ar") or []))
        album = (item.get("album") or item.get("al") or {}).get("name")
        milliseconds = item.get("duration") or item.get("dt")
    else:
        identifier, title, artist = (item.get(k) for k in ("hash", "songname", "singername"))
        album = item.get("album_name")
        seconds = item.get("duration")
        milliseconds = seconds * 1000 if isinstance(seconds, (int, float)) else None
    if not identifier or not title or not artist or not isinstance(milliseconds, (int, float)):
        return None
    if not 12000 <= milliseconds <= (10800000 if specialty == "podcast" else 1200000):
        return None
    check = PATTERNS.get(specialty)
    # Recording-version proof must come from the recording title.
    field = title if specialty in {"medley", "dj", "cover", "slowed", "speed_edit", "tv_size", "bilingual", "complex_title"} else f"{title} {artist} {album or ''}"
    if check and not re.search(check, field, re.I if isinstance(check, str) else 0):
        return None
    return dict(zip(FIELDS, (f"{source}:{identifier}", bucket, language, title, artist, album or "",
                             f"{milliseconds / 1000:.3f}", f"{source}:{market}:{specialty}")))


def converted(row):
    # Dirt is applied at the software input boundary. The catalog keeps the
    # actual release metadata and never claims a Bilibili/Bandcamp source.
    for item in profiles(row):
        if row["metadata_source"].endswith(":bilibili_long") and item["profile"] == "youtube":
            item.update(title=f'【搬運｜雙語字幕】 {row["artist"]} - {row["title"]} (Official Video) [4K]',
                        artist=f'{row["artist"]} - Topic')
        if row["metadata_source"].endswith(":independent_release") and item["profile"] == "local_file":
            item.update(title=f'01. {row["artist"]} - {row["title"]} [Bandcamp].flac', artist="")
        yield item


def collect(archive, seen, *, log):
    rows, quotas = [], {}
    for bucket, language, markets, specialty, quota, terms in GROUPS:
        pool = []
        artists = specialty in INDIE_ARTIST_GROUPS
        sources = ("kugou", "netease", "itunes") if bucket == "chinese_viral" else ("itunes",)
        # Round-robin the top results across providers, queries and markets.
        sources_used = Counter()
        if specialty == "chart":
            for market in markets.split():
                rows_in_market = [record(item, source, market, bucket, language, specialty)
                                  for source, item in chart(archive, market)]
                pool.append(list(filter(None, rows_in_market)))
        for term in filter(None, terms.split("|")):
            for market in markets.split():
                for source in sources if market == markets.split()[0] else ("itunes",):
                    candidates = search(archive, source, market, term, artists, specialty)
                    subset = []
                    for item in candidates:
                        row = record(item, source, market, bucket, language, specialty)
                        if row and (not artists or key(term) in key(row["artist"])):
                            subset.append(row)
                    if subset:
                        pool.append(subset)
            if len(pool) >= 5:
                available = {key_ for group in pool for row in group if seen.isdisjoint(identities(row))
                             for key_ in identities(row) if isinstance(key_, tuple)}
                covered = {row["metadata_source"].split(":")[0] for group in pool for row in group}
                if len(available) >= quota * 1.2 and (bucket != "chinese_viral" or len(covered) == 3):
                    break
        count, active = 0, list(map(iter, pool))
        while active and count < quota:
            more = []
            for source_rows in active:
                for row in source_rows:
                    identity = identities(row)
                    if not seen.isdisjoint(identity):
                        continue
                    seen.update(identity)
                    rows.append(row)
                    sources_used[row["metadata_source"].split(":")[0]] += 1
                    count += 1
                    more.append(source_rows)
                    break
                if count == quota:
                    break
            active = more
        name = f"{bucket}/{language}/{specialty}"
        quotas[name] = dict(actual=count, target=quota, sources=sources_used)
        print(f"{name} {count}/{quota} {dict(sources_used)}", file=log, flush=True)
        write_rows(WORK / "candidate-catalog.tsv", FIELDS, rows)
        atomic(WORK / "catalog-progress.json", json.dumps(quotas, ensure_ascii=False, indent=2).encode())
    return rows, quotas


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--offline", action="store_true", help="Rebuild only from frozen responses")
    args = parser.parse_args()
    WORK.mkdir(parents=True, exist_ok=True)
    with (WORK / "metadata.lock").open("a") as lock, (WORK / "catalog.log").open("a") as log:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        original = hashlib.sha256(BATCH1.read_bytes()).hexdigest()
        rows, quotas = collect(Archive(args.offline), batch1_keys(), log=log)
        if hashlib.sha256(BATCH1.read_bytes()).hexdigest() != original:
            raise ValueError("Batch 1 fixture changed during construction")
        if len(rows) != 4000 or any(s["actual"] != s["target"] for s in quotas.values()):
            raise SystemExit(f"Frozen candidates: {len(rows)}/4000. See {WORK / 'catalog-progress.json'}")
        write_rows(CATALOG, FIELDS, rows)
        write_rows(VARIANTS, FIELDS + ["profile", "player"], chain.from_iterable(map(converted, rows)))


if __name__ == "__main__":
    main()
