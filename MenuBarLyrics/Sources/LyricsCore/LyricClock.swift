import Foundation

/// Prefix ranges retain real token timing; the renderer supplies actual layout widths.
public struct LyricHighlight: Equatable, Sendable {
    public let prefixBefore: String
    public let prefixThrough: String
    public let fraction: CGFloat

    public func progress(in text: String, measure: (String) -> CGFloat) -> CGFloat {
        let width = measure(text)
        guard width > 0 else { return 0 }
        let before = measure(prefixBefore), through = measure(prefixThrough)
        return max(0, min(1, (before + max(0, through - before) * fraction) / width))
    }
}

public struct LyricMoment: Equatable, Sendable {
    public let text: String
    public let translation: String?
    public let progress: CGFloat
    public let identity: Int
    public let timingFidelity: TimingFidelity
    public let highlight: LyricHighlight?
}

public enum LyricClock {
    /// Evaluates one stable display snapshot. All derived values use the same
    /// playback position, so pause, resume, seek, and track changes cannot
    /// leave one renderer one poll behind another.
    public static func frame(at position: TimeInterval, in document: TimedLyricDocument,
                             reducedMotion: Bool = false) -> LyricFrame {
        guard position.isFinite else { return LyricFrame(playbackTime: position) }
        let clockPosition = position + document.metadata.lyricOffset
        let moment = moment(at: clockPosition, in: document.lines)
        let line = moment.flatMap { document.lines.indices.contains($0.identity) ? document.lines[$0.identity] : nil }
        let wordTimed = line?.timingFidelity == .word && line?.segments.contains(where: { !$0.synthetic }) == true
        let sustained = reducedMotion ? 0 : sustainedIntensity(at: clockPosition, line: line, moment: moment)
        let interlude = reducedMotion ? nil : interludeProgress(at: clockPosition, in: document.lines)
        return LyricFrame(activeLineIndex: moment?.identity, moment: moment,
                          isWordTimed: wordTimed, sustainedNoteIntensity: sustained,
                          interludeProgress: interlude, playbackTime: position)
    }

    public static func moment(at position: TimeInterval, in document: TimedLyricDocument) -> LyricMoment? {
        moment(at: position + document.metadata.lyricOffset, in: document.lines)
    }

    public static func moment(at position: TimeInterval, in lines: [LyricLine]) -> LyricMoment? {
        guard !lines.isEmpty, position.isFinite else { return nil }
        var low = 0, high = lines.count - 1
        var match: Int?
        while low <= high {
            let mid = (low + high) / 2
            if lines[mid].time <= position { match = mid; low = mid + 1 } else { high = mid - 1 }
        }
        guard let index = match else { return nil }
        let line = lines[index]
        if !line.segments.isEmpty && !line.segments.contains(where: \.synthetic) {
            var prefix = ""
            for segment in line.segments {
                let through = prefix + segment.text
                if position < segment.endTime {
                    let fraction = CGFloat(max(0, min(1, (position - segment.time) / (segment.endTime - segment.time))))
                    let highlight = LyricHighlight(prefixBefore: prefix, prefixThrough: through, fraction: fraction)
                    return LyricMoment(text: line.text, translation: line.translation, progress: highlight.progress(in: line.text) { CGFloat($0.count) },
                                       identity: index, timingFidelity: line.timingFidelity, highlight: highlight)
                }
                prefix = through
            }
            return LyricMoment(text: line.text, translation: line.translation, progress: 1, identity: index, timingFidelity: line.timingFidelity,
                               highlight: LyricHighlight(prefixBefore: line.text, prefixThrough: line.text, fraction: 1))
        }
        guard let end = line.endTime, !line.endTimeIsEstimated else {
            // Missing genuine timing is static; line-start gaps are not vocal durations.
            return LyricMoment(text: line.text, translation: line.translation, progress: 1, identity: index, timingFidelity: line.timingFidelity, highlight: nil)
        }
        let progress = CGFloat(max(0, min(1, (position - line.time) / (end - line.time))))
        return LyricMoment(text: line.text, translation: line.translation, progress: progress, identity: index, timingFidelity: .lineWithEnd, highlight: nil)
    }

    public static func currentLine(at position: TimeInterval, in lines: [LyricLine]) -> String? {
        moment(at: position, in: lines)?.text
    }

    private static func sustainedIntensity(at position: TimeInterval, line: LyricLine?, moment: LyricMoment?) -> CGFloat {
        guard let line, line.timingFidelity == .word,
              let segment = line.segments.first(where: { position >= $0.time && position < $0.endTime }) else { return 0 }
        let duration = segment.endTime - segment.time
        guard duration >= 0.85 else { return 0 }
        let phase = min(1, max(0, (position - segment.time) / duration))
        // A raised sine keeps the glow smooth at segment boundaries while
        // preserving a visible, calm center for long notes.
        return CGFloat(0.15 + 0.85 * sin(.pi * phase))
    }

    private static func interludeProgress(at position: TimeInterval, in lines: [LyricLine]) -> CGFloat? {
        guard !lines.isEmpty, lines.allSatisfy({ !$0.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty }) else { return nil }
        if let first = lines.first, first.time >= 6, position >= 0, position < first.time {
            return CGFloat(min(1, max(0, position / first.time)))
        }
        for pair in zip(lines, lines.dropFirst()) {
            let previous = pair.0
            let next = pair.1
            let vocalEnd = previous.segments.last?.endTime ?? previous.endTime
            guard let vocalEnd, vocalEnd <= next.time, next.time - vocalEnd >= 6,
                  position >= vocalEnd, position < next.time else { continue }
            return CGFloat(min(1, max(0, (position - vocalEnd) / (next.time - vocalEnd))))
        }
        return nil
    }
}
