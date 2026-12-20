"""Private correction queue. Only explicit operator actions change the public catalog."""
from collections import Counter
from contextlib import closing, contextmanager
import hashlib
import json
import os
from pathlib import Path
import re
import sqlite3
import threading
import time
import unicodedata

MAX_BYTES = 8192
FIELDS = set("""recording_key platform native_track_id isrc title artist album duration_seconds
search_title search_artist auto_failure_reason auto_sources chosen_provider chosen_provider_id
document_hash app_version rules_version client_ts""".split())
PROVIDERS = {"NetEase", "QQ", "Kugou", "LRCLIB", "LRCMux", "Soda", "AMLL"}
PRIVATE = re.compile(
    r"[/\\@<>\x00-\x1f\x7f]|(?:%2f|%5c|%40)|(?:token|password|secret|authorization|cookie|"
    r"bearer|account|offset|email|api[_-]?key|javascript:|data:|file:|sk-|ghp_|eyJ[\w-]+\.)"
    r"|\[\d+:\d+|(?:^|\s)\S+\.(?:lrc|mp3|flac|wav|m4a)\b", re.I)
SCHEMA = """
CREATE TABLE IF NOT EXISTS corrections(
    id INTEGER PRIMARY KEY, key TEXT NOT NULL, fingerprint TEXT UNIQUE, payload TEXT NOT NULL,
    state TEXT DEFAULT 'pending' CHECK(state IN ('pending','verified','rejected','revoked')),
    reviewer TEXT, evidence TEXT, verified_at INTEGER, reason TEXT);
CREATE UNIQUE INDEX IF NOT EXISTS one_verified ON corrections(key) WHERE state='verified';
CREATE TABLE IF NOT EXISTS catalogs(version INTEGER PRIMARY KEY, ids TEXT, action TEXT, changed_at INTEGER);
INSERT OR IGNORE INTO catalogs VALUES (0,'[]','initial',0);
"""
_lock = threading.Lock()
_counts = {}
_salt = os.urandom(32)


