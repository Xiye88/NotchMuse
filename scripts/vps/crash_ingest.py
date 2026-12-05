"""Validate and group first-party crash reports with optional Sentry forwarding."""

from collections import deque
from contextlib import closing
from datetime import datetime, timezone
import hashlib
from http.client import HTTPException
import json
import os
from pathlib import Path
import re
import sqlite3
import stat
import threading
import time
from urllib.error import HTTPError
from urllib.parse import urlsplit, urlunsplit
from urllib.request import Request, build_opener
from uuid import uuid4

from llm_tools import NoRedirect

DEFAULT_CRASH_DB = "/var/lib/notchmuse/crashes.sqlite"
DEFAULT_SENTRY_CONFIG = "/etc/notchmuse/sentry-config.json"
KINDS = ("signal", "uncaught_exception", "unobserved_task", "non_fatal")
DISTINCT_ID = re.compile(r"(mac|win)_[A-Za-z0-9-]{8,64}")
UNIX_HOME = re.compile(r"(/(?:Users|home)/)[^/\s]+/")
WINDOWS_HOME = re.compile(r"[A-Za-z]:\\Users\\[^\\\s]+\\", re.IGNORECASE)
SCHEMA = """
CREATE TABLE IF NOT EXISTS crash_groups (
    fingerprint TEXT PRIMARY KEY, platform TEXT, exception_type TEXT, sample_message TEXT,
    sample_frames_json TEXT, first_seen TEXT, last_seen TEXT, occurrences INTEGER,
    last_app_version TEXT, last_os_version TEXT
);
CREATE TABLE IF NOT EXISTS crash_events (
    id INTEGER PRIMARY KEY AUTOINCREMENT, ts TEXT, date_utc TEXT, fingerprint TEXT, platform TEXT,
    app_version TEXT, build TEXT, os_version TEXT, arch TEXT, kind TEXT, exception_type TEXT,
    distinct_hash TEXT, sentry_forwarded INTEGER
);
CREATE INDEX IF NOT EXISTS crash_events_date ON crash_events (date_utc);
"""

_rate_lock = threading.Lock()
_requests = {}
_next_rate_cleanup = 0
_db_lock = threading.Lock()
_initialized_db = None
_config_lock = threading.Lock()
_config_stamp = None
_sentry_dsn = ""
_forward_slots = threading.BoundedSemaphore(8)
_sentry_opener = build_opener(NoRedirect())


class CrashError(Exception):
    def __init__(self, status, code):
        super().__init__(code)
        self.status = status
        self.code = code


def sanitize_text(text):
    return WINDOWS_HOME.sub(r"<user-dir>\\", UNIX_HOME.sub(r"\1<redacted>/", text))


def admit_crash(ip):
    global _next_rate_cleanup
    key = hashlib.sha256(ip.encode("utf-8")).hexdigest()
    with _rate_lock:
        now = time.monotonic()
        cutoff = now - 3600
        if now >= _next_rate_cleanup:
            for stale in [key for key, hits in _requests.items() if hits[-1] <= cutoff]:
                del _requests[stale]
            _next_rate_cleanup = now + 60
        hits = _requests.setdefault(key, deque())
        while hits and hits[0] <= cutoff:
            hits.popleft()
        if len(hits) >= 10:
            raise CrashError(429, "rate_limited")
        hits.append(now)


