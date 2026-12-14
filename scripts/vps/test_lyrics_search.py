import unittest
from unittest.mock import call, patch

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

        self.assertEqual([row["id"] for row in results], [2, 3, 1, 5, 4])
        self.assertTrue(results[0]["hasSynced"])
        self.assertFalse(results[0]["instrumental"])
        self.assertEqual(results[0]["artworkUrl"], ARTWORK)
        self.assertEqual(results[3]["artworkUrl"], ARTWORK)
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


if __name__ == "__main__":
    unittest.main()
