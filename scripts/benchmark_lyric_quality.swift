import Foundation
import LyricsCore
import NaturalLanguage

/// Evidence only. These alerts never change the production match decision.
struct BenchmarkLyricQuality: Encodable {
    let flags: [String]
    let effectiveLines: Int
    let totalLines: Int
    let spanSeconds: Double
    let overlaps: Int
    let nonIncreasingStarts: Int
    let rawBackwardStarts: Int?
    let detectedLanguage: String?
    let confidence: Double?

    private static let credit = try! NSRegularExpression(
        pattern: #"^\s*(?:词曲|作[词詞曲]|编曲|編曲|制作[人]?|製作[人]?|演唱|录音|錄音|混音|母[带帶]|策划|发行|歌手|producer|composer|arrangement|lyrics|music|vocals|mixing|mastering)(?:\s+by\b|\s*[:：/])|^\s*(?:written|performed|produced|mixed|mastered)\s+by\b"#,
        options: .caseInsensitive)
    private static let notices: Set<String> = [
        "纯音乐", "純音樂", "纯音乐请欣赏", "純音樂請欣賞", "本歌曲为纯音乐请欣赏", "本歌曲為純音樂請欣賞",
        "无歌词", "無歌詞", "纯音乐无歌词", "純音樂無歌詞", "instrumental", "instrumentalonly", "nolyrics",
        "instrumentalnolyrics", "instrumentalnolyric", "offvocal", "karaoke", "backingtrack"
    ]

    init(winner: LyricsCandidate, language: String, duration: Double, rawBackwardStarts: Int?) {
        let lines = winner.document.normalizedLines
        let key: (String) -> String = { $0.lowercased().filter { $0.isLetter || $0.isNumber } }
        let banners = Set([key(winner.sourceTitle + winner.sourceArtist), key(winner.sourceArtist + winner.sourceTitle)])
        var creditRows = 0
        var effective: [LyricLine] = []
        for line in lines {
            let text = line.text
            let cleaned = key(text)
            guard cleaned.contains(where: \.isLetter) else { continue }
            if Self.notices.contains(cleaned) || banners.contains(cleaned) ||
                Self.credit.firstMatch(in: text, range: NSRange(text.startIndex..., in: text)) != nil {
                creditRows += 1
            } else {
                effective.append(line)
            }
        }
        let span = max(0, (effective.last?.time ?? 0) - (effective.first?.time ?? 0))
        let overlaps = zip(lines, lines.dropFirst()).filter {
            ($0.endTime ?? $0.time) > $1.time + 0.25 && !$0.endTimeIsEstimated
        }.count
        let nonIncreasing = zip(effective, effective.dropFirst()).filter { $1.time <= $0.time }.count
        var flags: [String] = []
        if effective.count < 6 || span < duration * 0.20 { flags.append("too_short") }
        if creditRows >= max(1, effective.count * 2) { flags.append("credits_or_instrumental_notice") }
        if overlaps >= 3 && overlaps * 4 >= lines.count || nonIncreasing >= 3 && nonIncreasing * 4 >= effective.count ||
            (rawBackwardStarts ?? 0) > 0 {
            flags.append("timeline_order_or_overlap")
        }
        if effective.count >= 3, let first = effective.first?.time, first >= duration - min(10, duration * 0.08) {
            flags.append("timeline_tail_cluster")
        }
        let text = effective.map(\.text).joined(separator: "\n")
        let scalars = text.unicodeScalars
        let letters = scalars.filter(CharacterSet.letters.contains).count
        let kana = scalars.filter { (0x3041...0x30ff).contains($0.value) }.count
        let han = scalars.filter { (0x3400...0x9fff).contains($0.value) }.count
        let hangul = scalars.filter { (0xac00...0xd7a3).contains($0.value) }.count
        let thai = scalars.filter { (0x0e01...0x0e5b).contains($0.value) }.count
        var detected: String?
        var confidence: Double?
        // Language conclusions require substantial text and strong contrary evidence.
        // Script alone cannot differentiate Indonesian/Malay or Latin-language lyrics.
        if letters >= 90, effective.count >= 6, language != "none", language != "und" {
            let recognizer = NLLanguageRecognizer()
            recognizer.processString(text)
            if let top = recognizer.languageHypotheses(withMaximum: 1).first {
                detected = top.key.rawValue
                confidence = top.value
            }
            let stronglyEnglish = detected == "en" && (confidence ?? 0) >= 0.90
            let incompatibleJapanese = language == "ja" && kana < 3 &&
                (hangul * 2 >= letters || (han * 2 >= letters && detected?.hasPrefix("zh") == true && (confidence ?? 0) >= 0.85))
            let incompatibleEnglish = stronglyEnglish && (language == "id" || language == "th" && thai < 3)
            if incompatibleJapanese || incompatibleEnglish { flags.append("suspected_wrong_language") }
        }
        self.flags = flags
        self.effectiveLines = effective.count
        self.totalLines = lines.count
        self.spanSeconds = span
        self.overlaps = overlaps
        self.nonIncreasingStarts = nonIncreasing
        self.rawBackwardStarts = rawBackwardStarts
        self.detectedLanguage = detected
        self.confidence = confidence
    }