def normalize_crash(payload):
    if not isinstance(payload, dict):
        raise CrashError(400, "invalid_crash_payload")

    def field(name, limit=None, *, required=False):
        value = payload.get(name, "")
        if not isinstance(value, str) or (required and not value.strip()) or (
            limit is not None and len(value) > limit
        ):
            raise CrashError(400, "invalid_crash_payload")
        return value

    platform = field("platform", required=True)
    kind = field("kind", required=True)
    if platform not in ("macOS", "windows") or kind not in KINDS:
        raise CrashError(400, "invalid_crash_payload")
    frames = payload.get("frames", [])
    if not isinstance(frames, list) or len(frames) > 40 or any(
        not isinstance(frame, str) or not frame.strip() for frame in frames
    ):
        raise CrashError(400, "invalid_crash_payload")
    distinct_id = field("distinct_id")
    timestamp = field("timestamp_utc", 40)
    if "timestamp_utc" in payload:
        try:
            if not re.fullmatch(r"\d{4}-\d{2}-\d{2}T.+", timestamp):
                raise ValueError
            parsed = datetime.fromisoformat(timestamp.removesuffix("Z") + "+00:00" if timestamp.endswith("Z") else timestamp)
            timestamp = parsed.replace(tzinfo=parsed.tzinfo or timezone.utc).astimezone(timezone.utc).isoformat()
        except (ValueError, OverflowError):
            raise CrashError(400, "invalid_crash_payload") from None
    else:
        timestamp = datetime.now(timezone.utc).isoformat()

    return {
        "platform": platform, "kind": kind, "app_version": field("app_version", 32, required=True),
        "exception_type": field("exception_type", 120, required=True), "build": field("build", 32),
        "os_version": field("os_version", 120), "arch": field("arch", 32),
        "message": sanitize_text(field("message", 500))[:500],
        "frames": [sanitize_text(frame.strip())[:240] for frame in frames],
        "distinct_hash": hashlib.sha256(distinct_id.encode("utf-8")).hexdigest()[:24]
        if DISTINCT_ID.fullmatch(distinct_id) else "",
        "timestamp_utc": timestamp,
    }


def _connect(path):
    return sqlite3.connect(path, timeout=10)


def _initialize_db(path):
    global _initialized_db
    with _db_lock:
        if _initialized_db == path:
            return
        Path(path).parent.mkdir(parents=True, exist_ok=True)
        fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_NOFOLLOW | os.O_NONBLOCK, 0o600)
        try:
            info = os.fstat(fd)
            if not stat.S_ISREG(info.st_mode) or info.st_uid != os.geteuid():
                raise PermissionError("Crash database must be owned by the server user")
            if stat.S_IMODE(info.st_mode) != 0o600:
                os.fchmod(fd, 0o600)
        finally:
            os.close(fd)
        with closing(_connect(path)) as db:
            db.execute("PRAGMA journal_mode=WAL")
            db.executescript(SCHEMA)
        _initialized_db = path


def _load_sentry_dsn():
    global _config_stamp, _sentry_dsn
    path = Path(os.environ.get("NOTCHMUSE_SENTRY_CONFIG") or DEFAULT_SENTRY_CONFIG)
    with _config_lock:
        try:
            info = path.stat()
            if not stat.S_ISREG(info.st_mode):
                return ""
            stamp = (path, info.st_ino, info.st_mtime_ns, info.st_ctime_ns)
            if stamp == _config_stamp:
                return _sentry_dsn
            config = json.loads(path.read_text(encoding="utf-8"))
            value = config.get("dsn") if isinstance(config, dict) else None
            _sentry_dsn = value.strip() if isinstance(value, str) else ""
            _config_stamp = stamp
        except (OSError, ValueError, RecursionError):
            _config_stamp = None
            _sentry_dsn = ""
        return _sentry_dsn


