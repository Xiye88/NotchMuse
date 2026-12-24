"""Persist website feedback and deliver optional Feishu notifications."""

from base64 import b64encode
from contextlib import closing
from datetime import datetime, timedelta, timezone
import hashlib
import hmac
from http.client import HTTPException
import json
import os
from pathlib import Path
import re
import sqlite3
import stat
import threading
import time
import unicodedata
from urllib.error import HTTPError
from urllib.parse import quote, urlsplit
from urllib.request import Request, build_opener


DEFAULT_FEEDBACK_DB = "/var/lib/notchmuse/feedback.sqlite"
DEFAULT_LLM_CONFIG = "/etc/notchmuse/llm-config.json"

FEEDBACK_TYPES = {
    "feature_request": ("功能建议", "blue"),
    "missing_lyrics": ("歌词缺失", "orange"),
    "wrong_lyrics_match": ("歌词匹配错误", "orange"),
    "download_format": ("下载格式需求", "blue"),
    "download_failed": ("下载失败", "orange"),
    "view_only": ("仅在线查看歌词", "blue"),
    "positive": ("正面评价", "green"),
}

TOOL_NAME_RE = re.compile(r"^[a-z0-9_-]{1,64}$")
SOURCE_PAGE_RE = re.compile(r"^/[A-Za-z0-9/_-]{0,160}$")
EMAIL_RE = re.compile(r'^[^\s@<>(),;:"\[\]\\]+@[^\s@<>(),;:"\[\]\\]+\.[^\s@<>(),;:"\[\]\\]{2,}$')
CJK_RE = re.compile(r"[\u4e00-\u9fff]")
MARKDOWN_RE = re.compile(r"([\\`*_\[\]~>|#])")
BACKOFF_SECONDS = (15, 60, 300, 900)
BEIJING_TZ = timezone(timedelta(hours=8))

SCHEMA = """
CREATE TABLE IF NOT EXISTS feedback_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    created_at REAL,
    ts_utc TEXT,
    date_utc TEXT,
    project_name TEXT,
    tool_name TEXT,
    source_page TEXT,
    page_url TEXT,
    lang TEXT,
    placement TEXT,
    search_state TEXT,
    feedback_type TEXT,
    message TEXT,
    contact_email TEXT DEFAULT '',
    translated_zh TEXT,
    ip_hash TEXT,
    dedup_hash TEXT,
    content_fingerprint TEXT,
    duplicate_hits INTEGER DEFAULT 0,
    last_seen_at REAL,
    feishu_status TEXT,
    feishu_attempts INTEGER DEFAULT 0,
    feishu_last_error TEXT,
    feishu_sent_at TEXT,
    next_retry_at REAL
);
CREATE INDEX IF NOT EXISTS feedback_items_date
    ON feedback_items(date_utc);
CREATE INDEX IF NOT EXISTS feedback_items_dedup
    ON feedback_items(dedup_hash, created_at);
CREATE INDEX IF NOT EXISTS feedback_items_delivery
    ON feedback_items(feishu_status, next_retry_at);
CREATE INDEX IF NOT EXISTS feedback_items_type
    ON feedback_items(tool_name, feedback_type);
"""

_worker_lock = threading.Lock()
_worker_started = False
_worker_event = threading.Event()


class FeedbackError(Exception):
    def __init__(self, status, code):
        super().__init__(code)
        self.status = status
        self.code = code


def _db_path(path=None):
    return path or os.environ.get("NOTCHMUSE_FEEDBACK_DB") or DEFAULT_FEEDBACK_DB


def _connect(path):
    db = sqlite3.connect(path, timeout=10)
    db.row_factory = sqlite3.Row
    db.execute("PRAGMA busy_timeout=5000")
    return db