def admit(ip, device):
    # Per-process, short-lived counters only. No identifier enters the queue.
    minute = int(time.time() // 60)
    with _lock:
        if _counts.get("minute") != minute:
            _counts.clear()
            _counts["minute"] = minute
        for identity, limit in [(ip, 60), (device, 12)]:
            if identity:
                key = hashlib.sha256(_salt + identity.encode()).digest()
                _counts[key] = _counts.get(key, 0) + 1
                if _counts[key] > limit:
                    return False
    return True


def canonical(value):
    return json.dumps(value, sort_keys=True, ensure_ascii=False, separators=(",", ":"), allow_nan=False)


def digest(value):
    return hashlib.sha256(canonical(value).encode()).hexdigest()


def require(ok):
    if not ok:
        raise ValueError("Invalid correction or review transition")


def safe(value, limit=160):
    return (isinstance(value, str) and len(value) <= limit and value.isprintable()
            and not PRIVATE.search(unicodedata.normalize("NFKC", value)))


def validate(p):
    require(isinstance(p, dict) and p.keys() <= FIELDS)
    for k, v in p.items():
        if k not in ("auto_sources", "duration_seconds", "client_ts"):
            require(safe(v, 640 if k == "recording_key" else 160))
    for k in ("title", "artist", "recording_key", "platform", "chosen_provider_id"):
        require(p.get(k, "").strip())
    platform = p["platform"]
    require(re.fullmatch(r"[a-z][a-z0-9 ._()-]{0,63}", platform))
    native, isrc = p.get("native_track_id", ""), p.get("isrc", "")
    require(not native or re.fullmatch(r"[A-Za-z0-9:._-]{1,128}", native))
    require(not isrc or re.fullmatch(r"[A-Z]{2}[A-Z0-9]{3}\d{7}", isrc))
    duration = p.get("duration_seconds")
    require(type(duration) in (int, float) and 0.01 <= duration <= 86400)
    require(type(p.get("client_ts", 0)) is int and 0 <= p.get("client_ts", 0) < 10**11)

    def normalized(field):
        text = unicodedata.normalize("NFC", p.get(field, "")).lower()
        return " ".join(text.split()).replace("%", "%25").replace("|", "%7C")

    if native:
        require(native.lower() not in {"0", "-1", "null", "unknown", "undefined"})
        key = f"{platform}|native|{native}"
    elif isrc:
        key = f"{platform}|isrc|{isrc}"
    else:
        key = "|".join([platform, "metadata", normalized("title"), normalized("artist"),
                        str(round(duration)), normalized("album")])
    require(p["recording_key"] == key)
    require(platform != "unknown" and p.get("chosen_provider") in PROVIDERS)
    provider_id = p["chosen_provider_id"]
    require(re.fullmatch(r"[A-Za-z0-9_-]{1,128}", provider_id)
            or (p["chosen_provider"] == "AMLL" and re.fullmatch(r"[A-Za-z0-9_-]{1,123}\.ttml", provider_id)))
    if p["chosen_provider"] == "NetEase":
        require(re.fullmatch(r"[1-9][0-9]{0,18}", p["chosen_provider_id"]))
    require(not p.get("document_hash") or re.fullmatch("[0-9a-f]{64}", p["document_hash"]))
    sources = p.get("auto_sources", [])
    require(isinstance(sources, list) and len(sources) <= 6
            and all(isinstance(s, str) and s in PROVIDERS for s in sources))
    for field in ("rules_version", "app_version"):
        require(re.fullmatch(r"[A-Za-z0-9._-]{1,32}", p.get(field, "1")))
    require(p.get("auto_failure_reason", "source_missing") in {
        "traditional_simplified", "alias", "version_mismatch", "duration_mismatch",
        "source_missing", "no_match", "wrong_match", "manual", "timeout", "unknown"})


@contextmanager
def database():
    path = Path(os.environ.get("NOTCHMUSE_CORRECTIONS_DB", "/var/lib/notchmuse/lyrics-corrections.sqlite"))
    path.parent.mkdir(parents=True, exist_ok=True)
    os.close(os.open(path, os.O_CREAT | os.O_WRONLY | os.O_NOFOLLOW, 0o600))
    with closing(sqlite3.connect(path)) as db, db:
        db.row_factory = sqlite3.Row
        db.executescript(SCHEMA)
        db.execute("BEGIN IMMEDIATE")
        yield db


def submit(payload, sender):
    validate(payload)
    # Retries do not count as votes. No raw address or device field is stored.
    fingerprint = digest([sender, payload["recording_key"], payload["chosen_provider"],
                          payload["chosen_provider_id"], payload.get("document_hash")])
    with database() as db:
        db.execute("INSERT OR IGNORE INTO corrections(key,fingerprint,payload) VALUES (?,?,?)",
                   (payload["recording_key"], fingerprint, canonical(payload)))


def pending():
    with database() as db:
        return [dict(id=r["id"], **json.loads(r["payload"])) for r in
                db.execute("SELECT id,payload FROM corrections WHERE state='pending' ORDER BY id")]


def cluster():
    groups = {}
    for item in pending():
        group = groups.setdefault(item["recording_key"], Counter())
        reason = item.get("auto_failure_reason")
        category = {"traditional_simplified": "繁简", "alias": "别名", "version_mismatch": "版本",
                    "duration_mismatch": "时长"}.get(reason, "源遗漏")
        group[category] += 1
    return [{"recording_key": key, "count": sum(counts.values()), "reasons": counts}
            for key, counts in groups.items()]


def review(action, *, id=None, key=None, evidence="", reviewer="", reason="", version=None):
    now = int(time.time())
    with database() as db:
        if action in ("reject", "verify"):
            row = db.execute("SELECT key FROM corrections WHERE id=? AND state='pending'", (id,)).fetchone()
            require(row)
            key = row["key"]
        if action == "reject":
            require(reason.strip() and safe(reason))
            db.execute("UPDATE corrections SET state='rejected',reason=? WHERE id=?", (reason, id))
        elif action == "verify":
            require(evidence.strip() and reviewer.strip() and safe(evidence, 512) and safe(reviewer))
            db.execute("""UPDATE corrections SET state='revoked',reason='superseded'
                          WHERE key=? AND state='verified'""", (key,))
            db.execute("""UPDATE corrections SET state='verified',reviewer=?,evidence=?,verified_at=?
                          WHERE id=?""", (reviewer, evidence, now, id))
        elif action == "revoke":
            require(reason.strip() and safe(reason))
            require(db.execute("""UPDATE corrections SET state='revoked',reason=?
                                  WHERE key=? AND state='verified'""", (reason, key)).rowcount)
        elif action == "rollback":
            snapshot = db.execute("SELECT ids FROM catalogs WHERE version=?", (version,)).fetchone()
            require(snapshot)
            db.execute("UPDATE corrections SET state='revoked',reason='rollback' WHERE state='verified'")
            db.executemany("""UPDATE corrections SET state='verified' WHERE id=? AND state='revoked'
                              AND verified_at IS NOT NULL""", [(i,) for i in json.loads(snapshot["ids"])])
        else:
            raise ValueError("Unknown action")
        if action != "reject":
            ids = [r[0] for r in db.execute("SELECT id FROM corrections WHERE state='verified' ORDER BY id")]
            db.execute("INSERT INTO catalogs(ids,action,changed_at) VALUES (?,?,?)",
                       (canonical(ids), action if version is None else f"rollback {version}", now))
        return {"catalog_version": db.execute("SELECT MAX(version) FROM catalogs").fetchone()[0]}


def version_tags(text):
    tags = set(re.findall(r"\b(live|remix|acoustic|instrumental|remaster(?:ed)?|cover|rerecorded)\b",
                          text.lower()))
    for hint, tag in [("现场", "live"), ("現場", "live"), ("混音", "remix"), ("翻唱", "cover"),
                      ("伴奏", "instrumental"), ("重录", "rerecorded"), ("重錄", "rerecorded")]:
        if hint in text:
            tags.add(tag)
    if "remastered" in tags:
        tags.remove("remastered")
        tags.add("remaster")
    if "remaster" in tags:
        tags.update("remaster:" + year for year in re.findall(r"\b(?:19|20)\d{2}\b", text))
    return sorted(tags)


def export_public():
    now = int(time.time())
    with database() as db:
        version = db.execute("SELECT MAX(version) FROM catalogs").fetchone()[0]
        revoked = {r[0] for r in db.execute("SELECT key FROM corrections WHERE state='revoked'")}
        mappings = []
        for row in db.execute("SELECT * FROM corrections WHERE state='verified' ORDER BY key"):
            p = json.loads(row["payload"])
            revoked.discard(row["key"])
            duration = round(p["duration_seconds"], 3)
            mappings.append(dict(recording_key=row["key"], platform=p["platform"],
                native_track_id=p.get("native_track_id"), isrc=p.get("isrc"),
                expected_duration=int(duration) if int(duration) == duration else duration,
                duration_tolerance=5, version_tags=version_tags(p["title"] + " " + p.get("album", "")),
                provider=p["chosen_provider"], provider_id=p["chosen_provider_id"],
                document_hash=p.get("document_hash") or None, verified_at=row["verified_at"],
                rules_version=p.get("rules_version", "1")))
    result = dict(schema_version=1, catalog_version=version, generated_at=now, expires_at=now+86400,
                  mappings=mappings, revoked_keys=sorted(revoked))
    result["sha256"] = digest(result)
    return result
