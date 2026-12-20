import Foundation

public enum TimingFidelity: String, Equatable, Sendable {
    case word, lineWithEnd, lineStartOnly, estimated
}

public struct LyricSegment: Equatable, Sendable, Codable {
    public let time: TimeInterval
    public let endTime: TimeInterval
    public let text: String
    public let synthetic: Bool

    public init(time: TimeInterval, endTime: TimeInterval, text: String, synthetic: Bool = false) {
        self.time = time
        self.endTime = endTime
        self.text = text
        self.synthetic = synthetic
    }
}

public struct LyricLine: Equatable, Sendable, Codable {
    public let time: TimeInterval
    public let text: String
    public let translation: String?
    public let endTime: TimeInterval?
    public let segments: [LyricSegment]
    public let endTimeIsEstimated: Bool

    public init(time: TimeInterval, text: String, translation: String? = nil, endTime: TimeInterval? = nil, segments: [LyricSegment] = [], endTimeIsEstimated: Bool = false) {
        self.time = time
        self.text = text
        self.translation = translation?.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty == false ? translation : nil
        let validEnd = endTime.flatMap { $0.isFinite && $0 > time ? $0 : nil }
        self.endTime = validEnd
        self.endTimeIsEstimated = endTimeIsEstimated
        // Malformed word timing falls back to the line, never to incorrect text ranges.
        let valid = segments.enumerated().allSatisfy { index, segment in
            segment.time.isFinite && segment.endTime.isFinite && segment.time >= time &&
            segment.endTime > segment.time && (validEnd == nil || segment.endTime <= validEnd! + 0.001) &&
            (index == 0 || segment.time >= segments[index - 1].endTime - 0.001)
        }
        self.segments = valid && segments.map(\.text).joined() == text ? segments : []
    }

    public var timingFidelity: TimingFidelity {
        if !segments.isEmpty { return segments.contains(where: \.synthetic) ? .estimated : .word }
        return endTime == nil ? .lineStartOnly : (endTimeIsEstimated ? .estimated : .lineWithEnd)
    }

    public func shifted(by offset: TimeInterval) -> LyricLine {
        LyricLine(time: time + offset, text: text, translation: translation, endTime: endTime.map { $0 + offset },
                  segments: segments.map { LyricSegment(time: $0.time + offset, endTime: $0.endTime + offset, text: $0.text, synthetic: $0.synthetic) }, endTimeIsEstimated: endTimeIsEstimated)
    }
}

public struct LyricsMetadata: Equatable, Sendable {
    public var provider: String?
    public var platformTrackID: String?
    public var isrc: String?
    /// Seconds added to playback position. Applied once by the document clock.
    public var lyricOffset: TimeInterval
    /// Descriptive silence duration; never added as a second offset.
    public var leadingSilence: TimeInterval?
    public var ttmlFields: [String: [String]]
    public var ttmlDuration: TimeInterval?

    public init(provider: String? = nil, platformTrackID: String? = nil, isrc: String? = nil,
                lyricOffset: TimeInterval = 0, leadingSilence: TimeInterval? = nil,
                ttmlFields: [String: [String]] = [:], ttmlDuration: TimeInterval? = nil) {
        self.provider = provider
        self.platformTrackID = platformTrackID
        self.isrc = isrc
        self.lyricOffset = lyricOffset.isFinite ? lyricOffset : 0
        self.leadingSilence = leadingSilence
        self.ttmlFields = ttmlFields
        self.ttmlDuration = ttmlDuration
    }
}

public struct TimedLyricDocument: Equatable, Sendable {
    public let lines: [LyricLine]
    public let metadata: LyricsMetadata
    public let hasBackwardStarts: Bool

    public init(lines: [LyricLine], metadata: LyricsMetadata = LyricsMetadata(), hasBackwardStarts: Bool? = nil) {
        let valid = lines.filter { $0.time.isFinite }
        self.hasBackwardStarts = hasBackwardStarts ?? Self.backwardStarts(valid)
        self.lines = valid.sorted { $0.time < $1.time }
        self.metadata = metadata
    }

    fileprivate static func backwardStarts(_ lines: [LyricLine]) -> Bool {
        zip(lines, lines.dropFirst()).contains { $0.time - $1.time > 0.25 }
    }

