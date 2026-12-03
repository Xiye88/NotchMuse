#!/usr/bin/env python3
"""Freeze metadata responses and build the Round 1 recording and player fixtures."""
import argparse
import csv
import hashlib
import itertools
import json
import re
import sys
import time
from collections import Counter
from datetime import datetime, timezone
from email.utils import parsedate_to_datetime
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlencode
from urllib.request import Request, urlopen

from build_800_fixtures import GUARD_ALBUMS, VARIANT, VERSION, key, youtube

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / ".build/lyrics-4000"
FIELDS = "id bucket language title artist album duration metadata_source".split()
PROFILES = ("standard", "domestic", "soda", "youtube", "local_file")
# Language is a seed/cohort label. Metadata does not establish the sung language.
GROUPS = [
    ("chinese", "zh-Hans", "TW", 600, "周杰倫|林俊傑|孫燕姿|蔡依林|五月天|張惠妹|田馥甄|王力宏|李榮浩|周深|毛不易|薛之謙|趙雷|汪蘇瀧|告五人|陳粒|林宥嘉|張韶涵|梁靜茹|許嵩|陶喆|光良|任然|李宇春"),
    ("chinese", "yue", "HK", 300, "陳奕迅|張國榮|梅艷芳|Beyond|容祖兒|陳慧琳|王菲|張學友|楊千嬅|李克勤|古巨基|許冠傑|謝安琪|衛蘭|張敬軒|鄭秀文|RubberBand|林子祥"),
    ("western", "en", "US", 350, "Taylor Swift|Adele|Billie Eilish|The Weeknd|Lady Gaga|Bruno Mars|Dua Lipa|Ed Sheeran|Katy Perry|Olivia Rodrigo|Sabrina Carpenter|Ariana Grande"),
    ("western", "en", "US", 275, "Coldplay|Linkin Park|Queen|Paramore|Fall Out Boy|The Killers|The Strokes|Foo Fighters|Green Day|Imagine Dragons"),
    ("western", "en", "US", 275, "Beyoncé|SZA|Rihanna|Kendrick Lamar|J. Cole|Alicia Keys|Lauryn Hill|Nas|Outkast|Usher|Frank Ocean|Missy Elliott"),
    ("japan", "ja", "JP", 500, "宇多田ヒカル|Aimer|YOASOBI|米津玄師|LiSA|椎名林檎|RADWIMPS|ポルノグラフィティ|King Gnu|Official髭男dism|あいみょん|BUMP OF CHICKEN|Mrs. GREEN APPLE|緑黄色社会|Eve|King & Prince"),
    ("korea", "ko", "US", 350, "BTS|BLACKPINK|TWICE|IU|NewJeans|Red Velvet|SEVENTEEN|Girls' Generation|SHINee|Stray Kids|EXO|DAY6|aespa|IVE"),
    ("southeast_asia", "id", "ID", 250, "Raisa|Tulus|NOAH|Dewa 19|Sheila On 7|Mahalini|Lyodra|Isyana Sarasvati|Yura Yunita|Rossa|Judika|Nidji"),
    ("southeast_asia", "ms", "MY", 200, "Siti Nurhaliza|Yuna|Faizal Tahir|Aizat Amdan|Search|Ella|Hujan|Bunkface|Dayang Nurfaizah|Hafiz Suip|Noh Salleh|Anuar Zain"),
    ("europe", "it", "IT", 120, "Laura Pausini|Eros Ramazzotti|Tiziano Ferro|Giorgia|Marco Mengoni|Ultimo|Ligabue"),
    ("europe", "es", "ES", 60, "Alejandro Sanz|Rosalía|Aitana|La Oreja de Van Gogh|Pablo Alborán|Vetusta Morla"),
    ("europe", "fr", "FR", 60, "Stromae|Angèle|Zaz|Francis Cabrel|Mylène Farmer|Vianney"),
    ("europe", "de", "DE", 60, "Herbert Grönemeyer|Wir sind Helden|Clueso|AnnenMayKantereit|Die Ärzte|Die Toten Hosen"),
]
TARGETS = dict(chinese=900, western=900, japan=500, korea=350, southeast_asia=450,
               europe=300, soda_special=400, guard=200)
