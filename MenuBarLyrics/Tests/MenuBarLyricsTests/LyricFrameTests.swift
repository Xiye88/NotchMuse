import XCTest
import LyricsCore

final class LyricFrameTests: XCTestCase {
    func testRealWordsAndLongNoteIntensity() {
        let line = LyricLine(time: 10, text: "AB", endTime: 12, segments: [
            LyricSegment(time: 10, endTime: 10.2, text: "A"),
            LyricSegment(time: 10.2, endTime: 11.4, text: "B")
        ])
        let frame = LyricClock.frame(at: 10.8, in: TimedLyricDocument(lines: [line]))
        XCTAssertEqual(frame.activeLineIndex, 0)
        XCTAssertTrue(frame.isWordTimed)
        XCTAssertGreaterThan(frame.sustainedNoteIntensity, 0)
        XCTAssertLessThanOrEqual(frame.sustainedNoteIntensity, 1)
    }

    func testLineOnlyLyricsRemainStatic() {
        let frame = LyricClock.frame(at: 10.5, in: TimedLyricDocument(lines: [LyricLine(time: 10, text: "Hello", endTime: 12)]))
        XCTAssertFalse(frame.isWordTimed)
        XCTAssertNil(frame.moment?.highlight)
        XCTAssertEqual(frame.sustainedNoteIntensity, 0)
    }

    func testIntroAndInterludeThresholds() {
        let lines = [
            LyricLine(time: 8, text: "First", endTime: 9),
            LyricLine(time: 16, text: "Next", endTime: 17)
        ]
        let document = TimedLyricDocument(lines: lines)
        XCTAssertEqual(Double(LyricClock.frame(at: 4, in: document).interludeProgress ?? -1), 0.5, accuracy: 0.001)
        XCTAssertEqual(Double(LyricClock.frame(at: 12, in: document).interludeProgress ?? -1), 3.0 / 7.0, accuracy: 0.001)
        XCTAssertNil(LyricClock.frame(at: 10, in: TimedLyricDocument(lines: [LyricLine(time: 1, text: "A", endTime: 2), LyricLine(time: 7, text: "B")])).interludeProgress)
    }

    func testReducedMotionKeepsStaticFocus() {
        let line = LyricLine(time: 0, text: "A", endTime: 1, segments: [LyricSegment(time: 0, endTime: 1, text: "A")])
        let frame = LyricClock.frame(at: 0.5, in: TimedLyricDocument(lines: [line]), reducedMotion: true)
        XCTAssertEqual(frame.activeLineIndex, 0)
        XCTAssertEqual(frame.sustainedNoteIntensity, 0)
        XCTAssertNil(frame.interludeProgress)
    }

    func testRepeatedPauseSeekAndTrackSwitchesDoNotLeaveStateBehind() {
        let first = TimedLyricDocument(lines: [LyricLine(time: 0, text: "First")])
        let second = TimedLyricDocument(lines: [LyricLine(time: 20, text: "Second")])
        for _ in 0..<100 {
            let playing = LyricClock.frame(at: 0.4, in: first)
            let paused = LyricClock.frame(at: 0.4, in: first, reducedMotion: true)
            let seeked = LyricClock.frame(at: 20, in: second)
            XCTAssertEqual(playing.activeLineIndex, 0)
            XCTAssertEqual(paused.activeLineIndex, 0)
            XCTAssertNil(seeked.interludeProgress)
            XCTAssertEqual(seeked.moment?.text, "Second")
        }
    }
}
