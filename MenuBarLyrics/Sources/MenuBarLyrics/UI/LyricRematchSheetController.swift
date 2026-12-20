import AppKit
import LyricsCore
import UniformTypeIdentifiers

struct ManualLyricsPreview {
    let candidate: ManualLyricCandidate
    let document: TimedLyricDocument
    let lines: [LyricLine]
    var offset: TimeInterval
}

@MainActor
private final class RematchRowView: NSTableRowView {
    override var interiorBackgroundStyle: NSView.BackgroundStyle { .normal }

    override func drawSelection(in dirtyRect: NSRect) {
        let path = NSBezierPath(roundedRect: bounds.insetBy(dx: 5, dy: 1), xRadius: 10, yRadius: 10)
        AppearanceSurfaceColors.accentSoft.setFill()
        path.fill()
        AppearanceSurfaceColors.accentBorder.setStroke()
        path.stroke()
    }
}

@MainActor
final class LyricRematchSheetController: NSWindowController, NSWindowDelegate, NSTableViewDataSource, NSTableViewDelegate {
    private let lyricsClient: LyricsClient
    private let targetTrack: SpotifyTrack
    private let targetRecordingKey: String
    private let existing: ManualLyricOverride?
    private let onPreview: (ManualLyricsPreview?) -> Void
    private let onCommit: (ManualLyricOverride?) async throws -> Void
    private var results = ManualLyricsSearchReport()
    private var selection: ManualLyricsPreview?
    private var isPreviewing = false
    private var searchTask: Task<Void, Never>?
    private var previewTask: Task<Void, Never>?
    private var commitTask: Task<Void, Never>?
    private let zh = AppPreferences.language == .simplifiedChinese
    var currentRecordingKey: String? {
        didSet {
            if currentRecordingKey != targetRecordingKey {
                window?.attachedSheet?.cancelOperation(nil)
                close()
            }
        }
    }

    private let titleField = NSTextField()
    private let artistField = NSTextField()
    private let statusLabel = NSTextField(labelWithString: "")
    private let tableView = NSTableView()
    private let previewScroll = NSTextView.scrollableTextView()
    private var previewText: NSTextView { previewScroll.documentView as! NSTextView }
    private let spinner = NSProgressIndicator()
    private let offsetLabel = NSTextField(labelWithString: "0.0s")
    private var offsetButtons: [NSButton] = []
    private let shareButton = NSButton(checkboxWithTitle: "", target: nil, action: nil)
    private var userClearedShare = false
    private let isrc: String?
    private let automaticSources: [String]
    private let applyButton = NSButton()
    private let restoreButton = NSButton()