GUARDS = {"piano": 65, "instrumental": 65, "backing": 40, "live": 30}
INSTRUMENTAL_ALBUMS = {
    **GUARD_ALBUMS,
    "Tycho": ("Dive", "Awake", "Epoch", "Past Is Prologue"),
    "God Is an Astronaut": ("All Is Violent, All Is Bright", "Far From Refuge", "Age of the Fifth Sun", "Origins"),
    "This Will Destroy You": ("Young Mountain", "This Will Destroy You", "Tunnel Blanket", "Another Language"),
    "Ryuichi Sakamoto": ("1996", "BTTB", "Playing the Piano", "Piano Works"),
}
SODA_TYPES = {
    "medley": (r"串烧|串燒|联唱|聯唱|medley", "串烧|热门歌曲串烧|粤语串烧|流行串烧|经典串烧"),
    "dj": (r"\bdj\b|DJ版|DJ版本|DJ混音", "DJ版|热门DJ|抖音DJ|DJ舞曲|车载DJ"),
    "cover": (r"翻唱|cover|戏腔版|男女对唱", "抖音翻唱|热门翻唱|翻唱版|抖音神曲翻唱"),
    "slowed": (r"0[.．][78]|降调|降調|slowed|慢速", "0.8x|0.8倍速|降调|慢速版|slowed"),
    "albumless": (None, "抖音热歌|热门新歌|网络热歌|抖音神曲|热门音乐"),
}
SODA_PARAMS = dict(aid="386088", app_name="luna_pc", device_id="7382026773187073251",
                   install_id="7392026773187073251", did="7382026773187073251",
                   iid="7392026773187073251", device_platform="PC", device_type="pc",
                   version_code="2.1.0", version_name="2.1.0")
JP_TV_SIZE = re.compile(r"TV[\s.-]*(?:size|ver(?:sion)?)|テレビサイズ", re.I)
JP_BILINGUAL = re.compile(r"[ぁ-ゖァ-ヺ一-龯].*(?:[-–—/／]|[（(]).*[A-Z]{3}", re.I)
SODA_HEADERS = {"User-Agent": "LunaPC/2.1.0(12292405)", "Referer": "https://api.qishui.com/"}


def atomic(path, data):
    temp = path.with_suffix(path.suffix + ".tmp")
    temp.write_bytes(data)
    temp.replace(path)


class MetadataHTTP:
    def __init__(self, directory, offline):
        self.directory = directory
        directory.mkdir(parents=True, exist_ok=True)
        self.offline = offline
        self.ready = 0.0
        self.last_usable = False

    def fetch(self, endpoint, params, field, headers=None):
        url = f"{endpoint}?{urlencode(params, quote_via=quote)}"
        digest = hashlib.sha256(url.encode()).hexdigest()
        frozen = self.directory / f"{digest}.json"
        self.last_usable = False
        if frozen.exists():
            self.last_usable = True
            return json.loads(frozen.read_text())[field]
        if self.offline:
            return []
        run = str(time.time_ns())
        for attempt in range(3):
            time.sleep(max(0, self.ready - time.monotonic()))
            self.ready = time.monotonic() + 3.2
            status, fields, body, final_url, failure = None, [], b"", url, None
            delay = 0
            try:
                request = Request(url, headers=headers or {})
                try:
                    response = urlopen(request, timeout=25)
                except HTTPError as error:
                    response = error
                with response:
                    status, fields, final_url = response.status, list(response.headers.items()), response.url
                    body = response.read()
                    retry_after = response.headers.get("Retry-After")
                    if retry_after:
                        try:
                            delay = float(retry_after)
                        except ValueError:
                            try:
                                delay = (parsedate_to_datetime(retry_after) - datetime.now(timezone.utc)).total_seconds()
                            except (ValueError, TypeError):
                                pass
            except (OSError, URLError) as error:
                failure = str(error)
            prefix = self.directory / f"{digest}-{run}-{attempt}"
            atomic(prefix.with_suffix(".body"), body)
            evidence = dict(url=url, final_url=final_url, status=status, headers=fields,
                            transport_error=failure, body_file=prefix.with_suffix(".body").name)
            atomic(prefix.with_suffix(".json"), json.dumps(evidence).encode())
            try:
                payload = json.loads(body)
                rows = payload[field]
                if status == 200 and isinstance(rows, list):
                    atomic(frozen, body)
                    self.last_usable = True
                    print(f"{params.get('term', params.get('q'))}: {len(rows)}", flush=True)
                    return rows
            except (ValueError, KeyError, TypeError):
                pass
            print(f"{params.get('term', params.get('q'))}: HTTP {status}, {len(body)} bytes {failure or ''}",
                  file=sys.stderr, flush=True)
            if status is not None and status not in (200, 408, 429) and status < 500:
                break
            self.ready = max(self.ready, time.monotonic() + max(delay, 4 * (2 ** attempt), 60 if status == 429 else 0))
        return []


