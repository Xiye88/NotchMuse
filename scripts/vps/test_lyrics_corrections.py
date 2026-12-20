from contextlib import contextmanager
import hashlib
import http.client
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import threading
import unittest
from unittest.mock import patch

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import lyrics_correction_store as store
import site_server


@contextmanager
def loopback():
    with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {
        "NOTCHMUSE_CORRECTIONS_DB": str(Path(root) / "private.db")
    }), site_server.SiteServer(("127.0.0.1", 0), site_server.SiteHandler) as server:
        store._counts.clear()
        thread = threading.Thread(target=server.serve_forever, args=(0.02,))
        thread.start()
        try:
            yield server.server_port
        finally:
            server.shutdown()
            thread.join()


PAYLOAD = dict(recording_key="spotify|native|song", platform="spotify", native_track_id="song",
               title="歌 (Live)", artist="Artist", album="Album", duration_seconds=201.25,
               chosen_provider="NetEase", chosen_provider_id="12345", document_hash="a"*64,
               auto_sources=["QQ"], auto_failure_reason="alias", app_version="0.9.2",
               rules_version="1", client_ts=1770000000)


class Corrections(unittest.TestCase):
    def setUp(self):
        self.port = self.enterContext(loopback())

    def request(self, payload=None, device="", path=None, status=200):
        conn = http.client.HTTPConnection("127.0.0.1", self.port, timeout=3)
        try:
            if payload is None:
                conn.request("GET", path or site_server.MAPPING_PATH)
            else:
                body = payload if isinstance(payload, bytes) else json.dumps(payload).encode()
                conn.request("POST", site_server.CORRECTION_PATH, body,
                             {"Content-Type": "application/json", "X-Device-Hash": device})
            response = conn.getresponse()
            data = response.read()
            self.assertEqual(response.status, status, data)
            return json.loads(data)
        finally:
            conn.close()

    def cli(self, *args, valid=True):
        result = subprocess.run([sys.executable, str(HERE / "lyrics_correction_cli.py"), *args],
                                text=True, capture_output=True)
        self.assertEqual(result.returncode == 0, valid, result.stderr)
        if valid:
            return json.loads(result.stdout)

    def test_review(self):
        self.request(PAYLOAD, status=202)
        self.request(dict(PAYLOAD, client_ts=1780000000), status=202)
        self.request(dict(PAYLOAD, auto_failure_reason="version_mismatch"), "b"*64, status=202)
        self.assertEqual(len(self.cli("list-pending")), 2)
        self.assertEqual(self.cli("cluster")[0]["reasons"], {"别名": 1, "版本": 1})
        self.assertEqual(self.request()["mappings"], [])
        self.request(path=site_server.CORRECTION_PATH, status=405)
        self.cli("verify", "--id", "1", valid=False)
        self.cli("verify", "--id", "1", "--evidence", " ", "--reviewer", "QA", valid=False)
        self.cli("reject", "--id", "2", "--reason", "wrong recording")
        self.cli("verify", "--id", "2", "--evidence", "same timeline", "--reviewer", "QA", valid=False)
        self.assertEqual(self.request()["catalog_version"], 0)
        self.cli("verify", "--id", "1", "--evidence", "same timeline", "--reviewer", "QA")
        public = self.request()
        digest = public.pop("sha256")
        self.assertEqual(digest, hashlib.sha256(json.dumps(public, ensure_ascii=False, sort_keys=True,
                                                           separators=(",", ":")).encode()).hexdigest())
        mapping, = public["mappings"]
        self.assertEqual(mapping["provider_id"], "12345")
        self.assertEqual(mapping["version_tags"], ["live"])
        self.assertEqual(public["expires_at"] - public["generated_at"], 86400)
        for secret in ("title", "artist", "reviewer", "evidence", "auto_sources", "client_ts"):
            self.assertNotIn(secret, mapping)
        self.assertEqual(self.cli("export-public")["mappings"], [mapping])
        self.cli("revoke", "--key", PAYLOAD["recording_key"], "--reason", "incorrect")
        revoked = self.request()
        self.assertEqual(revoked["mappings"], [])
        self.assertEqual(revoked["revoked_keys"], [PAYLOAD["recording_key"]])
        self.cli("rollback", "--version", "1")
        restored = self.request()
        self.assertGreater(restored["catalog_version"], revoked["catalog_version"])
        self.assertEqual(restored["mappings"], [mapping])
        self.assertEqual(restored["revoked_keys"], [])
        self.cli("rollback", "--version", "0")
        self.assertEqual(self.request()["revoked_keys"], [PAYLOAD["recording_key"]])
        self.cli("rollback", "--version", "999", valid=False)

    def test_privacy(self):
        for change in [dict(lyrics="private"), dict(audio="private"), dict(offset_seconds=-1),
                       dict(title="/Users/user/song"), dict(search_artist="abc@example.com"),
                       dict(title="token=private"), dict(search_title="a\nb"), dict(album="[00:03]abc"),
                       dict(auto_sources=[{"email": "a"}]), dict(chosen_provider="LocalLRC"),
                       dict(chosen_provider_id="<script>"), dict(recording_key="spotify|native|other"),
                       dict(native_track_id="account:secret"), dict(auto_failure_reason="private"),
                       dict(title="a"*500), dict(duration_seconds=True), dict(duration_seconds=float("nan"))]:
            self.request(dict(PAYLOAD, **change), status=400)
        for body in (b'{}', b'[]', b'{"title":"private",'+json.dumps(PAYLOAD).encode()[1:], b'\xff'):
            self.request(body, status=400)
        self.request(b"x" * (store.MAX_BYTES+1), status=413)
        self.assertEqual(store.pending(), [])

    def test_new_providers_are_pending_until_review(self):
        payload = dict(PAYLOAD, auto_sources=["AMLL", "Soda"],
                       recording_key="spotify|metadata|歌 (live)|artist|201|album")
        del payload["native_track_id"]
        for provider, provider_id in (("Soda", "7668140588072962058"), ("AMLL", "a1b2-c3.ttml")):
            self.request(dict(payload, chosen_provider=provider, chosen_provider_id=provider_id), status=202)
        for provider, provider_id in (("AMLL", "../private.ttml"), ("Soda", "file.ttml"), ("LocalLRC", "imported")):
            self.request(dict(payload, chosen_provider=provider, chosen_provider_id=provider_id), status=400)
        self.request(dict(payload, recording_key=payload["recording_key"].replace("|201|", "|unknown|")), status=400)
        self.assertEqual([row["chosen_provider"] for row in store.pending()], ["Soda", "AMLL"])
        self.assertEqual(self.request()["mappings"], [])
        self.cli("verify", "--id", "2", "--evidence", "same recording and timeline", "--reviewer", "QA")
        mapping, = self.request()["mappings"]
        self.assertEqual((mapping["provider"], mapping["provider_id"]), ("AMLL", "a1b2-c3.ttml"))

    def test_rate(self):
        for _ in range(12):
            self.request(PAYLOAD, "a"*64, status=202)
        self.request(PAYLOAD, "a"*64, status=429)
        with patch.object(store.time, "time", return_value=600):
            for i in range(60):
                self.assertTrue(store.admit("ip", str(i)))
            self.assertFalse(store.admit("ip", "another"))


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "--swift":
        with loopback() as port:
            subprocess.run([sys.argv[2], f"http://127.0.0.1:{port}", sys.executable,
                            str(HERE / "lyrics_correction_cli.py")], check=True)
    else:
        unittest.main()
