import AppKit
import LyricsCore

@MainActor
final class FeedbackWindowController: NSWindowController, NSTextViewDelegate, NSWindowDelegate {
    private let language: AppLanguage
    private let appVersion: String
    private let diagnostics: String
    private let message = NSTextView()
    private let count = NSTextField(labelWithString: "0 / 800")
    private let contact = NSTextField()
    private let status = NSTextField(wrappingLabelWithString: "")
    private let category = NSSegmentedControl()
    private let includeInfo = NSButton()
    private let submit = NSButton()
    private var submission: Task<Void, Never>?

    init(appVersion: String, diagnostics: String) {
        self.language = AppPreferences.language
        self.appVersion = appVersion
        self.diagnostics = diagnostics
        let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 460, height: 440),
                              styleMask: [.titled, .closable], backing: .buffered, defer: false)
        super.init(window: window)
        window.delegate = self
        window.title = text("Send Feedback")
        buildContent(in: window)
        window.center()
    }

    required init?(coder: NSCoder) { nil }

    private func text(_ key: String) -> String { L10n.text(key, language: language) }

    private func buildContent(in window: NSWindow) {
        let surface = AppearanceSurfaceView()
        surface.wantsLayer = true
        surface.surfaceColor = AppearanceSurfaceColors.windowBackground
        let body = NSStackView()
        body.orientation = .vertical
        body.alignment = .leading
        body.spacing = 12
        body.translatesAutoresizingMaskIntoConstraints = false
        surface.addSubview(body)
        window.contentView = surface

        let title = NSTextField(labelWithString: text("Send Feedback"))
        title.font = .systemFont(ofSize: 22, weight: .semibold)
        let intro = NSTextField(wrappingLabelWithString: text("Independently built and still improving — bugs happen. Bug reports, lyrics fixes, and feature ideas are very welcome."))
        intro.textColor = .secondaryLabelColor

        category.segmentCount = FeedbackCategory.allCases.count
        category.segmentDistribution = .fillEqually
        category.trackingMode = .selectOne
        for (index, key) in ["Issue / Idea", "Missing Lyrics", "Wrong Lyrics", "Praise"].enumerated() {
            category.setLabel(text(key), forSegment: index)
        }
        category.selectedSegment = 0

        let scroll = NSScrollView()
        scroll.borderType = .bezelBorder
        scroll.hasVerticalScroller = true
        message.isRichText = false
        message.font = .systemFont(ofSize: 13)
        message.textColor = .labelColor
        message.insertionPointColor = .labelColor
        message.backgroundColor = .textBackgroundColor
        message.isVerticallyResizable = true
        message.autoresizingMask = [.width]
        message.textContainer?.widthTracksTextView = true
        message.textContainerInset = NSSize(width: 5, height: 5)
        message.delegate = self
        message.setAccessibilityLabel(text("Feedback description"))
        scroll.documentView = message

        count.alignment = .right
        count.font = .monospacedDigitSystemFont(ofSize: 11, weight: .regular)
        count.textColor = .secondaryLabelColor
        contact.placeholderString = text("Contact (optional, email or QQ)")
        contact.setAccessibilityLabel(contact.placeholderString)
        includeInfo.setButtonType(.switch)
        includeInfo.title = text("Include version and player info (helps us troubleshoot)")
        includeInfo.state = .on
        includeInfo.toolTip = diagnostics

        let copy = NSButton(title: text("Copy QQ group 1137981671"), target: self, action: #selector(copyGroup))
        let cancel = NSButton(title: text("Cancel"), target: self, action: #selector(cancelFeedback))
        cancel.keyEquivalent = "\u{1b}"
        submit.title = text("Submit Feedback")
        submit.target = self
        submit.action = #selector(sendFeedback)
        submit.bezelStyle = .rounded
        submit.bezelColor = AppearanceSurfaceColors.accent

        let actions = NSStackView(views: [copy, NSView(), cancel, submit])
        actions.spacing = 8
        status.textColor = .secondaryLabelColor
        for row in [title, intro, category, scroll, count, contact, includeInfo, status, actions] {
            body.addArrangedSubview(row)
            row.widthAnchor.constraint(equalTo: body.widthAnchor).isActive = true
        }
        body.setCustomSpacing(4, after: scroll)
        NSLayoutConstraint.activate([
            body.leadingAnchor.constraint(equalTo: surface.leadingAnchor, constant: 22),
            body.trailingAnchor.constraint(equalTo: surface.trailingAnchor, constant: -22),
            body.topAnchor.constraint(equalTo: surface.topAnchor, constant: 20),
            body.bottomAnchor.constraint(equalTo: surface.bottomAnchor, constant: -20),
            scroll.heightAnchor.constraint(greaterThanOrEqualToConstant: 100),
            status.heightAnchor.constraint(greaterThanOrEqualToConstant: 20),
        ])
        window.initialFirstResponder = message
    }

    func textDidChange(_ notification: Notification) {
        if message.string.count > 800 && !message.hasMarkedText() {
            message.string = String(message.string.prefix(800))
        }
        count.stringValue = "\(message.string.count) / 800"
    }

    func windowWillClose(_ notification: Notification) {
        submission?.cancel()
    }

    @objc private func cancelFeedback() { close() }

    @objc private func copyGroup() {
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString("1137981671", forType: .string)
        status.stringValue = text("QQ group number copied.")
    }

    @objc private func sendFeedback() {
        guard submission == nil else { return }
        let description = String(message.string.prefix(800)).trimmingCharacters(in: .whitespacesAndNewlines)
        guard !description.isEmpty else {
            status.stringValue = text("Enter a description before submitting.")
            window?.makeFirstResponder(message)
            return
        }
        let request = FeedbackSubmission.makeRequest(
            description: description, contact: contact.stringValue,
            category: FeedbackCategory.allCases[category.selectedSegment], languageCode: language.rawValue,
            appVersion: appVersion, diagnostics: includeInfo.state == .on ? diagnostics : ""
        )
        submit.isEnabled = false
        status.stringValue = text("Sending…")
        submission = Task { [weak self] in
            do {
                let (_, response) = try await URLSession.shared.data(for: request)
                try Task.checkCancellation()
                guard let response = response as? HTTPURLResponse else { throw URLError(.badServerResponse) }
                if response.statusCode == 429 {
                    guard let self else { return }
                    status.stringValue = text("Too many submissions. Please wait a few minutes and try again.")
                    submit.isEnabled = true
                    submission = nil
                    return
                }
                guard (200..<300).contains(response.statusCode) else {
                    throw URLError(.badServerResponse)
                }
                self?.status.stringValue = self?.text("Thanks! We received your feedback.") ?? ""
                try await Task.sleep(for: .milliseconds(1200))
                self?.close()
            } catch {
                guard !Task.isCancelled, let self else { return }
                status.stringValue = text("Couldn’t send feedback. Try again or join our QQ group.")
                submit.isEnabled = true
                submission = nil
            }
        }
    }
}


@MainActor
final class FeedbackCapsuleButton: NSButton {
    var onHover: ((Bool) -> Void)?
    private var hoverArea: NSTrackingArea?

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        if let hoverArea { removeTrackingArea(hoverArea) }
        let area = NSTrackingArea(rect: .zero, options: [.activeInKeyWindow, .mouseEnteredAndExited, .inVisibleRect], owner: self)
        addTrackingArea(area)
        hoverArea = area
    }

    override func mouseEntered(with event: NSEvent) { onHover?(true) }
    override func mouseExited(with event: NSEvent) { onHover?(false) }

    override func highlight(_ flag: Bool) {
        super.highlight(flag)
        alphaValue = flag ? 0.65 : 1
    }
}