def itunes(http, market, term, *, artist=True):
    params = dict(term=term, country=market, media="music", entity="song", limit=120)
    if artist:
        params["attribute"] = "artistTerm"
    return http.fetch("https://itunes.apple.com/search", params, "results")


def apple_record(item, bucket, language, market, variant=""):
    title, artist, album = (item.get(k, "") for k in ("trackName", "artistName", "collectionName"))
    duration, identifier = item.get("trackTimeMillis", 0), item.get("trackId")
    if not (title and artist and album and identifier and 45_000 <= duration <= 540_000):
        return None
    return dict(zip(FIELDS, (f"itunes:{identifier}", bucket, language, title, artist,
                             album, f"{duration / 1000:.3f}", f"itunes:{market}{variant}")))


def artist_pool(http, bucket, language, market, artist):
    for item in itunes(http, market, artist):
        record = apple_record(item, bucket, language, market)
        if record and key(artist) in key(record["artist"]) and not VERSION.search(record["title"] + " " + record["album"]):
            if language == "ja" and JP_TV_SIZE.search(record["title"]):
                record["metadata_source"] += ":tv_size"
            yield record


def select(pools, quota, seen, distinct_versions=False):
    selected = []
    for level in itertools.zip_longest(*pools):
        for row in filter(None, level):
            title = row["title"] if distinct_versions else VARIANT.sub("", row["title"])
            identities = (row["id"], (key(title), key(row["artist"])))
            if any(identity in seen for identity in identities):
                continue
            seen.update(identities)
            selected.append(row)
            if len(selected) == quota:
                return selected
    return selected


def guard_pool(http, market, term, kind, artist=False):
    for item in itunes(http, market, term, artist=artist):
        row = apple_record(item, "guard", "none" if kind != "live" else "en", market, f":{kind}")
        if row is None:
            continue
        title_album = row["title"] + " " + row["album"]
        if kind in ("piano", "instrumental"):
            if key(row["artist"]) != key(term) or not any(
                    key(row["album"]).startswith(key(album)) for album in INSTRUMENTAL_ALBUMS[term]):
                continue
        elif kind == "backing":
            if not re.search(r"backing track|instrumental|karaoke|伴奏", title_album, re.I):
                continue
        elif not re.search(r"\blive\b|concert", title_album, re.I):
            continue
        yield row


def soda_rows(http, seen):
    rows = []
    titles = []
    with (ROOT / "scripts/fixtures/benchmark_800_catalog.tsv").open(encoding="utf-8", newline="") as file:
        for row in csv.DictReader(file, delimiter="\t"):
            if row["bucket"] in ("viral_chart_ost", "mainland_online"):
                titles.append(re.split(r"[(（]", row["title"], maxsplit=1)[0])
    valid_response = False
    for kind, (pattern, seeds) in SODA_TYPES.items():
        broad = seeds.split("|")
        terms = broad + [f"{title} {broad[0]}" for title in dict.fromkeys(titles)]
        count_before = len(rows)
        for index, query in enumerate(terms):
            params = dict(SODA_PARAMS, q=query, cursor="", search_id="", search_method="input")
            groups = http.fetch("https://api.qishui.com/luna/pc/search/track", params, "result_groups", SODA_HEADERS)
            valid_response |= http.last_usable
            pool = []
            for group in groups:
                for item in group.get("data", []):
                    if item.get("meta", {}).get("item_type") != "track":
                        continue
                    track = item.get("entity", {}).get("track") or {}
                    title, duration, identifier = track.get("name"), track.get("duration"), track.get("id")
                    artists = ", ".join(a["name"] for a in track.get("artists", []) if a.get("name"))
                    album = (track.get("album") or {}).get("name") or ""
                    if not (title and artists and identifier and isinstance(duration, int) and duration > 0):
                        continue
                    if not (re.search(pattern, title, re.I) if pattern else not album.strip()):
                        continue
                    pool.append(dict(zip(FIELDS, (f"soda:{identifier}", "soda_special", "und", title,
                                                 artists, album, f"{duration / 1000:.3f}", f"soda:search:{kind}"))))
            rows.extend(select([pool], 80 - (len(rows) - count_before), seen, distinct_versions=True))
            if len(rows) - count_before == 80:
                break
            if index == 2 and not valid_response and not http.offline:
                print("Soda search: three queries returned no usable response; ending live catalog probes.",
                      file=sys.stderr)
                return rows
    return rows