def _initialize_db(path):
    Path(path).parent.mkdir(parents=True, exist_ok=True)

    flags = os.O_WRONLY | os.O_CREAT | os.O_NOFOLLOW | os.O_NONBLOCK
    fd = os.open(path, flags, 0o600)
    try:
        info = os.fstat(fd)
        if not stat.S_ISREG(info.st_mode):
            raise PermissionError("Feedback database must be a regular file")
        if info.st_uid != os.geteuid():
            raise PermissionError("Feedback database must be owned by the server user")
        if stat.S_IMODE(info.st_mode) != 0o600:
            os.fchmod(fd, 0o600)
    finally:
        os.close(fd)

    with closing(_connect(path)) as db:
        db.execute("PRAGMA journal_mode=WAL")
        db.executescript(SCHEMA)
        with db:
            db.execute("BEGIN IMMEDIATE")
            columns = db.execute("PRAGMA table_info(feedback_items)")
            if "contact_email" not in {column["name"] for column in columns}:
                db.execute("ALTER TABLE feedback_items ADD COLUMN contact_email TEXT DEFAULT ''")


def _string_field(payload, name, limit=None):
    value = payload.get(name, "")
    if not isinstance(value, str):
        raise FeedbackError(400, "invalid_feedback")
    if limit is not None and len(value) > limit:
        raise FeedbackError(400, "input_too_large")
    return value


def _normalize_message(value):
    if value is None:
        return ""
    if not isinstance(value, str):
        raise FeedbackError(400, "invalid_feedback")
    value = value.replace("\r\n", "\n").replace("\r", "\n")
    value = "".join(char for char in value if char in "\n\t" or ord(char) >= 32)
    value = value.strip()
    if len(value) > 1000:
        raise FeedbackError(400, "input_too_large")
    return value


def _normalize_page_url(value, source_page):
    if value == "":
        return f"https://notchmuse.com{source_page}"
    try:
        parts = urlsplit(value)
        host = parts.hostname
        valid = (
            parts.scheme == "https"
            and host == "notchmuse.com"
            and parts.username is None
            and parts.password is None
            and parts.port in (None, 443)
        )
        local = (
            parts.scheme == "http"
            and host in ("127.0.0.1", "localhost")
            and parts.username is None
            and parts.password is None
        )
        if valid or local:
            return f"{parts.scheme}://{parts.netloc}{source_page}"
    except ValueError:
        pass
    return f"https://notchmuse.com{source_page}"


def _normalize_email(value):
    if value is None:
        return ""
    if not isinstance(value, str):
        raise FeedbackError(400, "invalid_email")
    email = value.strip()
    if not email:
        return ""
    if (
        len(value) > 254
        or any(unicodedata.category(char) == "Cc" for char in value)
        or not EMAIL_RE.fullmatch(email)
    ):
        raise FeedbackError(400, "invalid_email")
    return email.lower()


def _normalize_payload(payload):
    if not isinstance(payload, dict):
        raise FeedbackError(400, "invalid_feedback")

    website = payload.get("website", "")
    if website is not None and not isinstance(website, str):
        raise FeedbackError(400, "invalid_feedback")
    if isinstance(website, str) and website.strip():
        return None

    tool_name = _string_field(payload, "tool_name")
    source_page = _string_field(payload, "source_page")
    if not TOOL_NAME_RE.fullmatch(tool_name) or not SOURCE_PAGE_RE.fullmatch(source_page):
        raise FeedbackError(400, "invalid_feedback")
    if ".." in source_page:
        raise FeedbackError(400, "invalid_feedback")

    page_url = _string_field(payload, "page_url", 2048)
    page_url = _normalize_page_url(page_url, source_page)

    lang_value = payload.get("lang")
    if lang_value is None:
        lang = "zh-Hans" if source_page.startswith("/zh/") else "en"
    elif not isinstance(lang_value, str) or len(lang_value) > 32:
        raise FeedbackError(400, "invalid_feedback")
    elif lang_value not in ("en", "zh-Hans"):
        raise FeedbackError(400, "invalid_feedback")
    else:
        lang = lang_value

    placement = payload.get("placement", "floating")
    if placement not in ("floating", "results_inline"):
        raise FeedbackError(400, "invalid_feedback")

    search_state = payload.get("search_state", "")
    if search_state not in ("", "idle", "has_results", "no_results"):
        raise FeedbackError(400, "invalid_feedback")

    feedback_type = payload.get("feedback_type", "")
    if feedback_type not in FEEDBACK_TYPES:
        raise FeedbackError(400, "invalid_feedback")

    message = _normalize_message(payload.get("message", ""))
    return {
        "tool_name": tool_name,
        "source_page": source_page,
        "page_url": page_url,
        "lang": lang,
        "placement": placement,
        "search_state": search_state,
        "feedback_type": feedback_type,
        "message": message,
        "contact_email": _normalize_email(payload.get("contact_email", "")),
    }


