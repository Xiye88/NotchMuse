import Foundation
import LyricsCore

/// Identity gates precede timing quality. Network completion order is never confidence.
enum LyricsSelection {
    struct Decision: Sendable {
        let winner: LyricsCandidate?
        let tier: String?
        let reason: String
        let rejected: [String: String]
    }

    static func select(_ candidates: [LyricsCandidate], context: LyricsSelectionContext) -> Decision {
        select(candidates, context: context, favorBrowserAudio: true)
    }

    private static func select(_ candidates: [LyricsCandidate], context: LyricsSelectionContext, favorBrowserAudio: Bool) -> Decision {
        if isExplicitInstrumental(context.track.name, album: context.track.album) {
            return Decision(winner: nil, tier: nil, reason: "instrumental_recording",
                            rejected: Dictionary(candidates.map { ($0.provider, "instrumental_recording") }, uniquingKeysWith: { first, _ in first }))
        }
        let candidates = candidates.map { repairedTiming($0, among: candidates, context: context) }
        var rejected: [String: String] = [:]
        if let instrumentalTier = candidates.filter({ confirmsInstrumental($0, context: context) })
            .map({ identityTier($0, context: context) }).min() {
            let hasStrongerVocalIdentity = candidates.contains {
                identityTier($0, context: context) < instrumentalTier && rejection($0, context: context) == nil
            }
            if !hasStrongerVocalIdentity {
                for candidate in candidates { rejected[candidate.provider] = "instrumental_recording" }
                return Decision(winner: nil, tier: nil, reason: "instrumental_recording", rejected: rejected)
            }
        }
        var eligible: [(candidate: LyricsCandidate, tier: Int)] = []
        for candidate in candidates {
            if let reason = rejection(candidate, context: context) {
                rejected[candidate.provider] = reason
            } else {
                eligible.append((candidate, identityTier(candidate, context: context)))
            }
        }
        if isExplicitLive(context.track.name), context.track.relaxedDurationMatching {
            let resolverDurations = candidates.compactMap { candidate -> Double? in
                guard candidate.provider == "LRCMux", let duration = candidate.sourceDuration,
                      (8...22).contains(context.track.duration - duration) else { return nil }
                return duration
            }
            if let resolverDuration = resolverDurations.first {
                eligible.removeAll { item in
                    guard item.tier > 2, item.candidate.provider != "LRCMux", let duration = item.candidate.sourceDuration,
                          abs(context.track.duration - duration) <= 5,
                          abs(duration - resolverDuration) > 8 else { return false }
                    rejected[item.candidate.provider] = "live_edition_duration_outlier"
                    return true
                }
            }
        }
        let incompleteEvidencePool = eligible.map(\.candidate)
        eligible.removeAll { item in
            guard item.tier > 2, !albumMatches(item.candidate, context: context),
                  hasOnlyOpeningLyrics(item.candidate),
                  !incompleteEvidencePool.contains(where: {
                      independent(item.candidate, $0) && timelinesAgree(item.candidate, $0)
                  }) else { return false }
            rejected[item.candidate.provider] = "unverified_partial_lyrics"
            return true
        }
        let usable = eligible.map(\.candidate)
        if favorBrowserAudio, let audioDuration = videoAudioConsensus(usable, original: candidates, context: context, preferShorter: true) {
            let audio = usable.filter { abs(($0.sourceDuration ?? 0) - audioDuration) <= 5 }
            if audio.count < usable.count {
                let narrower = select(audio, context: context, favorBrowserAudio: false)
                if narrower.winner != nil {
                    for candidate in usable where !audio.contains(candidate) {
                        rejected[candidate.provider] = "video_duration_outlier"
                    }
                    return Decision(winner: narrower.winner, tier: narrower.tier, reason: narrower.reason,
                                    rejected: rejected.merging(narrower.rejected) { _, latest in latest })
                }
            }
        }
        if let audioDuration = videoAudioConsensus(usable, original: candidates, context: context) {
            eligible.removeAll { item in
                guard let duration = item.candidate.sourceDuration, abs(duration - audioDuration) > 5 else { return false }
                rejected[item.candidate.provider] = "video_duration_outlier"
                return true
            }
        }
        // The live guarded result establishes the NetEase catalog namespace for this request.
        // Another payload for that same catalog ID has equal identity, not merely affinity.
        if let bound = eligible.first(where: { $0.tier == 1 && $0.candidate.liveIdentityVerified })?.candidate,
           bound.sourcePlatform == "netease" {
            eligible = eligible.map { item in
                let sameID = item.candidate.provider == "NetEase" && item.candidate.sourcePlatform == "netease" && item.candidate.sourceTrackID == bound.sourceTrackID
                return (item.candidate, sameID ? 1 : item.tier)
            }
        }
        // Community lyrics can be paired with the right catalog metadata even
        // when the text describes a different performance of the recording.
        let directEvidence = eligible.map(\.candidate).filter {
            $0.provider != "LRCMux" && $0.evidence == .timedLyrics
        }
        eligible = eligible.filter { item in
            let candidate = item.candidate
            guard candidate.evidence == .userContribution else { return true }
            let corroborated = directEvidence.contains {
                $0.provider != candidate.provider && $0.sourcePlatform != nil &&
                $0.sourcePlatform != candidate.sourcePlatform &&
                timelinesAgree(candidate, $0) && disagreement(candidate, $0) == nil
            }
            if !corroborated { rejected[candidate.provider] = "unverified_user_contribution" }
            return corroborated
        }
        // Resolver track metadata is not automatically bound to its lyric payload.
        // Accept LRCMux only when corroborated by a direct adapter (same or independent platform),
        // or as a strict solo fallback when no direct provider returned a candidate and album + full vocal span match.
        let direct = eligible.filter { $0.candidate.provider != "LRCMux" }
        eligible = eligible.filter { item in
            guard item.candidate.provider == "LRCMux" else { return true }
            let supportedByDirect = item.candidate.sourcePlatform != nil && direct.contains {
                $0.candidate.sourcePlatform != nil && timelinesAgree(item.candidate, $0.candidate)
            }
            let strictSoloFallback = direct.isEmpty && strongResolverFallback(item.candidate, context: context)
            let supported = supportedByDirect || strictSoloFallback
            if !supported { rejected[item.candidate.provider] = "resolver_metadata_unverified" }
            return supported
        }
        // Unknown album evidence needs independent corroboration; it cannot veto an
        // explicitly matched album before its own recording identity is established.
        // Exception: when the player itself provides no album (e.g. YouTube Music / Kugou),
        // a single direct high-confidence provider with full vocal span and zero conflicts
        // may serve as a controlled fallback.
        let evidencePool = eligible
        let trackHasNoAlbum = context.track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        eligible = evidencePool.compactMap { item in
            guard item.tier == 4 else { return item }
            let bound = evidencePool.filter { identityTier($0.candidate, context: context) == 3 && $0.candidate.provider != "LRCMux" }
            let compatibleWithBound = !bound.contains { disagreement(item.candidate, $0.candidate) == "timeline_conflict" }
            let vocalTimes = anchors(item.candidate).values.flatMap { $0 }.sorted()
            let hasNoTimelineConflict = !evidencePool.contains { other in
                other.candidate.provider != item.candidate.provider
                    && other.candidate.provider != "LRCMux"
                    && disagreement(item.candidate, other.candidate) == "timeline_conflict"
            }
            let singleDirectEmptyAlbumFallback = trackHasNoAlbum
                && bound.isEmpty
                && item.candidate.provider != "LRCMux"
                && (item.candidate.matcherScore ?? 0) >= 85
                && vocalTimes.count >= 5
                && hasNoTimelineConflict
            let fullSongExactDirectFallback = bound.isEmpty
                && item.candidate.provider != "LRCMux"
                && (item.candidate.matcherScore ?? 0) >= 96
                && vocalTimes.count >= 12
                && (vocalTimes.last ?? 0) >= context.track.duration * 0.55
                && ((vocalTimes.last ?? 0) - (vocalTimes.first ?? 0)) >= context.track.duration * 0.45
                && hasNoTimelineConflict
            let corroborated = compatibleWithBound && (
                singleDirectEmptyAlbumFallback ||
                fullSongExactDirectFallback ||
                (item.candidate.provider == "LRCMux" && direct.isEmpty && strongResolverFallback(item.candidate, context: context)) ||
                evidencePool.contains { other in
                    guard item.candidate.provider != other.candidate.provider,
                          let platform = item.candidate.sourcePlatform,
                          let otherPlatform = other.candidate.sourcePlatform else { return false }
                    let independent = platform != otherPlatform && other.candidate.provider != "LRCMux"
                    let backedResolver = item.candidate.provider == "LRCMux" && other.candidate.provider != "LRCMux" &&
                        ((platform == otherPlatform && other.tier <= 3) || platform != otherPlatform)
                    let directBackedByDifferentPlatformResolver = item.candidate.provider != "LRCMux" &&
                        other.candidate.provider == "LRCMux" && platform != otherPlatform
                    return (independent || backedResolver || directBackedByDifferentPlatformResolver) && timelinesAgree(item.candidate, other.candidate)
                }
            )
            if !corroborated { rejected[item.candidate.provider] = "identity_ambiguous" }
            return corroborated ? (item.candidate, 3) : nil
        }
        // Conflicting generic timelines cannot establish the player's recording identity.
        var conflicting: [String: String] = [:]
        for i in eligible.indices {
            for j in eligible.indices where j > i {
                if let reason = disagreement(eligible[i].candidate, eligible[j].candidate) {
                    for item in [eligible[i], eligible[j]] {
                        if conflicting[item.candidate.provider] != "timeline_conflict" { conflicting[item.candidate.provider] = reason }
                    }
                }
            }
        }
        if let bestTier = eligible.map(\.tier).min(), bestTier < 3 {
            let trusted = eligible.filter { $0.tier == bestTier }
            if trusted.contains(where: { a in trusted.contains { b in
                a.candidate.provider != b.candidate.provider && timelinesConflict(a.candidate, b.candidate)
            } }) {
                for item in eligible { rejected[item.candidate.provider] = "trusted_timeline_conflict" }
                return Decision(winner: nil, tier: nil, reason: "timeline_conflict", rejected: rejected)
            }
            eligible = trusted
        } else if !conflicting.isEmpty {
            let bound = eligible.filter { identityTier($0.candidate, context: context) == 3 && $0.candidate.provider != "LRCMux" }
            let boundConflicts = bound.contains { a in bound.contains { b in
                a.candidate.provider != b.candidate.provider && timelinesConflict(a.candidate, b.candidate)
            } }
            if !bound.isEmpty, !boundConflicts,
               bound.contains(where: { strongMetadata($0.candidate, context: context) }) {
                // Release-unbound outliers cannot veto an otherwise validated album recording.
                // Never use source majority to break a conflict between equally bound recordings.
                for item in eligible where identityTier(item.candidate, context: context) == 4 {
                    rejected[item.candidate.provider] = "lower_confidence_content_conflict"
                }
                eligible = bound
            } else if !conflicting.values.contains("timeline_conflict") {
                // When >=2 independent direct Tier-3 providers form a mutually-agreeing group
                // (with zero timeline_conflict anywhere), uncorroborated formatting/script outliers
                // (content_ambiguity only) must not poison the corroborated consensus.
                let cliquePool = eligible.filter { $0.tier == 3 && $0.candidate.provider != "LRCMux" }
                func bestClique(allowPrimaryBody: Bool) -> [(candidate: LyricsCandidate, tier: Int)] {
                    var best: [(candidate: LyricsCandidate, tier: Int)] = []
                    for seed in cliquePool {
                        var clique = [seed]
                        for other in cliquePool where other.candidate.provider != seed.candidate.provider {
                            let agreesWithAll = clique.allSatisfy { member in
                                let a = member.candidate, b = other.candidate
                                guard a.sourcePlatform != nil, b.sourcePlatform != nil, a.sourcePlatform != b.sourcePlatform else { return false }
                                return (timelinesAgree(a, b) && disagreement(a, b) == nil) ||
                                    (allowPrimaryBody && timelinesAgree(a, b, allowPrimaryBody: true))
                            }
                            if agreesWithAll { clique.append(other) }
                        }
                        if clique.count > best.count { best = clique }
                    }
                    return best
                }
                let exact = bestClique(allowPrimaryBody: false)
                let consensus = exact.count >= 2 ? exact : bestClique(allowPrimaryBody: true)
                if consensus.count >= 2 {
                    let kept = Set(consensus.map { $0.candidate.provider })
                    for item in eligible where !kept.contains(item.candidate.provider) {
                        rejected[item.candidate.provider] = "uncorroborated_content_outlier"
                    }
                    eligible = consensus
                } else {
                    for item in eligible { rejected[item.candidate.provider] = conflicting[item.candidate.provider] ?? "unresolved_content_ambiguity" }
                    return Decision(winner: nil, tier: nil, reason: "content_ambiguity", rejected: rejected)
                }
            } else {
                let reason = conflicting.values.contains("timeline_conflict") ? "timeline_conflict" : "content_ambiguity"
                for item in eligible { rejected[item.candidate.provider] = conflicting[item.candidate.provider] ?? "unresolved_\(reason)" }
                return Decision(winner: nil, tier: nil, reason: reason, rejected: rejected)
            }
        }
        // Strict album-bound metadata plus a substantial vocal span can stand alone.
        // Other Spotify generic timelines still need independent source agreement.
        if context.platform == "spotify", eligible.allSatisfy({ $0.tier == 3 }) {
            let pool = eligible
            eligible = pool.filter { item in
                let vocalTimes = anchors(item.candidate).values.flatMap { $0 }.sorted()
                let exactFullSong = item.candidate.provider != "LRCMux"
                    && (item.candidate.matcherScore ?? 0) >= 96
                    && vocalTimes.count >= 12
                    && (vocalTimes.last ?? 0) >= context.track.duration * 0.55
                    && ((vocalTimes.last ?? 0) - (vocalTimes.first ?? 0)) >= context.track.duration * 0.45
                return strongMetadata(item.candidate, context: context) || exactFullSong || pool.contains { other in
                    item.candidate.provider != other.candidate.provider &&
                    item.candidate.sourcePlatform != nil && other.candidate.sourcePlatform != nil &&
                    item.candidate.sourcePlatform != other.candidate.sourcePlatform &&
                    timelinesAgree(item.candidate, other.candidate)
                }
            }
            if eligible.isEmpty {
                for candidate in candidates where rejected[candidate.provider] == nil { rejected[candidate.provider] = "unverified_cross_platform_timeline" }
            }
        }
        let scores = Dictionary(eligible.map { ($0.candidate.provider, confidence($0.candidate, among: eligible.map(\.candidate), context: context)) }, uniquingKeysWith: max)
        let ranked = eligible.sorted { a, b in
            if a.tier != b.tier { return a.tier < b.tier }
            if context.platform == "soda" {
                let aOfficial = isHighConfidenceSodaWordTiming(a.candidate)
                let bOfficial = isHighConfidenceSodaWordTiming(b.candidate)
                if aOfficial != bOfficial { return aOfficial }
            }
            let af = a.candidate.sourcePlatform == context.platform, bf = b.candidate.sourcePlatform == context.platform
            if af != bf { return af }
            if context.platform == "spotify" {
                let ac = scores[a.candidate.provider] ?? 0
                let bc = scores[b.candidate.provider] ?? 0
                if ac != bc { return ac > bc }
            }
            if context.platform == "youtube music", a.tier >= 3 {
                let aExact = TrackMatcher.artistKeys([a.candidate.sourceArtist] + TrackMatcher.titleCollaborators(in: a.candidate.sourceTitle)).group
                    == TrackMatcher.artistKeys([context.track.artist] + TrackMatcher.titleCollaborators(in: context.track.name)).group
                let bExact = TrackMatcher.artistKeys([b.candidate.sourceArtist] + TrackMatcher.titleCollaborators(in: b.candidate.sourceTitle)).group
                    == TrackMatcher.artistKeys([context.track.artist] + TrackMatcher.titleCollaborators(in: context.track.name)).group
                if aExact != bExact { return aExact }
            }
            let aq = fidelityRank(a.candidate.document), bq = fidelityRank(b.candidate.document)
            if aq != bq { return aq < bq }
            if a.candidate.matcherScore != b.candidate.matcherScore { return (a.candidate.matcherScore ?? 0) > (b.candidate.matcherScore ?? 0) }
            let ao = sourceOrder(a.candidate.provider), bo = sourceOrder(b.candidate.provider)
            if ao != bo { return ao < bo }
            return a.candidate.elapsed < b.candidate.elapsed
        }
        guard let preferred = ranked.first else {
            return Decision(winner: nil, tier: nil, reason: candidates.isEmpty ? "no_candidates" : "rejected", rejected: rejected)
        }
        var selected = preferred.candidate.document.hasTimingAnomaly ? ranked.dropFirst().first { peer in
            peer.tier == preferred.tier && !peer.candidate.document.hasTimingAnomaly &&
            (sameRecordingTimeline(preferred.candidate, peer.candidate) ||
             corroboratedTimingFallback(preferred.candidate, peer.candidate, among: ranked.filter {
                 $0.tier == peer.tier
             }.map(\.candidate)))
        } ?? preferred : preferred
        if selected.candidate.provider != preferred.candidate.provider {
            rejected[preferred.candidate.provider] = "timeline_order_or_overlap"
        }
        if selected.candidate.provider != "AMLL", !isHighConfidenceSodaWordTiming(selected.candidate),
           let amll = ranked.first(where: { peer in
               peer.candidate.provider == "AMLL" && peer.tier == selected.tier &&
                   !peer.candidate.document.hasTimingAnomaly && sameRecordingTimeline(peer.candidate, selected.candidate) &&
                   improvesPresentation(peer.candidate.document, over: selected.candidate.document)
           }) {
            selected = amll
        }
        for candidate in candidates where candidate.provider != selected.candidate.provider && rejected[candidate.provider] == nil {
            rejected[candidate.provider] = conflicting[candidate.provider].map { "\($0)_lower_identity" } ?? "lower_rank"
        }
        let tier = selected.tier == 3 ? (albumMatches(selected.candidate, context: context) ? "C strong metadata" : "C corroborated metadata") : [1: "A exact platform", 2: "B exact ISRC"][selected.tier]
        return Decision(winner: selected.candidate, tier: tier, reason: "selected", rejected: rejected)
    }