def profiles(row):
    identifier = row["id"]
    index = int(hashlib.sha256(identifier.encode()).hexdigest()[:8], 16)
    title, artist, album, duration = (row[k] for k in ("title", "artist", "album", "duration"))
    for profile in PROFILES:
        converted = dict(row, profile=profile)
        if profile == "standard":
            converted["player"] = ("Apple Music", "Spotify")[index % 2]
        elif profile == "domestic":
            converted["player"] = ("NetEase Cloud Music", "QQ Music", "Kugou Music")[index % 3]
            if index % 3 != 0:
                converted["album"] = ""
        elif profile == "soda":
            converted["player"] = "Soda Music"
            if not identifier.startswith("soda:") and index % 3 == 0:
                converted["album"] = ""
        elif profile == "youtube":
            _, converted["title"], converted["artist"], converted["album"], *_ = youtube(
                (row["bucket"], title, artist, album, duration, identifier, ""), index)
            converted.update(player="YouTube Music", duration=f"{float(duration) + 15:.3f}")
        else:
            player = ("IINA", "foobar2000", "VLC")[index % 3]
            filename = (f"01. {artist} - {title}.flac", f"{artist} - {title}.mp3", f"03 - {title}.m4a")[index % 3]
            converted.update(player=player, title=filename, artist="" if index % 3 != 2 else artist, album="")
        yield converted


