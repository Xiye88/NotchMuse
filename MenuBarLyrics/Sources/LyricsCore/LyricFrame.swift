import Foundation

/// The immutable display snapshot shared by every lyrics renderer.
/// It deliberately keeps source timing fidelity visible so line-level LRC can
/// never be rendered as synthetic word timing.
public struct LyricFrame: Equatable, Sendable {
    public let activeLineIndex: Int?
    public let moment: LyricMoment?
    public let isWordTimed: Bool
    public let sustainedNoteIntensity: CGFloat
    public let interludeProgress: CGFloat?
    public let playbackTime: TimeInterval
    public let reading: String?
    public let voiceRole: String?

    public init(activeLineIndex: Int? = nil, moment: LyricMoment? = nil,
                isWordTimed: Bool = false, sustainedNoteIntensity: CGFloat = 0,
                interludeProgress: CGFloat? = nil, playbackTime: TimeInterval = 0,
                reading: String? = nil, voiceRole: String? = nil) {
        self.activeLineIndex = activeLineIndex
        self.moment = moment
        self.isWordTimed = isWordTimed
        self.sustainedNoteIntensity = min(1, max(0, sustainedNoteIntensity))
        self.interludeProgress = interludeProgress.map { min(1, max(0, $0)) }
        self.playbackTime = playbackTime
        self.reading = reading
        self.voiceRole = voiceRole
    }
}

