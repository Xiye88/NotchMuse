from contextlib import redirect_stdout
from datetime import datetime, timezone
from http.client import HTTPMessage
import gzip
import hashlib
from io import BytesIO, StringIO
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import Mock, patch

import dau_report
import site_server


AS_OF = "2026-12-05"
NOW = datetime(2026, 12, 5, 12, tzinfo=timezone.utc)
SALT = "test-salt"


def app_payload(**overrides):
    payload = {"distinct_id": "mac_00000000-0000-4000-8000-000000000001",
               "event": "app_launched", "properties": {"app_version": "0.9.0", "is_first_launch": True}}
    return {**payload, **overrides}


def encode(payload):
    return json.dumps(payload).encode("utf-8")


def event_row(day, time, did, event, *, platform="macOS", **fields):
    version, country = ("0.9.0", "CN") if platform == "macOS" else ("0.9.1", "US")
    return {"ts": f"{day}T{time}:00Z", "date": day, "did": did, "event": event,
            "platform": platform, "version": version, "country": country, **fields}


class LogTests(unittest.TestCase):
    def setUp(self):
        root = Path(self.enterContext(TemporaryDirectory()))
        self.active = root / "active.jsonl"
        self.events = root / "events.jsonl"
        self.enterContext(patch.multiple(site_server, DAU_LOG_PATH=self.active,
                                         APP_EVENT_LOG_PATH=self.events, DAU_SALT=SALT))

    def test_daily_and_weekly_ids_rotate_at_utc_boundaries(self):
        dates = [datetime.fromisoformat(day).replace(tzinfo=timezone.utc)
                 for day in ("2026-12-31", "2027-01-01", "2027-01-04")]
        ip = "192.0.2.15"
        headers = {"CF-Connecting-IP": ip, "CF-IPCountry": "CN", "User-Agent": "NotchMuse/81"}
        with patch.object(site_server, "datetime") as clock:
            clock.now.side_effect = dates
            site_server.record_anonymous_active("/index.html", headers, "127.0.0.1")
            for path in ("/appcast.xml", "/announcements.json", "/appcast.xml"):
                site_server.record_anonymous_active(path, headers, "127.0.0.1")
        raw = self.active.read_text(encoding="utf-8")
        rows = [json.loads(line) for line in raw.splitlines()]
        self.assertEqual(len(rows), 3)
        self.assertNotIn(ip, raw)
        self.assertEqual(len({row["uid"] for row in rows}), 3)
        self.assertEqual(rows[0]["wuid"], rows[1]["wuid"])
        self.assertNotEqual(rows[1]["wuid"], rows[2]["wuid"])
        self.assertEqual(rows[0], {
            "ts": "2026-12-31T00:00:00Z", "date": "2026-12-31", "path": "/appcast.xml", "country": "CN",
            "uid": hashlib.sha256(f"2026-12-31:{SALT}:{ip}".encode()).hexdigest()[:12],
            "wuid": hashlib.sha256(f"2026-W53:{SALT}:{ip}".encode()).hexdigest()[:12], "ua": "NotchMuse/81",
        })

    def test_records_hashed_device_and_allowed_fields(self):
        ip = "192.0.2.15"
        mac = app_payload(properties={"app_version": "0.9.0", "is_first_launch": True, "ip": ip})
        win = app_payload(distinct_id="win_00000000-0000-4000-8000-000000000002",
                          event="app_active_heartbeat", properties={"app_version": "v" * 40, "is_first_launch": True})
        headers = HTTPMessage()
        headers["cf-ipcountry"] = "US123456789"
        headers["CF-Connecting-IP"] = ip
        site_server.record_app_event("/capture/?test=1", {"cF-iPcOuNtRy": "CN"}, encode(mac), NOW)
        site_server.record_app_event("/capture", headers, encode(win), NOW)
        site_server.record_app_event("/capture", {}, encode(app_payload(properties=None)), NOW)

        raw = self.events.read_text(encoding="utf-8")
        first, second, third = map(json.loads, raw.splitlines())
        for private in (ip, mac["distinct_id"], win["distinct_id"]):
            self.assertNotIn(private, raw)
        self.assertEqual(first, {
            "ts": "2026-12-05T12:00:00Z", "date": AS_OF,
            "did": hashlib.sha256(f'{SALT}:{mac["distinct_id"]}'.encode()).hexdigest()[:12],
            "event": "app_launched", "platform": "macOS", "version": "0.9.0", "country": "CN", "first": True,
        })
        self.assertEqual(second, {
            "ts": first["ts"], "date": AS_OF,
            "did": hashlib.sha256(f'{SALT}:{win["distinct_id"]}'.encode()).hexdigest()[:12],
            "event": "app_active_heartbeat", "platform": "Windows", "version": "v" * 32, "country": "US123456",
        })
        self.assertEqual(third, {**first, "version": "unknown", "country": "XX", "first": False})

    def test_skips_invalid_and_non_app_payloads(self):
        valid = encode(app_payload())
        rejected = (
            b"", b"{invalid", b"\xff", gzip.compress(valid), b"null", b"[]",
            encode(app_payload(properties={"is_preview": True})),
            encode(app_payload(distinct_id="00000000-0000-4000-8000-000000000001")),
            encode(app_payload(distinct_id=42)), encode(app_payload(event="unknown")),
            encode(app_payload(event=[])), encode(app_payload(properties=[])),
        )
        for body in rejected:
            with self.subTest(body=body):
                site_server.record_app_event("/capture/", {}, body, NOW)
        site_server.record_app_event("/capture/", {"content-ENCODING": "br, GZip"}, valid, NOW)
        headers = HTTPMessage()
        headers["Content-Encoding"] = "gzip"
        headers["Content-Encoding"] = "br"
        site_server.record_app_event("/capture/", headers, valid, NOW)
        site_server.record_app_event("/batch/", {}, valid, NOW)
        self.assertFalse(self.events.exists())

    def test_proxy_logs_before_forwarding_and_survives_log_failure(self):
        body = encode(app_payload())
        response = Mock(status=200)
        response.read.return_value = b"ok"
        response.getheaders.return_value = []
        for method, path, should_record in (("POST", "/t/capture/?q=1", True),
                                            ("POST", "/t/batch/", False), ("GET", "/t/capture/", False)):
            with self.subTest(method=method, path=path):
                handler = Mock(path=path, headers={"Content-Length": str(len(body))},
                               rfile=BytesIO(body), client_address=("127.0.0.1", 0))
                with patch.object(site_server, "record_app_event", side_effect=OSError) as record, \
                        patch.object(site_server.urllib.request, "urlopen") as urlopen:
                    def upstream(request, timeout):
                        self.assertEqual(record.called, should_record)
                        self.assertEqual(request.data, body if method == "POST" else None)
                        return urlopen.return_value

                    urlopen.side_effect = upstream
                    urlopen.return_value.__enter__.return_value = response
                    site_server.SiteHandler._proxy_posthog(handler, method)
                if should_record:
                    record.assert_called_once_with("/capture/?q=1", handler.headers, body)
                handler.send_response.assert_called_once_with(200)
                handler.wfile.write.assert_called_once_with(b"ok")