def _utc_values(now):
    current = datetime.fromtimestamp(now, timezone.utc)
    return (
        current.isoformat(timespec="seconds"),
        current.date().isoformat(),
    )


def _translate(message):
    if os.environ.get("NOTCHMUSE_FEEDBACK_TRANSLATE_ZH", "1") != "1" or not message:
        return ""
    cjk_count = len(CJK_RE.findall(message))
    if cjk_count / max(1, len(message)) >= 0.30:
        return ""

    try:
        config_path = Path(os.environ.get("NOTCHMUSE_LLM_CONFIG", DEFAULT_LLM_CONFIG))
        config = json.loads(config_path.read_text(encoding="utf-8"))
        if not isinstance(config, dict):
            return ""

        route = ((config.get("tools") or {}).get("lyrics_translator") or {}).get("primary")
        providers = config.get("providers") or {}
        if not isinstance(route, dict):
            return ""

        provider_name = route.get("provider")
        provider = providers.get(provider_name)
        if not isinstance(provider, dict):
            return ""

        key = provider.get("api_key")
        if not isinstance(key, str) or not key.strip():
            key_env = provider.get("api_key_env")
            key = os.environ.get(key_env, "") if isinstance(key_env, str) else ""
        if not isinstance(key, str) or not key.strip():
            return ""

        provider_type = provider.get("type")
        base_url = provider.get("base_url")
        model = route.get("model")
        if provider_type not in ("gemini", "openai_compatible"):
            return ""
        if not isinstance(base_url, str) or not base_url or not isinstance(model, str) or not model:
            return ""

        system = (
            "Translate the user feedback into natural Simplified Chinese. "
            "Return only the translation. Do not add explanations, labels, quotes, or JSON."
        )

        if provider_type == "gemini":
            url = f"{base_url.rstrip('/')}/models/{quote(model, safe='')}:generateContent"
            body = {
                "systemInstruction": {"parts": [{"text": system}]},
                "contents": [{"role": "user", "parts": [{"text": message}]}],
                "generationConfig": {"temperature": 0.2, "maxOutputTokens": 600},
            }
            headers = {"x-goog-api-key": key}
        else:
            url = f"{base_url.rstrip('/')}/chat/completions"
            body = {
                "model": model,
                "temperature": 0.2,
                "max_tokens": 600,
                "messages": [
                    {"role": "system", "content": system},
                    {"role": "user", "content": message},
                ],
            }
            headers = {"Authorization": f"Bearer {key}"}

        request = Request(
            url,
            data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
            headers=headers | {
                "Content-Type": "application/json",
                "Accept": "application/json",
            },
            method="POST",
        )
        with build_opener().open(request, timeout=6) as response:
            data = json.loads(response.read(1024 * 1024))

        if provider_type == "gemini":
            parts = data.get("candidates", [{}])[0].get("content", {}).get("parts", [])
            translated = "".join(
                part.get("text", "") for part in parts if isinstance(part, dict)
            )
        else:
            translated = data.get("choices", [{}])[0].get("message", {}).get("content", "")

        if not isinstance(translated, str):
            return ""
        translated = translated.strip()
        while len(translated) >= 2 and translated[0] == translated[-1] and translated[0] in "\"'“”‘’":
            translated = translated[1:-1].strip()
        return translated[:1200]
    except (
        OSError,
        HTTPError,
        HTTPException,
        ValueError,
        KeyError,
        IndexError,
        TypeError,
        RecursionError,
    ):
        return ""