def build_sentry_envelope(dsn, record):
    if re.search(r"[\s\x00-\x1f\x7f\\]", dsn):
        raise ValueError("Invalid Sentry DSN")
    parts = urlsplit(dsn)
    prefix, _, project_id = parts.path.rstrip("/").rpartition("/")
    if (parts.scheme != "https" or not parts.hostname or parts.password is not None
            or parts.query or parts.fragment or not re.fullmatch(r"[0-9]+", project_id)
            or not re.fullmatch(r"[A-Za-z0-9_-]+", parts.username or "") or parts.port == 0):
        raise ValueError("Invalid Sentry DSN")
    endpoint = urlunsplit(("https", parts.netloc.rsplit("@", 1)[1], f"{prefix}/api/{project_id}/envelope/", "", ""))
    auth = f"Sentry sentry_version=7, sentry_client=notchmuse/1.0, sentry_key={parts.username}"
    event_id = uuid4().hex
    kind = record["kind"]
    frames = [{"function": frame} for frame in reversed(record["frames"])]
    event = {
        "event_id": event_id, "timestamp": record["timestamp_utc"],
        "level": "fatal" if kind in ("signal", "uncaught_exception") else "error",
        "platform": "cocoa" if record["platform"] == "macOS" else "csharp",
        "release": f"notchmuse@{record['app_version']}", "environment": "production",
        "exception": {"values": [{"type": record["exception_type"], "value": record["message"],
                                 "stacktrace": {"frames": frames}}]},
        "tags": {"os": record["os_version"], "arch": record["arch"], "kind": kind},
    }
    header = {"event_id": event_id, "sent_at": datetime.now(timezone.utc).isoformat(), "dsn": dsn}
    lines = (header, {"type": "event"}, event)
    return endpoint, auth, ("\n".join(json.dumps(line, ensure_ascii=False) for line in lines) + "\n").encode("utf-8")


def _forward(path, event_id, dsn, record):
    try:
        endpoint, auth, envelope = build_sentry_envelope(dsn, record)
        request = Request(endpoint, data=envelope, method="POST", headers={
            "Content-Type": "application/x-sentry-envelope", "X-Sentry-Auth": auth,
        })
        with _sentry_opener.open(request, timeout=8) as response:
            if not 200 <= response.status < 300:
                return
        with closing(_connect(path)) as db, db:
            db.execute("UPDATE crash_events SET sentry_forwarded=1 WHERE id=?", (event_id,))
    except HTTPError as error:
        error.close()
    except (OSError, HTTPException, sqlite3.Error, ValueError):
        pass
    finally:
        _forward_slots.release()


def crash_ingest(payload):
    record = normalize_crash(payload)
    frames = record["frames"]
    platform = record["platform"]
    exception_type = record["exception_type"]
    app_version = record["app_version"]
    os_version = record["os_version"]
    signature = f"{platform}|{exception_type}|" + "|".join(frames[:3])
    fingerprint = hashlib.sha256(signature.encode("utf-8")).hexdigest()[:24]
    path = os.environ.get("NOTCHMUSE_CRASH_DB") or DEFAULT_CRASH_DB
    _initialize_db(path)
    with closing(_connect(path)) as db, db:
        db.execute("BEGIN IMMEDIATE")
        now = datetime.now(timezone.utc)
        seen = now.isoformat()
        db.execute("""
            INSERT INTO crash_groups (fingerprint, platform, exception_type, sample_message,
                sample_frames_json, first_seen, last_seen, occurrences, last_app_version, last_os_version)
            VALUES (?, ?, ?, ?, ?, ?, ?, 1, ?, ?)
            ON CONFLICT(fingerprint) DO UPDATE SET occurrences=occurrences+1,
                last_seen=excluded.last_seen, last_app_version=excluded.last_app_version,
                last_os_version=excluded.last_os_version
            """, (fingerprint, platform, exception_type, record["message"], json.dumps(frames, ensure_ascii=False),
                  seen, seen, app_version, os_version))
        event_id = db.execute("""
            INSERT INTO crash_events (ts, date_utc, fingerprint, platform, app_version, build, os_version,
                arch, kind, exception_type, distinct_hash, sentry_forwarded)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 0)
            """, (record["timestamp_utc"], now.date().isoformat(), fingerprint, platform, app_version,
                  record["build"], os_version, record["arch"], record["kind"], exception_type, record["distinct_hash"])).lastrowid
    dsn = _load_sentry_dsn()
    if dsn and _forward_slots.acquire(blocking=False):
        try:
            threading.Thread(target=_forward, args=(path, event_id, dsn, record), daemon=True).start()
        except RuntimeError:
            _forward_slots.release()
    return fingerprint
