import AppKit
import LyricsCore

/// Measures the same font and prefixes used to draw the lyric. Token count is not pixel width.
@MainActor
enum LyricHighlightLayout {
    /// A static fully lit line starts at its first glyph, independent of color progress.
    static func verticalStart(glyphCount: Int, rows: Int, progress: CGFloat, staticText: Bool) -> Int {
        guard !staticText, glyphCount > rows * 2 else { return 0 }
        return min(glyphCount - rows * 2, Int(CGFloat(glyphCount - rows * 2) * min(max(progress, 0), 1)))
    }

    static func progress(_ highlight: LyricHighlight, text: String, font: NSFont, prefix: String = "") -> CGFloat {
        let display = prefix + text
        let total = (display as NSString).size(withAttributes: [.font: font]).width
        guard total > 0 else { return 0 }
        let before = ((prefix + highlight.prefixBefore) as NSString).size(withAttributes: [.font: font]).width
        let through = ((prefix + highlight.prefixThrough) as NSString).size(withAttributes: [.font: font]).width
        return max(0, min(1, (before + max(0, through - before) * highlight.fraction) / total))
    }

    /// Returns the cumulative sweep progress using the actual laid-out glyph widths.
    /// This keeps mixed scripts, punctuation, spaces, and wrapped fragments at the
    /// same visual speed as the text that is drawn on screen.
    static func laidOutProgress(_ highlight: LyricHighlight, text: String, font: NSFont, width: CGFloat) -> CGFloat {
        let style = NSMutableParagraphStyle()
        style.alignment = .center
        style.lineBreakMode = .byWordWrapping
        let storage = NSTextStorage(string: text, attributes: [.font: font, .paragraphStyle: style])
        let manager = NSLayoutManager()
        let container = NSTextContainer(size: NSSize(width: max(20, width), height: .greatestFiniteMagnitude))
        container.lineFragmentPadding = 0
        manager.addTextContainer(container)
        storage.addLayoutManager(manager)
        manager.ensureLayout(for: container)

        let glyphRange = manager.glyphRange(for: container)
        guard glyphRange.length > 0 else { return 0 }
        let beforeCount = min((highlight.prefixBefore as NSString).length, storage.length)
        let throughCount = min(max(beforeCount, (highlight.prefixThrough as NSString).length), storage.length)
        let before = manager.glyphRange(forCharacterRange: NSRange(location: 0, length: beforeCount), actualCharacterRange: nil)
        let through = manager.glyphRange(forCharacterRange: NSRange(location: 0, length: throughCount), actualCharacterRange: nil)

        var totalWidth: CGFloat = 0
        var completedWidth: CGFloat = 0
        var activeWidth: CGFloat = 0
        manager.enumerateLineFragments(forGlyphRange: glyphRange) { _, usedRect, _, fragmentRange, _ in
            let lineWidth = max(0, usedRect.width)
            totalWidth += lineWidth
            let fragmentStart = fragmentRange.location
            let fragmentEnd = NSMaxRange(fragmentRange)
            let completedEnd = min(fragmentEnd, NSMaxRange(before))
            if completedEnd > fragmentStart {
                let range = NSRange(location: fragmentStart, length: completedEnd - fragmentStart)
                completedWidth += max(0, manager.boundingRect(forGlyphRange: range, in: container).width)
            }
            let activeStart = max(fragmentStart, NSMaxRange(before))
            let activeEnd = min(fragmentEnd, NSMaxRange(through))
            if activeEnd > activeStart {
                let range = NSRange(location: activeStart, length: activeEnd - activeStart)
                activeWidth += max(0, manager.boundingRect(forGlyphRange: range, in: container).width)
            }
        }
        guard totalWidth > 0 else { return 0 }
        let fraction = highlight.fraction.isFinite ? max(0, min(1, highlight.fraction)) : 0
        let value = (completedWidth + activeWidth * fraction) / totalWidth
        return max(0, min(1, value))
    }

    static func smoothedProgress(displayed: CGFloat, previousTarget: CGFloat, target: CGFloat,
                                 isActive: Bool, immediately: Bool, reduceMotion: Bool) -> CGFloat {
        let safeTarget = target.isFinite ? min(1, max(0, target)) : 0
        guard !immediately, !reduceMotion, isActive,
              safeTarget + 0.0005 >= previousTarget else { return safeTarget }
        let largeStep = safeTarget - previousTarget > 0.035 || safeTarget - displayed > 0.035
        guard largeStep else { return safeTarget }
        let error = safeTarget - displayed
        return abs(error) < 0.002 ? safeTarget : displayed + error * 0.34
    }

    static func shouldRedrawSweep(displayed: CGFloat, lastDrawn: CGFloat, target: CGFloat) -> Bool {
        lastDrawn < 0
            || abs(displayed - lastDrawn) > 0.0005
            || abs(target - displayed) > 0.0005
            || ((displayed == 0 || displayed == 1) && lastDrawn != displayed)
    }

    /// Wrapped lyrics need a path through glyphs rather than a sweep across both rows at once.
    static func clipRects(_ highlight: LyricHighlight, text: String, font: NSFont, rect: NSRect) -> [NSRect] {
        let storage = NSTextStorage(string: text, attributes: [.font: font])
        let manager = NSLayoutManager()
        let container = NSTextContainer(containerSize: rect.size)
        container.lineFragmentPadding = 0
        storage.addLayoutManager(manager)
        manager.addTextContainer(container)
        manager.ensureLayout(for: container)
        let beforeCount = (highlight.prefixBefore as NSString).length
        let throughCount = (highlight.prefixThrough as NSString).length
        let completed = manager.glyphRange(forCharacterRange: NSRange(location: 0, length: beforeCount), actualCharacterRange: nil)
        let active = manager.glyphRange(forCharacterRange: NSRange(location: beforeCount, length: throughCount - beforeCount), actualCharacterRange: nil)
        func rectangles(_ range: NSRange) -> [NSRect] {
            guard range.length > 0 else { return [] }
            var result: [NSRect] = []
            manager.enumerateEnclosingRects(forGlyphRange: range, withinSelectedGlyphRange: NSRange(location: NSNotFound, length: 0), in: container) { bounds, _ in result.append(bounds) }
            return result
        }
        var result = rectangles(completed)
        let activeRects = rectangles(active)
        var remaining = activeRects.reduce(CGFloat(0)) { $0 + $1.width } * highlight.fraction
        for bounds in activeRects where remaining > 0 {
            var part = bounds
            part.size.width = min(part.width, remaining)
            result.append(part)
            remaining -= part.width
        }
        return result.map { NSRect(x: rect.minX + $0.minX, y: rect.maxY - $0.maxY, width: $0.width, height: $0.height) }
    }
}