def sign_feishu(secret, timestamp):
    string_to_sign = f"{timestamp}\n{secret}"
    hmac_code = hmac.new(
        string_to_sign.encode("utf-8"),
        digestmod=hashlib.sha256,
    ).digest()
    return b64encode(hmac_code).decode("utf-8")


def _escape_markdown(value):
    return MARKDOWN_RE.sub(r"\\\1", str(value))


def _feedback_channel_label(tool_name):
    if tool_name == "windows_app":
        return "Windows App 端反馈"
    if tool_name == "macos_app":
        return "macOS App 端反馈"
    return "网页端反馈"


def build_feishu_card(row):
    channel_label = _feedback_channel_label(row["tool_name"])
    type_zh, color = FEEDBACK_TYPES[row["feedback_type"]]
    ts_utc = row["ts_utc"]
    try:
        dt = datetime.fromisoformat(ts_utc.replace("Z", "+00:00"))
        beijing = dt.astimezone(BEIJING_TZ).strftime("%Y-%m-%d %H:%M:%S UTC+8")
    except ValueError:
        beijing = ts_utc

    state = row["placement"]
    if row["search_state"]:
        state += f" / {row['search_state']}"

    message = row["message"] or "（用户仅选择了快捷反馈类型，未填写补充说明）"
    fields = [
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**反馈来源**\n{_escape_markdown(channel_label)}"}},
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**项目名称**\n{_escape_markdown(row['project_name'])}"}},
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**反馈类型**\n{_escape_markdown(type_zh)} ({row['feedback_type']})"}},
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**来源页面**\n{_escape_markdown(row['source_page'])} / {_escape_markdown(row['tool_name'])}"}},
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**页面语言**\n{row['lang']}"}},
        {"is_short": True, "text": {"tag": "lark_md", "content": f"**触发位置 / 状态**\n{_escape_markdown(state)}"}},
        {"is_short": False, "text": {"tag": "lark_md", "content": f"**提交时间**\n{beijing} / {ts_utc}"}},
        {"is_short": False, "text": {"tag": "lark_md", "content": f"**页面 URL**\n[{_escape_markdown(row['page_url'])}]({row['page_url']})"}},
        {"is_short": False, "text": {"tag": "lark_md", "content": f"**反馈原文**\n{_escape_markdown(message)}"}},
    ]

    if row["translated_zh"]:
        fields.append({
            "is_short": False,
            "text": {
                "tag": "lark_md",
                "content": f"**中文翻译**\n{_escape_markdown(row['translated_zh'])}",
            },
        })

    if row["contact_email"]:
        fields.append({
            "is_short": False,
            "text": {
                "tag": "lark_md",
                "content": f"**联系邮箱**\n{_escape_markdown(row['contact_email'])}",
            },
        })

    return {
        "msg_type": "interactive",
        "card": {
            "config": {"wide_screen_mode": True},
            "header": {
                "template": color,
                "title": {
                    "tag": "plain_text",
                    "content": f"{row['project_name']} {channel_label} · {type_zh}",
                },
            },
            "elements": [
                {"tag": "div", "fields": fields},
                {
                    "tag": "note",
                    "elements": [{
                        "tag": "plain_text",
                        "content": (
                            f"记录 ID: {row['id']} · "
                            f"内容指纹: {row['content_fingerprint']}"
                        ),
                    }],
                },
            ],
        },
    }


