"""Run the stdlib tests, or start the loopback fixture for the Playwright suites."""

from concurrent.futures import ThreadPoolExecutor
from contextlib import closing, redirect_stderr
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.error import HTTPError
from urllib.parse import parse_qs, urlsplit
from urllib.request import Request, urlopen
import hashlib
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

# Allow unittest's root-level module invocation as well as direct script execution.
if __package__:
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import llm_tools
from llm_tools import Catalog, LLMTools, RateWindows, ToolError, _lyric_match, _translation, canonical_translation_key, simplify_cjk
import site_server

HERE = Path(__file__).resolve().parent
EXAMPLE = HERE / "llm-config.example.json"
COVER = "https://is1-ssl.mzstatic.com/music/mock/100x100bb.jpg"
YELLOW = {
    "id": 41, "trackName": "Yellow", "artistName": "Coldplay", "albumName": "Parachutes",
    "duration": 267, "plainLyrics": "Look at the stars\nSee how they shine",
    "syncedLyrics": "[00:10.20] Look at the stars\n[00:12.45] See how they shine",
}
SUN = {
    "id": 42, "trackName": "Here Comes the Sun", "artistName": "The Beatles", "albumName": "Abbey Road",
    "duration": 185, "plainLyrics": "Here comes the sun\nMorning on the pier",
    "syncedLyrics": "[00:12.45] Here comes the sun\n[00:14.60] Morning on the pier",
}
TRACKS = (YELLOW, SUN)
TRANSLATE = {"lyrics": "[00:01.10] First line\n[00:04.3][00:24.62] The second line.",
             "targetLang": "ja", "includeNotes": True}


class MockHandler(BaseHTTPRequestHandler):
    def log_message(self, *_args):
        pass

    def reply(self, payload, status=200, content_type="application/json"):
        data = json.dumps(payload, ensure_ascii=False).encode() if content_type == "application/json" else payload
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        parts = urlsplit(self.path)
        query = {k: v[0].casefold() for k, v in parse_qs(parts.query).items()}
        if parts.path == "/api/search":
            if query.get("q") == "here comes the sun":
                return self.reply([SUN])
            if query.get("q", "").startswith("yellow"):
                return self.reply([YELLOW])
            return self.reply([row for row in TRACKS if
                               row["trackName"].casefold() == query.get("track_name") and
                               row["artistName"].casefold() == query.get("artist_name")])
        if parts.path.startswith("/api/get/"):
            return self.reply(next((row for row in TRACKS if parts.path.endswith(f"/{row['id']}")), {}))
        if parts.path == "/itunes":
            return self.reply({"results": [
                row | {"collectionName": row["albumName"], "artworkUrl100": COVER, "trackId": row["id"],
                       "trackTimeMillis": row["duration"] * 1000}
                for row in TRACKS if row["trackName"].casefold() in query.get("term", "")
            ]})
        self.reply({}, 404)

    def do_POST(self):
        data = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        gemini = self.path.endswith(":generateContent")
        self.server.calls.append((self.path, self.headers.get("x-goog-api-key"),
                                  self.headers.get("Authorization"), data))
        if self.path.startswith("/limited/"):
            return self.reply({}, 429)
        if gemini:
            prompt = data["contents"][0]["parts"][0]["text"]
            system = data["systemInstruction"]["parts"][0]["text"]
        else:
            prompt = data["messages"][1]["content"]
            system = data["messages"][0]["content"]
        if "Identify up to" in system:
            candidates = [{"title": "Fabricated Fixture Anthem", "artist": "Invented Fixture Band"}]
            if "discard all" not in json.loads(prompt)["snippet"].casefold():
                candidates.append({"title": "Yellow", "artist": "Coldplay", "album_hint": "Parachutes"})
            result = {"candidates": candidates}
        else:
            result = {
                "detectedLang": "en", "translations": [] if "bad count" in prompt else
                [f"訳文 {i}" for i, _ in enumerate(prompt.splitlines(), 1)],
                "meaning": {"summary": "静かな夜の情景", "mood": ["穏やか"], "culturalNotes": ["音の反復"]},
            }
        content = json.dumps(result, ensure_ascii=False)
        if gemini:
            self.reply({"candidates": [{"content": {"parts": [{"text": content}]}}],
                        "usageMetadata": {"promptTokenCount": 127, "candidatesTokenCount": 40,
                                          "cachedContentTokenCount": 23}})
        else:
            self.reply({"choices": [{"message": {"content": content}}],
                        "usage": {"prompt_tokens": 110, "completion_tokens": 30,
                                  "prompt_tokens_details": {"cached_tokens": 20}}})


