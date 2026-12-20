import Foundation

enum TrackMatcher {
    static let acceptanceThreshold = 82

    struct Candidate {
        let title: String
        let artists: [String]
        let durationMs: Int
    }

    struct CandidateDiagnostics {
        let index: Int
        let score: Int
        let rejectReason: String
    }

    struct Diagnostics {
        let selectedIndex: Int?
        let rejectReason: String
        let topScore: Int
        let secondScore: Int
        let ambiguityGap: Int
        let candidates: [CandidateDiagnostics]
    }

    static func identityRejectReason(_ track: SpotifyTrack, title: String, artist: String, album: String?,
                                     duration: Double? = nil) -> String? {
        if let reason = titleRejection(track.name, title, durationDelta: duration.map { abs(track.duration - $0) }) {
            return reason
        }
        let requested = parsedTitle(track.name)
        let expectedArtists = effectiveTrackArtists(for: track)
        let suppliedArtists = [artist] + titleCollaborators(in: title)
        let exactArtist = sameArtistMembers(expectedArtists, suppliedArtists)
        let a = artistKeys(expectedArtists).group
        let candidateGroup = Set(suppliedArtists.flatMap { artistGroupKey($0, expectedArtists: expectedArtists) })
        let collabSubset = artistsMatchWithCollabFallback(source: a, candidate: candidateGroup, allowReverse: track.relaxedDurationMatching)
        if !exactArtist && !collabSubset { return "artist_mismatch" }
        func versions(_ value: String) -> Set<String> {
            var result = parsedTitle(value).versions
            for hint in ["现场", "翻唱", "伴奏", "混音", "重录"] where value.contains(hint) { result.insert(hint) }
            return result
        }
        if let album, !track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
           !versionsCompatible(versions(track.name + " " + track.album), versions(title + " " + album),
                               delta: duration.map { abs(track.duration - $0) }) { return "album_version_mismatch" }
        if track.relaxedDurationMatching, track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
           let album, !requested.versions.contains("live"),
           (parsedTitle(album).versions.contains("live") ||
            simplifiedChinese(album).contains("演唱会") ||
            album.range(of: #"\b(?:in concert|concert recording)\b"#, options: [.regularExpression, .caseInsensitive]) != nil) {
            return "album_version_mismatch"
        }
        return nil
    }

    static func score(_ track: SpotifyTrack, candidate: Candidate) -> Int {
        let durationDifference = abs(track.duration - Double(candidate.durationMs) / 1000)

        let maxDurationDelta: TimeInterval = track.relaxedDurationMatching ? 22 : 8

        guard durationDifference <= maxDurationDelta,
              titleRejection(track.name, candidate.title, durationDelta: durationDifference) == nil else { return 0 }

        let expectedArtists = effectiveTrackArtists(for: track)
        let sourceArtists = artistKeys(expectedArtists)
        let candidateAllArtists = candidate.artists + titleCollaborators(in: candidate.title)
        let contextCandidateGroup = Set(candidateAllArtists.flatMap { artistGroupKey($0, expectedArtists: expectedArtists) })
        let exactArtistMatch = sameArtistMembers(expectedArtists, candidateAllArtists)
        let collabSubsetMatch = !exactArtistMatch && artistsMatchWithCollabFallback(
            source: sourceArtists.group,
            candidate: contextCandidateGroup,
            allowReverse: track.relaxedDurationMatching
        )
        let artistScore = exactArtistMatch ? 30 : (collabSubsetMatch ? 27 : 0)
        let durationScore: Int
        switch durationDifference {
        case ...2: durationScore = 15
        case ...5: durationScore = 11
        case ...8: durationScore = 7
        default: durationScore = 3
        }
        return 55 + artistScore + durationScore
    }

    static func bestMatchIndex(for track: SpotifyTrack, candidates: [Candidate], provider: String = "unknown") -> Int? {
        let result = diagnostics(for: track, candidates: candidates)
        DebugLog.lyricsDiagnostic(
            "matcher.ranking provider=\(provider) candidates=\(candidates.count) top=\(result.topScore) second=\(result.secondScore) gap=\(result.ambiguityGap) selected=\(result.selectedIndex.map(String.init) ?? "none") reason=\(result.rejectReason)"
        )
        for ranked in result.candidates.prefix(3) {
            let candidate = candidates[ranked.index]
            let artist = candidate.artists.joined(separator: "/")
            DebugLog.lyricsDiagnostic(
                "matcher.candidate provider=\(provider) rank=\(ranked.index) title=\(DebugLog.metadata(candidate.title)) artist=\(DebugLog.metadata(artist)) duration=\(candidate.durationMs / 1000) score=\(ranked.score) reason=\(ranked.rejectReason)"
            )
        }
        return result.selectedIndex
    }

    static func diagnostics(for track: SpotifyTrack, candidates: [Candidate]) -> Diagnostics {
        let ranked = candidates.enumerated()
            .map { (index: $0.offset, score: score(track, candidate: $0.element)) }
            .sorted {
                let a = abs(track.duration - Double(candidates[$0.index].durationMs) / 1000)
                let b = abs(track.duration - Double(candidates[$1.index].durationMs) / 1000)
                return (-$0.score, a, $0.index) < (-$1.score, b, $1.index)
            }
        struct Cluster {
            let title: String
            let versions: Set<String>
            let artists: Set<String>
            var minimum: Int
            var maximum: Int
        }
        let expected = effectiveTrackArtists(for: track)
        var clusters: [Cluster] = []
        var duplicates: Set<Int> = []
        let representatives = ranked.filter { item in
            guard item.score >= acceptanceThreshold else { return true }
            let candidate = candidates[item.index]
            let title = parsedTitle(candidate.title)
            let artists = Set((candidate.artists + titleCollaborators(in: candidate.title))
                .flatMap { artistGroupKey($0, expectedArtists: expected) })
            let duration = candidate.durationMs
            if let index = clusters.firstIndex(where: {
                $0.title == title.name && $0.versions == title.versions && $0.artists == artists
                    && max($0.maximum, duration) - min($0.minimum, duration) <= 3000
            }) {
                clusters[index].minimum = min(clusters[index].minimum, duration)
                clusters[index].maximum = max(clusters[index].maximum, duration)
                duplicates.insert(item.index)
                return false
            }
            clusters.append(Cluster(title: title.name, versions: title.versions, artists: artists,
                                    minimum: duration, maximum: duration))
            return true
        }
        let topScore = representatives.first?.score ?? 0
        let secondScore = representatives.dropFirst().first?.score ?? 0
        let gap = representatives.count >= 2 ? topScore - secondScore : topScore
        let selectedIndex: Int?
        let reason: String
        if representatives.isEmpty {
            selectedIndex = nil
            reason = "no_candidates"
        } else if topScore < acceptanceThreshold {
            selectedIndex = nil
            reason = "below_threshold"
        } else if secondScore >= acceptanceThreshold && gap < 6 {
            selectedIndex = nil
            reason = "ambiguous_gap"
        } else {
            selectedIndex = representatives[0].index
            reason = "selected"
        }
        let selected = selectedIndex
        return Diagnostics(
            selectedIndex: selectedIndex,
            rejectReason: reason,
            topScore: topScore,
            secondScore: secondScore,
            ambiguityGap: gap,
            candidates: ranked.map { item in
                CandidateDiagnostics(
                    index: item.index,
                    score: item.score,
                    rejectReason: item.index == selected ? "selected" : duplicates.contains(item.index) ? "same_recording_duplicate"
                        : rejectReason(track, candidate: candidates[item.index], score: item.score)
                )
            }
        )
    }

    private static func rejectReason(_ track: SpotifyTrack, candidate: Candidate, score: Int) -> String {
        let durationDifference = abs(track.duration - Double(candidate.durationMs) / 1000)
        if let reason = titleRejection(track.name, candidate.title, durationDelta: durationDifference) { return reason }
        if durationDifference > (track.relaxedDurationMatching ? 22 : 8) { return "duration_over_8s" }
        return score < acceptanceThreshold ? "artist_mismatch" : "ambiguous_shadow"
    }

    private static let languageSuffix = #"(?i)\s*[（(]\s*(?:廣東話|粵語|粤语|國語|国语|Cantonese|Mandarin)\s*[)）]\s*$"#

    private static func titleRejection(_ requested: String, _ supplied: String, durationDelta: Double?) -> String? {
        var a = parsedTitle(requested), b = parsedTitle(supplied)
        if a.name != b.name, let durationDelta, durationDelta <= 3,
           !a.versions.contains("cover"), !b.versions.contains("cover") {
            a = parsedTitle(requested.replacingOccurrences(of: languageSuffix, with: "", options: .regularExpression))
            b = parsedTitle(supplied.replacingOccurrences(of: languageSuffix, with: "", options: .regularExpression))
        }
        if a.name != b.name { return "title_mismatch" }
        return versionsCompatible(a.versions, b.versions, delta: durationDelta) ? nil : "version_mismatch"
    }

    private static func versionsCompatible(_ a: Set<String>, _ b: Set<String>, delta: Double?) -> Bool {
        if a == b { return true }
        guard let delta, delta <= 3, a.isEmpty || b.isEmpty else { return false }
        return a.union(b).allSatisfy { $0 == "remaster" || $0.hasPrefix("remaster:") }
    }

    private static func sameArtistMembers(_ expected: [String], _ supplied: [String]) -> Bool {
        let a = artistKeys(expected), b = artistKeys(supplied)
        if a.members == b.members { return true }
        let contextualA = Set(expected.flatMap { artistGroupKey($0, expectedArtists: supplied) })
        let contextualB = Set(supplied.flatMap { artistGroupKey($0, expectedArtists: expected) })
        return !contextualA.isEmpty && contextualA == contextualB
    }

    static func titleCollaborators(in title: String) -> [String] {
        guard let regex = try? NSRegularExpression(pattern: #"[\(\[]\s*with\s+([^\)\]]+)[\)\]]"#, options: .caseInsensitive) else {
            return []
        }
        let range = NSRange(title.startIndex..., in: title)
        return regex.matches(in: title, range: range).compactMap { match -> String? in
            guard match.numberOfRanges > 1, let r = Range(match.range(at: 1), in: title) else { return nil }
            let value = title[r].trimmingCharacters(in: .whitespacesAndNewlines)
            return value.isEmpty ? nil : value
        }
    }

    private static func effectiveTrackArtists(for track: SpotifyTrack) -> [String] {
        [track.artist] + titleCollaborators(in: track.name)
    }

    // These are soundtrack billing credits. Edition or performance words stay in the title.
    private static let localizedSoundtrackSuffix =
        #"\s*[\(（\[]\s*(?:[電电][視视][劇剧]|[連连][續续][劇剧]|[網网][劇剧]|[電电]影|[動动][畫画]|[動动]漫|[遊游][戲戏]|[綜综][藝艺])\s*《[^》]+》\s*(?:主[題题]曲|片[頭头]曲|片尾曲|插曲|心[動动]曲|[開开]場曲|自[癒愈]曲|宣[傳传]曲|推[廣广]曲|情感曲|人物曲|影[視视]曲|推[廣广]主[題题]曲)\s*[\)）\]]\s*$"#

    static func parsedTitle(_ title: String) -> (name: String, versions: Set<String>) {
        let folded = title.folding(options: [.caseInsensitive, .diacriticInsensitive], locale: .current)
        var name = folded.replacingOccurrences(of: localizedSoundtrackSuffix, with: "", options: .regularExpression)
        for pattern in [
            #"[\(\[].*?\b(feat\.?|ft\.?|featuring|with)\b.*?[\)\]]"#,
            #"\s+\b(feat\.?|ft\.?|featuring)\b.*$"#,
            #"[\(\[（](?:电视剧|电影|网剧|动画|动漫|游戏|综艺)?《[^》]+》[^\)）\]]*[\)\]）]"#
        ] {
            name = name.replacingOccurrences(of: pattern, with: "", options: .regularExpression)
        }
        // Strip trailing Chinese parenthetical subtitle appended to an English title (e.g. "The Moment You Saw Me（当我，在你的目光里）"),
        // unless it contains a version hint.
        if let subRange = name.range(of: #"\s*[\(（][^\(\)（）]*[\u{4E00}-\u{9FFF}][^\(\)（）]*[\)）]\s*$"#, options: .regularExpression) {
            let prefix = String(name[..<subRange.lowerBound]).trimmingCharacters(in: .whitespacesAndNewlines)
            let sub = String(name[subRange])
            let hasVersionHint = ["live", "remix", "acoustic", "instrumental", "remaster", "cover", "现场", "翻唱", "伴奏", "混音", "重录"].contains { sub.contains($0) }
            let prefixIsLatin = !prefix.isEmpty && prefix.unicodeScalars.allSatisfy { $0.value < 0x3400 }
            if prefixIsLatin && !hasVersionHint && name.range(of: languageSuffix, options: .regularExpression) == nil {
                name = prefix
            }
        }
        var versions = Set(["live", "remix", "acoustic", "instrumental", "remaster", "remastered", "cover", "rerecorded"].filter {
            name.range(of: "\\b\($0)\\b", options: .regularExpression) != nil
        }.map { $0 == "remastered" ? "remaster" : $0 })
        for hint in ["现场", "翻唱", "伴奏", "混音", "重录"] where name.contains(hint) {
            versions.insert(hint == "翻唱" ? "cover" : hint)
        }
        if name.contains("現場") { versions.insert("现场") }
        if versions.contains("remaster") {
            let year = try! NSRegularExpression(pattern: #"\b(?:19|20)\d{2}\b"#)
            for match in year.matches(in: name, range: NSRange(name.startIndex..., in: name)) {
                if let range = Range(match.range, in: name) { versions.insert("remaster:" + name[range]) }
            }
        }
        for pattern in [
            #"[\(\[].*?\b(remaster(ed)?|live|remix|acoustic|instrumental)\b.*?[\)\]]"#,
            #"\s+-\s+.*\b(remaster(ed)?|live|remix|acoustic|instrumental)\b.*$"#,
            #"\s+remaster(?:ed)?(?:\s+(?:19|20)\d{2})?\s*$"#
        ] {
            name = name.replacingOccurrences(of: pattern, with: "", options: .regularExpression)
        }
        return (normalize(name), versions)
    }

    /// Returns a candidate's grouped artist identity while treating a literal "and"
    /// as a separator only when every resulting part is already present in the
    /// expected track artist group. This keeps natural-language names intact and
    /// avoids global string replacement.
    static func artistGroupKey(_ artist: String, expectedArtists: [String]) -> Set<String> {
        let base = artistKeys([artist]).group
        let expected = artistKeys(expectedArtists).group
        let inverted = artist.split(separator: ",", omittingEmptySubsequences: false)
            .map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }
        if inverted.count == 2, inverted.allSatisfy({ !$0.isEmpty && !$0.contains(where: \.isWhitespace) }),
           expected.count == 1, let key = expected.first,
           normalizeArtist(inverted.reversed().joined(separator: " ")) == key {
            return [key]
        }
        guard expected.count >= 2 else { return base }
        // Resolve a collaborator's affiliation only against independently
        // credited artist names. Names that contain "from" remain whole.
        if !base.isSubset(of: expected),
           let suffix = artist.range(of: #"(?i)\s+from\s+[^,&;/×、()]+$"#, options: .regularExpression) {
            let prefix = String(artist[..<suffix.lowerBound])
            if prefix.range(of: #"(?i)\s+(?:feat\.?|ft\.?|featuring|x)\s+"#, options: .regularExpression) != nil {
                let credited = artistKeys([prefix]).group
                if credited.count >= 2, credited.isSubset(of: expected) { return credited }
            }
        }

        let andSeparated = artist.replacingOccurrences(of: #"\s+\band\b\s+"#, with: ",", options: .regularExpression)
        let parts = andSeparated.components(separatedBy: ",")
            .map(normalize)
            .filter { !$0.isEmpty }
        guard parts.count >= 2 else { return base }
        let split = Set(parts)
        guard split.isSubset(of: expected) else { return base }
        return base.subtracting([normalize(artist)]).union(split)
    }

    static func simplifiedChinese(_ text: String) -> String {
        text.applyingTransform(StringTransform("Traditional-Simplified"), reverse: false) ?? text
    }

    static func canonicalArtistForChineseSearch(_ artist: String) -> String {
        let hasHan = artist.range(of: #"\p{Han}"#, options: .regularExpression) != nil
        let delimiters = CharacterSet(charactersIn: hasHan ? ",;/×、&" : ",;/×、")
        let parts = artist.replacingOccurrences(of: #"\s+[xX]\s+"#, with: ",", options: .regularExpression)
            .components(separatedBy: delimiters)
            .map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }
            .filter { !$0.isEmpty }
        let mapped = parts.map { part -> String in
            let key = normalize(part)
            return artistAliases[key] ?? simplifiedChinese(part)
        }
        return mapped.isEmpty ? simplifiedChinese(artist) : mapped.joined(separator: " ")
    }

    static func chineseSearchQuery(for track: SpotifyTrack) -> String {
        var cleanedTitle = track.name.replacingOccurrences(of: localizedSoundtrackSuffix, with: "", options: .regularExpression)
        for pattern in [
            #"[\(\[]\s*(?:feat\.?|ft\.?|featuring|with)\s+[^\)\]]+[\)\]]"#,
            #"[\(\[（](?:电视剧|电影|网剧|动画|动漫|游戏|综艺)?《[^》]+》[^\)）\]]*[\)\]）]"#
        ] {
            cleanedTitle = cleanedTitle.replacingOccurrences(of: pattern, with: "", options: [.regularExpression, .caseInsensitive])
        }
        cleanedTitle = cleanedTitle.trimmingCharacters(in: .whitespacesAndNewlines)
        let title = simplifiedChinese(cleanedTitle.isEmpty ? track.name : cleanedTitle)
        let artist = canonicalArtistForChineseSearch(track.artist)
        return "\(title) \(artist)".trimmingCharacters(in: .whitespacesAndNewlines)
    }

    private static let artistAliases: [String: String] = [
        "jjlin": "林俊杰",
        "jaychou": "周杰伦",
        "easonchan": "陈奕迅",
        "gem": "邓紫棋",
        "gem邓紫棋": "邓紫棋",
        "mayday": "五月天",
        "jokexue": "薛之谦",
        "ericchou": "周兴哲",
        "ronghaoli": "李荣浩",
        "lironghao": "李荣浩",
        "leehomwang": "王力宏",
        "wangleehom": "王力宏",
        "davidtao": "陶喆",
        "khalilfong": "方大同",
        "jolintsai": "蔡依林",
        "hebetien": "田馥甄",
        "stefaniesun": "孙燕姿",
        "fishleong": "梁静茹",
        "amei": "张惠妹",
        "jackycheung": "张学友",
        "lesliecheung": "张国荣",
        "fayewong": "王菲",
        "sodagreen": "苏打绿",
        "silencewang": "汪苏泷",
        "charliezhou": "周深",
        "zhoushen": "周深",
        "maobuyi": "毛不易",
        "huachenyu": "华晨宇",
        "karenmok": "莫文蔚",
        "tanyachua": "蔡健雅",
        "lalahsu": "徐佳莹",
        "crowlu": "卢广仲",
        "weibird": "韦礼安",
        "yogalin": "林宥嘉",
        "jamhsiao": "萧敬腾",
        "zhangyuan": "张远",
        "zhangzining": "张紫宁",
        "evangeline": "王艳薇",
        "아일릿": "illit",
        "리센느": "rescene",
        "에이티즈": "ateez",
        "태연": "taeyeon",
        "girlsgeneration": "少女时代",
        "snsd": "少女时代",
        "소녀시대": "少女时代",
        "방탄소년단": "bts",
        "블랙핑크": "blackpink",
        "뉴진스": "newjeans",
        "에스파": "aespa",
        "아이브": "ive",
        "르세라핌": "lesserafim",
        "세븐틴": "seventeen",
        "트와이스": "twice",
        "아이유": "iu",
        "지드래곤": "gdragon",
        "kenshiyonezu": "米津玄师",
        "米津玄師": "米津玄师",
        "hikaruutada": "宇多田ヒカル",
        "utadahikaru": "宇多田ヒカル",
        "officialhigedandism": "official髭男dism",
        "fujiikaze": "藤井風",
        "yorushika": "ヨルシカ",
        "aimyon": "あいみょん",
        "sakanaction": "サカナクション",
        "sukimaswitch": "スキマスイッチ",
        "mrsgreenapple": "mrsgreenapple",
        "kinggnu": "kinggnu",
        "vaundy": "vaundy",
        "ado": "ado",
        "lisa": "lisa"
    ]

    static func artistKeys(_ artists: [String]) -> (members: Set<String>, group: Set<String>) {
        let cleaned = artists.map {
            $0.replacingOccurrences(of: "薛之謙", with: "薛之谦")
                .replacingOccurrences(of: "JC 陈咏桐", with: "JC", options: .caseInsensitive)
                .replacingOccurrences(of: #"\s+[xX]\s+"#, with: ",", options: .regularExpression)
                .replacingOccurrences(of: #"(?<![\p{L}\p{N}])(?:featuring\s+|(?:feat|ft)(?:[.．]\s*|\s+))"#, with: ",", options: [.regularExpression, .caseInsensitive])
        }
        let members = cleaned.flatMap {
            $0.components(separatedBy: CharacterSet(charactersIn: ",，;/×、"))
                .map(normalizeArtist)
                .filter { !$0.isEmpty }
        }
        let group = Set(cleaned.flatMap {
            $0.components(separatedBy: CharacterSet(charactersIn: ",，&＆;/×、"))
                .map(normalizeArtist)
                .filter { !$0.isEmpty }
        })
        return (Set(members), group)
    }

    private static func normalizeArtist(_ text: String) -> String {
        let cleaned = text
            .replacingOccurrences(of: #"(?i)^\s*(?:dato['’](?:\s+sri)?|datuk(?:\s+seri)?|tan\s+sri)\s+"#,
                                  with: "", options: .regularExpression)
            .replacingOccurrences(of: #"(?i)\s+[（(][^()（）]+[)）]\s*$"#, with: "", options: .regularExpression)
        let key = normalize(cleaned)
        // Identity aliases do not change source query spelling.
        return key == "hatsunemiku" ? "初音ミク" : artistAliases[key] ?? key
    }

    private static func artistsMatch(source: Set<String>, candidate: Set<String>) -> Bool {
        source == candidate
    }

    private static func artistsMatchWithCollabFallback(source: Set<String>, candidate: Set<String>, allowReverse: Bool) -> Bool {
        guard !source.isEmpty, !candidate.isEmpty else { return false }
        if source.count == 1, candidate.count >= 2, let primary = source.first, candidate.contains(primary) {
            return true
        }
        if allowReverse, candidate.count == 1, source.count >= 2, let primary = candidate.first, source.contains(primary) {
            return true
        }
        return false
    }

    static func normalizedTitleFormatting(_ title: String) -> String {
        foldedSimplified(title)
            .replacingOccurrences(of: "（", with: "(")
            .replacingOccurrences(of: "）", with: ")")
            .filter { !$0.isWhitespace }
    }

    private static func normalize(_ text: String) -> String {
        foldedSimplified(text).unicodeScalars.filter(CharacterSet.alphanumerics.contains)
            .map(String.init).joined()
    }

    private static func foldedSimplified(_ text: String) -> String {
        let folded = text.folding(options: [.caseInsensitive, .diacriticInsensitive], locale: .current)
        // 乾 stays distinct in names such as 乾隆. Only the established adjective maps.
        let contextual = folded.replacingOccurrences(of: "乾淨", with: "干净")
            .replacingOccurrences(of: "乾净", with: "干净")
        return contextual.map { ch -> String in
            if ch == "乾" || ch == "幹" { return String(ch) }
            let s = String(ch)
            return s.applyingTransform(StringTransform("Traditional-Simplified"), reverse: false) ?? s
        }.joined()
    }
}
