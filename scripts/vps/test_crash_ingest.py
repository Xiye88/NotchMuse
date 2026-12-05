from contextlib import closing, redirect_stderr
from functools import partial
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import io
import json
import os
import sqlite3
import subprocess
import sys
import tempfile
import threading
import unittest
from unittest.mock import patch
from urllib.error import HTTPError
from urllib.request import build_opener, ProxyHandler, Request

import crash_ingest
import site_server


class QuietHandler(site_server.SiteHandler):
    def log_message(self, *_args):
        super().log_message(*_args)


def payload(platform="macOS", kind="signal", *, distinct_id="mac_00000000-0000-4000-8000-000000000001"):
    return {
        "platform": platform,
        "kind": kind,
        "app_version": "0.9.0",
        "build": "110",
        "os_version": "macOS 14" if platform == "macOS" else "Windows 11",
        "arch": "arm64" if platform == "macOS" else "X64",
        "exception_type": "SIGSEGV" if kind == "signal" else "System.InvalidOperationException",
        "message": "private message /Users/carlos/Library/Logs/private.txt",
        "frames": ["NotchMuse + 0x1a4c", "/home/bob/project/main.cs:4", r"C:\Users\Alice\AppData\Local\NotchMuse\Main.cs:8"],
        "timestamp_utc": "2026-12-05T08:09:10Z",
        "distinct_id": distinct_id,
    }