def config_for(port):
    config = json.loads(EXAMPLE.read_text())
    base = f"http://127.0.0.1:{port}"
    for provider, suffix in (("gemini", "/gemini/v1beta"), ("deepseek", "/openai/v1")):
        config["providers"][provider]["base_url"] = base + suffix
        config["providers"][provider]["api_key_env"] = "NOTCHMUSE_MOCK_CREDENTIAL"
    return config


def make_server(handler=MockHandler):
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    server.calls = []
    return server


def serve_mock(config_path):
    with make_server() as server:
        config = config_for(server.server_port)
        for tool in config["tools"].values():
            tool["primary"] = {"provider": "deepseek", "model": "deepseek-flash", "free_tier": True}
        Path(config_path).write_text(json.dumps(config))
        print(server.server_port, flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


class RateWindowTests(unittest.TestCase):
    def test_rate_limit_detail_for_each_window(self):
        ip = "192.0.2.70"
        for window, seconds in (("per_min", 60), ("per_hour", 3600), ("per_day", llm_tools.DAY)):
            with self.subTest(window=window), patch.object(llm_tools.time, "monotonic", return_value=100000) as clock:
                rate = RateWindows()
                limits = {"per_min": 8, "per_hour": 60, "per_day": 150} | {window: 1}
                rate.admit(ip, limits)
                clock.return_value += 1.25
                with self.assertRaisesRegex(ToolError, "^rate_limited$") as caught:
                    rate.admit(ip, limits)
                self.assertEqual(caught.exception.status, 429)
                self.assertEqual(caught.exception.detail, {
                    "window": window,
                    "limits": {"perMin": limits["per_min"], "perHour": limits["per_hour"], "perDay": limits["per_day"]},
                    "retryAfterSec": seconds - 1,
                    "contactEmail": "support@notchmuse.com",
                })
                clock.return_value = 100000 + seconds
                rate.admit(ip, limits)

    def test_whitelist_bypasses_without_counting_and_ignores_malformed_entries(self):
        rate = RateWindows()
        limits = {"per_min": 1, "per_hour": 60, "per_day": 150}
        whitelist = [None, 42, {}, "", "  ", "invalid", "192.0.2.70/99",
                     "192.0.2.70", "2001:db8::10", "198.51.100.19/24", "2001:db8:1::/48"]
        for ip in ("192.0.2.70", "2001:db8:0::10", "198.51.100.42", "2001:db8:1::42"):
            with self.subTest(ip=ip):
                rate.admit(ip, limits, whitelist)
                rate.admit(ip, limits, whitelist)
        self.assertEqual(rate.hits, {})

        for ip in ("192.0.2.71", "2001:db8:2::42", "invalid"):
            with self.subTest(ip=ip):
                rate.admit(ip, limits, whitelist)
                with self.assertRaisesRegex(ToolError, "^rate_limited$") as caught:
                    rate.admit(ip, limits, whitelist)
                self.assertEqual(caught.exception.status, 429)


class ToolTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.mock = make_server()
        cls.thread = threading.Thread(target=cls.mock.serve_forever, daemon=True)
        cls.thread.start()

    @classmethod
    def tearDownClass(cls):
        cls.mock.shutdown()
        cls.thread.join()
        cls.mock.server_close()

    def setUp(self):
        self.directory = self.enterContext(tempfile.TemporaryDirectory(dir=Path(__file__).resolve().parents[2]))
        self.config_path = Path(self.directory) / "llm-config.json"
        self.db_path = Path(self.directory) / "tools_cache.sqlite"
        self.config = config_for(self.mock.server_port)
        self.save_config()
        self.mock.calls.clear()
        self.enterContext(patch.dict(os.environ, {"NOTCHMUSE_MOCK_CREDENTIAL": "local-fixture"}))
        self.base = f"http://127.0.0.1:{self.mock.server_port}"
        self.enterContext(patch.multiple(site_server, LRCLIB=self.base + "/api", ITUNES=self.base + "/itunes"))
        self.enterContext(patch.object(site_server, "_cache", site_server.OrderedDict()))
        self.service = LLMTools(Catalog(site_server.lrclib_search, site_server.music_search),
                                self.config_path, self.db_path)

    def save_config(self):
        tmp = self.config_path.with_suffix(".new")
        tmp.write_text(json.dumps(self.config))
        tmp.replace(self.config_path)

    def rows(self, query, params=()):
        with closing(sqlite3.connect(self.db_path)) as db:
            return db.execute(query, params).fetchall()

    def post(self, body=None, ip="192.0.2.70"):
        return self.service.translate_lyrics(TRANSLATE if body is None else body, ip)

    def error(self, code, action):
        with self.assertRaisesRegex(ToolError, f"^{code}$") as caught:
            action()
        return caught.exception.status

    def test_config_hot_reload_explicit_and_environment_keys(self):
        self.assertEqual(self.post()["provider"], "gemini")
        self.assertEqual(self.mock.calls[-1][1], "local-fixture")
        self.config["tools"]["lyrics_translator"]["primary"] = {
            "provider": "deepseek", "model": "deepseek-flash", "free_tier": False}
        self.config["providers"]["deepseek"]["api_key"] = "explicit-fixture"
        self.save_config()
        self.assertEqual(self.post(TRANSLATE | {"targetLang": "zh-Hans"})["provider"], "deepseek")
        self.assertEqual(self.mock.calls[-1][2], "Bearer explicit-fixture")
        self.assertEqual(self.mock.calls[-1][3]["response_format"], {"type": "json_object"})
        self.config_path.write_text("{")
        self.assertEqual(self.error("llm_not_configured", lambda: self.post(TRANSLATE | {"targetLang": "fr"})), 503)
        self.assertTrue(self.post()["cached"])

    def test_canonical_web_app_key_vectors(self):
        digest = hashlib.sha256("first line\nthe second line.".encode()).hexdigest()
        web = canonical_translation_key(" ＷＡＶＥ ", "THE    Artist", 181, ["First line", "The second line."], "ja", True)
        app = canonical_translation_key("wave", "the artist", 180.6, ["  FIRST  LINE  ", "THE SECOND LINE."], "ja", True)
        self.assertEqual(web, f"track:wave|the artist|180|ja|notes=1|{digest[:16]}")
        self.assertEqual(web, app)
        self.assertEqual(canonical_translation_key("", "artist", 181, ["First line", "The second line."], "ja", False),
                         f"text:{digest[:32]}|ja|notes=0")

    def test_notes_prompt_includes_non_empty_json_example_for_fast_model(self):
        self.config["tools"]["lyrics_translator"]["primary"] = {
            "provider": "deepseek", "model": "deepseek-flash", "free_tier": True}
        self.save_config()
        response = self.post()
        prompt = self.mock.calls[-1][3]["messages"][0]["content"]
        self.assertIn("Japanese", prompt)
        self.assertIn("non-empty fields in the target language", prompt)
        example, _ = json.JSONDecoder().raw_decode(prompt[prompt.index("{"):])
        self.assertEqual(set(example), {"detectedLang", "translations", "meaning"})
        self.assertEqual(set(example["meaning"]), {"summary", "mood", "culturalNotes"})
        self.assertTrue(all(example["meaning"].values()))
        self.assertTrue(all(response["meaning"].values()))

        response = self.post(TRANSLATE | {"includeNotes": False})
        prompt = self.mock.calls[-1][3]["messages"][0]["content"]
        self.assertNotIn("culturalNotes", prompt)
        self.assertEqual(response["meaning"], {"summary": "", "mood": [], "culturalNotes": []})

    def test_cache_and_lossless_timestamps_with_changes(self):
        first = self.post()
        self.assertFalse(first["cached"])
        self.assertEqual([line["timestamp"] for line in first["lines"]], ["[00:01.10]", "[00:04.3][00:24.62]"])
        self.assertEqual(first["meaning"]["mood"], ["穏やか"])
        payload = self.mock.calls[-1][3]
        self.assertEqual(payload["generationConfig"]["responseMimeType"], "application/json")
        self.assertEqual(payload["contents"][0]["parts"][0]["text"], "1. First line\n2. The second line.")
        new = self.post(TRANSLATE | {"lyrics": "[ar:example]\n[0:06.100] FIRST LINE\nThe second line."})
        self.assertTrue(new["cached"])
        self.assertEqual([line["timestamp"] for line in new["lines"]], ["[0:06.100]", None])
        self.assertEqual(new["lines"][0]["original"], "FIRST LINE")
        self.assertEqual(len(self.mock.calls), 1)
        cache, = self.rows("SELECT payload_json, hit_count, expires_at - created_at FROM translation_cache")
        self.assertNotIn("First line", cache[0])
        self.assertEqual(set(json.loads(cache[0])), {"detectedLang", "lines", "meaning"})
        self.assertEqual(cache[1:], (1, 30 * 86400))
        self.assertEqual(self.rows("SELECT cache_hit, used_llm, estimated_cost_usd FROM llm_usage_ledger"), [(0, 1, 0), (1, 0, 0)])
        self.assertGreater(self.rows("SELECT reference_cost_usd FROM llm_usage_ledger")[0][0], 0)

    def test_cache_expiry(self):
        self.post()
        with closing(sqlite3.connect(self.db_path)) as db, db:
            db.execute("UPDATE translation_cache SET expires_at = 0")
        self.assertFalse(self.post()["cached"])
        self.assertEqual(len(self.mock.calls), 2)

    def test_429_fallback_and_paid_usage(self):
        self.config["providers"]["gemini"]["base_url"] = self.base + "/limited/v1"
        limits = self.config["tools"]["lyrics_translator"]
        limits["daily_llm_limit"] = 1
        limits["fallback"] = {"provider": "deepseek", "model": "deepseek-flash", "free_tier": False}
        self.save_config()
        self.assertEqual(self.post()["provider"], "deepseek")
        self.assertEqual(len(self.mock.calls), 2)
        self.assertEqual(self.rows("SELECT provider, success, request_start FROM llm_usage_ledger"),
                         [("gemini", 0, 1), ("deepseek", 1, 0)])
        paid, = self.rows("SELECT input_tokens, output_tokens, cached_tokens, estimated_cost_usd, reference_cost_usd "
                          "FROM llm_usage_ledger WHERE provider = 'deepseek'")
        expected = (90 * .15 + 20 * .003 + 30 * .60) / 1_000_000
        self.assertEqual(paid[:3], (110, 30, 20))
        self.assertAlmostEqual(paid[3], expected)
        self.assertEqual(paid[3], paid[4])
        with self.assertRaisesRegex(ToolError, "^daily_limit_reached$") as caught:
            self.post(TRANSLATE | {"targetLang": "fr"})
        self.assertEqual(caught.exception.status, 429)
        self.assertEqual(caught.exception.detail, {"window": "global_day", "contactEmail": "support@notchmuse.com"})

    def test_rate_windows_do_not_charge_cache_hits(self):
        self.config["rate_limits"]["per_min"] = 1
        self.save_config()
        self.post()
        self.assertTrue(self.post()["cached"])
        different = TRANSLATE | {"targetLang": "de"}
        self.assertEqual(self.error("rate_limited", lambda: self.post(different)), 429)
        self.assertFalse(self.post(different, "192.0.2.80")["cached"])
        self.assertEqual(len(self.mock.calls), 2)

    def test_rate_limit_whitelist_hot_reload(self):
        self.config["rate_limits"]["per_min"] = 1
        self.save_config()
        self.assertEqual(self.service.config.get()["rate_limit_whitelist"], [])
        self.post()
        different = TRANSLATE | {"targetLang": "de"}
        self.assertEqual(self.error("rate_limited", lambda: self.post(different)), 429)

        self.config["rate_limit_whitelist"] = ["192.0.2.0/24"]
        self.save_config()
        self.assertEqual(self.service.config.get()["rate_limit_whitelist"], ["192.0.2.0/24"])
        self.assertFalse(self.post(different)["cached"])

    def test_long_translation_chunks_once_per_request_and_caches_merged_result(self):
        self.config["rate_limits"]["per_min"] = 1
        self.save_config()
        lyrics = "\n".join(f"Line {index}" for index in range(65))
        data = TRANSLATE | {"lyrics": lyrics}
        result = self.post(data)
        self.assertFalse(result["cached"])
        self.assertEqual(len(result["lines"]), 65)
        self.assertEqual([line["original"] for line in result["lines"]],
                         [f"Line {index}" for index in range(65)])
        self.assertEqual([line["translation"] for line in result["lines"]],
                         [f"訳文 {index}" for index in range(1, 41)] +
                         [f"訳文 {index}" for index in range(1, 26)])
        self.assertEqual(len(self.mock.calls), 2)
        self.assertIn("exactly 40 strings in input order", self.mock.calls[0][3]["systemInstruction"]["parts"][0]["text"])
        self.assertIn("exactly 25 strings in input order", self.mock.calls[1][3]["systemInstruction"]["parts"][0]["text"])
        self.assertTrue(self.post(data)["cached"])
        self.assertEqual(len(self.mock.calls), 2)
        self.assertEqual(self.error("rate_limited", lambda: self.post(TRANSLATE)), 429)

    def test_invalid_translation_response_retries_on_fallback(self):
        self.config["tools"]["lyrics_translator"]["fallback"] = {
            "provider": "deepseek", "model": "deepseek-flash", "free_tier": True}
        self.save_config()
        calls = []

        def provider_call(provider, model, key, system, content, max_output, extra_body=None):
            calls.append(model)
            if model == "gemini-2.5-flash-lite":
                return json.dumps({"detectedLang": "en", "translations": []}), (1, 1, 0)
            return json.dumps({"detectedLang": "en", "translations": ["first", "second"]}), (1, 1, 0)

        with patch.object(llm_tools, "provider_call", side_effect=provider_call):
            result = self.post()
        self.assertEqual(calls, ["gemini-2.5-flash-lite", "deepseek-flash"])
        self.assertEqual(result["provider"], "deepseek")
        self.assertEqual([line["translation"] for line in result["lines"]], ["first", "second"])

    def test_dict_indexed_translation_is_normalized(self):
        payload = _translation({"translations": {"2": "second", "1": "first"}}, 2, False)
        self.assertEqual(payload["lines"], ["first", "second"])

    def test_input_limits_and_bad_translation_count(self):
        for data, code in (
            ({}, "invalid_input"), (TRANSLATE | {"targetLang": []}, "invalid_input"),
            (TRANSLATE | {"targetLang": "zz"}, "invalid_input"), (TRANSLATE | {"lyrics": "[ar:Name]"}, "invalid_input"),
            (TRANSLATE | {"lyrics": "a" * 4501}, "input_too_large"),
            (TRANSLATE | {"lyrics": "xx\n" * 121}, "input_too_large"),
            (TRANSLATE | {"lyrics": "bad count"}, "invalid_llm_response"),
        ):
            with self.subTest(code=code):
                self.error(code, lambda: self.post(data))
        self.assertFalse(self.rows("SELECT cache_key FROM translation_cache"))
        self.assertEqual(self.rows("SELECT input_tokens, success FROM llm_usage_ledger WHERE used_llm=1"), [(127, 0)])
        self.error("invalid_input", lambda: self.service.find_song_by_lyrics({"snippet": "short"}, "127.0.0.1"))
        self.error("invalid_input", lambda: self.service.find_song_by_lyrics({"snippet": "x" * 301}, "127.0.0.1"))

    def test_paid_daily_and_monthly_budget_reservations(self):
        route = self.config["tools"]["lyrics_translator"]["primary"]
        route["free_tier"] = False
        self.config["budgets"]["daily_usd"] = 0.00001
        self.save_config()
        self.assertEqual(self.error("budget_exceeded", self.post), 503)
        self.config["budgets"] = {"daily_usd": 1, "monthly_usd": 0.00001}
        self.save_config()
        self.assertEqual(self.error("budget_exceeded", self.post), 503)
        self.assertFalse(self.mock.calls)
        self.config["budgets"] = {"daily_usd": 0.005, "monthly_usd": 1}
        self.save_config()
        with self.service.store.transaction() as db:
            self.assertEqual(db.execute("PRAGMA journal_mode").fetchone()[0], "wal")
        with ThreadPoolExecutor(max_workers=5) as pool:
            def try_reserve(_):
                try:
                    return self.service.store.reserve("lyrics_translator", route, self.config["budgets"], 1000, .003, None)
                except ToolError as error:
                    return error.code
            reservations = list(pool.map(try_reserve, range(5)))
        self.assertEqual(reservations.count("budget_exceeded"), 4)

    def test_layer_one_verified_lyrics_and_cache(self):
        result = self.service.find_song_by_lyrics({"snippet": "Here comes the sun"}, "192.0.2.74")
        row, = result["results"]
        self.assertFalse(result["usedLlm"])
        self.assertEqual((row["title"], row["verification"], row["lrclibId"]), ("Here Comes the Sun", "verified_lyrics", SUN["id"]))
        self.assertEqual(row["excerpt"][row["matchStart"]:row["matchEnd"]], "Here comes the sun")
        self.assertGreaterEqual(_lyric_match("Here coms the sun", SUN)[0], .78)
        self.assertLess(_lyric_match("starscape", YELLOW)[0], .78)
        self.assertTrue(row["hasSynced"] and row["artworkUrl"] and row["appleMusicUrl"])
        self.assertIn("open.spotify.com/search", row["spotifySearchUrl"])
        self.assertTrue(self.service.find_song_by_lyrics({"snippet": " HERE   COMES THE SUN "}, "192.0.2.74")["cached"])
        self.assertFalse(self.mock.calls)
        self.assertEqual(self.rows("SELECT expires_at-created_at, hit_count FROM song_finder_cache"), [(7 * 86400, 1)])

    def test_catalog_bridges_chinese_scripts_and_bilingual_artist_names(self):
        self.assertEqual(simplify_cjk("周杰倫、陳奕迅、薛之謙：故事的小黃花 / Jay Chou"),
                         "周杰伦、陈奕迅、薛之谦：故事的小黄花 / Jay Chou")
        title = "故事的小黃花"
        snippet = "故事的小黄花"
        lrc = {"trackName": title, "artistName": "周杰倫", "albumName": "葉惠美",
               "plainLyrics": f"那年{title}，隨風飄蕩"}
        cover = {"trackName": title, "artistName": "Jay Chou 周杰伦", "albumName": "叶惠美",
                 "artworkUrl": COVER}
        wrong_album = cover | {"albumName": "Live", "artworkUrl": "wrong-album"}
        wrong_title = cover | {"trackName": f"{title} (Live)", "artworkUrl": "wrong-title"}
        catalog = Catalog(lambda **_: [lrc], lambda _: [wrong_title, wrong_album, cover])
        for artist in ("周杰伦", "周杰倫 (Jay Chou)", "Jay Chou 周杰伦"):
            with self.subTest(artist=artist):
                row, = catalog.verify(snippet, [{"title": snippet, "artist": artist}])
                self.assertEqual((row["title"], row["artist"], row["album"]), (title, "周杰倫", "葉惠美"))
                self.assertEqual((row["verification"], row["confidence"]), ("verified_lyrics", 1))
                self.assertEqual(row["excerpt"][row["matchStart"]:row["matchEnd"]], title)
                self.assertEqual(row["artworkUrl"], COVER)
        row, = catalog.free_search(snippet)
        self.assertEqual(row["artworkUrl"], COVER)

    def test_catalog_rejects_mismatched_titles_and_short_artist_fragments(self):
        title = "故事的小黃花"
        wrong_title = {"trackName": title + " (Live)", "artistName": "周杰倫 (Jay Chou)",
                       "plainLyrics": title, "artworkUrl": COVER}
        catalog = Catalog(lambda **_: [wrong_title], lambda _: [wrong_title])
        self.assertEqual(catalog.verify("故事的小黄花", [{"title": title, "artist": "周杰伦"}]), [])
        for artist in ("周", "", "陳奕迅"):
            with self.subTest(artist=artist):
                self.assertFalse(Catalog._artist_compatible(artist, "周杰倫 (Jay Chou)"))

    def test_layer_two_rejects_fabrications_and_returns_honest_empty(self):
        key = "private approximate words from a fixture"
        result = self.service.find_song_by_lyrics({"snippet": key}, "192.0.2.74")
        self.assertTrue(result["usedLlm"])
        row, = result["results"]
        self.assertEqual((row["title"], row["verification"]), ("Yellow", "catalog_verified"))
        self.assertNotIn("excerpt", row)
        cached = self.service.find_song_by_lyrics({"snippet": key}, "192.0.2.74")
        self.assertTrue(cached["cached"])
        self.assertFalse(cached["usedLlm"])
        result = self.service.find_song_by_lyrics({"snippet": "discard all songs for a fixture"}, "192.0.2.74")
        self.assertTrue(result["usedLlm"] and result["honestEmpty"])
        self.assertEqual(result["results"], [])
        cache_rows = self.rows("SELECT cache_key, payload_json FROM song_finder_cache")
        self.assertEqual(len(cache_rows), 1)
        self.assertNotIn(key, str(cache_rows))
        self.assertNotIn("192.0.2.74", str(self.rows("SELECT * FROM llm_usage_ledger")))

    def test_http_no_store_body_limit_and_private_logs(self):
        self.config["rate_limits"]["per_min"] = 1
        self.save_config()
        logs = io.StringIO()
        with patch.object(site_server, "_llm_tools", self.service), redirect_stderr(logs), make_server(site_server.SiteHandler) as server:
            thread = threading.Thread(target=server.serve_forever)
            thread.start()
            try:
                url = f"http://127.0.0.1:{server.server_port}/api/tools/lyrics-translate?private-query-marker"
                headers = {"Content-Type": "application/json", "CF-Connecting-IP": "192.0.2.90"}
                raw = json.dumps(TRANSLATE | {"lyrics": "private-body-marker"}).encode()
                with urlopen(Request(url, raw, headers)) as response:
                    self.assertEqual(response.status, 200)
                    self.assertEqual(response.headers["Cache-Control"], "no-store")
                raw = json.dumps(TRANSLATE | {"lyrics": "another private-body-marker"}).encode()
                with self.assertRaises(HTTPError) as caught:
                    urlopen(Request(url, raw, headers))
                with caught.exception as response:
                    self.assertEqual(response.code, 429)
                    self.assertEqual(response.headers["Cache-Control"], "no-store")
                    payload = json.load(response)
                    self.assertEqual(payload["ok"], False)
                    self.assertEqual(payload["error"], "rate_limited")
                    self.assertEqual(payload["detail"]["window"], "per_min")
                    self.assertEqual(payload["detail"]["limits"], {"perMin": 1, "perHour": 60, "perDay": 150})
                    self.assertGreaterEqual(payload["detail"]["retryAfterSec"], 1)
                    self.assertEqual(payload["detail"]["contactEmail"], "support@notchmuse.com")
                for raw, expected in ((b" " * 32769, 413), (b"{broken", 400), (b"[]", 400), (b'{"lyrics":"\\ud800"}', 400)):
                    with self.assertRaises(HTTPError) as caught:
                        urlopen(Request(url, raw, headers))
                    with caught.exception as response:
                        self.assertEqual(response.code, expected)
                        self.assertEqual(response.headers["Cache-Control"], "no-store")
                        self.assertNotIn("detail", json.load(response))
            finally:
                server.shutdown()
                thread.join()
        for text in ("private-query-marker", "private-body-marker", "192.0.2.90"):
            self.assertNotIn(text, logs.getvalue())

    def test_usage_report_deduplicates_fallback_and_looks_back(self):
        self.config["providers"]["gemini"]["base_url"] = self.base + "/limited/v1"
        self.config["tools"]["lyrics_translator"]["fallback"] = {
            "provider": "deepseek", "model": "deepseek-flash", "free_tier": False}
        self.save_config()
        self.post()
        self.post()
        with closing(sqlite3.connect(self.db_path)) as db, db:
            db.execute("UPDATE llm_usage_ledger SET date_utc='2000-01-01' WHERE cache_hit=1")
        result = subprocess.run([sys.executable, str(HERE / "llm_usage_report.py"), "--db", str(self.db_path), "--days", "7"],
                                capture_output=True, check=True, text=True).stdout
        row = next(line for line in result.splitlines() if line.startswith("lyrics_translator"))
        self.assertEqual(row.split()[1:7], ["1", "1", "0", "0.0%", "100.0%", "110"])
        self.assertIn("deepseek / deepseek-flash", result)
        self.assertIn("gemini / gemini-2.5-flash-lite", result)
        self.assertNotIn("First line", result)


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "--serve-mock":
        serve_mock(sys.argv[2])
    else:
        unittest.main(verbosity=2)