    public var hasTimingAnomaly: Bool {
        if hasBackwardStarts { return true }
        let overlaps = zip(lines, lines.dropFirst()).filter {
            !$0.endTimeIsEstimated && ($0.endTime ?? $0.time) - $1.time > 0.25
        }.count
        return overlaps >= 3 && overlaps * 4 >= lines.count
    }

    /// Compatibility with providers returning arrays; bake the document offset in once.
    public var normalizedLines: [LyricLine] { lines.map { $0.shifted(by: -metadata.lyricOffset) } }
    public var timingFidelity: TimingFidelity {
        guard !lines.isEmpty else { return .lineStartOnly }
        if lines.allSatisfy({ $0.timingFidelity == .word }) { return .word }
        if lines.allSatisfy({ $0.endTime != nil }) { return lines.contains(where: \.endTimeIsEstimated) ? .estimated : .lineWithEnd }
        return .lineStartOnly
    }
}

public enum LyricParser {
    public static func parse(_ lrc: String) -> [LyricLine] { parseDocument(lrc).normalizedLines }

    public static func parseTTML(_ text: String, provider: String? = "AMLL") -> TimedLyricDocument {
        let empty = TimedLyricDocument(lines: [], metadata: LyricsMetadata(provider: provider))
        guard text.utf8.count <= 2 * 1024 * 1024, !text.contains("<!DOCTYPE"),
              let root = TTMLReader.parse(text), root.name == "tt",
              let body = elements(root, "body").first else { return empty }
        let head = elements(root, "head").first.flatMap { elements($0, "metadata").first }
        var fields: [String: [String]] = [:]
        var subtitles: [String: [(language: String, text: String)]] = [:]
        if let head {
            for meta in elements(head, "meta") where meta.uri == "http://www.example.com/ns/amll" {
                guard let key = attribute(meta, "key"), let value = attribute(meta, "value"), !value.isEmpty else { continue }
                fields[key, default: []].append(value)
            }
            for itunes in elements(head, "iTunesMetadata") {
                for container in elements(itunes, "translations") {
                    for track in elements(container, "translation") where attribute(track, "type") == "subtitle" {
                        for node in elements(track, "text") {
                            guard let key = attribute(node, "for") else { continue }
                            subtitles[key, default: []].append((attribute(track, "lang", uri: xmlNamespace) ?? "",
                                                               ttmlPieces(node).map(\.text).joined()))
                        }
                    }
                }
            }
        }
        func rows(_ parent: TTMLReader.Element) -> [TTMLReader.Element] {
            parent.children.compactMap(\.element).flatMap { node -> [TTMLReader.Element] in
                if ttmlRole(node) != nil { return [] }
                if node.name == "p" { return [node] }
                return node.name == "div" ? rows(node) : []
            }
        }
        let lines: [LyricLine] = rows(body).compactMap { row in
            guard let start = ttmlTime(attribute(row, "begin")), let end = ttmlTime(attribute(row, "end")), end > start else { return nil }
            var translations = elements(row, "span").filter { ttmlRole($0) == "x-translation" }.map {
                (language: attribute($0, "lang", uri: xmlNamespace) ?? "", text: ttmlPieces($0).map(\.text).joined())
            }
            if let key = attribute(row, "key", uri: "http://music.apple.com/lyric-ttml-internal") {
                translations += subtitles[key] ?? []
            }
            let usable = translations.filter { !$0.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty }
            let translation = (usable.first { $0.language.lowercased().hasPrefix("zh") } ?? usable.first)?
                .text.trimmingCharacters(in: .whitespacesAndNewlines)
            let pieces = ttmlPieces(row)
            let content = pieces.map(\.text).joined().trimmingCharacters(in: .whitespacesAndNewlines)
            guard !content.isEmpty else { return nil }
            var words: [LyricSegment] = [], spaces = ""
            for piece in pieces {
                if let begin = piece.begin, let end = piece.end, end > begin {
                    let word = words.isEmpty ? piece.text.replacingOccurrences(of: #"^\s+"#, with: "", options: .regularExpression) : spaces + piece.text
                    words.append(LyricSegment(time: begin, endTime: end, text: word))
                    spaces = ""
                } else if piece.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
                    spaces += piece.text
                } else {
                    words.removeAll(); break
                }
            }
            if let last = words.popLast() {
                words.append(LyricSegment(time: last.time, endTime: last.endTime,
                    text: last.text.replacingOccurrences(of: #"\s+$"#, with: "", options: .regularExpression)))
            }
            return LyricLine(time: start, text: content, translation: translation, endTime: end, segments: words)
        }
        guard !lines.isEmpty else { return empty }
        return TimedLyricDocument(lines: lines, metadata: LyricsMetadata(provider: provider, isrc: fields["isrc"]?.first,
            ttmlFields: fields, ttmlDuration: ttmlTime(attribute(body, "dur"))))
    }

    private static let xmlNamespace = "http://www.w3.org/XML/1998/namespace"

    private static func elements(_ parent: TTMLReader.Element, _ name: String) -> [TTMLReader.Element] {
        parent.children.compactMap(\.element).filter { $0.name == name }
    }

    private static func attribute(_ node: TTMLReader.Element, _ name: String, uri: String? = nil) -> String? {
        return node.attributes[uri.map { $0 + "}" + name } ?? name]
    }

    private static func ttmlRole(_ node: TTMLReader.Element) -> String? {
        let role = attribute(node, "role", uri: "http://www.w3.org/ns/ttml#metadata")
        return role.flatMap { ["x-bg", "x-translation", "x-roman"].contains($0) ? $0 : nil }
    }

    private static func ttmlPieces(_ node: TTMLReader.Element) -> [(text: String, begin: Double?, end: Double?)] {
        node.children.flatMap { child -> [(text: String, begin: Double?, end: Double?)] in
            if let element = child.element {
                guard ttmlRole(element) == nil else { return [] }
                let pieces = ttmlPieces(element)
                if element.name == "span", let begin = ttmlTime(attribute(element, "begin")),
                   let end = ttmlTime(attribute(element, "end")) {
                    let content = pieces.map(\.text).joined()
                    return content.isEmpty ? [] : [(content, begin, end)]
                }
                return pieces
            }
            guard case let .text(raw) = child else { return [] }
            if raw.contains(where: \.isNewline), raw.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty { return [] }
            return [(raw.replacingOccurrences(of: #"[ \t]*[\r\n]+[ \t]*"#, with: " ", options: .regularExpression), nil, nil)]
        }
    }

    private static func ttmlTime(_ raw: String?) -> Double? {
        guard let raw, raw.range(of: #"\A(?:[0-9]+:){0,2}[0-9]+(?:\.[0-9]+)?s?\z"#, options: .regularExpression) != nil,
              !(raw.hasSuffix("s") && raw.contains(":")) else { return nil }
        let parts = (raw.hasSuffix("s") ? raw.dropLast() : raw[...]).split(separator: ":")
        let numbers = parts.compactMap { Double($0) }
        guard numbers.count == parts.count, numbers.dropFirst().allSatisfy({ $0 < 60 }) else { return nil }
        let result = numbers.reduce(0) { $0 * 60 + $1 }
        return result.isFinite ? result : nil
    }

    // XMLParser preserves whitespace between spans and resolves any namespace prefix used by the file.
    private final class TTMLReader: NSObject, XMLParserDelegate {
        struct Element {
            let name: String
            let uri: String
            let attributes: [String: String]
            var children: [Child] = []
        }
        enum Child {
            case element(Element)
            case text(String)

            var element: Element? {
                if case let .element(value) = self { return value }
                return nil
            }
        }

        private var root: Element?
        private var stack: [Element] = []
        private var namespaces = ["xml": [xmlNamespace]]
        private var characters = ""

        static func parse(_ text: String) -> Element? {
            let delegate = TTMLReader()
            let parser = XMLParser(data: Data(text.utf8))
            parser.shouldProcessNamespaces = true
            parser.shouldReportNamespacePrefixes = true
            parser.shouldResolveExternalEntities = false
            parser.delegate = delegate
            return parser.parse() ? delegate.root : nil
        }

        func parser(_ parser: XMLParser, didStartMappingPrefix prefix: String, toURI uri: String) {
            namespaces[prefix, default: []].append(uri)
        }

        func parser(_ parser: XMLParser, didEndMappingPrefix prefix: String) {
            _ = namespaces[prefix]?.popLast()
        }

        func parser(_ parser: XMLParser, didStartElement name: String, namespaceURI: String?,
                    qualifiedName: String?, attributes: [String: String]) {
            guard stack.count < 32 else { parser.abortParsing(); return }
            flushText()
            var resolved: [String: String] = [:]
            for (key, value) in attributes {
                let parts = key.split(separator: ":", maxSplits: 1)
                if parts.count == 2, let uri = namespaces[String(parts[0])]?.last {
                    resolved[uri + "}" + String(parts[1])] = value
                } else {
                    resolved[key] = value
                }
            }
            stack.append(Element(name: name, uri: namespaceURI ?? "", attributes: resolved))
        }

        func parser(_ parser: XMLParser, didEndElement name: String, namespaceURI: String?, qualifiedName: String?) {
            flushText()
            guard let element = stack.popLast() else { return }
            if stack.isEmpty { root = element }
            else { stack[stack.count - 1].children.append(.element(element)) }
        }

        func parser(_ parser: XMLParser, foundCharacters string: String) { characters += string }
        func parser(_ parser: XMLParser, foundCDATA data: Data) { characters += String(decoding: data, as: UTF8.self) }

        private func flushText() {
            if !characters.isEmpty, !stack.isEmpty { stack[stack.count - 1].children.append(.text(characters)) }
            characters = ""
        }
    }

    public static func parseDocument(_ lrc: String, provider: String? = nil) -> TimedLyricDocument {
        let rows = lrc.split(whereSeparator: \.isNewline).map(parseLine)
        return TimedLyricDocument(lines: rows.flatMap { $0 },
                                  metadata: LyricsMetadata(provider: provider, lyricOffset: offset(in: lrc)),
                                  hasBackwardStarts: TimedLyricDocument.backwardStarts(rows.compactMap(\.first)))
    }

    public static func offset(in text: String) -> TimeInterval {
        let regex = try! NSRegularExpression(pattern: #"(?im)^\s*\[offset:([+-]?\d+(?:\.\d+)?)\]\s*$"#)
        guard let match = regex.matches(in: text, range: NSRange(text.startIndex..., in: text)).last,
              let range = Range(match.range(at: 1), in: text), let milliseconds = Double(text[range]),
              milliseconds.isFinite else { return 0 }
        return milliseconds / 1000
    }

    /// KRC token times are relative to the line; YRC token times are absolute milliseconds.
    public static func parseKRC(_ text: String) -> [LyricLine] { parseKRCDocument(text).normalizedLines }
    public static func parseYRC(_ text: String) -> [LyricLine] { parseYRCDocument(text).normalizedLines }
    public static func parseKRCDocument(_ text: String) -> TimedLyricDocument {
        parseTimedText(text, tokenPattern: #"<(\d+),(\d+),\d+>"#, relative: true)
    }
    public static func parseYRCDocument(_ text: String) -> TimedLyricDocument {
        parseTimedText(text, tokenPattern: #"\((\d+),(\d+),\d+\)"#, relative: false)
    }

    private static func parseTimedText(_ text: String, tokenPattern: String, relative: Bool) -> TimedLyricDocument {
        let lineRegex = try! NSRegularExpression(pattern: #"^\[(\d+),(\d+)\](.*)$"#)
        let tokenRegex = try! NSRegularExpression(pattern: tokenPattern)
        let lines: [LyricLine] = text.split(whereSeparator: \.isNewline).compactMap { raw in
            let line = String(raw)
            guard let match = lineRegex.firstMatch(in: line, range: NSRange(line.startIndex..., in: line)),
                  let startRange = Range(match.range(at: 1), in: line), let durationRange = Range(match.range(at: 2), in: line),
                  let bodyRange = Range(match.range(at: 3), in: line),
                  let start = Double(line[startRange]), let duration = Double(line[durationRange]) else { return nil }
            let body = String(line[bodyRange])
            let tokens = tokenRegex.matches(in: body, range: NSRange(body.startIndex..., in: body))
            var segments: [LyricSegment] = []
            for (index, token) in tokens.enumerated() {
                guard let timeRange = Range(token.range(at: 1), in: body), let lengthRange = Range(token.range(at: 2), in: body),
                      let time = Double(body[timeRange]), let length = Double(body[lengthRange]),
                      let textRange = Range(NSRange(location: token.range.upperBound,
                                                   length: (index + 1 < tokens.count ? tokens[index + 1].range.location : (body as NSString).length) - token.range.upperBound), in: body) else { continue }
                var tokenText = String(body[textRange])
                if index == 0 { tokenText = tokenText.replacingOccurrences(of: #"^\s+"#, with: "", options: .regularExpression) }
                if index == tokens.count - 1 { tokenText = tokenText.replacingOccurrences(of: #"\s+$"#, with: "", options: .regularExpression) }
                segments.append(LyricSegment(time: (relative ? start + time : time) / 1000,
                                             endTime: ((relative ? start + time : time) + length) / 1000, text: tokenText))
            }
            let content = tokenRegex.stringByReplacingMatches(in: body, range: NSRange(body.startIndex..., in: body), withTemplate: "")
                .trimmingCharacters(in: .whitespacesAndNewlines)
            guard !content.isEmpty else { return nil }
            return LyricLine(time: start / 1000, text: content, endTime: (start + duration) / 1000, segments: segments)
        }
        return TimedLyricDocument(lines: lines, metadata: LyricsMetadata(lyricOffset: offset(in: text)))
    }

    private static let enhancedTokenRegex = try! NSRegularExpression(pattern: #"<(\d+:\d+(?:\.\d+)?)>"#)

    private static func parseLine(_ rawLine: Substring) -> [LyricLine] {
        var rest = String(rawLine)
        var times: [TimeInterval] = []
        while rest.first == "[" {
            guard let close = rest.firstIndex(of: "]") else { break }
            let tag = String(rest[rest.index(after: rest.startIndex)..<close])
            if let time = parseTime(tag) { times.append(time) }
            rest = String(rest[rest.index(after: close)...])
        }
        guard !times.isEmpty else { return [] }
        let body = rest.trimmingCharacters(in: .whitespaces)
        let tokens = enhancedTokenRegex.matches(in: body, range: NSRange(body.startIndex..., in: body))
        if tokens.isEmpty {
            guard !body.isEmpty else { return [] }
            return times.map { LyricLine(time: $0, text: body) }
        }
        let cleaned = enhancedTokenRegex.stringByReplacingMatches(in: body, range: NSRange(body.startIndex..., in: body), withTemplate: "")
            .trimmingCharacters(in: .whitespaces)
        guard !cleaned.isEmpty else { return [] }
        if times.count == 1 {
            let lineStart = times[0]
            var parsedTokens: [(time: TimeInterval, range: NSRange)] = []
            for match in tokens {
                if let r = Range(match.range(at: 1), in: body), let t = parseTime(String(body[r])) {
                    parsedTokens.append((t, match.range))
                }
            }
            var segments: [LyricSegment] = []
            var lineEnd: TimeInterval? = nil
            for (index, token) in parsedTokens.enumerated() {
                let textStart = token.range.upperBound
                let textEnd = index + 1 < parsedTokens.count ? parsedTokens[index + 1].range.location : (body as NSString).length
                if textEnd <= textStart {
                    if index == parsedTokens.count - 1 && token.time > lineStart { lineEnd = token.time }
                    continue
                }
                guard let textRange = Range(NSRange(location: textStart, length: textEnd - textStart), in: body) else { continue }
                var tokenText = String(body[textRange])
                if segments.isEmpty { tokenText = tokenText.replacingOccurrences(of: #"^\s+"#, with: "", options: .regularExpression) }
                let nextTime: TimeInterval? = index + 1 < parsedTokens.count ? parsedTokens[index + 1].time : nil
                if let nextTime, nextTime > token.time {
                    if index + 1 == parsedTokens.count - 1 {
                        tokenText = tokenText.replacingOccurrences(of: #"\s+$"#, with: "", options: .regularExpression)
                    }
                    segments.append(LyricSegment(time: token.time, endTime: nextTime, text: tokenText))
                    lineEnd = max(lineEnd ?? nextTime, nextTime)
                }
            }
            return [LyricLine(time: lineStart, text: cleaned, endTime: lineEnd, segments: segments)]
        }
        return times.map { LyricLine(time: $0, text: cleaned) }
    }

    private static func parseTime(_ tag: String) -> TimeInterval? {
        let parts = tag.split(separator: ":", maxSplits: 1)
        guard parts.count == 2, let minutes = Double(parts[0]), let seconds = Double(parts[1]),
              minutes.isFinite, seconds.isFinite, minutes >= 0, seconds >= 0, seconds < 60 else { return nil }
        return minutes * 60 + seconds
    }
}