def _feishu_request(row):
    webhook = os.environ.get("NOTCHMUSE_FEEDBACK_FEISHU_WEBHOOK", "").strip()
    if not webhook:
        return True, "unconfigured"

    secret = os.environ.get("NOTCHMUSE_FEEDBACK_FEISHU_SECRET", "")
    body = build_feishu_card(row)
    if secret:
        timestamp = str(int(time.time()))
        body["timestamp"] = timestamp
        body["sign"] = sign_feishu(secret, timestamp)

    request = Request(
        webhook,
        data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    try:
        with build_opener().open(request, timeout=8) as response:
            raw = response.read(1024 * 1024)
            if response.status != 200:
                return False, f"http_status_{response.status}"
            data = json.loads(raw)
            if data.get("code") == 0 or data.get("StatusCode") == 0:
                return True, ""
            return False, json.dumps(data, ensure_ascii=False)[:300]
    except HTTPError as error:
        error.close()
        return False, f"http_status_{error.code}"
    except (OSError, HTTPException, ValueError, TypeError) as error:
        return False, str(error)[:300]


def feedback_ingest(payload, ip, salt):
    normalized = _normalize_payload(payload)
    if normalized is None:
        return {
            "ok": True,
            "accepted": True,
            "deduplicated": False,
            "honeypot": True,
        }

    message = normalized["message"]
    if not message and normalized["feedback_type"] not in FEEDBACK_TYPES:
        raise FeedbackError(400, "invalid_feedback")

    path = _db_path()
    _initialize_db(path)

    ip_hash = hashlib.sha256(
        f"feedback:{salt}:{ip}".encode("utf-8")
    ).hexdigest()[:24]
    norm_msg = " ".join(
        unicodedata.normalize("NFKC", message).casefold().split()
    )
    dedup_hash = hashlib.sha256(
        (
            f"{ip_hash}|{normalized['tool_name']}|{normalized['source_page']}|"
            f"{normalized['feedback_type']}|{norm_msg}"
        ).encode("utf-8")
    ).hexdigest()[:32]
    content_fingerprint = hashlib.sha256(
        f"{normalized['tool_name']}|{normalized['feedback_type']}|{norm_msg}".encode("utf-8")
    ).hexdigest()[:24]

    now = time.time()
    dedup_seconds = int(os.environ.get("NOTCHMUSE_FEEDBACK_DEDUP_SECONDS", "900"))
    project_name = os.environ.get("NOTCHMUSE_FEEDBACK_PROJECT", "NotchMuse")
    ts_utc, date_utc = _utc_values(now)

    with closing(_connect(path)) as db, db:
        db.execute("BEGIN IMMEDIATE")

        recent = now - 600
        count_10m = db.execute(
            """
            SELECT COUNT(*) FROM feedback_items
            WHERE ip_hash = ? AND created_at >= ?
            """,
            (ip_hash, recent),
        ).fetchone()[0]
        count_day = db.execute(
            """
            SELECT COUNT(*) FROM feedback_items
            WHERE ip_hash = ? AND created_at >= ?
            """,
            (ip_hash, now - 86400),
        ).fetchone()[0]
        if count_10m >= 5 or count_day >= 15:
            raise FeedbackError(429, "rate_limited")

        existing = db.execute(
            """
            SELECT * FROM feedback_items
            WHERE dedup_hash = ? AND created_at >= ?
            ORDER BY id LIMIT 1
            """,
            (dedup_hash, now - dedup_seconds),
        ).fetchone()
        if existing:
            db.execute(
                """
                UPDATE feedback_items
                SET duplicate_hits = duplicate_hits + 1, last_seen_at = ?,
                    contact_email = COALESCE(NULLIF(contact_email, ''), NULLIF(?, ''), contact_email)
                WHERE id = ?
                """,
                (now, normalized["contact_email"], existing["id"]),
            )
            return {
                "ok": True,
                "id": existing["id"],
                "deduplicated": True,
            }

        webhook_configured = bool(
            os.environ.get("NOTCHMUSE_FEEDBACK_FEISHU_WEBHOOK", "").strip()
        )
        feishu_status = "pending" if webhook_configured else "unconfigured"
        record_id = db.execute(
            """
            INSERT INTO feedback_items (
                created_at, ts_utc, date_utc, project_name, tool_name, source_page,
                page_url, lang, placement, search_state, feedback_type, message,
                contact_email, translated_zh, ip_hash, dedup_hash, content_fingerprint,
                duplicate_hits, last_seen_at, feishu_status, feishu_attempts,
                feishu_last_error, feishu_sent_at, next_retry_at
            )
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 0, ?, ?, 0, '', '', ?)
            """,
            (
                now,
                ts_utc,
                date_utc,
                project_name,
                normalized["tool_name"],
                normalized["source_page"],
                normalized["page_url"],
                normalized["lang"],
                normalized["placement"],
                normalized["search_state"],
                normalized["feedback_type"],
                message,
                normalized["contact_email"],
                "",
                ip_hash,
                dedup_hash,
                content_fingerprint,
                now,
                feishu_status,
                now,
            ),
        ).lastrowid

    _worker_event.set()

    if os.environ.get("NOTCHMUSE_FEEDBACK_SYNC_DELIVERY", "0") == "1":
        deliver_pending_once(path)

    return {
        "ok": True,
        "id": record_id,
        "deduplicated": False,
    }


def _load_due_rows(db, now):
    return db.execute(
        """
        SELECT * FROM feedback_items
        WHERE feishu_status IN ('pending', 'retrying')
          AND (next_retry_at IS NULL OR next_retry_at <= ?)
        ORDER BY id
        LIMIT 20
        """,
        (now,),
    ).fetchall()


def _deliver_row(path, row):
    if not row["translated_zh"] and row["message"]:
        translated = _translate(row["message"])
        if translated:
            with closing(_connect(path)) as db, db:
                db.execute(
                    "UPDATE feedback_items SET translated_zh = ? WHERE id = ?",
                    (translated, row["id"]),
                )
            row = dict(row)
            row["translated_zh"] = translated

    success, error = _feishu_request(row)
    now = time.time()
    attempts = row["feishu_attempts"] + 1

    with closing(_connect(path)) as db, db:
        if success:
            status = "unconfigured" if error == "unconfigured" else "sent"
            db.execute(
                """
                UPDATE feedback_items
                SET feishu_status = ?, feishu_attempts = ?, feishu_last_error = '',
                    feishu_sent_at = ?, next_retry_at = NULL
                WHERE id = ?
                """,
                (
                    status,
                    attempts,
                    datetime.now(timezone.utc).isoformat(timespec="seconds"),
                    row["id"],
                ),
            )
        elif attempts < 5:
            db.execute(
                """
                UPDATE feedback_items
                SET feishu_status = 'retrying', feishu_attempts = ?,
                    feishu_last_error = ?, next_retry_at = ?
                WHERE id = ?
                """,
                (
                    attempts,
                    error[:300],
                    now + BACKOFF_SECONDS[attempts - 1],
                    row["id"],
                ),
            )
        else:
            db.execute(
                """
                UPDATE feedback_items
                SET feishu_status = 'failed', feishu_attempts = ?,
                    feishu_last_error = ?, next_retry_at = NULL
                WHERE id = ?
                """,
                (attempts, error[:300], row["id"]),
            )


def deliver_pending_once(db_path=None):
    path = _db_path(db_path)
    _initialize_db(path)

    if not os.environ.get("NOTCHMUSE_FEEDBACK_FEISHU_WEBHOOK", "").strip():
        return 0

    with closing(_connect(path)) as db:
        rows = _load_due_rows(db, time.time())

    delivered = 0
    for row in rows:
        _deliver_row(path, row)
        delivered += 1
    return delivered


def _delivery_worker():
    while True:
        try:
            deliver_pending_once()
        except (OSError, sqlite3.Error):
            pass
        _worker_event.wait(30)
        _worker_event.clear()


def start_delivery_worker():
    global _worker_started
    with _worker_lock:
        if _worker_started:
            return
        _worker_started = True
        thread = threading.Thread(
            target=_delivery_worker,
            name="feedback-delivery",
            daemon=True,
        )
        thread.start()