    private static func sameRecordingTimeline(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Bool {
        let title = TrackMatcher.parsedTitle(a.sourceTitle)
        let other = TrackMatcher.parsedTitle(b.sourceTitle)
        let artists = TrackMatcher.artistKeys([a.sourceArtist] + TrackMatcher.titleCollaborators(in: a.sourceTitle)).group
        return title.name == other.name && title.versions == other.versions &&
            !artists.isEmpty && artists == TrackMatcher.artistKeys([b.sourceArtist] + TrackMatcher.titleCollaborators(in: b.sourceTitle)).group &&
            a.sourceDuration.map { x in b.sourceDuration.map { $0 > 0 && x > 0 && abs(x - $0) <= 3 } ?? false } == true &&
            timelinesAgree(a, b) && disagreement(a, b) == nil
    }

    private static func corroboratedTimingFallback(_ damaged: LyricsCandidate, _ clean: LyricsCandidate,
                                                    among candidates: [LyricsCandidate]) -> Bool {
        guard independent(damaged, clean), sameRecordingMetadata(damaged, clean),
              let damagedDuration = damaged.sourceDuration, damagedDuration > 0,
              let cleanDuration = clean.sourceDuration, cleanDuration > 0,
              abs(damagedDuration - cleanDuration) <= 3,
              let album = damaged.sourceAlbum?.trimmingCharacters(in: .whitespacesAndNewlines), !album.isEmpty,
              let cleanAlbum = clean.sourceAlbum?.trimmingCharacters(in: .whitespacesAndNewlines),
              album.utf8.elementsEqual(cleanAlbum.utf8),
              (damaged.document.timingFidelity != .word || clean.document.timingFidelity == .word),
              (damaged.document.timingFidelity != .lineWithEnd || [.word, .lineWithEnd].contains(clean.document.timingFidelity)) else { return false }
        // If damaged line boundaries cannot corroborate a clean copy, require
        // a second independent clean timeline from the same recording.
        return candidates.contains { peer in
            independent(damaged, peer) && independent(clean, peer) &&
                !peer.document.hasTimingAnomaly && sameRecordingTimeline(clean, peer)
        }
    }

    /// Browser duration can include video credits. A full timed document from
    /// an independent source must corroborate the audio duration before any
    /// otherwise-conforming candidate can be treated as a video outlier.
    private static func videoAudioConsensus(_ eligible: [LyricsCandidate], original: [LyricsCandidate],
                                            context: LyricsSelectionContext, preferShorter: Bool = false) -> Double? {
        guard context.platform == "youtube music", context.track.relaxedDurationMatching,
              context.nativeTrackID == nil, context.isrc == nil,
              !original.contains(where: { $0.evidence == .instrumental }),
              TrackMatcher.parsedTitle(context.track.name + " " + context.track.album).versions.isEmpty else { return nil }
        let evidence = eligible.filter { item in
            guard item.evidence == .timedLyrics, item.sourcePlatform?.isEmpty == false,
                  item.sourceTrackID?.isEmpty == false,
                  let duration = item.sourceDuration, (abs(context.track.duration - duration) <= 5 ||
                  (8...22).contains(context.track.duration - duration)),
                  TrackMatcher.parsedTitle(item.sourceTitle + " " + (item.sourceAlbum ?? "")).versions.isEmpty else { return false }
            let vocal = anchors(item).values.flatMap { $0 }.sorted()
            guard vocal.count >= 8, let first = vocal.first, let last = vocal.last else { return false }
            return last <= duration + 4 && last - first >= duration * 0.45
        }
        var corroborated: [Double] = [], shorter: [Double] = []
        for i in evidence.indices {
            for j in evidence.indices where j > i {
                let a = evidence[i], b = evidence[j]
                guard a.provider != b.provider, a.sourcePlatform != b.sourcePlatform,
                      a.provider != "LRCMux" || b.provider != "LRCMux",
                      let x = a.sourceDuration, let y = b.sourceDuration else { continue }
                if preferShorter, sameRecordingMetadata(a, b) {
                    let (first, second) = x <= y ? (a, b) : (b, a)
                    let (lo, hi) = (min(x, y), max(x, y))
                    if (10...20).contains(context.track.duration - lo) {
                        if hi - lo <= 3, (10...20).contains(context.track.duration - hi),
                           timelinesAgree(first, second), disagreement(first, second) == nil {
                            shorter += [lo, hi]
                        } else if hi - lo >= 8, abs(context.track.duration - hi) <= 5,
                                  independent(first, second), provesShorterVocalBody(first, second, duration: lo) {
                            shorter.append(lo)
                        }
                    }
                    continue
                }
                guard !preferShorter, abs(x - y) <= 3, timelinesAgree(a, b) else { continue }
                corroborated += [x, y]
            }
        }
        let durations = preferShorter ? shorter : corroborated
        guard let lo = durations.min(), let hi = durations.max(), hi - lo <= 3 else { return nil }
        return (lo + hi) / 2
    }

    private static func provesShorterVocalBody(_ a: LyricsCandidate, _ b: LyricsCandidate, duration: Double) -> Bool {
        let at = anchors(a).values.flatMap { $0 }, bt = anchors(b).values.flatMap { $0 }
        guard let lastA = at.max(), let lastB = bt.max(), abs(lastA - lastB) <= 4,
              min(lastA, lastB) >= duration * 0.55, max(lastA, lastB) <= duration + 4 else { return false }
        let shifts = deltas(a, b)
        return shifts.count >= 10 && shifts.count * 10 >= min(at.count, bt.count) * 7 &&
            shifts[shifts.count / 2] <= 1 && shifts.filter { $0 > 2 }.count * 5 <= shifts.count
    }

    static func identityTier(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> Int {
        // LRCMux's resolver IDs/ISRC describe its lookup, not proven lyric identity.
        guard candidate.provider != "LRCMux" else { return 4 }
        if candidate.liveIdentityVerified && candidate.provider == "NetEaseExactID (Preview)" && context.platform == "netease" && candidate.sourcePlatform == "netease" && candidate.sourceTrackID?.isEmpty == false { return 1 }
        if candidate.provider == "AMLL" && context.platform == "netease" && candidate.sourcePlatform == "netease",
           let id = candidate.sourceTrackID, id == context.nativeTrackID { return 1 }
        if candidate.sourcePlatform == context.platform, let source = candidate.sourceTrackID, !source.isEmpty,
           let native = catalogNativeID(context), normalizedID(source, platform: context.platform) == native { return 1 }
        if let source = RecordingISRC.normalized(candidate.sourceISRC), let isrc = RecordingISRC.normalized(context.isrc),
           source == isrc { return 2 }
        if albumMatches(candidate, context: context) { return 3 }
        if context.track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
           candidate.sourcePlatform == context.platform,
           candidate.sourceTrackID?.isEmpty == false { return 3 }
        return 4
    }

    private static func albumKey(_ value: String) -> String {
        let releaseName = value.replacingOccurrences(of: #"\s*[-–—]\s*(Single|EP)\s*$"#, with: "", options: [.regularExpression, .caseInsensitive])
        let simplified = (releaseName.applyingTransform(StringTransform("Traditional-Simplified"), reverse: false) ?? releaseName)
            .replacingOccurrences(of: "十二月", with: "12月")
            .replacingOccurrences(of: "十一月", with: "11月")
            .replacingOccurrences(of: "十月", with: "10月")
        return TrackMatcher.parsedTitle(simplified).name
    }
    private static func albumMatches(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> Bool {
        albumMatches(candidate.sourceAlbum, track: context.track)
    }
    static func albumMatches(_ album: String?, track: SpotifyTrack) -> Bool {
        let requested = albumKey(track.album)
        guard let album else { return false }
        let candidate = albumKey(album)
        guard !requested.isEmpty, !candidate.isEmpty else { return false }
        if requested == candidate { return true }
        // Apple Music often appends an English subtitle to a CJK album name (e.g. "因你而在 Stories Untold").
        // Allow matching when one side is bilingual CJK+Latin and both share the exact same CJK core.
        guard TrackMatcher.parsedTitle(track.album).versions == TrackMatcher.parsedTitle(album).versions else { return false }
        let reqHan = hanOnly(requested), candHan = hanOnly(candidate)
        let reqHasLatin = hasLatin(requested), candHasLatin = hasLatin(candidate)
        if reqHan.count >= 2, reqHan == candHan, (reqHasLatin != candHasLatin) {
            return true
        }
        // Apple Music often appends an alternate title in parentheses (e.g. "第二天堂 (江南)" vs "第二天堂").
        let strippedReq = albumKey(stripNonVersionParenthetical(track.album))
        let strippedCand = albumKey(stripNonVersionParenthetical(album))
        if !strippedReq.isEmpty, strippedReq == strippedCand {
            return true
        }
        return false
    }
    private static func stripNonVersionParenthetical(_ value: String) -> String {
        value.replacingOccurrences(of: #"\s*[\(（][^\(\)（）]+[\)）]\s*$"#, with: "", options: .regularExpression)
    }
    private static func hanOnly(_ value: String) -> String {
        value.unicodeScalars.filter { (0x3400...0x9FFF).contains($0.value) || (0x20000...0x323AF).contains($0.value) }.map(String.init).joined()
    }
    private static func hasLatin(_ value: String) -> Bool {
        value.unicodeScalars.contains { (0x0041...0x007A).contains($0.value) }
    }

    static func strongMetadata(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> Bool {
        guard candidate.provider != "LRCMux", candidate.sourcePlatform != nil,
              candidate.sourceTrackID?.isEmpty == false, albumMatches(candidate, context: context),
              rejection(candidate, context: context) == nil else { return false }
        let vocalTimes = anchors(candidate).values.flatMap { $0 }.sorted()
        guard vocalTimes.count >= 5, let first = vocalTimes.first, let last = vocalTimes.last else { return false }
        return last >= context.track.duration * 0.6 && last - first >= context.track.duration * 0.5
    }

    private static func strongResolverFallback(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> Bool {
        let trackHasNoAlbum = context.track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        guard candidate.provider == "LRCMux", candidate.sourcePlatform != nil,
              (albumMatches(candidate, context: context) ||
               (trackHasNoAlbum && candidate.sourceTrackID?.isEmpty == false)),
              rejection(candidate, context: context) == nil else { return false }
        let vocalTimes = anchors(candidate).values.flatMap { $0 }.sorted()
        guard vocalTimes.count >= 10, let first = vocalTimes.first, let last = vocalTimes.last else { return false }
        return last >= context.track.duration * 0.5 && last - first >= context.track.duration * 0.45
    }

    /// An explainable evidence score, not a probability. Hard contradictions always win.
    static func confidence(_ candidate: LyricsCandidate, among pool: [LyricsCandidate], context: LyricsSelectionContext) -> Int {
        guard rejection(candidate, context: context) == nil else { return 0 }
        if identityTier(candidate, context: context) < 3 { return 100 }
        let independent = pool.contains {
            $0.provider != candidate.provider && $0.provider != "LRCMux" && candidate.provider != "LRCMux" &&
            $0.sourcePlatform != nil && candidate.sourcePlatform != nil && $0.sourcePlatform != candidate.sourcePlatform &&
            rejection($0, context: context) == nil && timelinesAgree(candidate, $0)
        }
        // Valid title/artist/version/duration: 80, bound release: 10, independent recording: 10.
        return 80 + (albumMatches(candidate, context: context) ? 10 : 0) + (independent ? 10 : 0)
    }

    private static func repairedTiming(_ candidate: LyricsCandidate, among pool: [LyricsCandidate], context: LyricsSelectionContext) -> LyricsCandidate {
        let endCeiling = context.track.duration + (context.track.relaxedDurationMatching ? 20 : 8)
        let startCeiling = context.track.duration + (context.track.relaxedDurationMatching ? 15 : 4)
        let normLines = candidate.document.normalizedLines
        let hasTrailingOverflow = normLines.contains(where: { $0.time > startCeiling || ($0.endTime ?? $0.time) > endCeiling })
        guard hasTrailingOverflow,
              rejection(candidate, context: context) == "timeline_out_of_recording",
              candidate.provider != "LRCMux", candidate.sourcePlatform != nil,
              candidate.sourceTrackID?.isEmpty == false else { return candidate }
        let inBoundsCount = normLines.filter { $0.time >= -1 && $0.time <= startCeiling }.count
        let mostlyInBounds = normLines.count >= 8 && inBoundsCount * 10 >= normLines.count * 9
        let valid = pool.filter { $0.provider != "LRCMux" && rejection($0, context: context) == nil }
        let bound = valid.filter { identityTier($0, context: context) == 3 }
        let independentlyVerified = rejection(candidate, context: context, checkRichEnds: false) == nil
            && !bound.contains(where: { timelinesConflict(candidate, $0) })
            && valid.contains(where: {
                $0.provider != candidate.provider && $0.sourcePlatform != nil &&
                $0.sourcePlatform != candidate.sourcePlatform && timelinesAgree(candidate, $0)
            })
        guard independentlyVerified || mostlyInBounds else { return candidate }
        let offset = candidate.document.metadata.lyricOffset
        let lines: [LyricLine] = candidate.document.lines.compactMap { line in
            if line.time - offset > startCeiling {
                // Drop bogus trailing watermark/outro line when >=90% of the song is cleanly in bounds
                return nil
            }
            if let end = line.endTime, !end.isFinite || end - offset > endCeiling || end < line.time {
                return LyricLine(time: line.time, text: line.text, translation: line.translation)
            }
            return line
        }
        guard !lines.isEmpty else { return candidate }
        let repaired = LyricsCandidate(document: TimedLyricDocument(lines: lines, metadata: candidate.document.metadata,
                                                                         hasBackwardStarts: candidate.document.hasBackwardStarts),
            provider: candidate.provider, sourcePlatform: candidate.sourcePlatform, sourceTrackID: candidate.sourceTrackID,
            sourceTitle: candidate.sourceTitle, sourceArtist: candidate.sourceArtist, sourceAlbum: candidate.sourceAlbum,
            sourceDuration: candidate.sourceDuration, sourceISRC: candidate.sourceISRC, matcherScore: candidate.matcherScore,
            elapsed: candidate.elapsed, liveIdentityVerified: candidate.liveIdentityVerified, evidence: candidate.evidence)
        DebugLog.lyricsDiagnostic("selection.timing_downgrade provider=\(candidate.provider) reason=repaired_trailing_overflow")
        return repaired
    }

    static func confirmsInstrumental(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> Bool {
        guard candidate.evidence == .instrumental,
              candidate.sourcePlatform == "netease",
              recordingRejection(candidate, context: context) == nil else { return false }
        if identityTier(candidate, context: context) <= 2 { return true }
        guard (candidate.matcherScore ?? 0) == 100, let duration = candidate.sourceDuration,
              abs(duration - context.track.duration) <= 1 else { return false }
        return albumMatches(candidate, context: context) ||
            context.track.album.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
    }

    static func rejection(_ candidate: LyricsCandidate, context: LyricsSelectionContext, checkRichEnds: Bool = true) -> String? {
        if candidate.evidence == .instrumental { return "instrumental_recording" }
        let lines = candidate.document.normalizedLines
        guard !lines.isEmpty, lines.contains(where: { !$0.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty }) else { return "empty" }
        guard let first = lines.first(where: { vocalText($0, candidate: candidate) != nil }) else {
            return lines.contains(where: { isInstrumentalNotice($0.text) }) ? "instrumental_notice" : "no_vocal_text"
        }
        if first.time <= 8, hasConflictingCredit(first.text, candidate: candidate) {
            return "lyric_credit_artist_mismatch"
        }
        if let duration = candidate.sourceDuration, duration >= 120, lines.count >= 5,
           first.time <= duration * 0.10, let last = lines.last, last.time >= duration * 0.88,
           zip(lines, lines.dropFirst()).contains(where: {
               $0.time <= duration * 0.10 && $1.time >= duration * 0.88 && $1.time - $0.time >= duration * 0.72
           }) {
            return "edge_only_transcript"
        }
        if context.track.relaxedDurationMatching, let duration = candidate.sourceDuration,
           context.track.duration - duration >= 8, let last = lines.last, last.time > duration + 10 {
            let afterAudio = lines.filter { $0.time > duration + 5 && vocalText($0, candidate: candidate) != nil }
            if afterAudio.count >= 2, (afterAudio.last?.time ?? 0) > duration + 10 {
                return "timeline_exceeds_source_duration"
            }
        }
        let startCeiling = context.track.duration + (context.track.relaxedDurationMatching ? 15 : 4)
        let endCeiling = context.track.duration + (context.track.relaxedDurationMatching ? 20 : 8)
        if lines.contains(where: { !$0.time.isFinite || $0.time < -1 || $0.time > startCeiling ||
            (checkRichEnds && (!($0.endTime ?? $0.time).isFinite || ($0.endTime ?? $0.time) > endCeiling)) }) { return "timeline_out_of_recording" }
        return recordingRejection(candidate, context: context)
    }

    private static func recordingRejection(_ candidate: LyricsCandidate, context: LyricsSelectionContext) -> String? {
        if let reason = TrackMatcher.identityRejectReason(context.track, title: candidate.sourceTitle, artist: candidate.sourceArtist, album: candidate.sourceAlbum, duration: candidate.sourceDuration) { return reason }
        if candidate.provider != "LRCMux", candidate.sourcePlatform == context.platform,
           let sourceID = candidate.sourceTrackID, let native = catalogNativeID(context),
           normalizedID(sourceID, platform: context.platform) != native { return "exact_id_mismatch" }
        if candidate.provider != "LRCMux", let source = RecordingISRC.normalized(candidate.sourceISRC), let isrc = RecordingISRC.normalized(context.isrc),
           source != isrc { return "isrc_mismatch" }
        guard let duration = candidate.sourceDuration, duration.isFinite, duration > 0 else { return "source_duration_unknown" }
        let browserPadding = context.track.duration - duration
        let live = isExplicitLive(context.track.name) || isExplicitLive(candidate.sourceTitle)
        let maxAllowedDelta: Double
        if context.track.relaxedDurationMatching && live {
            // Browser metadata can add a fixed trailer. Keep a direct candidate
            // in the pool when its own release duration is the shorter audio take.
            maxAllowedDelta = (8...22).contains(browserPadding) ? 22 : 5
        } else {
            maxAllowedDelta = context.track.relaxedDurationMatching ? 22 : 5
        }
        if abs(browserPadding) > maxAllowedDelta { return "duration_risk" }
        return nil
    }

    private static func normalizedID(_ value: String, platform: String?) -> String {
        platform == "spotify" ? value.replacingOccurrences(of: "spotify:track:", with: "") : value
    }

    private static func catalogNativeID(_ context: LyricsSelectionContext) -> String? {
        guard let id = context.nativeTrackID, context.platform != "netease" else { return nil }
        // MediaRemote can identify a Soda playback item with an opaque value outside the catalog namespace.
        if context.platform == "soda", !(15...20).contains(id.utf8.count) || !id.utf8.allSatisfy({ (48...57).contains($0) }) {
            return nil
        }
        return normalizedID(id, platform: context.platform)
    }

    static func isExplicitInstrumental(_ title: String, album: String = "") -> Bool {
        if album.range(of: #"(?i)(?:[（(]\s*minus[\s-]+one\s+versions?\s*[)）]|[\[【]\s*minus[\s-]+one\s+versions?\s*[\]】])\s*$"#,
                       options: .regularExpression) != nil { return true }
        return title.range(of: #"(?i)(?:^|[\s(\[（【–—-])(?:karaoke|off[\s-]+vocal|backing\s+track|instrumental)(?:\s+(?:version|mix|edit))?(?:\s+with\s+(?:(?:background|backing)\s+vocals?|bgv))?(?=\s*(?:$|[)\]）】–—-]))|(?:[\(\[（【]\s*|\s+[-–—]\s+)minus[\s-]+one(?:\s+versions?)?(?=\s*(?:$|[)\]）】]))|(?:伴奏(?:版)?(?:\s*[带帶含](?:有)?和[声聲])?|[纯純]音[乐樂](?:版)?)(?=\s*(?:$|[)\]）】–—-]))"#,
                    options: .regularExpression) != nil
    }

    private static func isExplicitLive(_ title: String) -> Bool {
        title.range(of: #"(?i)(?:[（(\[【]\s*|\s[-–—]\s*)live\b|\blive\s+(?:at|in|from)\b|(?:现场|現場)(?:版|[)\]）】]|$)"#,
                    options: .regularExpression) != nil
    }

    private static func hasConflictingCredit(_ text: String, candidate: LyricsCandidate) -> Bool {
        let fields = text.components(separatedBy: " - ")
        guard fields.count == 2, TrackMatcher.parsedTitle(fields[1]).name == TrackMatcher.parsedTitle(candidate.sourceTitle).name else { return false }
        let credited = TrackMatcher.artistKeys([fields[0]]).group
        let artist = TrackMatcher.artistKeys([candidate.sourceArtist]).group
        return !credited.isEmpty && !artist.isEmpty && credited.isDisjoint(with: artist)
    }

    private static func hasOnlyOpeningLyrics(_ candidate: LyricsCandidate) -> Bool {
        guard let duration = candidate.sourceDuration, duration >= 240 else { return false }
        // A substantial vocal section can legitimately precede a long instrumental outro.
        let openingLimit = min(duration * 0.47, 150)
        guard let end = candidate.document.normalizedLines.last?.time, end < openingLimit else { return false }
        let times = anchors(candidate).values.flatMap { $0 }
        return times.count >= 8 && (times.min() ?? 0) <= duration * 0.08 && (times.max() ?? 0) < openingLimit
    }

    private static func independent(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Bool {
        a.evidence == .timedLyrics && b.evidence == .timedLyrics && a.provider != b.provider &&
            a.sourcePlatform?.isEmpty == false && b.sourcePlatform?.isEmpty == false && a.sourcePlatform != b.sourcePlatform &&
            a.provider != "LRCMux" && b.provider != "LRCMux"
    }

    private static func sameRecordingMetadata(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Bool {
        let at = TrackMatcher.parsedTitle(a.sourceTitle), bt = TrackMatcher.parsedTitle(b.sourceTitle)
        let aa = TrackMatcher.artistKeys([a.sourceArtist] + TrackMatcher.titleCollaborators(in: a.sourceTitle)).group
        let ba = TrackMatcher.artistKeys([b.sourceArtist] + TrackMatcher.titleCollaborators(in: b.sourceTitle)).group
        return !at.name.isEmpty && at.name == bt.name && at.versions == bt.versions && !aa.isEmpty && aa == ba
    }

    private static let instrumentalNotices: Set<String> = [
        "纯音乐请欣赏", "純音樂請欣賞", "纯音乐无歌词", "純音樂無歌詞",
        "本歌曲为纯音乐请欣赏", "本歌曲為純音樂請欣賞",
        "instrumental", "instrumentalonly", "instrumentalnolyric", "instrumentalnolyrics"
    ]

    private static func isInstrumentalNotice(_ value: String) -> Bool {
        let text = value.lowercased().unicodeScalars
            .filter(CharacterSet.alphanumerics.contains).map(String.init).joined()
        return instrumentalNotices.contains(text)
    }

    /// Align matching vocal text; raw first timestamps often refer to credits.
    private static func vocalText(_ line: LyricLine, candidate: LyricsCandidate) -> String? {
        func normalized(_ value: String) -> String {
            let folded = value.folding(options: [.caseInsensitive, .diacriticInsensitive], locale: Locale(identifier: "en_US_POSIX"))
            let hasHan = folded.unicodeScalars.contains { (0x3400...0x9FFF).contains($0.value) || (0x20000...0x323AF).contains($0.value) }
            let canonical: String
            if hasHan {
                // Convert Traditional to Simplified (including 妳→你, 著→着, 為→为) so cross-provider
                // Traditional/Simplified lyrics corroborate each other, while keeping ambiguous
                // Traditional-only pairs (髮/發, 幹/乾) distinct.
                let ambiguous: Set<Character> = ["髮", "發", "幹", "乾"]
                canonical = folded.map { ch -> String in
                    if ambiguous.contains(ch) { return String(ch) }
                    if ch == "妳" { return "你" }
                    let s = String(ch)
                    return s.applyingTransform(StringTransform("Traditional-Simplified"), reverse: false) ?? s
                }.joined()
            } else {
                canonical = folded
            }
            return canonical.unicodeScalars.filter(CharacterSet.alphanumerics.contains).map(String.init).joined()
        }
        let raw = line.text.trimmingCharacters(in: .whitespacesAndNewlines), text = normalized(raw)
        guard !text.isEmpty, !instrumentalNotices.contains(text),
              raw.range(of: #"(?i)^\s*(?:mixed|mastered|recorded|arranged|performed)\s+by\b|^\s*(?:engineer(?:ing)?|mastering|mixing)\s*[:：]"#, options: .regularExpression) == nil,
              text != normalized(candidate.sourceTitle + candidate.sourceArtist),
              text != normalized(candidate.sourceArtist + candidate.sourceTitle),
              !["作词", "作曲", "编曲", "制作", "词", "曲", "监制", "出品", "发行", "统筹", "企划", "文案", "宣传", "版权", "未经许可", "lyrics", "composer", "produced", "written"].contains(where: { text.hasPrefix($0) }) else { return nil }
        if raw.range(of: "[:：]", options: .regularExpression) != nil,
           ["录音", "混音", "母带", "人声", "和声", "弦乐", "音乐录音", "音乐工作", "插画", "吉他", "古典吉他", "贝斯", "鼓", "键盘", "OP", "SP", "op", "sp"].contains(where: { raw.hasPrefix($0) }) { return nil }
        return text
    }
    private static func anchors(_ candidate: LyricsCandidate) -> [String: [Double]] {
        var result: [String: [Double]] = [:]
        for line in candidate.document.normalizedLines {
            guard let text = vocalText(line, candidate: candidate), text.count >= 4 else { continue }
            result[text, default: []].append(line.time)
        }
        return result
    }
    private static func deltas(_ a: LyricsCandidate, _ b: LyricsCandidate) -> [Double] {
        if let shifts = completeBodyBoundaryDeltas(a, b) { return shifts }
        let aa = anchors(a), bb = anchors(b)
        var exact = aa.keys.sorted().flatMap { key -> [Double] in
            guard let av = aa[key], let bv = bb[key] else { return [] }
            if av.count == bv.count {
                return zip(av, bv).map { abs($0 - $1) }
            }
            // Pair each occurrence in the shorter list with its closest unused timestamp in the longer list
            // so a single extra/missing chorus repetition doesn't wipe out all occurrences of that line.
            let shorter = av.count <= bv.count ? av : bv
            var longer = av.count <= bv.count ? bv : av
            var matched: [Double] = []
            for t in shorter {
                if let bestIdx = longer.indices.min(by: { abs(longer[$0] - t) < abs(longer[$1] - t) }) {
                    matched.append(abs(longer[bestIdx] - t))
                    longer.remove(at: bestIdx)
                }
            }
            return matched
        }
        // Providers frequently merge two consecutive short lines into one line (e.g. LRCLIB vs QQ/Kugou).
        // Match unique >=5-char line-start prefixes when exact line equality is sparse.
        let matchedKeys = Set(aa.keys).intersection(bb.keys)
        let unmatchedA = aa.filter { !matchedKeys.contains($0.key) && $0.value.count == 1 && $0.key.count >= 5 }
        let unmatchedB = bb.filter { !matchedKeys.contains($0.key) && $0.value.count == 1 && $0.key.count >= 5 }
        if !unmatchedA.isEmpty && !unmatchedB.isEmpty {
            var usedB = Set<String>()
            for (ka, va) in unmatchedA.sorted(by: { $0.key < $1.key }) {
                let prefixMatches = unmatchedB.filter { kb, _ in
                    !usedB.contains(kb) && (ka.hasPrefix(kb) || kb.hasPrefix(ka))
                }
                if prefixMatches.count == 1, let match = prefixMatches.first {
                    usedB.insert(match.key)
                    exact.append(abs(va[0] - match.value[0]))
                }
            }
        }
        return exact.sorted()
    }
    // Different line breaks are not a different lyric body. Only byte-equivalent
    // normalized complete vocals and shared timed boundaries qualify; no fuzzy text.
    private static func completeBodyBoundaryDeltas(_ a: LyricsCandidate, _ b: LyricsCandidate) -> [Double]? {
        func body(_ candidate: LyricsCandidate) -> (String, [Int: Double]) {
            var text = "", boundaries: [Int: Double] = [:]
            for line in candidate.document.normalizedLines {
                guard let normalized = vocalText(line, candidate: candidate) else { continue }
                boundaries[text.count] = line.time
                text += normalized
            }
            return (text, boundaries)
        }
        let (at, ab) = body(a), (bt, bb) = body(b)
        guard !at.isEmpty, at == bt else { return nil }
        let shared = ab.keys.filter { bb[$0] != nil }.sorted()
        guard shared.count >= min(5, min(ab.count, bb.count)),
              let first = shared.first, let last = shared.last, last - first >= at.count / 2 else { return nil }
        return shared.map { abs(ab[$0]! - bb[$0]!) }.sorted()
    }

    /// Only explicit inline alternatives and local line joins may stand in for a
    /// line. The shorter document still needs ordered, exact vocal text across
    /// most of its span at substantially the same timestamps.
    private static func primaryBodyAgrees(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Bool {
        guard independent(a, b), let ad = a.sourceDuration, let bd = b.sourceDuration, abs(ad - bd) <= 3,
              sameRecordingMetadata(a, b) else { return false }
        func pieces(_ candidate: LyricsCandidate) -> [(time: Double, whole: String, parts: [String])] {
            candidate.document.normalizedLines.compactMap { line in
                guard let whole = vocalText(line, candidate: candidate) else { return nil }
                let raw = line.text.replacingOccurrences(of: #"\s+[|/／｜]+\s+|[\r\n]+"#, with: "\n", options: .regularExpression)
                let parts = raw.contains("\n") ? raw.split(separator: "\n").compactMap {
                    vocalText(LyricLine(time: line.time, text: String($0)), candidate: candidate)
                } : []
                return (line.time, whole, parts)
            }
        }
        let aa = pieces(a), bb = pieces(b)
        let shorter = min(aa.count, bb.count)
        guard shorter >= 5 else { return false }
        typealias Piece = (time: Double, whole: String, parts: [String])
        func options(_ lines: [Piece], _ i: Int) -> [(String, Int)] {
            var result = [(lines[i].whole, 1)] + lines[i].parts.map { ($0, 1) }
            if i + 1 < lines.count, lines[i + 1].time - lines[i].time <= 8 {
                result.append((lines[i].whole + lines[i + 1].whole, 2))
            }
            return result
        }
        var x = 0, y = 0, matchedA = 0, matchedB = 0
        var distinct = Set<String>(), times: [Double] = []
        while x < aa.count && y < bb.count {
            let t = aa[x].time, u = bb[y].time
            if abs(t - u) <= 1.25 {
                let right = options(bb, y)
                if let match = options(aa, x).filter({ item in
                    item.0.count >= 4 && right.contains { $0.0 == item.0 }
                }).max(by: { $0.0.count < $1.0.count }),
                   let peer = right.first(where: { $0.0 == match.0 }) {
                    distinct.insert(match.0)
                    times.append(min(t, u))
                    x += match.1; y += peer.1
                    matchedA += match.1; matchedB += peer.1
                    continue
                }
            }
            if t <= u { x += 1 } else { y += 1 }
        }
        return distinct.count >= 5 && min(matchedA, matchedB) * 10 >= shorter * 7 &&
            (times.last ?? 0) - (times.first ?? 0) >= min(ad, bd) * 0.40
    }

    static func timelinesAgree(_ a: LyricsCandidate, _ b: LyricsCandidate, allowPrimaryBody: Bool = false) -> Bool {
        let shifts = deltas(a, b)
        let required = completeBodyBoundaryDeltas(a, b) == nil ? requiredAnchors(a, b) : min(5, shifts.count)
        guard required > 0, shifts.count >= required else { return allowPrimaryBody && primaryBodyAgrees(a, b) }
        return shifts[shifts.count / 2] <= 1 && shifts.filter { $0 > 2 }.count * 5 <= shifts.count
    }
    static func timelinesConflict(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Bool {
        disagreement(a, b) != nil
    }
    private static func disagreement(_ a: LyricsCandidate, _ b: LyricsCandidate) -> String? {
        let shifts = deltas(a, b)
        // Disjoint or insufficiently comparable bodies are ambiguity, not agreement.
        let required = completeBodyBoundaryDeltas(a, b) == nil ? requiredAnchors(a, b) : min(5, shifts.count)
        guard required > 0, shifts.count >= required else { return "content_ambiguity" }
        if shifts[shifts.count / 2] > 3 || shifts.filter({ $0 > 3 }).count * 2 > shifts.count { return "timeline_conflict" }
        // A partial timeline may share its intro but truncate the rest of the recording.
        let al = a.document.normalizedLines.filter { vocalText($0, candidate: a) != nil }
        let bl = b.document.normalizedLines.filter { vocalText($0, candidate: b) != nil }
        if abs((al.last?.time ?? 0) - (bl.last?.time ?? 0)) > 20 && Double(min(al.count, bl.count)) / Double(max(al.count, bl.count)) < 0.65 { return "timeline_conflict" }
        return nil
    }
    private static func requiredAnchors(_ a: LyricsCandidate, _ b: LyricsCandidate) -> Int {
        let shorter = min(anchors(a).values.reduce(0) { $0 + $1.count }, anchors(b).values.reduce(0) { $0 + $1.count })
        return max(min(5, shorter), Int(ceil(Double(shorter) * 0.35)))
    }
    private static func fidelityRank(_ document: TimedLyricDocument) -> Int {
        switch document.timingFidelity {
        case .word: return 0
        case .lineWithEnd: return 1
        case .lineStartOnly, .estimated:
            // A malformed row must not erase the genuine timing retained by other rows.
            if document.lines.contains(where: { line in
                line.timingFidelity == .word || (line.endTime != nil && !line.endTimeIsEstimated)
            }) { return 2 }
            return document.timingFidelity == .lineStartOnly ? 3 : 4
        }
    }

    private static func isHighConfidenceSodaWordTiming(_ candidate: LyricsCandidate) -> Bool {
        candidate.provider == "Soda" && candidate.sourcePlatform == "soda" && candidate.evidence == .timedLyrics &&
            candidate.document.timingFidelity == .word && (candidate.matcherScore ?? 0) >= 96
    }

    private static func improvesPresentation(_ incoming: TimedLyricDocument, over current: TimedLyricDocument) -> Bool {
        let rank = fidelityRank(incoming), currentRank = fidelityRank(current)
        return rank < currentRank || (rank == currentRank &&
            incoming.lines.filter { $0.translation != nil }.count > current.lines.filter { $0.translation != nil }.count)
    }

    private static func sourceOrder(_ provider: String) -> Int {
        ["NetEaseExactID (Preview)", "AMLL", "LRCLIB", "NetEase", "LRCMux", "QQ", "Kugou", "Soda"].firstIndex(of: provider) ?? 100
    }
}