    init(lyricsClient: LyricsClient, track: SpotifyTrack, recordingKey: String, isrc: String?,
         existing: ManualLyricOverride?, automatic: ManualLyricCandidate?, rejected: [ManualLyricCandidate],
         onPreview: @escaping (ManualLyricsPreview?) -> Void,
         onCommit: @escaping (ManualLyricOverride?) async throws -> Void) {
        self.lyricsClient = lyricsClient
        self.isrc = isrc
        automaticSources = (rejected + [automatic].compactMap { $0 }).map(\.provider)
        targetTrack = track
        targetRecordingKey = recordingKey
        currentRecordingKey = recordingKey
        self.existing = existing
        self.onPreview = onPreview
        self.onCommit = onCommit
        let current = existing?.candidate ?? automatic
        if let current { results.append([current]) }
        results.append(rejected)
        let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 740, height: 540),
                              styleMask: [.titled, .closable], backing: .buffered, defer: false)
        window.title = zh ? "修正歌词" : "Rematch Lyrics"
        window.isReleasedWhenClosed = false
        super.init(window: window)
        window.delegate = self
        buildUI()
        tableView.reloadData()
        if current != nil { selectFirst() }
    }

    required init?(coder: NSCoder) { nil }

    override func showWindow(_ sender: Any?) {
        window?.center()
        super.showWindow(sender)
        NSApp.activate(ignoringOtherApps: true)
        startSearch()
    }

    func windowWillClose(_ notification: Notification) {
        searchTask?.cancel()
        previewTask?.cancel()
        commitTask?.cancel()
        stopPreview()
    }

    private func surface(_ color: NSColor, radius: CGFloat) -> AppearanceSurfaceView {
        let view = AppearanceSurfaceView()
        view.wantsLayer = true
        view.surfaceColor = color
        view.layer?.cornerRadius = radius
        view.layer?.cornerCurve = .continuous
        view.layer?.borderWidth = 0.5
        view.translatesAutoresizingMaskIntoConstraints = false
        return view
    }

    private func pill(_ label: NSTextField, accent: Bool, height: CGFloat = 18) -> NSView {
        let view = surface(accent ? AppearanceSurfaceColors.accentSoft : AppearanceSurfaceColors.hairline, radius: height / 2)
        view.surfaceBorderColor = accent ? AppearanceSurfaceColors.accentBorder : .clear
        label.textColor = accent ? AppearanceSurfaceColors.accent : .secondaryLabelColor
        label.alignment = .center
        label.translatesAutoresizingMaskIntoConstraints = false
        view.addSubview(label)
        NSLayoutConstraint.activate([
            view.heightAnchor.constraint(equalToConstant: height),
            label.centerYAnchor.constraint(equalTo: view.centerYAnchor),
            label.leadingAnchor.constraint(equalTo: view.leadingAnchor, constant: 7),
            label.trailingAnchor.constraint(equalTo: view.trailingAnchor, constant: -7)
        ])
        return view
    }

    private func card(_ scroll: NSScrollView) -> NSView {
        let view = surface(AppearanceSurfaceColors.card, radius: 14)
        scroll.borderType = .noBorder
        scroll.drawsBackground = false
        scroll.hasVerticalScroller = true
        scroll.hasHorizontalScroller = false
        scroll.translatesAutoresizingMaskIntoConstraints = false
        view.addSubview(scroll)
        NSLayoutConstraint.activate([
            scroll.topAnchor.constraint(equalTo: view.topAnchor, constant: 6),
            scroll.bottomAnchor.constraint(equalTo: view.bottomAnchor, constant: -6),
            scroll.leadingAnchor.constraint(equalTo: view.leadingAnchor, constant: 2),
            scroll.trailingAnchor.constraint(equalTo: view.trailingAnchor, constant: -2)
        ])
        return view
    }

    private func row(_ views: [NSView], spacing: CGFloat = 8) -> NSStackView {
        let stack = NSStackView(views: views)
        stack.orientation = .horizontal
        stack.alignment = .centerY
        stack.spacing = spacing
        stack.translatesAutoresizingMaskIntoConstraints = false
        return stack
    }

    private func buildUI() {
        let content = surface(AppearanceSurfaceColors.windowBackground, radius: 0)
        content.translatesAutoresizingMaskIntoConstraints = true
        content.layer?.borderWidth = 0
        window?.contentView = content
        titleField.stringValue = targetTrack.name
        artistField.stringValue = targetTrack.artist
        titleField.placeholderString = zh ? "歌名" : "Title"
        artistField.placeholderString = zh ? "歌手" : "Artist"
        for field in [titleField, artistField] {
            field.bezelStyle = .roundedBezel
            field.font = .systemFont(ofSize: 13)
            field.target = self
            field.action = #selector(search)
            field.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
        }
        let searchButton = NSButton(title: zh ? "搜索" : "Search", target: self, action: #selector(search))
        let retry = NSButton(title: zh ? "自动重试" : "Auto Retry", target: self, action: #selector(restoreAutomatic))
        retry.isHidden = existing != nil
        let fields = row([titleField, artistField, searchButton, retry])
        statusLabel.font = .systemFont(ofSize: 11)
        statusLabel.textColor = .secondaryLabelColor
        statusLabel.lineBreakMode = .byTruncatingTail
        statusLabel.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
        spinner.style = .spinning
        spinner.controlSize = .small
        spinner.isDisplayedWhenStopped = false
        let status = row([statusLabel, spinner, NSView()], spacing: 6)

        let column = NSTableColumn(identifier: NSUserInterfaceItemIdentifier("candidate"))
        column.resizingMask = .autoresizingMask
        column.width = 366
        tableView.addTableColumn(column)
        tableView.style = .plain
        tableView.columnAutoresizingStyle = .uniformColumnAutoresizingStyle
        tableView.headerView = nil
        tableView.backgroundColor = .clear
        tableView.delegate = self
        tableView.dataSource = self
        tableView.rowHeight = 78
        tableView.intercellSpacing = NSSize(width: 0, height: 2)
        let list = NSScrollView()
        list.documentView = tableView
        let candidates = card(list)
        previewText.isEditable = false
        previewText.isSelectable = true
        previewText.drawsBackground = false
        previewText.font = .systemFont(ofSize: 13)
        previewText.textColor = .labelColor
        previewText.textContainerInset = NSSize(width: 12, height: 9)
        previewText.string = zh ? "选择候选歌词以预览" : "Select a result to preview lyrics"
        let preview = card(previewScroll)
        let body = row([candidates, preview], spacing: 12)

        let offsetTitle = NSTextField(labelWithString: zh ? "单曲偏移" : "Track offset")
        offsetTitle.font = .systemFont(ofSize: 12, weight: .medium)
        offsetLabel.font = .monospacedDigitSystemFont(ofSize: 12, weight: .semibold)
        let value = pill(offsetLabel, accent: true, height: 26)
        offsetButtons = [(-5, "-0.5s"), (-1, "-0.1s"), (1, "+0.1s"), (5, "+0.5s"), (0, zh ? "重置偏移" : "Reset offset")].map { step, title in
            let button = NSButton(title: title, target: self, action: #selector(offsetClicked(_:)))
            button.tag = step
            return button
        }
        let offsets = row([offsetTitle, NSView(), offsetButtons[0], offsetButtons[1], value,
                           offsetButtons[2], offsetButtons[3], NSView(), offsetButtons[4]])
        let importButton = NSButton(title: zh ? "导入 LRC…" : "Import LRC…", target: self, action: #selector(importLRC))
        restoreButton.title = zh ? "恢复自动匹配" : "Restore Automatic"
        restoreButton.target = self
        restoreButton.action = #selector(restoreAutomatic)
        applyButton.title = zh ? "应用所选歌词" : "Apply Selected Lyrics"
        applyButton.target = self
        applyButton.action = #selector(applySelected)
        applyButton.bezelStyle = .rounded
        applyButton.bezelColor = AppearanceSurfaceColors.accent
        applyButton.font = .systemFont(ofSize: 13, weight: .semibold)
        let cancel = NSButton(title: zh ? "取消" : "Cancel", target: self, action: #selector(cancel))
        cancel.keyEquivalent = "\u{1b}"
        shareButton.title = zh ? "分享本次修正，帮助改进歌词匹配" : "Share this fix to improve lyrics matching"
        shareButton.state = .on
        shareButton.target = self
        shareButton.action = #selector(shareClicked)
        shareButton.toolTip = zh
            ? "仅上传歌曲元数据和所选来源 ID，不上传歌词正文、音频、个人路径或时间偏移。"
            : "Only song metadata and the chosen source ID are shared. Lyrics, audio, personal paths and timing offsets stay private."
        let sharing = row([shareButton, NSView()])
        let actions = row([importButton, restoreButton, NSView(), cancel, applyButton])
        let separator = NSBox()
        separator.boxType = .separator
        separator.translatesAutoresizingMaskIntoConstraints = false
        for view in [fields, status, body, offsets, separator, sharing, actions] {
            content.addSubview(view)
            view.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 20).isActive = true
            view.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -20).isActive = true
        }
        NSLayoutConstraint.activate([
            fields.topAnchor.constraint(equalTo: content.topAnchor, constant: 16),
            titleField.widthAnchor.constraint(equalTo: artistField.widthAnchor, multiplier: 1.32),
            status.topAnchor.constraint(equalTo: fields.bottomAnchor, constant: 8),
            status.heightAnchor.constraint(equalToConstant: 16),
            body.topAnchor.constraint(equalTo: status.bottomAnchor, constant: 10),
            candidates.widthAnchor.constraint(equalToConstant: 370),
            candidates.heightAnchor.constraint(equalTo: body.heightAnchor),
            preview.heightAnchor.constraint(equalTo: body.heightAnchor),
            body.bottomAnchor.constraint(equalTo: offsets.topAnchor, constant: -15),
            value.widthAnchor.constraint(equalToConstant: 108),
            offsets.bottomAnchor.constraint(equalTo: separator.topAnchor, constant: -14),
            separator.bottomAnchor.constraint(equalTo: sharing.topAnchor, constant: -10),
            sharing.bottomAnchor.constraint(equalTo: actions.topAnchor, constant: -8),
            actions.bottomAnchor.constraint(equalTo: content.bottomAnchor, constant: -17)
        ])
        refreshControls()
    }

    func numberOfRows(in tableView: NSTableView) -> Int { results.candidates.count }

    func tableView(_ tableView: NSTableView, rowViewForRow row: Int) -> NSTableRowView? {
        RematchRowView()
    }

    func tableView(_ tableView: NSTableView, viewFor tableColumn: NSTableColumn?, row index: Int) -> NSView? {
        let candidate = results.candidates[index]
        let cell = NSTableCellView()
        let title = NSTextField(labelWithString: candidate.title)
        title.font = .systemFont(ofSize: 13, weight: .semibold)
        let detail = NSTextField(labelWithString: [candidate.artist, candidate.album ?? ""].filter { !$0.isEmpty }.joined(separator: " · "))
        detail.font = .systemFont(ofSize: 11)
        detail.textColor = .secondaryLabelColor
        for label in [title, detail] {
            label.maximumNumberOfLines = 1
            label.lineBreakMode = .byTruncatingTail
            label.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
            label.toolTip = label.stringValue
            label.translatesAutoresizingMaskIntoConstraints = false
        }
        let duration = NSTextField(labelWithString: "–:––")
        if let time = candidate.duration, time.isFinite, time > 0 {
            let seconds = Int(time.rounded())
            duration.stringValue = String(format: "%d:%02d", seconds / 60, seconds % 60)
        }
        duration.font = .monospacedDigitSystemFont(ofSize: 11, weight: .medium)
        duration.textColor = .secondaryLabelColor
        duration.translatesAutoresizingMaskIntoConstraints = false
        let provider = NSTextField(labelWithString: ManualLyricsProviderPresentation.displayName(
            candidate.provider, manual: candidate.provider == existing?.provider && candidate.providerID == existing?.providerID))
        let precision = NSTextField(labelWithString: ManualLyricsProviderPresentation.precisionName(candidate.precision))
        for label in [provider, precision] { label.font = .systemFont(ofSize: 10, weight: .medium) }
        let badges = row([pill(provider, accent: true), pill(precision, accent: false)], spacing: 5)
        for view in [title, detail, duration, badges] { cell.addSubview(view) }
        NSLayoutConstraint.activate([
            title.topAnchor.constraint(equalTo: cell.topAnchor, constant: 9),
            title.leadingAnchor.constraint(equalTo: cell.leadingAnchor, constant: 16),
            title.trailingAnchor.constraint(equalTo: duration.leadingAnchor, constant: -10),
            duration.trailingAnchor.constraint(equalTo: cell.trailingAnchor, constant: -16),
            duration.centerYAnchor.constraint(equalTo: title.centerYAnchor),
            detail.topAnchor.constraint(equalTo: title.bottomAnchor, constant: 3),
            detail.leadingAnchor.constraint(equalTo: title.leadingAnchor),
            detail.trailingAnchor.constraint(equalTo: duration.trailingAnchor),
            badges.leadingAnchor.constraint(equalTo: title.leadingAnchor),
            badges.bottomAnchor.constraint(equalTo: cell.bottomAnchor, constant: -9)
        ])
        return cell
    }

    @objc private func search() {
        guard commitTask == nil else { return }
        clearSelection()
        tableView.deselectAll(nil)
        results = ManualLyricsSearchReport()
        tableView.reloadData()
        startSearch()
    }

    private func startSearch() {
        searchTask?.cancel()
        spinner.startAnimation(nil)
        statusLabel.stringValue = zh ? "搜索中…" : "Searching…"
        let title = titleField.stringValue, artist = artistField.stringValue
        searchTask = Task { [weak self, lyricsClient, targetTrack] in
            let report = await lyricsClient.searchManualCandidates(title: title, artist: artist, track: targetTrack) { [weak self] partial in
                guard let self, !Task.isCancelled, self.currentRecordingKey == self.targetRecordingKey else { return }
                let count = self.results.candidates.count
                self.results.append(partial.candidates)
                let added = count..<self.results.candidates.count
                if !added.isEmpty { self.tableView.insertRows(at: IndexSet(integersIn: added), withAnimation: []) }
            }
            guard let self, !Task.isCancelled, self.currentRecordingKey == self.targetRecordingKey else { return }
            self.spinner.stopAnimation(nil)
            let names = report.statuses.filter { $0.value == .success }.keys.sorted()
                .map { ManualLyricsProviderPresentation.displayName($0) }.joined(separator: self.zh ? "、" : ", ")
            let count = self.results.candidates.count
            let summary = self.zh ? "\(count) 个候选" : "\(count) results"
            self.statusLabel.stringValue = names.isEmpty ? summary : "\(summary) · \(names)"
        }
    }

    private func stopPreview() {
        if isPreviewing {
            isPreviewing = false
            onPreview(nil)
        }
    }

    private func clearSelection() {
        previewTask?.cancel()
        stopPreview()
        selection = nil
        previewText.string = ""
        refreshControls()
    }

    private func selectFirst() {
        tableView.selectRowIndexes(IndexSet(integer: 0), byExtendingSelection: false)
        tableView.scrollRowToVisible(0)
    }

    func tableViewSelectionDidChange(_ notification: Notification) {
        clearSelection()
        let index = tableView.selectedRow
        guard results.candidates.indices.contains(index) else { return }
        var candidate = results.candidates[index]
        previewText.string = zh ? "加载歌词中…" : "Loading lyrics…"
        previewTask = Task { [weak self, lyricsClient] in
            do {
                let document = try await lyricsClient.loadManualCandidateLines(candidate)
                guard let self, !Task.isCancelled, currentRecordingKey == targetRecordingKey,
                      tableView.selectedRow == index else { return }
                guard !document.lines.isEmpty else { throw ManualLyricsError.empty }
                if candidate.precision != .plain { candidate.precision = .timed(document) }
                results.candidates[index] = candidate
                tableView.reloadData(forRowIndexes: IndexSet(integer: index), columnIndexes: IndexSet(integer: 0))
                let offset = existing?.offset(for: candidate, document: document) ?? 0
                selection = ManualLyricsPreview(candidate: candidate, document: document, lines: document.normalizedLines, offset: offset)
                previewText.string = document.lines.map(\.text).joined(separator: "\n")
                previewText.scrollToBeginningOfDocument(nil)
                refreshControls()
            } catch {
                guard let self, !Task.isCancelled, currentRecordingKey == targetRecordingKey else { return }
                previewText.string = zh ? "歌词加载失败，请稍后重试。" : "Unable to load lyrics. Please try again."
            }
        }
    }

    @objc private func offsetClicked(_ sender: NSButton) {
        guard var preview = selection, preview.candidate.precision != .plain, currentRecordingKey == targetRecordingKey else { return }
        let tenths = sender.tag == 0 ? 0 : Int((preview.offset * 10).rounded()) + sender.tag
        preview.offset = Double(max(-50, min(50, tenths))) / 10
        selection = preview
        refreshControls()
        isPreviewing = true
        onPreview(preview)
        InteractionSoundEngine.shared.play(.dial)
    }

    @objc private func shareClicked() {
        userClearedShare = shareButton.state == .off
    }

    private func refreshControls() {
        let offset = selection?.offset ?? 0
        let direction = offset > 0 ? (zh ? "提前" : "Early") : (zh ? "延后" : "Late")
        offsetLabel.stringValue = offset == 0 ? "0.0s" : direction + String(format: " %+.1fs", offset)
        for button in offsetButtons {
            button.isEnabled = commitTask == nil && selection != nil && selection?.candidate.precision != .plain
        }
        let eligible = selection.map { LyricsCorrectionSync.canShare(
            $0.candidate, track: targetTrack, recordingKey: targetRecordingKey, isrc: isrc)
        } ?? false
        shareButton.isEnabled = commitTask == nil && eligible
        shareButton.state = !userClearedShare && (selection == nil || eligible) ? .on : .off
        applyButton.isEnabled = commitTask == nil && selection != nil
        restoreButton.isEnabled = commitTask == nil && existing != nil
        tableView.isEnabled = commitTask == nil
    }

    @objc private func applySelected() {
        guard let selection else { return }
        commit(ManualLyricOverride(recordingKey: targetRecordingKey, candidate: selection.candidate,
                                   document: selection.document, offset: selection.offset))
    }

    @objc private func restoreAutomatic() { commit(nil) }

    private func commit(_ record: ManualLyricOverride?) {
        guard currentRecordingKey == targetRecordingKey, commitTask == nil else { return }
        searchTask?.cancel()
        spinner.startAnimation(nil)
        let consent = shareButton.isEnabled && shareButton.state == .on
        let title = titleField.stringValue, artist = artistField.stringValue
        commitTask = Task { [weak self] in
            guard let self, !Task.isCancelled else { return }
            do {
                try await onCommit(record)
                if consent, let record {
                    Task { [targetTrack, automaticSources, isrc] in
                        await LyricsCorrectionSync().share(consent: consent, record: record, track: targetTrack,
                            searchTitle: title, searchArtist: artist, sources: automaticSources, isrc: isrc)
                    }
                }
                isPreviewing = false
                close()
            } catch {
                guard !Task.isCancelled else { return }
                commitTask = nil
                spinner.stopAnimation(nil)
                refreshControls()
                statusLabel.stringValue = error is ManualLyricsError
                    ? (zh ? "无法应用，请确认当前歌曲。" : "Unable to apply. Check the current track.")
                    : (zh ? "无法保存歌词，请重试。" : "Could not save lyrics. Please retry.")
            }
        }
        refreshControls()
    }

    @objc private func cancel() { close() }

    @objc private func importLRC() {
        guard let window, commitTask == nil else { return }
        let panel = NSOpenPanel()
        panel.allowedContentTypes = [UTType(filenameExtension: "lrc"), .plainText].compactMap { $0 }
        panel.allowsMultipleSelection = false
        panel.beginSheetModal(for: window) { [weak self] response in
            guard let self, response == .OK, let url = panel.url, currentRecordingKey == targetRecordingKey else { return }
            searchTask?.cancel()
            spinner.stopAnimation(nil)
            var encoding = String.Encoding.utf8
            guard let text = try? String(contentsOf: url, usedEncoding: &encoding), !text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
                statusLabel.stringValue = zh ? "文件为空或无法读取。" : "The file is empty or unreadable."
                return
            }
            let (document, precision) = ManualLyricCandidate.textDocument(text, provider: "LocalLRC")
            let candidate = ManualLyricCandidate(provider: "LocalLRC", providerID: ManualLyricsStore.hash(document),
                title: targetTrack.name, artist: targetTrack.artist, album: targetTrack.album, duration: targetTrack.duration,
                precision: precision, preloadedDocument: document)
            tableView.deselectAll(nil)
            results.candidates.removeAll { $0.id == candidate.id }
            results.candidates.insert(candidate, at: 0)
            tableView.reloadData()
            selectFirst()
            statusLabel.stringValue = url.lastPathComponent
        }
    }
}
