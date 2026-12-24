from contextlib import closing
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import base64
import csv
import hashlib
import hmac
import io
import json
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import threading
import unittest
from unittest.mock import patch
from urllib.error import HTTPError
from urllib.request import ProxyHandler, Request, build_opener

import feedback_ingest
import site_server


class MockPostHandler(BaseHTTPRequestHandler):
    state = None

    def log_message(self, *_args):
        pass

    def do_POST(self):
        length = int(self.headers.get("Content-Length", "0"))
        body = self.rfile.read(length)
        self.state["requests"].append({
            "headers": dict(self.headers),
            "body": body,
        })

        response = self.state.get("response", {"status": 200, "body": {"code": 0}})
        status = response.get("status", 200)
        payload = response.get("body", {})
        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")

        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)


class MockLLMHandler(BaseHTTPRequestHandler):
    state = None

    def log_message(self, *_args):
        pass

    def do_POST(self):
        length = int(self.headers.get("Content-Length", "0"))
        self.state["requests"].append(self.rfile.read(length))

        response = self.state.get("response", {
            "status": 200,
            "body": {
                "choices": [
                    {"message": {"content": "这是中文翻译"}}
                ]
            },
        })
        status = response.get("status", 200)
        data = json.dumps(response.get("body", {}), ensure_ascii=False).encode("utf-8")

        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)