class CrashTests(unittest.TestCase):
    def setUp(self):
        self.root = Path(self.enterContext(tempfile.TemporaryDirectory(dir=Path(__file__).resolve().parents[2])))
        self.db = self.root / "crashes.sqlite"
        self.config = self.root / "sentry.json"
        self.enterContext(patch.dict(os.environ, {"NOTCHMUSE_CRASH_DB": str(self.db)}, clear=False))
        self.enterContext(patch.object(crash_ingest, "_initialized_db", None))
        self.enterContext(patch.object(crash_ingest, "_config_stamp", None))
        self.enterContext(patch.object(crash_ingest, "_sentry_dsn", ""))
        with crash_ingest._rate_lock:
            crash_ingest._requests.clear()
            crash_ingest._next_rate_cleanup = 0
        self.server = self.enterContext(ThreadingHTTPServer(("127.0.0.1", 0), partial(QuietHandler, directory=self.root)))
        self.thread = threading.Thread(target=self.server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True)
        self.thread.start()
        self.addCleanup(self.thread.join)
        self.addCleanup(self.server.shutdown)
        self.base = f"http://127.0.0.1:{self.server.server_port}"
        self.opener = build_opener(ProxyHandler({}))

    def request(self, body, *, method="POST", ip="192.0.2.70", path="/t/crash/"):
        data = None if body is None else json.dumps(body, ensure_ascii=False).encode()
        headers = {"Host": "notchmuse.com", "X-Forwarded-For": ip}
        if data is not None:
            headers.update({"Content-Type": "application/json", "Content-Length": str(len(data))})
        request = Request(self.base + path, data=data, headers=headers, method=method)
        try:
            response = self.opener.open(request, timeout=5)
        except HTTPError as error:
            response = error
        with response:
            return response.code, response.headers, response.read()

    def rows(self, query, params=()):
        with closing(sqlite3.connect(self.db)) as db:
            return db.execute(query, params).fetchall()

    def test_valid_platforms_group_and_sanitization(self):
        first = payload()
        second = payload(distinct_id="mac_00000000-0000-4000-8000-000000000002")
        self.assertEqual(crash_ingest.crash_ingest(first), crash_ingest.crash_ingest(second))
        crash_ingest.crash_ingest(payload("windows", "uncaught_exception", distinct_id="win_00000000-0000-4000-8000-000000000003"))
        group = self.rows("SELECT platform, exception_type, occurrences, sample_frames_json FROM crash_groups WHERE platform='macOS'")[0]
        self.assertEqual(group[:3], ("macOS", "SIGSEGV", 2))
        self.assertEqual(json.loads(group[3])[0], "NotchMuse + 0x1a4c")
        self.assertIn("/Users/<redacted>/Library", crash_ingest.sanitize_text(r"/Users/carlos/Library/a /home/bob/cache"))
        self.assertIn("<user-dir>\\", crash_ingest.sanitize_text(r"C:\Users\Alice\AppData\Local\NotchMuse"))

    def test_http_validation_and_distinct_privacy(self):
        status, _, body = self.request(payload(distinct_id="private-id"))
        self.assertEqual(status, 202)
        self.assertEqual(self.request(payload("windows", "uncaught_exception",
                                             distinct_id="win_00000000-0000-4000-8000-000000000006"))[0], 202)
        row = self.rows("SELECT distinct_hash FROM crash_events")[0]
        self.assertEqual(row[0], "")
        for body, expected in (({"platform": "macOS"}, 400), (payload() | {"timestamp_utc": "tomorrow"}, 400)):
            status, _, response = self.request(body, ip="192.0.2." + str(expected))
            self.assertEqual(status, expected, response)
        oversized = json.dumps(payload() | {"message": "x" * (32 * 1024)}).encode()
        request = Request(self.base + "/t/crash/", data=oversized,
                          headers={"Host": "notchmuse.com", "Content-Type": "application/json",
                                   "Content-Length": str(len(oversized)), "X-Forwarded-For": "192.0.2.99"}, method="POST")
        with self.assertRaises(HTTPError) as caught:
            self.opener.open(request, timeout=5)
        self.assertEqual(caught.exception.code, 413)
        
    def test_rate_limit_hashes_ip_and_sentry_envelope(self):
        ip = "198.51.100.42"
        statuses = [self.request(payload(), ip=ip)[0] for _ in range(11)]
        self.assertEqual(statuses[-1], 429)
        with crash_ingest._rate_lock:
            self.assertTrue(crash_ingest._requests)
            self.assertNotIn(ip, crash_ingest._requests)

        record = crash_ingest.normalize_crash(payload())
        endpoint, auth, envelope = crash_ingest.build_sentry_envelope("https://public@example.invalid/42", record)
        self.assertEqual(endpoint, "https://example.invalid/api/42/envelope/")
        self.assertTrue(auth.startswith("Sentry sentry_version=7,"))
        self.assertEqual(len(envelope.decode().splitlines()), 3)
        self.assertEqual(json.loads(envelope.decode().splitlines()[1]), {"type": "event"})
        self.assertEqual(json.loads(envelope.decode().splitlines()[2])["platform"], "cocoa")

        received = {}
        done = threading.Event()

        class SentryHandler(BaseHTTPRequestHandler):
            def log_message(self, *_args):
                pass

            def do_POST(self):
                received["headers"] = dict(self.headers)
                received["body"] = self.rfile.read(int(self.headers["Content-Length"]))
                self.send_response(200)
                self.end_headers()
                done.set()

        with ThreadingHTTPServer(("127.0.0.1", 0), SentryHandler) as sentry:
            sentry_thread = threading.Thread(target=sentry.serve_forever, daemon=True)
            sentry_thread.start()
            dsn = "https://public@example.invalid/42"
            self.config.write_text(json.dumps({"dsn": dsn}), encoding="utf-8")
            self.enterContext(patch.dict(os.environ, {"NOTCHMUSE_SENTRY_CONFIG": str(self.config)}, clear=False))
            original = crash_ingest.build_sentry_envelope

            def local_envelope(value, item):
                _, value_auth, value_body = original(value, item)
                return f"http://127.0.0.1:{sentry.server_port}/api/42/envelope/", value_auth, value_body

            self.enterContext(patch.object(crash_ingest, "build_sentry_envelope", local_envelope))
            crash_ingest.crash_ingest(payload("windows", "uncaught_exception",
                                               distinct_id="win_00000000-0000-4000-8000-000000000004"))
            self.assertTrue(done.wait(3))
            sentry.shutdown()
            sentry_thread.join()
        self.assertTrue(received["headers"]["X-Sentry-Auth"].startswith("Sentry sentry_version=7,"))
        self.assertEqual(len(received["body"].decode().splitlines()), 3)

    def test_report_script_and_loopback_http(self):
        crash_ingest.crash_ingest(payload())
        crash_ingest.crash_ingest(payload("windows", "uncaught_exception",
                                          distinct_id="win_00000000-0000-4000-8000-000000000005"))
        report = subprocess.run([sys.executable, str(Path(__file__).with_name("crash_report.py")),
                                 "--db", str(self.db), "--days", "7"], capture_output=True, text=True,
                                check=True, env={**os.environ, "PYTHONPATH": str(Path(__file__).parent)})
        self.assertIn("macOS: 1", report.stdout)
        self.assertIn("windows: 1", report.stdout)
        self.assertIn("SIGSEGV", report.stdout)

        secret = "private message /Users/carlos/Library/private.txt"
        frame = "/home/bob/private.swift:9"
        with redirect_stderr(io.StringIO()) as error_log:
            status, headers, _ = self.request(payload() | {"message": secret, "frames": [frame]})
            self.assertEqual(status, 202)
            self.assertEqual(headers["Cache-Control"], "no-store")
            status, _, _ = self.request(None, method="GET")
            self.assertEqual(status, 405)
        log = error_log.getvalue()
        self.assertIn("crash API 202", log)
        self.assertNotIn("private", log)
        self.assertNotIn(frame, log)


if __name__ == "__main__":
    unittest.main()