def apportion(groups, target):
    total = sum(map(len, groups.values()))
    allocations = {group: len(pool) * target // total for group, pool in groups.items()}
    remaining = target - sum(allocations.values())
    ranking = sorted(groups, key=lambda group: (-(len(groups[group]) * target % total), group))
    for group in ranking[:remaining]:
        allocations[group] += 1
    return allocations


def stratified(rows, target):
    buckets = {}
    for row in rows:
        buckets.setdefault(row["bucket"], []).append(row)
    allocation = apportion(buckets, target)
    picked = []
    for bucket, rows in buckets.items():
        groups = {}
        for row in rows:
            subtype = row["metadata_source"].split(":")[-1] if bucket in ("guard", "soda_special") else ""
            groups.setdefault((row["language"], subtype), []).append(row)
        for group, count in apportion(groups, allocation[bucket]).items():
            ranking = sorted(groups[group], key=lambda row: hashlib.sha256(f"round1:{row['id']}".encode()).digest())
            picked.extend(ranking[:count])
    return picked


def write_rows(path, fields, rows):
    temp = path.with_suffix(".tmp")
    with temp.open("w", encoding="utf-8", newline="") as output:
        writer = csv.writer(output, delimiter="\t", lineterminator="\n", quoting=csv.QUOTE_NONE, quotechar=None)
        writer.writerow(fields)
        writer.writerows([re.sub(r"[\r\n\t]", " ", str(row[field])) for field in fields] for row in rows)
    temp.replace(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cache", type=Path, default=CACHE / "metadata")
    parser.add_argument("--output", type=Path, default=ROOT / "scripts/fixtures")
    parser.add_argument("--offline", action="store_true")
    parser.add_argument("--skip-soda-network", action="store_true", help="Reuse any frozen Soda payloads and continue iTunes collection.")
    args = parser.parse_args()
    http = MetadataHTTP(args.cache, args.offline)
    rows, seen, deficits = [], set(), {}
    # Exhaust the independent Soda check first so its availability is known early.
    soda_http = MetadataHTTP(args.cache, True) if args.skip_soda_network else http
    rows.extend(soda_rows(soda_http, seen))
    for bucket, language, market, count, artists in GROUPS:
        pools = [list(artist_pool(http, bucket, language, market, artist)) for artist in artists.split("|")]
        specialized = []
        if bucket == "japan":
            tv = [row for pool in pools for row in pool if JP_TV_SIZE.search(row["title"])]
            for term in ("アニメ TV Size", "TVサイズ", "TV Size anime", "アニソン TV Ver"):
                for item in itunes(http, market, term, artist=False):
                    record = apple_record(item, bucket, language, market, ":tv_size")
                    if record and JP_TV_SIZE.search(record["title"]):
                        tv.append(record)
            specialized.extend(select([tv], 25, seen, distinct_versions=True))
            bilingual = [row for pool in pools for row in pool if JP_BILINGUAL.search(row["title"])]
            specialized.extend(select([bilingual], 25, seen))
            for row in specialized:
                if not row["metadata_source"].endswith(":tv_size"):
                    row["metadata_source"] += ":bilingual_title"
            variants = Counter(r["metadata_source"].split(":")[-1] for r in specialized)
            print(f"japan variant targets 25 each: {dict(variants)}", flush=True)
        group = specialized + select(pools, count - len(specialized), seen)
        rows.extend(group)
        if len(group) != count:
            deficits[f"{bucket}/{language}/{count}"] = count - len(group)
        print(f"{bucket}/{language}: {len(group)}/{count}", flush=True)
    guard_seeds = {
        "piano": ("US", ("Yiruma", "Ludovico Einaudi", "Joe Hisaishi", "Nils Frahm"), True),
        "instrumental": ("US", ("Max Richter", "Explosions in the Sky", "Ólafur Arnalds", "Brian Eno",
                                "Tycho", "God Is an Astronaut", "This Will Destroy You", "Ryuichi Sakamoto"), True),
        "backing": ("US", ("Karaoke Version", "Ameritz Karaoke", "Karaoke Backing Track"), False),
        "live": ("US", ("Queen Live at Wembley", "Coldplay Live 2012", "Adele Live at the Royal Albert Hall",
                        "Taylor Swift Live from Paris", "Nirvana Live at Reading", "Green Day Bullet in a Bible",
                        "Linkin Park Live in Texas", "Ed Sheeran Live at Wembley"), False),
    }
    for kind, (market, terms, artists) in guard_seeds.items():
        group = select([list(guard_pool(http, market, term, kind, artists)) for term in terms],
                       GUARDS[kind], seen, distinct_versions=True)
        rows.extend(group)
        print(f"guard/{kind}: {len(group)}/{GUARDS[kind]}", flush=True)
        if len(group) != GUARDS[kind]:
            deficits[f"guard/{kind}"] = GUARDS[kind] - len(group)
    counts = Counter(row["bucket"] for row in rows)
    full = counts == TARGETS
    output = args.output if full else args.cache.parent / "partial-fixtures"
    output.mkdir(parents=True, exist_ok=True)
    catalog = "benchmark_4000_catalog.tsv" if full else "benchmark_partial_catalog.tsv"
    live = "benchmark_500_live.tsv" if full else "benchmark_partial_live.tsv"
    write_rows(output / catalog, FIELDS, rows)
    write_rows(output / "benchmark_profiles.tsv", FIELDS + ["profile", "player"],
               itertools.chain.from_iterable(map(profiles, rows)))
    if rows:
        write_rows(output / live, FIELDS, stratified(rows, 500 if full else min(len(rows), round(len(rows) / 8))))
    if counts["soda_special"] != TARGETS["soda_special"]:
        deficits["soda_special"] = TARGETS["soda_special"] - counts["soda_special"]
    print(json.dumps(dict(counts=counts, targets=TARGETS, deficits=deficits, output=str(output)), ensure_ascii=False))
    return 0 if full else 2


if __name__ == "__main__":
    sys.exit(main())