class FeedbackTests(unittest.TestCase):
    def setUp(self):
        self.temp_dir = self.enterContext(
            tempfile.TemporaryDirectory(
                dir=Path(__file__).resolve().parents[2]
            )
        )
        self.root = Path(self.temp_dir)
        self.db = self.root / "feedback.sqlite"
        self.llm_config = self.root / "llm-config.json"
        self.original_environment = os.environ.copy()

        self.enterContext(patch.dict(
            os.environ,
            {
                "NOTCHMUSE_FEEDBACK_DB": str(self.db),
                "NOTCHMUSE_FEEDBACK_SALT": "test-salt",
                "NOTCHMUSE_FEEDBACK_PROJECT": "Test NotchMuse",
                "NOTCHMUSE_FEEDBACK_TRANSLATE_ZH": "1",
                "NOTCHMUSE_FEEDBACK_SYNC_DELIVERY": "0",
            },
            clear=False,
        ))

        self.enterContext(patch.object(
            feedback_ingest,
            "_worker_started",
            False,
        ))

        self.opener = build_opener(ProxyHandler({}))
        self.servers = []

    def tearDown(self):
        os.environ.clear()
        os.environ.update(self.original_environment)

    def start_mock_server(self, handler_class, state):
        handler_class.state = state
        server = ThreadingHTTPServer(("127.0.0.1", 0), handler_class)
        thread = threading.Thread(
            target=server.serve_forever,
            kwargs={"poll_interval": 0.01},
            daemon=True,
        )
        thread.start()
        self.servers.append((server, thread))
        self.addCleanup(server.server_close)
        self.addCleanup(thread.join)
        self.addCleanup(server.shutdown)
        return f"http://127.0.0.1:{server.server_port}"

    def start_feishu(self, response=None):
        state = {
            "requests": [],
            "response": response or {"status": 200, "body": {"code": 0}},
        }
        url = self.start_mock_server(MockPostHandler, state)
        return url, state

    def start_llm(self, response=None):
        state = {
            "requests": [],
            "response": response or {
                "status": 200,
                "body": {
                    "choices": [
                        {"message": {"content": "这是中文翻译"}}
                    ]
                },
            },
        }
        url = self.start_mock_server(MockLLMHandler, state)
        return url, state

    def set_feishu(self, url, *, secret=""):
        values = {
            "NOTCHMUSE_FEEDBACK_FEISHU_WEBHOOK": url,
            "NOTCHMUSE_FEEDBACK_FEISHU_SECRET": secret,
        }
        self.enterContext(patch.dict(os.environ, values, clear=False))

    def rows(self, query="SELECT * FROM feedback_items", params=()):
        with closing(sqlite3.connect(self.db)) as db:
            db.row_factory = sqlite3.Row
            return db.execute(query, params).fetchall()

    def feedback_payload(self, **overrides):
        payload = {
            "tool_name": "lyrics-downloader",
            "source_page": "/lyrics-downloader/",
            "page_url": "",
            "lang": "en",
            "placement": "floating",
            "search_state": "idle",
            "feedback_type": "feature_request",
            "message": "Please add a better export format.",
            "website": "",
        }
        payload.update(overrides)
        return payload

    def ingest(self, payload=None, *, ip="192.0.2.10", salt="test-salt"):
        return feedback_ingest.feedback_ingest(
            payload or self.feedback_payload(),
            ip,
            salt,
        )

    def http_request(self, url, body, *, headers=None):
        data = json.dumps(body, ensure_ascii=False).encode("utf-8")
        request_headers = {
            "Content-Type": "application/json",
            "Content-Length": str(len(data)),
        }
        if headers:
            request_headers.update(headers)
        request = Request(
            url,
            data=data,
            headers=request_headers,
            method="POST",
        )
        try:
            response = self.opener.open(request, timeout=5)
        except HTTPError as error:
            response = error
        with response:
            return response.code, response.headers, json.loads(
                response.read().decode("utf-8")
            )

    def test_all_feedback_types_and_basic_validation(self):
        for index, feedback_type in enumerate(feedback_ingest.FEEDBACK_TYPES):
            result = self.ingest(
                self.feedback_payload(
                    feedback_type=feedback_type,
                    message="",
                ),
                ip=f"192.0.2.{10 + index}",
            )
            self.assertTrue(result["ok"])
            self.assertFalse(result["deduplicated"])

        self.assertEqual(len(self.rows()), 7)

        with self.assertRaises(feedback_ingest.FeedbackError) as caught:
            self.ingest(self.feedback_payload(feedback_type="unknown"))
        self.assertEqual((caught.exception.status, caught.exception.code), (400, "invalid_feedback"))

        with self.assertRaises(feedback_ingest.FeedbackError) as caught:
            self.ingest(self.feedback_payload(tool_name="../lyrics"))
        self.assertEqual((caught.exception.status, caught.exception.code), (400, "invalid_feedback"))

        with self.assertRaises(feedback_ingest.FeedbackError) as caught:
            self.ingest(self.feedback_payload(source_page="/lyrics/../private"))
        self.assertEqual((caught.exception.status, caught.exception.code), (400, "invalid_feedback"))

        with self.assertRaises(feedback_ingest.FeedbackError) as caught:
            self.ingest(self.feedback_payload(message="x" * 1001))
        self.assertEqual((caught.exception.status, caught.exception.code), (400, "input_too_large"))

    def test_page_url_is_normalized(self):
        self.ingest(self.feedback_payload(
            page_url="https://evil.example/phishing",
            message="external URL",
        ))
        self.ingest(self.feedback_payload(
            page_url="https://notchmuse.com/lyrics-downloader/?q=secret#hash",
            message="local URL",
        ), ip="192.0.2.11")

        rows = self.rows("SELECT page_url FROM feedback_items ORDER BY id")
        self.assertEqual(rows[0][0], "https://notchmuse.com/lyrics-downloader/")
        self.assertEqual(rows[1][0], "https://notchmuse.com/lyrics-downloader/")

    def test_honeypot_does_not_write_or_deliver(self):
        url, state = self.start_feishu()
        self.set_feishu(url)

        result = self.ingest(self.feedback_payload(website="https://spam.example"))
        self.assertTrue(result["honeypot"])
        self.assertEqual(result["deduplicated"], False)
        self.assertFalse(self.db.exists())
        self.assertEqual(state["requests"], [])

    def test_duplicate_submission_is_case_and_whitespace_insensitive(self):
        url, state = self.start_feishu()
        self.set_feishu(url)
        os.environ["NOTCHMUSE_FEEDBACK_SYNC_DELIVERY"] = "1"

        first = self.ingest(self.feedback_payload(
            message="  Please   add export  ",
        ))
        second = self.ingest(self.feedback_payload(
            message="please add export",
            tool_name="LYRICS-DOWNLOADER".lower(),
        ))

        self.assertFalse(first["deduplicated"])
        self.assertTrue(second["deduplicated"])
        self.assertEqual(second["id"], first["id"])
        self.assertEqual(len(state["requests"]), 1)
        self.assertEqual(
            self.rows("SELECT duplicate_hits FROM feedback_items")[0][0],
            1,
        )

    def test_rate_limit_after_five_distinct_records(self):
        ip = "198.51.100.40"
        for index in range(5):
            self.ingest(
                self.feedback_payload(
                    message=f"distinct message {index}",
                ),
                ip=ip,
            )

        with self.assertRaises(feedback_ingest.FeedbackError) as caught:
            self.ingest(
                self.feedback_payload(message="sixth distinct message"),
                ip=ip,
            )

        self.assertEqual(caught.exception.status, 429)
        self.assertEqual(caught.exception.code, "rate_limited")

    def test_feishu_v2_signature_and_card_contents(self):
        url, state = self.start_feishu()
        secret = "test-secret-key"
        self.set_feishu(url, secret=secret)
        os.environ["NOTCHMUSE_FEEDBACK_SYNC_DELIVERY"] = "1"

        self.ingest(self.feedback_payload(
            feedback_type="positive",
            message="The lyrics downloader works very well.",
            lang="en",
            source_page="/lyrics-downloader/",
            page_url="https://notchmuse.com/lyrics-downloader/?secret#hash",
        ))

        self.assertEqual(len(state["requests"]), 1)
        body = json.loads(state["requests"][0]["body"].decode("utf-8"))
        self.assertIn("timestamp", body)
        self.assertIn("sign", body)
        self.assertEqual(body["msg_type"], "interactive")

        expected = base64.b64encode(
            hmac.new(
                f"{body['timestamp']}\n{secret}".encode(),
                digestmod=hashlib.sha256,
            ).digest()
        ).decode()
        self.assertEqual(body["sign"], expected)

        card_text = json.dumps(body["card"], ensure_ascii=False)
        for value in (
            "Test NotchMuse",
            "/lyrics-downloader/",
            "正面评价",
            "The lyrics downloader works very well.",
            "en",
            "https://notchmuse.com/lyrics-downloader/",
            "UTC+8",
        ):
            self.assertIn(value, card_text)

    def test_translation_is_stored_and_added_to_card(self):
        llm_url, llm_state = self.start_llm()
        feishu_url, feishu_state = self.start_feishu()

        self.llm_config.write_text(
            json.dumps({
                "tools": {
                    "lyrics_translator": {
                        "primary": {
                            "provider": "local",
                            "model": "test-model",
                        }
                    }
                },
                "providers": {
                    "local": {
                        "type": "openai_compatible",
                        "base_url": llm_url,
                        "api_key": "test-key",
                    }
                },
            }),
            encoding="utf-8",
        )

        self.enterContext(patch.dict(os.environ, {
            "NOTCHMUSE_LLM_CONFIG": str(self.llm_config),
            "NOTCHMUSE_FEEDBACK_SYNC_DELIVERY": "1",
        }, clear=False))
        self.set_feishu(feishu_url)

        self.ingest(self.feedback_payload(
            message="The download button is difficult to find.",
        ))

        row = self.rows("SELECT translated_zh FROM feedback_items")[0]
        self.assertEqual(row[0], "这是中文翻译")
        self.assertEqual(len(llm_state["requests"]), 1)
        self.assertEqual(len(feishu_state["requests"]), 1)
        card = json.loads(feishu_state["requests"][0]["body"].decode("utf-8"))
        self.assertIn("这是中文翻译", json.dumps(card, ensure_ascii=False))

    def test_translation_failure_does_not_block_delivery(self):
        llm_url, _ = self.start_llm({
            "status": 500,
            "body": {"error": "temporary failure"},
        })
        feishu_url, feishu_state = self.start_feishu()

        self.llm_config.write_text("{broken", encoding="utf-8")
        self.enterContext(patch.dict(os.environ, {
            "NOTCHMUSE_LLM_CONFIG": str(self.llm_config),
            "NOTCHMUSE_FEEDBACK_SYNC_DELIVERY": "1",
        }, clear=False))
        self.set_feishu(feishu_url)

        self.ingest(self.feedback_payload(
            message="The download button is difficult to find.",
        ))

        row = self.rows("SELECT translated_zh, feishu_status FROM feedback_items")[0]
        self.assertEqual(row[0], "")
        self.assertEqual(row[1], "sent")
        self.assertEqual(len(feishu_state["requests"]), 1)
        card = json.loads(feishu_state["requests"][0]["body"].decode("utf-8"))
        self.assertNotIn("中文翻译", json.dumps(card, ensure_ascii=False))

    def test_delivery_retries_and_recovers(self):
        feishu_url, state = self.start_feishu({
            "status": 200,
            "body": {"code": 19021, "msg": "bad"},
        })
        self.set_feishu(feishu_url)
        os.environ["NOTCHMUSE_FEEDBACK_SYNC_DELIVERY"] = "1"

        self.ingest(self.feedback_payload(message="delivery retry"))
        row = self.rows("SELECT feishu_status, feishu_attempts FROM feedback_items")[0]
        self.assertEqual(tuple(row), ("retrying", 1))

        state["response"] = {"status": 200, "body": {"code": 0}}
        with closing(sqlite3.connect(self.db)) as db, db:
            db.execute(
                "UPDATE feedback_items SET next_retry_at = 0"
            )

        self.assertEqual(feedback_ingest.deliver_pending_once(self.db), 1)
        row = self.rows("SELECT feishu_status, feishu_attempts FROM feedback_items")[0]
        self.assertEqual(tuple(row), ("sent", 2))

    def test_delivery_becomes_failed_after_five_attempts(self):
        feishu_url, _ = self.start_feishu({
            "status": 500,
            "body": {"error": "failure"},
        })
        self.set_feishu(feishu_url)
        os.environ["NOTCHMUSE_FEEDBACK_SYNC_DELIVERY"] = "1"

        self.ingest(self.feedback_payload(message="permanently failing delivery"))

        for _ in range(4):
            with closing(sqlite3.connect(self.db)) as db, db:
                db.execute("UPDATE feedback_items SET next_retry_at = 0")
            feedback_ingest.deliver_pending_once(self.db)

        row = self.rows(
            "SELECT feishu_status, feishu_attempts FROM feedback_items"
        )[0]
        self.assertEqual(tuple(row), ("failed", 5))

    def test_feedback_report_formats_exclude_sensitive_fields(self):
        self.ingest(self.feedback_payload(message="first report row"))
        self.ingest(self.feedback_payload(
            message="second report row",
            feedback_type="positive",
        ), ip="192.0.2.11")

        report_script = Path(__file__).with_name("feedback_report.py")
        environment = {
            **os.environ,
            "PYTHONPATH": str(Path(__file__).parent),
            "NOTCHMUSE_FEEDBACK_DB": str(self.db),
        }

        summary = subprocess.run(
            [
                sys.executable,
                str(report_script),
                "--db",
                str(self.db),
                "--format",
                "summary",
                "--days",
                "7",
            ],
            capture_output=True,
            text=True,
            env=environment,
            check=True,
        )
        self.assertIn("总条数: 2", summary.stdout)
        self.assertIn("feature_request: 1", summary.stdout)
        self.assertIn("positive: 1", summary.stdout)
        self.assertNotIn("ip_hash", summary.stdout)

        jsonl = subprocess.run(
            [
                sys.executable,
                str(report_script),
                "--db",
                str(self.db),
                "--format",
                "jsonl",
                "--days",
                "7",
            ],
            capture_output=True,
            text=True,
            env=environment,
            check=True,
        )
        lines = [json.loads(line) for line in jsonl.stdout.splitlines()]
        self.assertEqual(len(lines), 2)
        self.assertTrue(all("ip_hash" not in line for line in lines))
        self.assertTrue(all("dedup_hash" not in line for line in lines))

        csv_output = subprocess.run(
            [
                sys.executable,
                str(report_script),
                "--db",
                str(self.db),
                "--format",
                "csv",
                "--days",
                "7",
            ],
            capture_output=True,
            text=True,
            env=environment,
            check=True,
        )
        csv_rows = list(csv.reader(io.StringIO(csv_output.stdout)))
        self.assertEqual(csv_rows[0][0], "id")
        self.assertIn("message", csv_rows[0])
        self.assertNotIn("ip_hash", csv_rows[0])
        self.assertEqual(len(csv_rows), 3)

    def test_feedback_report_retry_failed(self):
        feishu_url, state = self.start_feishu({
            "status": 500,
            "body": {"error": "failure"},
        })
        self.set_feishu(feishu_url)
        os.environ["NOTCHMUSE_FEEDBACK_SYNC_DELIVERY"] = "1"

        self.ingest(self.feedback_payload(message="report retry"))
        for _ in range(4):
            with closing(sqlite3.connect(self.db)) as db, db:
                db.execute("UPDATE feedback_items SET next_retry_at = 0")
            feedback_ingest.deliver_pending_once(self.db)

        self.assertEqual(
            self.rows("SELECT feishu_status FROM feedback_items")[0][0],
            "failed",
        )

        state["response"] = {"status": 200, "body": {"code": 0}}
        report_script = Path(__file__).with_name("feedback_report.py")
        environment = {
            **os.environ,
            "PYTHONPATH": str(Path(__file__).parent),
            "NOTCHMUSE_FEEDBACK_DB": str(self.db),
        }

        result = subprocess.run(
            [
                sys.executable,
                str(report_script),
                "--db",
                str(self.db),
                "--format",
                "jsonl",
                "--days",
                "7",
                "--retry-failed",
            ],
            capture_output=True,
            text=True,
            env=environment,
            check=True,
        )

        self.assertIn("已处理失败投递记录: 1", result.stderr)
        row = self.rows(
            "SELECT feishu_status, feishu_attempts FROM feedback_items"
        )[0]
        self.assertEqual(tuple(row), ("sent", 1))
        self.assertEqual(len(state["requests"]), 6)

    def start_site_server(self):
        handler = type(
            "TestSiteHandler",
            (site_server.SiteHandler,),
            {
                "log_message": lambda self, *_args: None,
            },
        )
        server = site_server.SiteServer(
            ("127.0.0.1", 0),
            handler,
        )
        thread = threading.Thread(
            target=server.serve_forever,
            kwargs={"poll_interval": 0.01},
            daemon=True,
        )
        thread.start()
        self.addCleanup(server.server_close)
        self.addCleanup(thread.join)
        self.addCleanup(server.shutdown)
        return f"http://127.0.0.1:{server.server_port}"

    def test_site_handler_feedback_http_end_to_end(self):
        base = self.start_site_server()
        payload = self.feedback_payload(
            message="HTTP end-to-end feedback",
        )

        status, _, body = self.http_request(
            base + "/api/tools/feedback",
            payload,
            headers={"Origin": "https://evil.example"},
        )
        self.assertEqual(status, 403)
        self.assertEqual(body["error"], "forbidden_origin")

        status, headers, body = self.http_request(
            base + "/api/tools/feedback",
            payload,
            headers={
                "Origin": "https://notchmuse.com",
                "X-Forwarded-For": "203.0.113.50",
            },
        )
        self.assertEqual(status, 201)
        self.assertTrue(body["ok"])
        self.assertFalse(body["deduplicated"])
        self.assertEqual(headers["Cache-Control"], "no-store")

        status, headers, body = self.http_request(
            base + "/api/tools/feedback",
            self.feedback_payload(
                message="  http end-to-end   feedback ",
            ),
            headers={
                "Origin": "https://notchmuse.com",
                "X-Forwarded-For": "203.0.113.50",
            },
        )
        self.assertEqual(status, 200)
        self.assertTrue(body["ok"])
        self.assertTrue(body["deduplicated"])
        self.assertEqual(headers["Cache-Control"], "no-store")

    def test_initialize_db_adds_contact_email_to_legacy_database(self):
        legacy_schema = feedback_ingest.SCHEMA.replace(
            "    contact_email TEXT DEFAULT '',\n", ""
        )
        with closing(sqlite3.connect(self.db)) as db, db:
            db.executescript(legacy_schema)
            db.execute("INSERT INTO feedback_items (message) VALUES (?)", ("legacy",))

        feedback_ingest._initialize_db(self.db)
        feedback_ingest._initialize_db(self.db)
        self.assertEqual(
            tuple(self.rows("SELECT message, contact_email FROM feedback_items")[0]),
            ("legacy", ""),
        )

    def test_feishu_card_channels(self):
        self.ingest(self.feedback_payload())
        row = dict(self.rows()[0])
        for tool, label, kind, title in [
            ("windows_app", "Windows App 端反馈", "missing_lyrics", "歌词缺失"),
            ("macos_app", "macOS App 端反馈", "feature_request", "功能建议"),
            ("lyrics_downloader", "网页端反馈", "wrong_lyrics_match", "歌词匹配错误"),
        ]:
            with self.subTest(tool=tool):
                row.update(tool_name=tool, feedback_type=kind, project_name="NotchMuse")
                card = feedback_ingest.build_feishu_card(row)["card"]
                self.assertEqual(card["header"]["title"]["content"], f"NotchMuse {label} · {title}")
                self.assertEqual(card["elements"][0]["fields"][0], {
                    "is_short": True,
                    "text": {"tag": "lark_md", "content": f"**反馈来源**\n{label}"},
                })

    def test_contact_email_validation_and_feishu_card(self):
        for value in (None, "", " \t\n"):
            with self.subTest(value=value):
                self.assertEqual(feedback_ingest._normalize_email(value), "")

        for value in (123, "x" * 250 + "@example.com", "\tuser@example.com",
                      "user\x7f@example.com", "user@example.c", "user@@example.com"):
            with self.subTest(value=value):
                with self.assertRaises(feedback_ingest.FeedbackError) as caught:
                    self.ingest(self.feedback_payload(contact_email=value))
                self.assertEqual(
                    (caught.exception.status, caught.exception.code),
                    (400, "invalid_email"),
                )

        self.ingest(self.feedback_payload(contact_email="  User_Name@Example.COM  "))
        row = self.rows()[0]
        self.assertEqual(row["contact_email"], "user_name@example.com")
        fields = feedback_ingest.build_feishu_card(row)["card"]["elements"][0]["fields"]
        self.assertIn({
            "is_short": False,
            "text": {
                "tag": "lark_md",
                "content": "**联系邮箱**\nuser\\_name@example.com",
            },
        }, fields)

    def test_duplicate_submission_fills_missing_contact_email(self):
        first = self.ingest()
        for email in ("First@example.com", "second@example.com"):
            with self.subTest(email=email):
                result = self.ingest(self.feedback_payload(contact_email=email))
                self.assertTrue(result["deduplicated"])
                self.assertEqual(result["id"], first["id"])

        rows = self.rows("SELECT contact_email, duplicate_hits FROM feedback_items")
        self.assertEqual([tuple(row) for row in rows], [("first@example.com", 2)])


if __name__ == "__main__":
    unittest.main()
