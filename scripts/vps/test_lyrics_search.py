import base64
from collections import OrderedDict
from io import BytesIO
import json
import unittest
from unittest.mock import Mock, call, patch
from urllib.parse import parse_qs, urlsplit

import cn_lyrics_fallback
import site_server


TITLE = "我懷念的"
QUERY = "孙燕姿 我怀念的"
ARTWORK = "https://is1-ssl.mzstatic.com/image/thumb/600x600bb.jpg"


def music_row(title, artist, artwork=None):
    return {
        "trackName": title,
        "artistName": artist,
        "albumName": "",
        "artworkUrl": artwork,
    }


def lyric_row(row_id, title, artist, *, synced=False, instrumental=False):
    return {
        "id": row_id,
        "trackName": title,
        "artistName": artist,
        "syncedLyrics": "[00:01.00]Test lyrics" if synced else None,
        "instrumental": instrumental,
    }


class LyricsSearchTests(unittest.TestCase):
    @patch.object(site_server, "music_search")
    @patch.object(site_server, "lrclib_search")
    def test_cjk_single_box_bridges_and_ranks_artist_versions(self, lyrics, music):
        def search_music(query, country=None):
            if country == "tw":
                return [music_row(TITLE, "孫燕姿", ARTWORK)]
            return [
                music_row("另一首歌", "Stefanie Sun", ARTWORK),
                music_row(TITLE, "Stefanie Sun", ARTWORK),
            ]

        traditional = lyric_row(1, TITLE, "孫燕姿 (Yanzi Sun)")
        original = lyric_row(2, TITLE, "Stefanie Sun", synced=True)
        instrumental = lyric_row(
            3, TITLE, "Stefanie Sun", synced=True, instrumental=True
        )
        instrumental["syncedLyrics"] = "[00:01.00]Instrumental version"
        cover = lyric_row(4, TITLE, "Other Artist", synced=True)
        traditional_exact = lyric_row(5, TITLE, "孫燕姿")

        def search_lyrics(**params):
            if params == {"track_name": TITLE, "artist_name": "孫燕姿"}:
                return [traditional]
            if params == {"track_name": TITLE}:
                return [traditional, instrumental, cover, original, traditional_exact]
            return []

        music.side_effect = search_music
        lyrics.side_effect = search_lyrics

        results = site_server.lyrics_search(QUERY, "", "")

        self.assertEqual([row["id"] for row in results], [2, 1, 5, 4, 3])
        self.assertTrue(results[0]["hasSynced"])
        self.assertFalse(results[0]["instrumental"])
        self.assertEqual(results[0]["artworkUrl"], ARTWORK)
        self.assertEqual(results[2]["artworkUrl"], ARTWORK)
        self.assertEqual(music.call_args_list, [call(QUERY), call(QUERY, country="tw")])
        self.assertCountEqual(
            lyrics.call_args_list,
            [
                call(q=QUERY),
                call(track_name=TITLE, artist_name="孫燕姿"),
                call(track_name=TITLE, artist_name="Stefanie Sun"),
                call(track_name=TITLE),
            ],
        )

    @patch.object(site_server, "music_search")
    @patch.object(site_server, "lrclib_search")
    def test_cjk_artist_field_keeps_traditional_and_english_aliases(
        self, lyrics, music
    ):
        def search_music(query, country=None):
            if country == "tw":
                return [music_row(TITLE, "孫燕姿")]
            return [music_row(TITLE, "Stefanie Sun", ARTWORK)]

        def search_lyrics(**params):
            if params == {"q": "我怀念的 孙燕姿"}:
                return [lyric_row(1, TITLE, "Other Artist", synced=True)]
            if params == {"track_name": TITLE, "artist_name": "孫燕姿"}:
                return [lyric_row(2, TITLE, "孫燕姿 (Yanzi Sun)")]
            if params == {"track_name": TITLE, "artist_name": "Stefanie Sun"}:
                return [lyric_row(3, TITLE, "Sun, Stefanie", synced=True)]
            return []

        music.side_effect = search_music
        lyrics.side_effect = search_lyrics

        results = site_server.lyrics_search("我怀念的", "", "孙燕姿")

        self.assertEqual([row["id"] for row in results], [3, 2, 1])
        music.assert_any_call("我怀念的 孙燕姿", country="tw")
        self.assertNotIn(call(track_name=TITLE), lyrics.call_args_list)
        self.assertNotIn(call(q="我怀念的"), lyrics.call_args_list)

    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_english_artist_match_keeps_strict_filter_and_order(self, lyrics, music):
        lyrics.return_value = [
            lyric_row(1, "Yellow", "Other Artist", synced=True),
            lyric_row(2, "Yellow", "Coldplay"),
            lyric_row(3, "Yellow", "Coldplay", synced=True),
        ]

        results = site_server.lyrics_search("Yellow", "", "Coldplay")

        self.assertEqual([row["id"] for row in results], [2, 3])
        lyrics.assert_called_once_with(q="Yellow Coldplay")
        music.assert_called_once_with("Yellow Coldplay")

    @patch.object(site_server, "search_cn_lyrics", return_value=[])
    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_dedup_same_title_artist_duration_prefers_clean_synced(
        self, lyrics, music, fallback
    ):
        lyrics.return_value = [
            {
                **lyric_row(1, f"{TITLE}.FLAC", "孫燕姿", synced=True),
                "albumName": "正版数字专辑，访问 example.com",
                "duration": 210,
                "syncedLyrics": "[00:02.00]Test lyrics",
            },
            {
                **lyric_row(2, TITLE, "孫燕姿", synced=True),
                "albumName": "測試專輯",
                "duration": 211.5,
            },
        ]

        for options in ({}, {"country": "CN"}, {"more": True}):
            with self.subTest(options=options):
                results = site_server.lyrics_search(TITLE, "", "孫燕姿", **options)
                self.assertEqual([row["id"] for row in results], [2])
                self.assertEqual(results[0]["trackName"], TITLE)
                self.assertEqual(results[0]["albumName"], "測試專輯")
                self.assertTrue(results[0]["hasSynced"])

    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_demotes_spam_album_and_file_ext_entries(self, lyrics, music):
        lyrics.return_value = [
            {
                **lyric_row(1, "Yellow (Acoustic)", "Coldplay", synced=True),
                "albumName": "正版数字专辑，访问 example.com",
            },
            lyric_row(4, "Yellow (Live)", "Coldplay"),
            lyric_row(3, "Yellow (Demo).flac", "Coldplay", synced=True),
            lyric_row(2, "Yellow", "Coldplay"),
        ]

        for artist in ("", "Coldplay"):
            with self.subTest(artist=artist):
                results = site_server.lyrics_search("Yellow", "", artist)
                self.assertEqual([row["id"] for row in results], [4, 2, 3, 1])

    @patch.object(site_server, "search_cn_lyrics", return_value=[])
    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_instrumental_title_demoted_unless_requested(
        self, lyrics, music, fallback
    ):
        for title, artist in (("夜に駆ける", "YOASOBI"), ("Yellow", "Coldplay")):
            lyrics.return_value = [
                lyric_row(1, f"{title}(inst)", artist, synced=True),
                lyric_row(2, title, artist),
            ]
            for artist_filter in ("", artist):
                for query, expected in ((title, [2, 1]), (f"{title} inst", [1, 2])):
                    with self.subTest(query=query, artist=artist_filter):
                        results = site_server.lyrics_search(query, "", artist_filter)
                        self.assertEqual([row["id"] for row in results], expected)
        self.assertEqual(
            fallback.call_args_list,
            [
                call("夜に駆ける"),
                call("夜に駆ける inst"),
                call("夜に駆ける YOASOBI"),
                call("夜に駆ける inst YOASOBI"),
            ],
        )

    def test_lyric_result_matches_cover_for_parenthetical_artist_alias(self):
        row = lyric_row(1, TITLE, "孫燕姿 (Yanzi Sun)")
        cover = music_row(TITLE, "孫燕姿", ARTWORK)
        cover["appleMusicUrl"] = "https://music.apple.com/us/song/123"

        result = site_server.lyric_result(row, [cover])

        self.assertEqual(result["artworkUrl"], ARTWORK)
        self.assertEqual(result["appleMusicUrl"], cover["appleMusicUrl"])

        exact = {**cover, "artistName": row["artistName"], "artworkUrl": "exact"}
        result = site_server.lyric_result(row, [cover, exact])
        self.assertEqual(result["artworkUrl"], exact["artworkUrl"])

    @patch.object(site_server, "_cache", new_callable=OrderedDict)
    @patch.object(site_server.time, "monotonic")
    def test_cached_uses_short_ttl_for_empty_results(self, clock, cache):
        for value, ttl in (([], 30), ([1], 600)):
            with self.subTest(value=value):
                loader = Mock(side_effect=[value, [2]])
                key = ("lyrics-search", ttl)
                clock.return_value = 1000
                self.assertEqual(site_server.cached(key, 600, loader, empty_ttl=30), value)

                clock.return_value = 1000 + ttl - 1
                self.assertEqual(site_server.cached(key, 600, loader, empty_ttl=30), value)
                loader.assert_called_once_with()

                clock.return_value = 1000 + ttl
                self.assertEqual(site_server.cached(key, 600, loader, empty_ttl=30), [2])
                self.assertEqual(loader.call_count, 2)

    @patch.object(site_server, "music_search")
    @patch.object(site_server, "lrclib_search")
    def test_tw_failure_uses_default_candidate(self, lyrics, music):
        def search_music(query, country=None):
            if country == "tw":
                raise OSError("iTunes TW unavailable")
            return [music_row(TITLE, "Stefanie Sun", ARTWORK)]

        def search_lyrics(**params):
            if params == {"track_name": TITLE, "artist_name": "Stefanie Sun"}:
                return [lyric_row(1, TITLE, "Stefanie Sun", synced=True)]
            return []

        music.side_effect = search_music
        lyrics.side_effect = search_lyrics

        results = site_server.lyrics_search(QUERY, "", "")

        self.assertEqual([row["id"] for row in results], [1])
        self.assertEqual(music.call_args_list, [call(QUERY), call(QUERY, country="tw")])
        self.assertEqual(
            lyrics.call_args_list,
            [call(q=QUERY), call(track_name=TITLE, artist_name="Stefanie Sun")],
        )

    @patch.object(site_server, "music_search")
    @patch.object(site_server, "lrclib_search")
    def test_empty_bridge_falls_back_to_query_without_artist(self, lyrics, music):
        def search_music(query, country=None):
            if country == "tw":
                raise OSError("iTunes TW unavailable")
            return [music_row(TITLE, "Stefanie Sun", ARTWORK)]

        def search_lyrics(**params):
            if params == {"track_name": TITLE, "artist_name": "Stefanie Sun"}:
                raise OSError("LRCLIB search unavailable")
            if params == {"q": "我怀念的"}:
                return [lyric_row(1, TITLE, "Stefanie Sun", synced=True)]
            return []

        music.side_effect = search_music
        lyrics.side_effect = search_lyrics

        results = site_server.lyrics_search("我怀念的", "", "孙燕姿")

        self.assertEqual([row["id"] for row in results], [1])
        self.assertEqual(
            lyrics.call_args_list,
            [
                call(q="我怀念的 孙燕姿"),
                call(track_name=TITLE, artist_name="Stefanie Sun"),
                call(q="我怀念的"),
            ],
        )

    @patch.object(site_server, "search_cn_lyrics")
    @patch.object(site_server, "music_search")
    @patch.object(site_server, "lrclib_search", return_value=[])
    def test_cn_fallback_triggered_when_cjk_lrclib_empty(
        self, lyrics, music, fallback
    ):
        title, artist = "西海谣", "旦增尼玛"
        query = f"{artist} {title}"
        music.side_effect = [
            [music_row(title, artist, ARTWORK)],
            [music_row("西海謠", "旦增尼瑪")],
        ]
        synced = "[00:01.00]测试歌词"
        fallback.return_value = [{
            **lyric_row("qq:mid", title, artist),
            "source": "qq",
            "syncedLyrics": synced,
            "plainLyrics": "测试歌词",
        }]

        results = site_server.lyrics_search(query, "", "")

        self.assertCountEqual(
            lyrics.call_args_list,
            [
                call(q=query),
                call(track_name="西海謠", artist_name="旦增尼瑪"),
                call(track_name="西海謠"),
            ],
        )
        fallback.assert_called_once_with(query)
        self.assertEqual(len(results), 1)
        self.assertEqual(results[0]["id"], "qq:mid")
        self.assertEqual(results[0]["source"], "qq")
        self.assertEqual(results[0]["syncedLyrics"], synced)
        self.assertTrue(results[0]["hasSynced"])
        self.assertEqual(results[0]["artworkUrl"], ARTWORK)

    @patch.object(site_server, "search_cn_lyrics")
    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_cn_fallback_not_triggered_when_lrclib_has_vocal_lyrics(
        self, lyrics, music, fallback
    ):
        for fields in (
            {"syncedLyrics": "[00:01.00]测试歌词"},
            {"plainLyrics": "测试歌词"},
        ):
            with self.subTest(fields=fields):
                lyrics.return_value = [
                    {**lyric_row(1, "西海谣", "旦增尼玛"), **fields}
                ]

                results = site_server.lyrics_search("旦增尼玛 西海谣", "", "")

                self.assertEqual([row["id"] for row in results], [1])
                self.assertEqual(results[0]["source"], "lrclib")

        fallback.assert_not_called()

    @patch.object(site_server, "search_cn_lyrics")
    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_non_cjk_weak_lrclib_triggers_cn_fallback(
        self, lyrics, music, fallback
    ):
        lyrics.return_value = [
            {**lyric_row(1, "That's All Right", "Elvis Presley"), "syncedLyrics": "[00:01.00]Well that's all right"}
        ]
        fallback.return_value = [
            {**lyric_row("ne:2", "Rock 'n' Roll That's All", "黄莺莺"), "source": "netease", "syncedLyrics": "[00:01.00]Rock n roll"}
        ]

        results = site_server.lyrics_search("Rock 'n' Roll That's All", "", "")

        fallback.assert_called_once_with("Rock 'n' Roll That's All")
        self.assertEqual(results[0]["artistName"], "黄莺莺")
        self.assertEqual(results[0]["trackName"], "Rock 'n' Roll That's All")

    @patch.object(site_server, "search_cn_lyrics")
    @patch.object(site_server, "music_search", return_value=[])
    @patch.object(site_server, "lrclib_search")
    def test_non_cjk_exact_lrclib_skips_cn_fallback(
        self, lyrics, music, fallback
    ):
        lyrics.return_value = [
            {**lyric_row(1, "Bohemian Rhapsody", "Queen"), "syncedLyrics": "[00:01.00]Is this the real life"}
        ]

        results = site_server.lyrics_search("Bohemian Rhapsody Queen", "", "")

        fallback.assert_not_called()
        self.assertEqual(len(results), 1)
        self.assertEqual(results[0]["trackName"], "Bohemian Rhapsody")
        self.assertEqual(results[0]["artistName"], "Queen")

    @patch.object(cn_lyrics_fallback, "urlopen")
    def test_cn_fallback_qq_and_netease_parsing_and_dedup(self, urlopen):
        query = "旦增尼玛 西海谣"
        qq_songs = [
            {"mid": "inst", "name": "间奏", "singer": "旦增尼玛"},
            {"mid": "vocal", "name": "西海谣", "singer": "旦增尼玛"},
        ]
        ne_songs = [
            {"id": 1, "name": "西海谣", "artists": [{"name": "旦增尼玛"}]},
            {
                "id": 2,
                "name": "另一首歌",
                "artists": [{"name": "甲"}, {"name": "乙"}],
                "album": {"name": "专辑"},
                "duration": 123500,
            },
            {"id": 3, "name": "未收录", "artists": [{"name": "甲"}]},
        ]
        qq_lyrics = {
            "inst": "[00:00.00]此歌曲为没有填词的纯音乐\r\n[00:01.0]",
            "vocal": "[ti:西海谣]\r\n[00:01.00][00:02.000]山 &amp; 海\r风",
        }
        ne_lyrics = {
            "1": "[00:01.00]重复版本",
            "2": "[ar:甲、乙]\r\n[offset:0]\r\n[00:01.000]甲 &amp; 乙",
            "3": "[00:00.00]暂无歌词",
        }

        def respond(request, timeout):
            url = urlsplit(request.full_url)
            params = parse_qs(url.query)
            if url.path.endswith("/smartbox_new.fcg"):
                payload = {"data": {"song": {"itemlist": qq_songs}}}
            elif url.path.endswith("/fcg_query_lyric_new.fcg"):
                lyric = qq_lyrics[params["songmid"][0]]
                payload = {"lyric": base64.b64encode(lyric.encode()).decode("ascii")}
            elif url.path == "/api/search/get":
                payload = {"result": {"songs": ne_songs}}
            else:
                payload = {"lrc": {"lyric": ne_lyrics[params["id"][0]]}}
            return BytesIO(json.dumps(payload).encode("utf-8"))

        urlopen.side_effect = respond

        rows = cn_lyrics_fallback.search_cn_lyrics(query)

        self.assertEqual(
            [row["id"] for row in rows], ["qq:vocal", "ne:2", "qq:inst"]
        )
        qq, ne, instrumental = rows
        self.assertEqual(qq["source"], "qq")
        self.assertEqual(qq["plainLyrics"], "山 & 海\n风")
        self.assertEqual(
            qq["syncedLyrics"], "[ti:西海谣]\n[00:01.00][00:02.000]山 & 海\n风"
        )
        self.assertEqual(ne["source"], "netease")
        self.assertEqual(ne["artistName"], "甲, 乙")
        self.assertEqual(ne["albumName"], "专辑")
        self.assertEqual(ne["duration"], 123.5)
        self.assertEqual(ne["plainLyrics"], "甲 & 乙")
        self.assertIn("[00:01.000]甲 & 乙", ne["syncedLyrics"])
        self.assertTrue(instrumental["instrumental"])
        self.assertIsNone(instrumental["syncedLyrics"])
        self.assertIsNone(instrumental["plainLyrics"])

        self.assertEqual(urlopen.call_count, 7)
        requests = [entry.args[0] for entry in urlopen.call_args_list]
        qq_search = next(req for req in requests if "smartbox_new" in req.full_url)
        ne_search = next(req for req in requests if req.get_method() == "POST")
        self.assertEqual(
            parse_qs(urlsplit(qq_search.full_url).query),
            {"key": [query], "format": ["json"]},
        )
        self.assertEqual(qq_search.get_header("Referer"), "https://y.qq.com/")
        self.assertEqual(
            parse_qs(ne_search.data.decode("ascii")),
            {"s": [query], "type": ["1"], "limit": ["3"], "offset": ["0"]},
        )
        self.assertEqual(ne_search.get_header("Referer"), "https://music.163.com/")
        self.assertTrue(
            all(entry.kwargs == {"timeout": 4} for entry in urlopen.call_args_list)
        )

    @patch.object(cn_lyrics_fallback, "urlopen")
    def test_cn_fallback_tolerates_single_source_failure(self, urlopen):
        for qq_failure in (TimeoutError("QQ timed out"), b"invalid JSON"):
            with self.subTest(qq_failure=qq_failure):
                def respond(request, timeout):
                    url = urlsplit(request.full_url)
                    if url.hostname == "c.y.qq.com":
                        if isinstance(qq_failure, TimeoutError):
                            raise qq_failure
                        return BytesIO(qq_failure)
                    if url.path == "/api/search/get":
                        payload = {"result": {"songs": [{
                            "id": 42, "name": "西海谣",
                            "artists": [{"name": "旦增尼玛"}],
                        }]}}
                    else:
                        payload = {"lrc": {"lyric": "[00:01.00]测试歌词"}}
                    return BytesIO(json.dumps(payload).encode("utf-8"))

                urlopen.side_effect = respond

                rows = cn_lyrics_fallback.search_cn_lyrics("旦增尼玛 西海谣")

                self.assertEqual([row["id"] for row in rows], ["ne:42"])
                self.assertEqual(rows[0]["source"], "netease")
                self.assertEqual(rows[0]["plainLyrics"], "测试歌词")


if __name__ == "__main__":
    unittest.main()