class ReportTests(unittest.TestCase):
    def setUp(self):
        root = Path(self.enterContext(TemporaryDirectory()))
        self.active = root / "active.jsonl"
        self.events = root / "events.jsonl"

    def write_log(self, path, rows):
        path.write_bytes(b"\n{malformed\n\xff\n[]\n{}\n" + b"".join(encode(row) + b"\n" for row in rows))

    def report(self, days=7):
        with redirect_stdout(StringIO()) as stdout:
            dau_report.main(["--days", str(days), "--active-log", str(self.active), "--events-log",
                             str(self.events), "--as-of", AS_OF])
        return stdout.getvalue()

    def test_all_version_dau_and_complete_iso_week_coverage(self):
        self.write_log(self.active, [
            {"date": "2026-12-01", "uid": "d", "wuid": "y", "country": "CA", "ua": "NotchMuse-Windows/0.9"},
            {"date": "2026-11-30", "uid": "b", "wuid": "y", "country": "CN", "ua": "NotchMuse/81 Sparkle/2.8"},
            {"date": "2026-11-30", "uid": "b", "wuid": "y", "country": "CN"},
            {"date": "2026-11-30", "uid": "c", "wuid": "z", "country": "US", "ua": "NotchMuse/110"},
            {"date": "2026-11-29", "uid": "a", "wuid": "x"},
            {"date": "2026-11-20", "uid": "old"},
            {"date": "invalid", "uid": "invalid"},
        ])
        output = self.report(days=3)
        self.assertIn("2026-11-30 | DAU=2 | Builds=[110, 81] | Geo=[CN:1, US:1]", output)
        self.assertIn("2026-12-01 | DAU=1 | Builds=[0.9] | Geo=[CA:1]", output)
        self.assertLess(output.index("2026-11-29"), output.index("2026-11-30"))
        self.assertLess(output.index("2026-11-30"), output.index("2026-12-01"))
        self.assertNotIn("2026-11-20", output)
        self.assertIn("Avg DAU (3d): 1.3", output)
        self.assertIn("2026-W48 | WAU=1 | >=2d=0", output)
        self.assertIn("2026-W49 | WAU=2 | >=2d=1", output)
        self.assertNotIn("wuid coverage:", output)

    def test_partial_weekly_coverage_and_legacy_only(self):
        legacy = [{"date": "2026-11-30", "uid": "legacy-a"}, {"date": "2026-12-01", "uid": "legacy-b"}]
        self.write_log(self.active, legacy)
        output = self.report()
        self.assertIn("wuid coverage: 0/2 days", output)
        self.assertIn("weekly WAU cannot be retroactively computed from daily uid", output)
        self.assertNotIn("WAU=", output)

        self.write_log(self.active, [*legacy, {"date": "2026-12-01", "uid": "new-a", "wuid": "x"},
                                     {"date": "2026-12-02", "uid": "new-b", "wuid": "y"}])
        output = self.report()
        self.assertIn("2026-12-01 | DAU=2", output)
        self.assertIn("wuid coverage: 2/3 days", output)
        self.assertIn("ISO-week metrics for covered rows only (2/4 rows):", output)
        self.assertIn("2026-W49 | WAU=2 | >=2d=0", output)

    def test_telemetry_window_retention_and_duration(self):
        current = [
            event_row("2026-11-29", "09:00", "a", "app_launched", first=True),
            event_row("2026-11-29", "09:00", "a", "app_launched", first=True),
            event_row("2026-11-29", "09:10", "a", "app_active_heartbeat"),
            event_row("2026-11-30", "11:00", "a", "feature_used"),
            event_row("2026-11-30", "09:00", "a", "app_active_heartbeat"),
            event_row("2026-12-01", "09:00", "a", "feature_used"),
            event_row("2026-12-01", "15:00", "a", "feature_used"),
            *(event_row("2026-11-29", time, "b", "app_active_heartbeat", platform="Windows", first=True)
              for time in ("12:00", "12:01", "12:02")),
            event_row("2026-12-02", "10:00", "b", "app_launched", platform="Windows", first=False),
            event_row(AS_OF, "13:00", "c", "app_launched", first=True),
        ]
        outside = [event_row(day, "12:00", "outside", "app_active_heartbeat")
                   for day in ("2026-11-21", "2026-12-06")]
        self.write_log(self.events, [*current, *outside, {**current[0], "did": "broken", "ts": "invalid"}])
        output = self.report()
        for expected in (
            "Window (UTC): 2026-11-29 to 2026-12-05", "WAU | Total=3 | macOS=2 | Windows=1",
            "2026-11-29 | DAU=2", "2026-11-30 | DAU=1", "2026-12-01 | DAU=1", "2026-12-02 | DAU=1",
            "2026-12-03 | DAU=0", "2026-12-04 | DAU=0", "2026-12-05 | DAU=1", "Avg DAU (7d): 0.9",
            "New Installs: 2", "Top Versions (devices): 0.9.0:2, 0.9.1:1", "Top Countries (devices): CN:2, US:1",
            ">=2d: 2/3 (66.7%)", ">=3d: 1/3 (33.3%)", "WoW Returning Users: Pending (need >=14d data)",
            "Daily Active / Stay Duration (30-min heartbeat intervals)", "Device-days=6 | Heartbeats=5",
            "Median=60.0m | Mean=100.0m", "<30m=2 | 30m-2h=2 | 2h-6h=1 | 6h+=1",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, output)

        prior = [event_row(day, "07:00", did, "app_active_heartbeat") for day, did in (
            ("2026-11-22", "a"), ("2026-11-28", "prior-only"), ("2026-11-28", "prior-only"),
        )]
        self.write_log(self.events, [*current, *outside, *prior])
        self.assertIn("WoW Returning Users: 1/2 (50.0%)", self.report())

    def test_missing_and_empty_events_have_one_clear_note(self):
        for contents in (None, b"", b"\ninvalid\n[]\n{}\n"):
            with self.subTest(contents=contents):
                if contents is not None:
                    self.events.write_bytes(contents)
                output = self.report()
                self.assertEqual(output.count("No /t/capture/ app telemetry events recorded yet "
                                              "(just enabled; populates automatically as v0.9.0+ clients launch/heartbeat)."), 1)
                self.assertNotIn("WAU |", output)


if __name__ == "__main__":
    unittest.main()