    static func backwardStarts(in text: String) -> Int {
        let pattern = try! NSRegularExpression(pattern: #"^\[([0-9]{1,3}):([0-9]{2}(?:[.:][0-9]{1,3})?)\]"#)
        let starts = text.split(whereSeparator: \.isNewline).compactMap { part -> Double? in
            let line = String(part)
            guard let match = pattern.firstMatch(in: line, range: NSRange(line.startIndex..., in: line)),
                  let m = Range(match.range(at: 1), in: line), let s = Range(match.range(at: 2), in: line),
                  let minutes = Double(line[m]), let seconds = Double(line[s].replacingOccurrences(of: ":", with: ".")) else { return nil }
            return 60 * minutes + seconds
        }
        return zip(starts, starts.dropFirst()).filter { $1 < $0 - 0.25 }.count
    }

    static func backwardYRCStarts(in text: String) -> Int {
        let pattern = try! NSRegularExpression(pattern: #"^\[([0-9]+),[0-9]+\]"#)
        let starts = text.split(whereSeparator: \.isNewline).compactMap { part -> Int? in
            let line = String(part)
            guard let match = pattern.firstMatch(in: line, range: NSRange(line.startIndex..., in: line)),
                  let range = Range(match.range(at: 1), in: line) else { return nil }
            return Int(line[range])
        }
        return zip(starts, starts.dropFirst()).filter { $1 < $0 - 250 }.count
    }

    static func rawTimings(url: URL, body: Data) -> [String: Int] {
        guard let json = try? JSONSerialization.jsonObject(with: body) else { return [:] }
        if url.host == "lrclib.net", let rows = json as? [[String: Any]] {
            return Dictionary(rows.compactMap { row in
                guard let id = row["id"] as? Int, let text = row["syncedLyrics"] as? String else { return nil }
                return (String(id), backwardStarts(in: text))
            }, uniquingKeysWith: max)
        }
        if url.host == "music.163.com", url.path.contains("/lyric"),
           let id = URLComponents(url: url, resolvingAgainstBaseURL: false)?.queryItems?.first(where: { $0.name == "id" })?.value,
           let row = json as? [String: Any] {
            if let yrc = row["yrc"] as? [String: Any], let text = yrc["lyric"] as? String, !text.isEmpty {
                return [id: backwardYRCStarts(in: text)]
            }
            if let lrc = row["lrc"] as? [String: Any], let text = lrc["lyric"] as? String {
                return [id: backwardStarts(in: text)]
            }
        }
        if url.host == "api.lrcmux.dev", let row = json as? [String: Any], let lines = row["lines"] as? [[String: Any]] {
            let times = lines.compactMap { $0["start"] as? Int }
            return ["": zip(times, times.dropFirst()).filter { $1 < $0 - 250 }.count]
        }
        return [:]
    }
}
