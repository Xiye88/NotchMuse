from functools import partial
from http.server import ThreadingHTTPServer
import json
from pathlib import Path
import tempfile
import threading
import unittest
from unittest.mock import patch
from urllib.error import HTTPError
from urllib.request import build_opener, ProxyHandler, Request

import site_server

BODY = b"0123456789"
VERSION = "/v0.9.0"
DMG = "NotchMuse.dmg"
EXE = "NotchMuse-Windows-win-x64-portable.exe"
SETUP = "NotchMuse-Windows-Setup.exe"
IMMUTABLE = "public, max-age=31536000, immutable"


class QuietHandler(site_server.SiteHandler):
    def log_message(self, *_args):
        pass


class DownloadTests(unittest.TestCase):
    def setUp(self):
        root = Path(self.enterContext(tempfile.TemporaryDirectory(dir=Path(__file__).resolve().parents[2])))
        downloads = root / "downloads"
        self.latest = downloads / "latest.txt"
        version = downloads / VERSION.lstrip("/")
        version.mkdir(parents=True)
        self.latest.write_text("  v0.9.0\n", encoding="utf-8")
        for filename in (DMG, EXE, "NotchMuse.zip", "SHA256SUMS.txt", "artifact.bin"):
            (version / filename).write_bytes(BODY)
        (version / "empty.zip").touch()
        (version / "file..zip").touch()
        (version / "directory.zip").mkdir()
        (root / "appcast.xml").write_bytes(b"main site fixture")
        (version / "outside.txt").symlink_to(root / "appcast.xml")
        self.dau_log = root / "active.jsonl"
        self.enterContext(patch.object(site_server, "DOWNLOADS_DIR", str(downloads)))
        self.enterContext(patch.object(site_server, "DAU_LOG_PATH", str(self.dau_log)))
        self.server = self.enterContext(site_server.SiteServer(("127.0.0.1", 0), partial(QuietHandler, directory=root)))
        thread = threading.Thread(target=self.server.serve_forever, kwargs={"poll_interval": 0.01})
        thread.start()
        self.addCleanup(thread.join)
        self.addCleanup(self.server.shutdown)
        self.base = f"http://127.0.0.1:{self.server.server_port}"
        self.opener = build_opener(ProxyHandler({}), site_server.NoRedirect())

    def request(self, path, method="GET", host="dl.notchmuse.com", **headers):
        request = Request(self.base + path, headers={"Host": host, **headers}, method=method)
        try:
            response = self.opener.open(request, timeout=5)
        except HTTPError as error:
            response = error
        with response:
            return response.code, response.headers, response.read()

    def test_health(self):
        status, headers, body = self.request("/health", host="DL.NotchMuse.COM:8789")
        self.assertEqual(status, 200)
        self.assertEqual(json.loads(body), {"ok": True, "latest": "v0.9.0"})
        self.assertEqual(headers["Content-Type"], "application/json; charset=utf-8")
        self.assertEqual(headers.get_all("Cache-Control"), ["no-store"])
        self.assertEqual(headers["X-Robots-Tag"], "noindex")
        status, headers, head = self.request("/health", "HEAD")
        self.assertEqual((status, headers["Content-Length"], head), (200, str(len(body)), b""))

    def test_latest_unavailable(self):
        self.latest.unlink()
        for latest in (None, b"../v0.9.0", b"v0.9.0-beta", b"\xff"):
            with self.subTest(latest=latest):
                if latest is not None:
                    self.latest.write_bytes(latest)
                status, _, body = self.request("/health")
                self.assertEqual(status, 200)
                self.assertEqual(json.loads(body), {"ok": True, "latest": None})
                status, headers, body = self.request(f"/latest/{DMG}")
                self.assertEqual(status, 503)
                self.assertFalse(json.loads(body)["ok"])
                self.assertEqual(headers["Cache-Control"], "no-store")
                self.assertEqual(headers["X-Robots-Tag"], "noindex")

    def test_latest_redirect(self):
        for method in ("GET", "HEAD"):
            with self.subTest(method=method):
                status, headers, body = self.request(f"/latest/{DMG}", method)
                self.assertEqual((status, body), (302, b""))
                self.assertEqual(headers["Location"], f"{VERSION}/{DMG}")
                self.assertEqual(headers.get_all("Cache-Control"), ["public, max-age=300"])
                self.assertEqual(headers["X-Robots-Tag"], "noindex")
                self.assertEqual(headers["Content-Length"], "0")

    def test_legacy_latest_alias_redirect(self):
        downloads = self.latest.parent
        version = downloads / VERSION.lstrip("/")
        setup = version / SETUP
        setup.write_bytes(BODY)
        path = f"/latest/{EXE}"

        status, headers, _ = self.request(path)
        self.assertEqual((status, headers["Location"]), (302, f"{VERSION}/{EXE}"))

        (version / EXE).unlink()
        for method in ("GET", "HEAD"):
            with self.subTest(method=method):
                status, headers, body = self.request(path, method)
                self.assertEqual((status, body), (302, b""))
                self.assertEqual(headers["Location"], f"{VERSION}/{SETUP}")
                self.assertEqual(headers.get_all("Cache-Control"), ["public, max-age=300"])
                self.assertEqual(headers["Content-Length"], "0")

        setup.unlink()
        self.assertEqual(self.request(path)[0], 404)
        outside = downloads / SETUP
        outside.write_bytes(BODY)
        setup.symlink_to(outside)
        self.assertEqual(self.request(path)[0], 404)

    def test_server_error_reporting(self):
        address = ("127.0.0.1", 12345)
        with patch.object(ThreadingHTTPServer, "handle_error") as report:
            for error in (BrokenPipeError, ConnectionResetError):
                with self.subTest(error=error):
                    try:
                        raise error
                    except error:
                        self.server.handle_error(None, address)
                    report.assert_not_called()
            try:
                raise RuntimeError
            except RuntimeError:
                self.server.handle_error(None, address)
            report.assert_called_once_with(None, address)

    def test_versioned_files(self):
        for filename, mime, attachment in (
            (DMG, "application/x-apple-diskimage", True),
            (EXE, "application/vnd.microsoft.portable-executable", True),
            ("NotchMuse.zip", "application/zip", True),
            ("SHA256SUMS.txt", "text/plain; charset=utf-8", False),
            ("artifact.bin", "application/octet-stream", False),
        ):
            for method in ("GET", "HEAD"):
                with self.subTest(filename=filename, method=method):
                    status, headers, body = self.request(f"{VERSION}/{filename}", method)
                    self.assertEqual(status, 200)
                    self.assertEqual(body, BODY if method == "GET" else b"")
                    self.assertEqual(headers["Content-Length"], "10")
                    self.assertEqual(headers["Accept-Ranges"], "bytes")
                    self.assertEqual(headers.get_all("Cache-Control"), [IMMUTABLE])
                    self.assertEqual(headers["X-Robots-Tag"], "noindex")
                    self.assertEqual(headers["X-Content-Type-Options"], "nosniff")
                    self.assertIsNone(headers["Content-Security-Policy"])
                    self.assertEqual(headers["Content-Type"], mime)
                    self.assertEqual(headers["Content-Disposition"],
                                     f'attachment; filename="{filename}"' if attachment else None)

    def test_single_ranges(self):
        for value, content_range, expected in (
            ("bytes=0-3", "bytes 0-3/10", b"0123"),
            ("bytes=4-", "bytes 4-9/10", b"456789"),
            ("bytes=-4", "bytes 6-9/10", b"6789"),
            ("bytes=7-999", "bytes 7-9/10", b"789"),
            ("bytes=-999", "bytes 0-9/10", BODY),
        ):
            for method in ("GET", "HEAD"):
                with self.subTest(range=value, method=method):
                    status, headers, body = self.request(f"{VERSION}/{DMG}", method, Range=value)
                    self.assertEqual((status, body), (206, expected if method == "GET" else b""))
                    self.assertEqual(headers["Content-Range"], content_range)
                    self.assertEqual(headers["Content-Length"], str(len(expected)))
                    self.assertEqual(headers["Cache-Control"], IMMUTABLE)

    def test_unsatisfiable_ranges(self):
        for value in ("", "bytes=", "bytes=10-", "bytes=4-3", "bytes=-0", "bytes=0-1,4-5",
                      "bytes=-1-2", "bytes=1-2.5", "items=0-1", "bytes=" + "9" * 5000 + "-"):
            with self.subTest(range=value[:40]):
                status, headers, body = self.request(f"{VERSION}/{DMG}", Range=value)
                self.assertEqual((status, body), (416, b""))
                self.assertEqual(headers["Content-Range"], "bytes */10")
                self.assertEqual(headers["Content-Length"], "0")
                self.assertEqual(headers["X-Robots-Tag"], "noindex")
        status, headers, body = self.request(f"{VERSION}/empty.zip")
        self.assertEqual((status, headers["Content-Length"], body), (200, "0", b""))
        status, headers, body = self.request(f"{VERSION}/empty.zip", Range="bytes=0-")
        self.assertEqual((status, headers["Content-Range"], body), (416, "bytes */0", b""))

    def test_if_none_match(self):
        path = f"{VERSION}/{DMG}"
        _, headers, _ = self.request(path)
        etag = headers["ETag"] or ""
        self.assertRegex(etag, r'^"10-[0-9]+"$')
        for value in (etag, f"W/{etag}", f'"other", W/{etag}', "*"):
            with self.subTest(value=value):
                status, headers, body = self.request(path, **{"If-None-Match": value, "Range": "bytes=99-"})
                self.assertEqual((status, body), (304, b""))
                self.assertEqual(headers["ETag"], etag)
                self.assertEqual(headers["Cache-Control"], IMMUTABLE)
                self.assertEqual(headers["X-Robots-Tag"], "noindex")
        status, _, body = self.request(path, **{"If-None-Match": '"different"'})
        self.assertEqual((status, body), (200, BODY))

    def test_unknown_and_unsafe_paths(self):
        paths = ["/../etc/passwd", "/%2e%2e/etc/passwd", "/", "/t/static/array.js", "/api/tools/lyrics-search"]
        paths.extend(f"{prefix}/{filename}" for prefix in ("/latest", VERSION)
                     for filename in (".", "..", "file..zip", "%2e%2e", "outside.txt", "directory.zip", "missing.zip"))
        for path in paths:
            with self.subTest(path=path):
                status, headers, _ = self.request(path)
                self.assertEqual(status, 404)
                self.assertEqual(headers["X-Robots-Tag"], "noindex")

    def test_non_download_methods(self):
        for method in ("POST", "OPTIONS", "PUT", "DELETE", "PATCH", "TRACE"):
            with self.subTest(method=method):
                path = "/t/static/array.js" if method == "OPTIONS" else "/health"
                status, headers, _ = self.request(path, method)
                self.assertEqual(status, 405)
                self.assertEqual(headers["Allow"], "GET, HEAD")

    def test_main_website_is_separate(self):
        for method in ("GET", "HEAD"):
            status, headers, _ = self.request("/appcast.xml", method)
            self.assertEqual(status, 404)
            self.assertIsNone(headers["Content-Security-Policy"])
        self.assertFalse(self.dau_log.exists())
        status, headers, body = self.request("/appcast.xml", host="notchmuse.com")
        self.assertEqual((status, body), (200, b"main site fixture"))
        self.assertEqual(headers["Cache-Control"], "no-cache, max-age=0, must-revalidate")
        self.assertIsNotNone(headers["Content-Security-Policy"])
        self.assertTrue(self.dau_log.exists())


if __name__ == "__main__":
    unittest.main()
