import Foundation
import AppKit
import LyricsCore

#if DEBUG
enum SelfTests {
    private static func check(_ condition: @autoclosure () -> Bool, _ message: String) {
        guard condition() else {
            fputs("Self-test failed: \(message)\n", stderr)
            exit(1)
        }
    }

    @MainActor
    private static func testAnonymousAnalytics() {
        let suite = "NotchMuse.AnalyticsTests.\(UUID().uuidString)"
        let defaults = UserDefaults(suiteName: suite)!
        defer { defaults.removePersistentDomain(forName: suite) }
        let analytics = AppAnalytics(defaults: defaults)
        let idKey = "NotchMuseAnonymousAnalyticsID"

        let distinctID = "mac_00000000-0000-4000-8000-000000000001"
        let properties: [String: Any] = [
            "outcome": "hit", "provider": "LRCLIB", "latency_ms": 25,
            "title": "private", "artist": "private", "album": "private",
            "file_path": "/private", "audio": [0, 1], "platform": "unexpected"
        ]
        let payload = AppAnalytics.buildPayload(event: "lyrics_match_result", properties: properties, distinctID: distinctID)!
        let json = (try? JSONSerialization.jsonObject(with: payload)) as? [String: Any] ?? [:]
        check(Set(json.keys) == ["api_key", "event", "distinct_id", "properties"], "analytics has the capture schema")
        check((json["api_key"] as? String)?.hasPrefix("phc_") == true &&
              json["event"] as? String == "lyrics_match_result" &&
              json["distinct_id"] as? String == distinctID, "analytics sets the project, event, and anonymous ID")
        let fields = json["properties"] as? [String: Any] ?? [:]
        check(Set(fields.keys) == [
            "platform", "app_version", "build", "os_version", "locale", "is_preview",
            "$geoip_disable", "$process_person_profile", "outcome", "provider", "latency_ms"
        ], "analytics includes only allowlisted properties and excludes title, artist, album, path and audio")
        check(fields["platform"] as? String == "macOS" && fields["app_version"] is String &&
              fields["build"] is String && fields["os_version"] is String && fields["locale"] is String &&
              fields["is_preview"] is Bool, "analytics preserves the standard context")
        check(fields["outcome"] as? String == "hit" && fields["provider"] as? String == "LRCLIB" &&
              fields["latency_ms"] as? Int == 25, "analytics preserves allowed event properties")
        check(fields["$geoip_disable"] as? Bool == true &&
              fields["$process_person_profile"] as? Bool == false, "analytics disables GeoIP and person profiles")

        check(analytics.isEnabled, "anonymous analytics defaults to ON")
        check(AppAnalytics.isTestMode, "analytics detects the self-test flag")
        analytics.capture("app_active_heartbeat")
        check(defaults.string(forKey: idKey) == nil, "self-test captures skip request preparation")
        analytics.isEnabled = false
        check(!AppAnalytics(defaults: defaults).isEnabled &&
              analytics.makeRequest(event: "app_active_heartbeat", properties: [:]) == nil &&
              defaults.string(forKey: idKey) == nil, "opt-out persists and prevents request and ID creation")
        analytics.isEnabled = true
        let request = analytics.makeRequest(event: "app_active_heartbeat", properties: [:])
        let storedID = defaults.string(forKey: idKey) ?? ""
        check(UUID(uuidString: storedID) != nil && request?.httpMethod == "POST" &&
              request?.timeoutInterval == 8, "opt-in prepares an eight-second POST with a local UUID")
        check(AppAnalytics(defaults: defaults).makeRequest(event: "app_active_heartbeat", properties: [:])?.httpBody ==
              request?.httpBody, "analytics reuses the persisted UUID across instances")
        print("Anonymous analytics payload and opt-out tests passed")
    }

    @MainActor
    private static func testCrashReporter() {
        let sanitized = CrashReporter.sanitize("/Users/carlos/Library/Application Support/NotchMuse /home/alice/cache")
        check(sanitized.contains("/Users/<redacted>/Library") && sanitized.contains("/home/<redacted>/cache"),
              "crash sanitizer redacts Unix home directories")

        let signalPayload = CrashReporter.parsePendingCrashLog(
            "SIGNAL SIGSEGV\nNotchMuse + 0x1a4c\n/Users/carlos/Library/Application Support/NotchMuse/main.swift:12",
            appVersion: "0.9.0", build: "110", osVersion: "macOS 14", arch: "arm64",
            distinctID: "mac_00000000-0000-4000-8000-000000000001")
        let signalJSON = (try? JSONSerialization.jsonObject(with: signalPayload ?? Data())) as? [String: Any] ?? [:]
        check(signalJSON["kind"] as? String == "signal" && signalJSON["exception_type"] as? String == "SIGSEGV" &&
              (signalJSON["frames"] as? [String])?.first == "NotchMuse + 0x1a4c" &&
              (signalJSON["distinct_id"] as? String)?.hasPrefix("mac_") == true,
              "crash parser preserves signal type and allowlisted identity")
        check((signalJSON["frames"] as? [String])?.contains(where: { $0.contains("<redacted>") }) == true,
              "crash parser redacts signal frames")

        let timestamp = "2026-12-05T08:09:10Z"
        let exceptionPayload = CrashReporter.parsePendingCrashLog(
            "kind=uncaught_exception\nexception_type=NSInvalidArgumentException\nmessage=private user input\ntimestamp=\(timestamp)\nemail=alice@example.com\n/Users/carlos/Library/Logs/NotchMuse.swift:44",
            appVersion: "0.9.0", build: "110", osVersion: "macOS 14", arch: "arm64", distinctID: nil)
        let exceptionJSON = (try? JSONSerialization.jsonObject(with: exceptionPayload ?? Data())) as? [String: Any] ?? [:]
        let exceptionFrames = exceptionJSON["frames"] as? [String] ?? []
        check(exceptionJSON["kind"] as? String == "uncaught_exception" &&
              exceptionJSON["timestamp_utc"] as? String == timestamp &&
              !exceptionJSON.keys.contains("email") && !exceptionFrames.contains(where: { $0.contains("email=") }) &&
              exceptionFrames.contains(where: { $0.contains("<redacted>") }),
              "crash parser keeps timestamp and omits arbitrary fields")

        let oversized = CrashReporter.buildPayload(
            kind: "non_fatal", exceptionType: "NSError", message: String(repeating: "message ", count: 100),
            frames: Array(repeating: String(repeating: "/Users/carlos/Library/frame ", count: 40), count: 80),
            timestampUTC: timestamp, appVersion: "0.9.0", build: "110", osVersion: "macOS 14", arch: "arm64",
            distinctID: "mac_00000000-0000-4000-8000-000000000001")
        let oversizedJSON = (try? JSONSerialization.jsonObject(with: oversized ?? Data())) as? [String: Any] ?? [:]
        check((oversized?.count ?? Int.max) <= 32 * 1024 && (oversizedJSON["frames"] as? [String])?.count == 40,
              "crash payload respects byte and frame caps")
        check(CrashReporter.buildPayload(kind: "invalid", exceptionType: "NSError", message: "", frames: [],
                                         timestampUTC: nil, appVersion: "0.9.0", build: "110", osVersion: "macOS 14",
                                         arch: "arm64", distinctID: "mac_00000000-0000-4000-8000-000000000001") == nil,
              "crash payload rejects unknown kinds")
        check(CrashReporter.buildPayload(kind: "signal", exceptionType: "SIGSEGV", message: "", frames: [],
                                         timestampUTC: nil, appVersion: "0.9.0", build: "110", osVersion: "macOS 14",
                                         arch: "arm64", distinctID: "private-id")?.contains(Data("private-id".utf8)) == false,
              "crash payload rejects invalid identities")

        let pending = FileManager.default.temporaryDirectory.appendingPathComponent("notchmuse-pending-\(UUID().uuidString).log")
        try? Data("private crash".utf8).write(to: pending)
        let reporter = CrashReporter(pendingURL: pending)
        check(reporter.consumePendingLog(isEnabled: false) == nil && !FileManager.default.fileExists(atPath: pending.path),
              "crash opt-out deletes pending records")
        print("Crash reporter parsing, privacy and payload tests passed")
    }

    private static func testInteractionSounds() {
        func read<T: FixedWidthInteger>(_ type: T.Type, from data: Data, at offset: Int) -> T {
            data.withUnsafeBytes { T(littleEndian: $0.loadUnaligned(fromByteOffset: offset, as: type)) }
        }

        var waves = Set<Data>()
        for cue in InteractionSoundEngine.Cue.allCases {
            let wave = InteractionSoundEngine.waveData(for: cue)
            check(wave.count > 44, "\(cue) contains PCM samples")
            check(wave.prefix(4) == Data("RIFF".utf8) &&
                  wave[8..<16] == Data("WAVEfmt ".utf8) &&
                  wave[36..<40] == Data("data".utf8), "\(cue) carries the WAV chunk identifiers")
            check(read(UInt32.self, from: wave, at: 4) == wave.count - 8 &&
                  read(UInt32.self, from: wave, at: 40) == wave.count - 44, "\(cue) WAV sizes match its PCM payload")
            check(read(UInt16.self, from: wave, at: 20) == 1 &&
                  read(UInt16.self, from: wave, at: 22) == 1 &&
                  read(UInt32.self, from: wave, at: 24) == 24_000 &&
                  read(UInt16.self, from: wave, at: 34) == 16, "\(cue) uses 24 kHz signed 16-bit mono PCM")
            let samples = stride(from: 44, to: wave.count, by: 2).map { read(Int16.self, from: wave, at: $0) }
            check(samples.count <= 2_400, "\(cue) lasts at most 100 ms")
            check(samples.first == 0 && samples.last == 0, "\(cue) starts and ends in silence")
            let peak = samples.map { abs(Int($0)) }.max() ?? 0
            check(peak > 0 && peak < Int(Int16.max) / 2, "\(cue) has audible, unclipped PCM")
            check((0.22...0.35).contains(cue.volume), "\(cue) uses restrained volume")
            check(waves.insert(wave).inserted, "\(cue) has a distinct waveform")
            check(NSSound(data: wave) != nil, "NSSound decodes \(cue) from memory")
        }

        let suite = "NotchMuse.InteractionSoundTests.\(UUID().uuidString)"
        let defaults = UserDefaults(suiteName: suite)!
        defer { defaults.removePersistentDomain(forName: suite) }
        check(AppPreferences.interactionSoundsEnabled(in: defaults), "interaction sounds default to ON")
        AppPreferences.setInteractionSoundsEnabled(false, in: defaults)
        let reopened = UserDefaults(suiteName: suite)!
        check(!AppPreferences.interactionSoundsEnabled(in: reopened), "interaction sounds persist explicit OFF")
        AppPreferences.setInteractionSoundsEnabled(true, in: reopened)
        check(defaults.persistentDomain(forName: suite)?[AppPreferences.interactionSoundsEnabledKey] as? Bool == true,
              "interaction sounds persist explicit ON")
        check(L10n.text("Interaction Sounds", language: .english) == "Interaction Sounds" &&
              L10n.text("Interaction Sounds", language: .simplifiedChinese) == "交互微音效", "interaction sounds switch is localized")
        print("Interaction sound PCM and preference tests passed (6 cues)")
    }

    @MainActor
    private static func testPreferredLaunchTransport() async {
        let spotify = URL(fileURLWithPath: "/Applications/Spotify.app")
        var opened: [URL] = []
        var scripts: [String] = []
        var remoteCommands: [UInt32] = []
        var mediaKeys: [Int] = []
        await SystemMediaTransport.launchPreferredPlayer(.player(.spotify), resolve: { preferred in
            check(preferred == .player(.spotify), "resolves the configured Spotify preference")
            return (spotify, .spotify)
        }, open: { url in
            opened.append(url)
            return "com.spotify.client"
        }, runScript: { script, bundleID in
            check(bundleID == "com.spotify.client", "script targets the launched player")
            scripts.append(script)
            return scripts.count == 2
        }, isActiveBundle: { _ in
            check(false, "Spotify startup does not depend on MediaRemote registration")
            return false
        }, sendRemote: { remoteCommands.append($0); return true })
        check(opened == [spotify], "idle play opens Spotify once")
        check(scripts == Array(repeating: "tell application \"Spotify\" to play", count: 2),
              "Spotify play retries once without falling back to Music")
        check(!SystemMediaTransport.send(.playPause, activeSource: nil, sendRemote: {
            remoteCommands.append($0)
            return false
        }, postKey: { mediaKeys.append($0) }), "normal transport rejects play without an active source")
        check(remoteCommands.isEmpty && mediaKeys.isEmpty, "idle Spotify play never sends a global command or media key")

        await SystemMediaTransport.launchPreferredPlayer(.none, resolve: { _ in
            check(false, "Do Not Auto-Launch does not resolve or open a player")
            return nil
        })
        await SystemMediaTransport.launchPreferredPlayer(.player(.spotify), resolve: { _ in nil }, open: { _ in
            check(false, "missing Spotify does not open a substitute player")
            return nil
        })
        await SystemMediaTransport.launchPreferredPlayer(.player(.appleMusic),
            resolve: { _ in (URL(fileURLWithPath: "/System/Applications/Music.app"), .appleMusic) },
            open: { _ in "com.apple.Music" },
            runScript: { script, bundleID in
                check(script == "tell application \"Music\" to play" && bundleID == "com.apple.Music",
                      "explicit Apple Music startup uses a targeted play command")
                return false
            },
            sendRemote: { _ in
                check(false, "Apple Music launch failure does not send a global command")
                return false
            })

        let netEase = URL(fileURLWithPath: "/Applications/NetEaseMusic.app")
        for isActive in [false, true] {
            remoteCommands.removeAll()
            await SystemMediaTransport.launchPreferredPlayer(.player(.netEaseMusic),
                resolve: { _ in (netEase, .netEaseMusic) },
                open: { _ in "com.netease.163music" },
                runScript: { _, _ in
                    check(false, "NetEase startup does not use AppleScript")
                    return false
                },
                isActiveBundle: { bundleID in bundleID == "com.netease.163music" && isActive },
                sendRemote: {
                    remoteCommands.append($0)
                    return false
                })
            check(remoteCommands == (isActive ? [0] : []), "NetEase only receives play after it owns MediaRemote")
        }
        print("PASS: preferred-player launch and idle media transport")
    }

    @MainActor private static func testSlimOverlayScroller() {
        for vertical in [true, false] {
            let frame = vertical ? NSRect(x: 0, y: 0, width: 10, height: 500)
                                 : NSRect(x: 0, y: 0, width: 500, height: 10)
            let scroller = SlimOverlayScroller(frame: frame)
            scroller.scrollerStyle = .overlay
            for proportion in [CGFloat(0.1), 0.9] {
                scroller.knobProportion = proportion
                for value in [0.0, 0.5, 1.0] {
                    scroller.doubleValue = value
                    let native = scroller.rect(for: .knob)
                    let visible = SlimOverlayScroller.visualKnobRect(native, vertical: vertical)
                    let slot = scroller.rect(for: .knobSlot)
                    check(slot.contains(visible) && native.contains(visible), "visible thumb stays inside the slot and native hit region")
                    check((vertical ? visible.width : visible.height) == 4, "thumb remains slim on the cross axis")
                    let min = vertical ? visible.minY : visible.minX
                    let max = vertical ? visible.maxY : visible.maxX
                    let nativeMin = vertical ? native.minY : native.minX
                    let nativeMax = vertical ? native.maxY : native.maxX
                    let slotMin = vertical ? slot.minY : slot.minX
                    let slotMax = vertical ? slot.maxY : slot.maxX
                    if value == 0 { check(min == nativeMin && abs(min - slotMin) <= 4, "thumb reaches the start of the slot") }
                    if value == 1 { check(max == nativeMax && abs(max - slotMax) <= 4, "thumb reaches the end of the slot") }
                }
            }
        }
        print("PASS: native vertical and horizontal scroller geometry, including both endpoints")
    }

    private static func testImmersiveSeekFeedback() {
        let seek = ImmersiveSeekFeedback(target: 90, issuedAt: 10)
        check(seek.awaitsPlayer(position: 25, playing: true, now: 10.1), "stale playback tick preserves the seek target")
        check(seek.awaitsPlayer(position: 25, playing: false, now: 11), "paused seeks also hold their target")
        check(!seek.awaitsPlayer(position: 91, playing: true, now: 11), "advancing playback acknowledges the seek")
        check(!seek.awaitsPlayer(position: 90, playing: false, now: 11), "paused playback acknowledges the seek")
        check(!seek.awaitsPlayer(position: 25, playing: true, now: 11.5), "failed seeks reconcile with the player")
        print("PASS: immersive seek holds stale samples and reconciles acknowledgements and timeout")
    }

    @MainActor static func run() {
        check(LoginAtLaunchPolicy.shouldEnableByDefault(existingPreferences: [:], isPreview: false), "fresh stable install opts into login launch")
        check(!LoginAtLaunchPolicy.shouldEnableByDefault(existingPreferences: ["Language": "en"], isPreview: false), "existing preferences are preserved")
        check(!LoginAtLaunchPolicy.shouldEnableByDefault(existingPreferences: [:], isPreview: true), "Preview never opts into login launch")
        testBrandStyle()
        testMenuBarSafety()
        testStatusFeedback()
        testLocalization()
        testInteractionSounds()
        testAnonymousAnalytics()
        testCrashReporter()
        testSlimOverlayScroller()
        testImmersiveSeekFeedback()
        SettingsWindowController.testPreviewCardLayout()
        testSingleInstanceLock()
        testMusicPlayerAdapterModel()
        testAppleMusicResponseParsing()
        testMediaRemoteBridge()
        testNetEaseEventConvergence()
        testLyricsIssueReport()

        testSmoothScroll()
        testOverlayGeometry()
        testNotchGeometry()
        testNumericInput()
        testDisplaySelection()
        check(OverlayLaneGeometry.centeredTextY(laneHeight: 32, lineHeight: 16) == 8, "centers lyrics vertically in the menu bar")
        let offsetBounds = NSRect(x: 100, y: 0, width: 500, height: 24)
        let centeredLane = NSRect(x: 250, y: 0, width: 200, height: 24)
        check(OverlayLaneGeometry.offsetFrame(centeredLane, within: offsetBounds, by: -100).minX == 150, "moves the full lyric lane left within its safe area")
        check(OverlayLaneGeometry.offsetFrame(centeredLane, within: offsetBounds, by: 100).minX == 350, "moves the full lyric lane right within its safe area")
        check(OverlayLaneGeometry.offsetFrame(centeredLane, within: offsetBounds, by: -500).minX == offsetBounds.minX, "clamps lyric lane movement at the safe boundary")
        check(OverlayLaneGeometry.offsetFrame(offsetBounds, within: offsetBounds, by: 100).minX == offsetBounds.minX, "keeps a full-width lyric lane inside its safe boundary")
        let compactLane = WidthGeometry.constrainedFrame(offsetBounds, width: WidthGeometry.statusBarWidth(mode: .compact, availableWidth: offsetBounds.width, customWidth: 320), alignToTrailingEdge: false)
        check(OverlayLaneGeometry.offsetFrame(compactLane, within: offsetBounds, by: 50).minX == 150, "allows movement when a compact lane leaves safe space")

        testTrackMatcher()
        testTrackMatcherDiagnostics()
        testLyricsHTTP()
        testLyricsCache()
        testNetEaseRequest()
        testLRCLIBRequest()
        testLRCLIBFixtures()
        testLRCMuxRequest()
        testLRCMuxResponse()
        testLRCMuxLanguageConflict()
        testQQMusicRequests()
        testQQMusicFixtures()
        testKugouRequests()
        testKugouFixtures()
        testSodaMusicProvider()

        let semaphore = DispatchSemaphore(value: 0)
        Task.detached {
            await testPreferredLaunchTransport()
            await testMediaRemotePlayerAdapter()
            await testNetEaseMusicAdapter()
            await testLyricsClient()
            if ProcessInfo.processInfo.environment["LRCLIB_LIVE_TESTS"] == "1" {
                await testLRCLIBLive()
            }
            if ProcessInfo.processInfo.environment["LIVE_LYRICS_TESTS"] == "1" {
                await testLRCMuxLive()
            }
            if ProcessInfo.processInfo.environment["QQ_LIVE_TESTS"] == "1" {
                await testQQMusicLive()
            }
            if ProcessInfo.processInfo.environment["SODA_LIVE_TESTS"] == "1" {
                await testSodaMusicLive()
            }
            semaphore.signal()
        }
        while semaphore.wait(timeout: .now()) != .success {
            RunLoop.current.run(until: Date(timeIntervalSinceNow: 0.01))
        }
        MenuBarController.testDisplayModeFocus()

        print("Self-tests passed")
    }

    private static func testBrandStyle() {
        check(BrandStyle.gradientColors.count == 3, "uses three brand gradient colors")
        for (color, expected) in zip(BrandStyle.gradientColors, [(232, 121, 36), (200, 90, 18), (150, 58, 8)]) {
            var red = CGFloat.zero
            var green = CGFloat.zero
            var blue = CGFloat.zero
            var alpha = CGFloat.zero
            color.getRed(&red, green: &green, blue: &blue, alpha: &alpha)
            check((red, green, blue) == (CGFloat(expected.0) / 255, CGFloat(expected.1) / 255, CGFloat(expected.2) / 255), "uses exact brand gradient RGB values")
        }
    }

    private static func testStatusFeedback() {
        check(PlayerFeedback.notRunning.menuTitle(for: .spotify, language: .english) == "Spotify: Not Running", "explains when Spotify is not running")
        check(PlayerFeedback.connected.menuTitle(for: .appleMusic, language: .english) == "Apple Music: Connected", "shows the selected player state")
        check(LyricsFeedback.searching.displayText == L10n.text("Searching lyrics..."), "explains that lyrics are still being searched")
        check(LyricsFeedback.notFound.displayText == AppPreferences.missingLyricsAnimationStyle.shortBarCaption(), "explains missing lyrics")
        check(LyricsFeedback.timeout.displayText == L10n.text("Lyrics search timed out"), "explains lyric search timeouts")
        check(LyricsFeedback.networkFailure.displayText == L10n.text("Lyrics network unavailable"), "explains lyric network failures")
        check(LyricsClient.shouldSurfaceTimeout(candidates: [], statuses: ["LRCLIB": "timeout"]), "surfaces an all-timeout search distinctly")
        check(!LyricsClient.shouldSurfaceTimeout(candidates: [], statuses: ["LRCLIB": "empty", "QQ": "timeout"]), "keeps a definitive empty result as No Lyrics")
    }

    private static func testLocalization() {
        check(L10n.text("Settings…", language: .english) == "Settings…", "loads English localization")
        check(L10n.text("Settings…", language: .simplifiedChinese) == "设置…", "loads Simplified Chinese localization")
        check(L10n.text("Preview lyric sample", language: .english) == "Music in the notch", "localizes the English preview lyric")
        check(L10n.text("Preview lyric sample", language: .simplifiedChinese) == "让音乐在刘海间流动", "localizes the Chinese preview lyric")
        check(L10n.text("Hide Lyrics", language: .simplifiedChinese) == "隐藏歌词", "localizes the hide lyrics menu item")
        check(L10n.text("Show Lyrics", language: .simplifiedChinese) == "显示歌词", "localizes the show lyrics menu item")
        check(L10n.text("Report Lyrics Issue…", language: .english) == "Report Lyrics Issue…", "localizes the English feedback entry")
        check(L10n.text("Report Lyrics Issue…", language: .simplifiedChinese) == "报告歌词问题…", "localizes the Chinese feedback entry")
        check(AppLanguage(rawValue: "zh-Hans") == .simplifiedChinese, "persists the selected app language")
        check(AppPreferences.normalizedPlayerSource(nil) == .auto, "defaults to automatic player detection")
        let groupedSources = PlayerSource.menuGroups.flatMap(\.sources)
        check(groupedSources.count == PlayerSource.allCases.count
              && Set(groupedSources) == Set(PlayerSource.allCases)
              && groupedSources.first == .auto
              && groupedSources.dropFirst().first == .allNowPlaying
              && PlayerSource.allCases.count == 38,
              "keeps all supported players, Auto Detect, and All Now Playing in Settings")
        check(AppPreferences.normalizedPlayerSource("Apple Music") == .appleMusic, "persists Apple Music selection")
        check(AppPreferences.normalizedPlayerSource("NetEase Cloud Music") == .netEaseMusic, "persists NetEase selection")
        check(AppPreferences.normalizedPlayerSource("QQ Music") == .qqMusic, "persists QQ Music selection")
        check(AppPreferences.normalizedPlayerSource("Soda Music") == .sodaMusic, "persists Soda Music selection")
        let suiteName = "app.notchmuse.self-test.\(UUID().uuidString)"
        let defaults = UserDefaults(suiteName: suiteName)!
        defer { defaults.removePersistentDomain(forName: suiteName) }
        for source in PlayerSource.allCases {
            AppPreferences.setPlayerSource(source, in: defaults)
            check(AppPreferences.playerSource(in: defaults) == source, "round-trips the \(source.rawValue) selection through defaults")
        }
        check(AppPreferences.playerStopBehavior(in: defaults) == .hide, "defaults to hiding lyrics when the player stops")
        check(!AppPreferences.notchBackgroundEnabled(in: defaults), "defaults the Notch background to off")
        check(AppPreferences.notchBackgroundMode(in: defaults) == .none, "labels the default Notch background as None")
        defaults.set(true, forKey: AppPreferences.notchBackgroundEnabledKey)
        check(AppPreferences.notchBackgroundMode(in: defaults) == .black, "labels enabled Notch background without a custom color as Black")
        let customBackground = try! NSKeyedArchiver.archivedData(withRootObject: NSColor.red, requiringSecureCoding: true)
        defaults.set(customBackground, forKey: AppPreferences.notchBackgroundColorKey)
        check(AppPreferences.notchBackgroundMode(in: defaults) == .custom, "labels custom Notch background colors as Custom")
        check(AppPreferences.notchHideOnHover(in: defaults), "defaults Notch lyrics to hide on hover")
        defaults.set(false, forKey: AppPreferences.notchHideOnHoverKey)
        check(!AppPreferences.notchHideOnHover(in: defaults), "restores the user's choice to keep lyrics visible on hover")
        check(AppPreferences.color(forKey: AppPreferences.customLyricsColorKey, in: defaults) == nil, "leaves custom lyric color unset by default")
        check(L10n.text("None", language: .english) == "None", "localizes the English None background choice")
        check(L10n.text("Black", language: .simplifiedChinese) == "黑色", "localizes the Chinese Black background choice")
        check(PlayerSource.netEaseMusic.displayName(language: .english) == "NetEase Cloud Music", "shows the English NetEase name")
        check(PlayerSource.netEaseMusic.displayName(language: .simplifiedChinese) == "网易云音乐", "shows the Chinese NetEase name")
        check(PlayerSource.qqMusic.bundleIdentifier == "com.tencent.QQMusicMac", "uses the QQ Music bundle identifier")
        check(PlayerSource.sodaMusic.bundleIdentifier == "com.soda.music", "uses the Soda Music bundle identifier")
        check(PlayerSource.qqMusic.displayName(language: .simplifiedChinese) == "QQ音乐", "shows the Chinese QQ Music name")
        check(PlayerSource.sodaMusic.displayName(language: .simplifiedChinese) == "汽水音乐", "shows the Chinese Soda Music name")
        check(PlayerSource.auto.displayName(language: .simplifiedChinese) == "自动检测（推荐）", "localizes the recommended player option")
        check(PlayerSource.kugouMusic.displayName(language: .simplifiedChinese) == "酷狗音乐", "shows the Chinese Kugou name")
        check(PlayerSource.allNowPlaying.displayName(language: .simplifiedChinese) == "所有系统播控应用", "localizes All Now Playing option")
        let detectableIDs = PlayerSource.detectable.compactMap(\.bundleIdentifier)
        check(detectableIDs.count == PlayerSource.detectable.count
              && PlayerSource.detectable.count == 33
              && detectableIDs.contains("com.spotify.client")
              && detectableIDs.contains("cn.kuwo.KuwoMusic")
              && detectableIDs.contains("cn.toside.music.desktop")
              && detectableIDs.contains("sh.cider.Cider")
              && detectableIDs.contains("org.jeffvli.feishin"),
              "registers all supported player bundle identifiers")
        testExpandedMediaRemotePlayersAndSanitizer()
    }

    private static func testExpandedMediaRemotePlayersAndSanitizer() {
        func makeEvent(
            bundle: String,
            parent: String? = nil,
            title: String,
            artist: String?,
            album: String? = nil,
            duration: TimeInterval? = 210,
            playing: Bool = true
        ) -> MediaRemoteEvent {
            MediaRemoteEvent(
                bundleIdentifier: bundle,
                parentApplicationBundleIdentifier: parent,
                playing: playing,
                title: title,
                artist: artist,
                album: album,
                duration: duration,
                elapsedTimeNow: 30,
                timestamp: nil,
                uniqueIdentifier: nil,
                contentItemIdentifier: nil,
                mediaType: nil
            )
        }

        // Kugou with empty artist packed in title "Artist - Song"
        let kugouEvent = makeEvent(bundle: "com.kugou.mac", title: "周杰伦 - 晴天", artist: "")
        if case let .playing(track) = MediaRemotePlayerAdapter.snapshot(from: kugouEvent, source: .kugouMusic, isRunning: true) {
            check(track.artist == "周杰伦" && track.title == "晴天", "splits Kugou Artist - Title when artist is empty")
        } else {
            fatalError("Expected Kugou track to parse")
        }

        // YouTube Music Chrome browser tab with MV noise + Topic suffix + redundant artist prefix
        let ytBrowserEvent = makeEvent(
            bundle: "com.google.Chrome",
            title: "Queen - Bohemian Rhapsody (Official Video) - YouTube Music",
            artist: "Queen - Topic",
            duration: 365
        )
        if case let .playing(track) = MediaRemotePlayerAdapter.snapshot(from: ytBrowserEvent, source: .youtubeMusic, isRunning: true) {
            check(track.title == "Bohemian Rhapsody" && track.artist == "Queen", "sanitizes YouTube Music browser title and Topic artist")
            check(track.spotifyTrack.relaxedDurationMatching, "enables relaxed MV duration tolerance for YouTube Music")
            let candidate = TrackMatcher.Candidate(title: "Bohemian Rhapsody", artists: ["Queen"], durationMs: 353_000)
            check(TrackMatcher.score(track.spotifyTrack, candidate: candidate) >= TrackMatcher.acceptanceThreshold,
                  "accepts 12s MV intro/outro duration delta for YouTube Music")
            let strictTrack = SpotifyTrack(name: "Bohemian Rhapsody", artist: "Queen", album: "", duration: 365)
            check(TrackMatcher.score(strictTrack, candidate: candidate) == 0,
                  "keeps strict 8s duration gate for non-YouTube players")
        } else {
            fatalError("Expected YouTube Music browser event to parse")
        }

        // Non-music browser guard (> 15 min video)
        let longTalk = makeEvent(bundle: "com.google.Chrome", title: "Swift Concurrency Deep Dive - YouTube", artist: "WWDC", duration: 2400)
        check(MediaRemotePlayerAdapter.snapshot(from: longTalk, source: .youtubeMusic, isRunning: true) == .stopped,
              "rejects long non-music YouTube talks in browser")

        // Global & niche explicit players: TIDAL, Amazon Music, Deezer, Qobuz, Plexamp, CN open-source, audiophile, NAS
        let explicitCases: [(PlayerSource, String)] = [
            (.youtubeMusic, "com.github.th-ch.youtube-music"),
            (.tidal, "com.tidal.desktop"),
            (.amazonMusic, "com.amazon.music"),
            (.deezer, "com.deezer.deezer-desktop"),
            (.qobuz, "com.qobuz.QobuzDesktop"),
            (.plexamp, "tv.plex.plexamp"),
            (.kuwoMusic, "cn.kuwo.KuwoMusic"),
            (.miguMusic, "cn.migu.music"),
            (.bodianMusic, "cn.kuwo.bodian"),
            (.qianqianMusic, "com.taihe.qianqianmusic"),
            (.lxMusic, "cn.toside.music.desktop"),
            (.yesPlayMusic, "com.qier222.yesplaymusic"),
            (.algerMusic, "com.alger.music"),
            (.listen1, "com.listen1.desktop"),
            (.splayer, "com.imsyy.splayer"),
            (.cider, "sh.cider.Cider"),
            (.soundCloud, "com.soundcloud.desktop"),
            (.bandcamp, "com.bandcamp.desktop"),
            (.swinsian, "com.swinsian.Swinsian"),
            (.vox, "com.coppertino.Vox"),
            (.foobar2000, "com.foobar2000.mac"),
            (.audirvana, "com.audirvana.Audirvana-Studio"),
            (.roon, "com.roon.Roon"),
            (.pinePlayer, "com.digibird.PinePlayer"),
            (.cog, "org.cogx.cog"),
            (.feishin, "org.jeffvli.feishin"),
            (.supersonic, "io.github.dweymouth.supersonic"),
            (.iina, "com.colliderli.iina"),
            (.vlc, "org.videolan.vlc"),
            (.bilibili, "tv.danmaku.bili")
        ]
        for (source, bundle) in explicitCases {
            let ev = makeEvent(bundle: bundle, title: "Blinding Lights", artist: "The Weeknd")
            if case let .playing(track) = MediaRemotePlayerAdapter.snapshot(from: ev, source: source, isRunning: true) {
                check(track.playerSource == source && track.title == "Blinding Lights", "parses \(source.rawValue) payload")
            } else {
                fatalError("Expected \(source.rawValue) payload to parse")
            }
        }

        // Manual-only video players (IINA / VLC / Bilibili) must NOT pollute Auto Detect or All Now Playing
        for manualSource in [PlayerSource.iina, .vlc, .bilibili] {
            check(!PlayerSource.detectable.contains(manualSource), "\(manualSource.rawValue) must not be in Auto Detect")
            if let bid = manualSource.bundleIdentifier {
                let videoEv = makeEvent(bundle: bid, title: "Movie.2026.1080p", artist: "Cinema")
                check(MediaRemotePlayerAdapter.snapshot(from: videoEv, source: .allNowPlaying, isRunning: true) == .stopped,
                      "\(manualSource.rawValue) must be blocked by All macOS Now Playing Apps denylist")
            }
        }

        // Browser web player title sanitization (Spotify Web, Apple Music Web, NetEase Web, QQ Web, SoundCloud Web)
        let webSanitizeCases: [(rawTitle: String, rawArtist: String?, expectedTitle: String, expectedArtist: String)] = [
            ("Blinding Lights - Spotify", "The Weeknd", "Blinding Lights", "The Weeknd"),
            ("Anti-Hero on Apple Music", "Taylor Swift", "Anti-Hero", "Taylor Swift"),
            ("晴天 - 单曲 - 网易云音乐", "周杰伦", "晴天", "周杰伦"),
            ("七里香 - QQ音乐-千万正版音乐海量无损曲库", "周杰伦", "七里香", "周杰伦"),
            ("Daft Punk - Get Lucky | Listen online for free on SoundCloud", "", "Get Lucky", "Daft Punk"),
            ("你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲)【動態歌詞】", "周興哲 - Topic", "你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲)", "周興哲"),
            ("Adele - Hello - 2015 Version (Official Video)", "Adele - Topic", "Hello - 2015 Version", "Adele"),
            ("Hello - Live", "Adele - Topic", "Hello - Live", "Adele"),
            ("Adele - Hello (Official Live Video)", "Adele - Topic", "Hello (Official Live Video)", "Adele")
        ]
        for item in webSanitizeCases {
            let sanitized = MediaRemoteMetadataSanitizer.sanitize(
                title: item.rawTitle, artist: item.rawArtist, album: "", isBrowserOrYouTube: true
            )
            check(sanitized?.title == item.expectedTitle && sanitized?.artist == item.expectedArtist,
                  "web sanitizer parses \(item.rawTitle) -> \(sanitized?.title ?? "nil") / \(sanitized?.artist ?? "nil")")
        }
        // Keep closing brace of previous for loop removed above by matching target accurately:
        if false {
        }

        // All macOS Now Playing Apps accepts unknown music player & rejects denylist (Zoom/FaceTime/Teams/QuickTime)
        let vox = makeEvent(bundle: "com.coppertino.Vox", title: "Clocks", artist: "Coldplay")
        if case let .playing(track) = MediaRemotePlayerAdapter.snapshot(from: vox, source: .allNowPlaying, isRunning: true) {
            check(track.title == "Clocks" && track.artist == "Coldplay", "All Now Playing accepts generic music players")
        } else {
            fatalError("Expected All Now Playing to accept generic player")
        }
        for denied in ["us.zoom.xos", "com.apple.FaceTime", "com.microsoft.teams2", "com.apple.QuickTimePlayerX"] {
            let ev = makeEvent(bundle: denied, title: "Weekly Sync", artist: "Team")
            check(MediaRemotePlayerAdapter.snapshot(from: ev, source: .allNowPlaying, isRunning: true) == .stopped,
                  "All Now Playing denylists \(denied)")
        }
    }

    @MainActor private static func testMusicPlayerAdapterModel() {
        let spotify = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        let nowPlaying = NowPlayingTrack(
            title: spotify.name,
            artist: spotify.artist,
            album: spotify.album,
            duration: spotify.duration,
            playbackPosition: 42,
            playbackState: .playing,
            playerSource: .spotify,
            nativeTrackID: nil,
            isrc: nil,
            versionHints: [.live]
        )

        check(nowPlaying.spotifyTrack == spotify, "preserves Spotify metadata at the lyrics boundary")
        check(nowPlaying.versionHints == [.live], "carries version hints without changing matching")
        let seeked = NowPlayingTrack(
            title: nowPlaying.title,
            artist: nowPlaying.artist,
            album: nowPlaying.album,
            duration: nowPlaying.duration,
            playbackPosition: 84,
            playbackState: .playing,
            playerSource: nowPlaying.playerSource,
            nativeTrackID: nowPlaying.nativeTrackID,
            isrc: nowPlaying.isrc,
            versionHints: nowPlaying.versionHints
        )
        let seekLines = [LyricLine(time: 10, text: "before seek"), LyricLine(time: 80, text: "after seek")]
        check(seeked.observationIdentity == nowPlaying.observationIdentity, "keeps track identity stable across a position jump")
        check(LyricClock.currentLine(at: seeked.playbackPosition, in: seekLines) == "after seek", "resynchronizes lyrics to a large position jump")
        check(!MenuBarController.shouldUpdateTrack(current: nowPlaying.spotifyTrack, currentIdentity: nowPlaying.observationIdentity, next: seeked.spotifyTrack, nextIdentity: seeked.observationIdentity, force: false), "does not request lyrics again after a position jump")
        check(MenuBarController.shouldUpdateTrack(current: spotify, currentIdentity: "same", next: spotify, nextIdentity: "same", force: false, resumed: true, playerSource: .netEaseMusic, identityRecoveryEnabled: true), "reauthorizes NetEase Exact-ID when identity recovery resumes the same song")
        check(!MenuBarController.shouldUpdateTrack(current: spotify, currentIdentity: "same", next: spotify, nextIdentity: "same", force: false, resumed: true, playerSource: .netEaseMusic, identityRecoveryEnabled: false), "preserves legacy same-song resume behavior without identity capability")
        check(!MenuBarController.shouldUpdateTrack(current: spotify, currentIdentity: "same", next: spotify, nextIdentity: "same", force: false, resumed: false, playerSource: .netEaseMusic, identityRecoveryEnabled: true), "does not reauthorize NetEase on every playing poll")
        check(!MenuBarController.shouldUpdateTrack(current: spotify, currentIdentity: "same", next: spotify, nextIdentity: "same", force: false, resumed: true, playerSource: .spotify, identityRecoveryEnabled: true), "does not requery Spotify solely for resume")
        check(TrackVersionHint.detect(title: "Oliver", album: "Album") == nil, "does not infer Live from a partial word")
        check(TrackVersionHint.detect(title: "Song (feat. Guest)", album: "Deluxe") == [.deluxe, .featuredArtist], "detects bounded version markers")
        check(MusicPlayerSnapshot.playing(nowPlaying).currentTrack == nowPlaying, "exposes the current adapter track")
        check(MusicPlayerSnapshot.playing(nowPlaying).playbackPosition == 42, "exposes the adapter playback position")
        let advanced = NowPlayingTrack(
            title: nowPlaying.title,
            artist: nowPlaying.artist,
            album: nowPlaying.album,
            duration: nowPlaying.duration,
            playbackPosition: 46,
            playbackState: .playing,
            playerSource: nowPlaying.playerSource,
            nativeTrackID: nowPlaying.nativeTrackID,
            isrc: nowPlaying.isrc,
            versionHints: nowPlaying.versionHints
        )
        check(advanced.observationIdentity == nowPlaying.observationIdentity, "does not report position ticks as track changes")
        check(SpotifyAdapter.snapshot(from: .closed) == .closed, "preserves Spotify closed state")
        check(SpotifyAdapter.snapshot(from: .unavailable) == .unavailable, "preserves Spotify unavailable state")
        guard case let .playing(adapted) = SpotifyAdapter.snapshot(from: .playing(track: spotify, position: 42)) else {
            check(false, "preserves Spotify playing state")
            return
        }
        check(adapted.spotifyTrack == spotify && adapted.playbackPosition == 42, "preserves Spotify track and position")
        let paused = MusicPlayerSnapshot.paused(nowPlaying)
        let playing = MusicPlayerSnapshot.playing(nowPlaying)
        check(AutoDetectAdapter.select([(.spotify, paused), (.appleMusic, playing)], current: .spotify).source == .appleMusic, "switches Auto Detect to the playing app")
        check(AutoDetectAdapter.select([(.spotify, paused), (.qqMusic, playing)], current: .spotify).source == .qqMusic, "selects QQ Music when it takes playback ownership")
        check(AutoDetectAdapter.select([(.qqMusic, paused), (.sodaMusic, playing)], current: .qqMusic).source == .sodaMusic, "switches from QQ Music to Soda Music when ownership changes")
        check(AutoDetectAdapter.select([(.spotify, playing), (.appleMusic, playing)], current: .appleMusic).source == .appleMusic, "retains the current app when multiple players report playing")
        check(AutoDetectAdapter.select([(.spotify, playing), (.appleMusic, playing)], current: .spotify, activity: [.spotify: 1, .appleMusic: 2]).source == .appleMusic, "uses recent playback activity when multiple players report playing")
        check(AutoDetectAdapter.select([(.spotify, playing), (.appleMusic, paused)], current: .spotify, freshPlaying: [.appleMusic]).source == .appleMusic, "does not retain a stale playing provider")
        let firstObservation = AutoDetectAdapter.observation(previous: nil, snapshot: playing, at: 0)
        let staleObservation = AutoDetectAdapter.observation(previous: firstObservation, snapshot: playing, at: 4)
        check(staleObservation.playbackFreshAt == 0, "does not refresh provider freshness when reported playback is frozen")
        let movingObservation = AutoDetectAdapter.observation(previous: firstObservation, snapshot: .playing(advanced), at: 4)
        check(movingObservation.playbackFreshAt == 4 && movingObservation.activityAt == 0, "separates live playback freshness from user activity")
        let stoppedSelection = AutoDetectAdapter.select([(.spotify, .closed), (.appleMusic, .stopped)], current: .spotify)
        check(stoppedSelection.source == nil && stoppedSelection.snapshot == .stopped, "does not select a player only because its app is open")
        check(MenuBarController.shouldUpdateTrack(current: spotify, currentIdentity: "old", next: spotify, nextIdentity: "new", force: false), "reloads lyrics when native track identity changes")
        check(!MenuBarController.shouldAnimateScroll(overflows: true, isPaused: true), "stops marquee scrolling while paused")
        check(MenuBarController.shouldAnimateScroll(overflows: true, isPaused: false), "keeps marquee scrolling while playing")
        check(MenuBarController.shouldHideLyrics(isUserHidden: false, isPlaying: false, stopBehavior: .hide), "hides lyrics by default while paused, stopped, closed, or switching players")
        check(!MenuBarController.shouldHideLyrics(isUserHidden: false, isPlaying: false, stopBehavior: .keep), "keeps the last lyric for non-playing states when configured")
        check(!MenuBarController.shouldHideLyrics(isUserHidden: false, isPlaying: true, stopBehavior: .hide), "shows lyrics while playing")
        for source in PlayerSource.allCases {
            let adapter = MenuBarController.adapter(for: source)
            check(adapter.source == source, "registers the \(source.rawValue) adapter")
            adapter.shutdown()
        }
    }

    private static func testMediaRemotePlayerAdapter() async {
        let event = MediaRemoteEvent(
            bundleIdentifier: "com.tencent.QQMusicMac",
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: "一半一半",
            artist: "Top Barry",
            album: "一半一半",
            duration: 235,
            elapsedTimeNow: 42,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: "qq-track-1",
            mediaType: "MRMediaRemoteMediaTypeMusic"
        )
        guard case let .playing(qqTrack) = MediaRemotePlayerAdapter.snapshot(from: event, source: .qqMusic, isRunning: true) else {
            check(false, "maps a playing QQ Music event")
            return
        }
        check(qqTrack.playerSource == .qqMusic && qqTrack.playbackPosition == 42, "maps QQ Music playback identity and position")
        check(qqTrack.duration == 235 && qqTrack.nativeTrackID == "qq-track-1", "maps QQ Music duration and native ID")

        let sodaEvent = MediaRemoteEvent(
            bundleIdentifier: "com.soda.music",
            parentApplicationBundleIdentifier: nil,
            playing: false,
            title: "周旋",
            artist: "王以太, 艾热 AIR",
            album: "太热爱",
            duration: 290,
            elapsedTimeNow: 67,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: "soda-track-1",
            mediaType: "MRMediaRemoteMediaTypeMusic"
        )
        guard case let .paused(sodaTrack) = MediaRemotePlayerAdapter.snapshot(from: sodaEvent, source: .sodaMusic, isRunning: true) else {
            check(false, "maps a paused Soda Music event")
            return
        }
        check(sodaTrack.playerSource == .sodaMusic && sodaTrack.playbackPosition == 67, "maps Soda Music playback identity and position")
        check(MediaRemotePlayerAdapter.snapshot(from: event, source: .sodaMusic, isRunning: true) == .stopped, "rejects metadata owned by another player")
        check(MediaRemotePlayerAdapter.snapshot(from: nil, source: .qqMusic, isRunning: false) == .closed, "reports a closed MediaRemote player")
        check(MediaRemotePlayerAdapter.snapshot(from: nil, source: .sodaMusic, isRunning: true) == .stopped, "reports a running player without owned metadata as stopped")

        let unavailable = MediaRemotePlayerAdapter(source: .qqMusic, bridge: nil, isRunning: { true })
        let unavailableSnapshot = await unavailable.snapshot()
        check(unavailableSnapshot == .unavailable, "reports missing MediaRemote resources")
        unavailable.shutdown()
    }

    private static func testMediaRemoteBridge() {
        let root = URL(fileURLWithPath: NSTemporaryDirectory())
            .appendingPathComponent("notchmuse-bridge-\(UUID().uuidString)")
        let framework = root.appendingPathComponent("MediaRemoteAdapter.framework")
        let helper = root.appendingPathComponent("MediaRemoteAdapterTestClient")
        let script = root.appendingPathComponent("mediaremote-adapter.pl")
        let watchdog = root.appendingPathComponent("mediaremote-watchdog.sh")
        try? FileManager.default.createDirectory(at: framework, withIntermediateDirectories: true)
        FileManager.default.createFile(atPath: helper.path, contents: Data())
        let fakeBridge = #"""
        use strict;
        use warnings;
        my $command = $ARGV[2] // '';
        if ($command eq 'test') { sleep 2; exit 0; }
        if ($command eq 'stream') { sleep 2; exit 0; }
        print "null\n";
        """#
        try? fakeBridge.write(to: script, atomically: true, encoding: .utf8)
        try? "exec /usr/bin/perl \"$@\"\n".write(to: watchdog, atomically: true, encoding: .utf8)
        try? FileManager.default.setAttributes([.posixPermissions: 0o755], ofItemAtPath: watchdog.path)
        defer { try? FileManager.default.removeItem(at: root) }

        let paths = MediaRemoteBridge.Paths(resourceDirectory: root)
        check(paths.script.path == script.path, "resolves the bridge script relative to resources")
        check(paths.framework.path == framework.path, "resolves the bridge framework relative to resources")
        check(paths.testClient.path == helper.path, "resolves the bridge helper relative to resources")
        check(paths.watchdog.path == watchdog.path, "resolves the bridge watchdog relative to resources")

        let sample = #"{"bundleIdentifier":"com.netease.163music","playing":true,"title":"晴天","uniqueIdentifier":535824739}"#.data(using: .utf8)!
        let event = try? JSONDecoder().decode(MediaRemoteEvent.self, from: sample)
        check(event?.uniqueIdentifier?.rawValue == "535824739", "decodes numeric MediaRemote identifiers")
        let stringID = #"{"bundleIdentifier":"com.netease.163music","playing":true,"title":"Song","uniqueIdentifier":"track-1"}"#.data(using: .utf8)!
        check((try? JSONDecoder().decode(MediaRemoteEvent.self, from: stringID))?.uniqueIdentifier?.rawValue == "track-1", "decodes string MediaRemote identifiers")

        let streamLine = #"{"type":"data","diff":false,"payload":{"bundleIdentifier":"com.netease.163music","playing":true,"title":"晴天"}}"#.data(using: .utf8)!
        check((try? MediaRemoteBridge.decodeStreamLine(streamLine))?.title == "晴天", "decodes a stream payload")
        let empty = #"{"type":"data","diff":false,"payload":{}}"#.data(using: .utf8)!
        check((try? MediaRemoteBridge.decodeStreamLine(empty)) == nil, "ignores an empty stream payload")
        check((try? MediaRemoteBridge.decodeStreamLine(Data("not-json".utf8))) == nil, "rejects malformed stream JSON")

        let bridge = MediaRemoteBridge(paths: paths)
        do {
            try bridge.healthCheck(timeout: 0.05)
            check(false, "times out a blocked bridge health check")
        } catch MediaRemoteBridgeError.timedOut {
            check(true, "times out a blocked bridge health check")
        } catch {
            check(false, "reports the bridge timeout accurately")
        }

        do {
            try bridge.startStream(onEvent: { _ in }, onFailure: { _ in })
            do {
                try bridge.startStream(onEvent: { _ in }, onFailure: { _ in })
                check(false, "rejects a duplicate bridge stream")
            } catch MediaRemoteBridgeError.streamAlreadyRunning {
                check(true, "rejects a duplicate bridge stream")
            } catch {
                check(false, "reports duplicate stream ownership accurately")
            }
            bridge.shutdown()
            check(!bridge.isStreamRunning, "stops the bridge stream synchronously")
        } catch {
            check(false, "starts and stops a bridge stream")
        }
    }

    private static func testNetEaseEventConvergence() {
        func event(
            _ title: String,
            playing: Bool = true,
            owner: String = "com.netease.163music",
            position: TimeInterval = 10
        ) -> MediaRemoteEvent {
            MediaRemoteEvent(
                bundleIdentifier: owner,
                parentApplicationBundleIdentifier: nil,
                playing: playing,
                title: title,
                artist: "Artist",
                album: "Album",
                duration: 200,
                elapsedTimeNow: position,
                timestamp: nil,
                uniqueIdentifier: nil,
                contentItemIdentifier: title,
                mediaType: "MRMediaRemoteMediaTypeMusic"
            )
        }

        var converger = NetEaseEventConverger(quietInterval: 0.3)
        let firstA = event("A")
        let confirmedA = event("A", position: 10.1)
        check(converger.consume(firstA, at: 0).isEmpty, "waits for a new identity to converge")
        check(converger.consume(confirmedA, at: 0.1) == [.event(confirmedA)], "commits two matching identities")
        check(converger.consume(confirmedA, at: 0.2).isEmpty, "drops exact duplicate events")

        let pausedA = event("A", playing: false)
        check(converger.consume(pausedA, at: 0.3) == [.event(pausedA)], "commits same-track playback changes immediately")

        var reusedID = event("Previous")
        reusedID = MediaRemoteEvent(
            bundleIdentifier: reusedID.bundleIdentifier,
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: reusedID.title,
            artist: reusedID.artist,
            album: reusedID.album,
            duration: reusedID.duration,
            elapsedTimeNow: reusedID.elapsedTimeNow,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: "A",
            mediaType: reusedID.mediaType
        )
        check(converger.consume(reusedID, at: 0.4).isEmpty, "treats changed metadata with a reused native ID as a new track")
        check(converger.flush(at: 0.7) == [.event(reusedID)], "converges previous and next actions with reused native IDs")

        let b = event("B")
        check(converger.consume(b, at: 1).isEmpty, "holds one new identity")
        check(converger.flush(at: 1.29).isEmpty, "does not flush before the quiet interval")
        check(converger.flush(at: 1.3) == [.event(b)], "commits a new identity after the quiet interval")

        let partial = MediaRemoteEvent(
            bundleIdentifier: NetEaseEventConverger.bundleIdentifier,
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: "",
            artist: nil,
            album: nil,
            duration: nil,
            elapsedTimeNow: nil,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: nil,
            mediaType: nil
        )
        check(converger.consume(partial, at: 1.4).isEmpty, "ignores partial NetEase metadata")

        var albumChange = event("B", position: 12)
        albumChange = MediaRemoteEvent(
            bundleIdentifier: albumChange.bundleIdentifier,
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: albumChange.title,
            artist: albumChange.artist,
            album: "Transient Album",
            duration: albumChange.duration,
            elapsedTimeNow: albumChange.elapsedTimeNow,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: albumChange.contentItemIdentifier,
            mediaType: albumChange.mediaType
        )
        guard case let .event(stableAlbumEvent) = converger.consume(albumChange, at: 1.5).first else {
            check(false, "keeps album-only changes on the confirmed track")
            return
        }
        check(stableAlbumEvent.album == "Album", "does not churn lyrics for transient album metadata")

        let foreign = event("Other", owner: "com.spotify.client")
        check(converger.consume(foreign, at: 2) == [.clear], "clears NetEase state when another player owns Now Playing")
        check(converger.consume(foreign, at: 2.1).isEmpty, "does not repeat an identical foreign-owner clear")

        var rapid = NetEaseEventConverger(quietInterval: 0.3)
        check(rapid.consume(event("A"), at: 0).isEmpty, "holds rapid transition A")
        check(rapid.consume(event("B"), at: 0.05).isEmpty, "replaces rapid transition A with B")
        check(rapid.consume(event("C"), at: 0.1).isEmpty, "replaces rapid transition B with C")
        check(rapid.flush(at: 0.4) == [.event(event("C"))], "commits only the final rapid transition")
    }

    private static func testNetEaseMusicAdapter() async {
        let event = MediaRemoteEvent(
            bundleIdentifier: NetEaseMusicAdapter.bundleIdentifier,
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: "晴天",
            artist: "周杰伦",
            album: "叶惠美",
            duration: 269,
            elapsedTimeNow: 42,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: "track-1",
            mediaType: "MRMediaRemoteMediaTypeMusic"
        )
        guard case let .playing(track) = NetEaseMusicAdapter.snapshot(from: event, isRunning: true) else {
            check(false, "maps a playing NetEase event")
            return
        }
        check(track.title == "晴天" && track.playerSource == .netEaseMusic, "maps NetEase track metadata")
        check(track.nativeTrackID == "track-1", "preserves the NetEase native track ID")
        guard case let .playing(advanced) = NetEaseMusicAdapter.advanced(.playing(track), since: 100, now: 105) else {
            check(false, "advances a playing NetEase track")
            return
        }
        check(advanced.playbackPosition == 47, "advances cached NetEase playback position between stream events")
        let unknownDuration = NowPlayingTrack(
            title: track.title,
            artist: track.artist,
            album: track.album,
            duration: 0,
            playbackPosition: 42,
            playbackState: .playing,
            playerSource: .netEaseMusic,
            nativeTrackID: track.nativeTrackID,
            isrc: nil,
            versionHints: nil
        )
        check(NetEaseMusicAdapter.advanced(.playing(unknownDuration), since: 100, now: 105).playbackPosition == 47, "advances NetEase playback when duration is unavailable")
        check(!NetEaseMusicAdapter.shouldRefreshPosition(last: 100, now: 100.99), "waits for the NetEase seek refresh interval")
        check(NetEaseMusicAdapter.shouldRefreshPosition(last: 100, now: 101), "refreshes NetEase playback position within one second for seeks")
        check(NetEaseMusicAdapter.isProviderFresh(snapshot: .playing(track), lastUpdateAt: 100, now: 106), "keeps recent NetEase provider data")
        check(!NetEaseMusicAdapter.isProviderFresh(snapshot: .playing(track), lastUpdateAt: 100, now: 106.1), "expires NetEase playback when stream and position refreshes stop succeeding")

        var paused = event
        paused.playing = false
        let pausedSnapshot = NetEaseMusicAdapter.snapshot(from: paused, isRunning: true)
        check(pausedSnapshot.playbackState == .paused, "maps NetEase pause state")
        check(NetEaseMusicAdapter.advanced(pausedSnapshot, since: 100, now: 105).playbackPosition == 42, "does not advance a paused NetEase track")
        let foreign = MediaRemoteEvent(
            bundleIdentifier: "com.spotify.client",
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: "Other",
            artist: nil,
            album: nil,
            duration: nil,
            elapsedTimeNow: nil,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: nil,
            mediaType: nil
        )
        check(NetEaseMusicAdapter.snapshot(from: foreign, isRunning: true) == .stopped, "rejects a foreign Now Playing owner")
        check(NetEaseMusicAdapter.snapshot(from: nil, isRunning: false) == .closed, "reports a closed NetEase app")
        check(NetEaseMusicAdapter.snapshot(from: nil, isRunning: true) == .stopped, "reports a running NetEase app without a current track")
        var incomplete = event
        incomplete = MediaRemoteEvent(
            bundleIdentifier: incomplete.bundleIdentifier,
            parentApplicationBundleIdentifier: nil,
            playing: true,
            title: incomplete.title,
            artist: nil,
            album: incomplete.album,
            duration: incomplete.duration,
            elapsedTimeNow: incomplete.elapsedTimeNow,
            timestamp: nil,
            uniqueIdentifier: nil,
            contentItemIdentifier: incomplete.contentItemIdentifier,
            mediaType: incomplete.mediaType
        )
        check(NetEaseMusicAdapter.snapshot(from: incomplete, isRunning: true) == .stopped, "rejects incomplete NetEase metadata")

        let unavailable = NetEaseMusicAdapter(bridge: nil, isRunning: { true })
        let unavailableSnapshot = await unavailable.snapshot()
        check(unavailableSnapshot == .unavailable, "reports missing bridge resources")
        unavailable.shutdown()
    }

    private static func testAppleMusicResponseParsing() {
        let response = "playing\u{1F}Song\u{1F}Artist\u{1F}Album\u{1F}200\u{1F}42.5\u{1F}ABC123"
        guard case let .playing(track) = AppleMusicAdapter.parse(response) else {
            check(false, "parses a playing Apple Music response")
            return
        }
        check(track.title == "Song" && track.nativeTrackID == "ABC123", "maps Apple Music identity fields")
        check(track.playbackPosition == 42.5 && track.playerSource == .appleMusic, "maps Apple Music playback fields")
        let paused = "paused\u{1F}歌曲 (Live)\u{1F}歌手\u{1F}专辑\u{1F}240\u{1F}12\u{1F}"
        guard case let .paused(pausedTrack) = AppleMusicAdapter.parse(paused) else {
            check(false, "parses a paused Apple Music response")
            return
        }
        check(pausedTrack.nativeTrackID == nil && pausedTrack.versionHints == [.live], "allows missing Apple Music identity and preserves metadata hints")
        check(AppleMusicAdapter.parse("closed") == .closed, "maps a closed Apple Music state")
        check(AppleMusicAdapter.parse("stopped") == .stopped, "maps a stopped Apple Music state")
    }

    private static func testLyricsIssueReport() {
        let track = NowPlayingTrack(
            title: "Song & More",
            artist: "Artist",
            album: "Album",
            duration: 200,
            playbackPosition: 42,
            playbackState: .playing,
            playerSource: .spotify,
            nativeTrackID: nil,
            isrc: nil,
            versionHints: nil
        )
        let url = LyricsIssueReporter.mailtoURL(
            recipient: "feedback@example.com",
            track: track,
            provider: "LRCLIB",
            appVersion: "0.6"
        )
        check(url?.scheme == "mailto", "builds a mailto feedback URL")
        check(url?.absoluteString.contains("Song%20%26%20More") == true, "percent-encodes feedback metadata")
        let chineseURL = LyricsIssueReporter.mailtoURL(
            recipient: "feedback@example.com",
            track: track,
            provider: "LRCLIB",
            appVersion: "0.6",
            language: .simplifiedChinese
        )
        let chineseBody = URLComponents(url: chineseURL!, resolvingAgainstBaseURL: false)?
            .queryItems?.first(where: { $0.name == "body" })?.value
        check(chineseBody?.contains("问题类型") == true, "localizes the Chinese feedback draft")
        let appleMusicTrack = NowPlayingTrack(
            title: "Apple Song",
            artist: "Apple Artist",
            album: "Apple Album",
            duration: 180,
            playbackPosition: 10,
            playbackState: .playing,
            playerSource: .appleMusic,
            nativeTrackID: "ABC",
            isrc: nil,
            versionHints: nil
        )
        let appleMusicURL = LyricsIssueReporter.mailtoURL(
            recipient: "feedback@example.com",
            track: appleMusicTrack,
            provider: "LRCMux",
            appVersion: "0.6",
            language: .english
        )
        let appleMusicBody = URLComponents(url: appleMusicURL!, resolvingAgainstBaseURL: false)?
            .queryItems?.first(where: { $0.name == "body" })?.value
        check(appleMusicBody?.contains("Player source: Apple Music") == true, "includes Apple Music source metadata")
        let emptyURL = LyricsIssueReporter.mailtoURL(
            recipient: "feedback@example.com",
            track: nil,
            provider: nil,
            appVersion: "0.6",
            language: .english
        )
        let emptyBody = URLComponents(url: emptyURL!, resolvingAgainstBaseURL: false)?
            .queryItems?.first(where: { $0.name == "body" })?.value
        check(emptyBody?.contains("Current song: Unknown") == true, "supports feedback with no playing song")
        check(LyricsIssueReporter.mailtoURL(recipient: "FEEDBACK_EMAIL", track: track, provider: nil, appVersion: "0.6") == nil, "does not open an unconfigured feedback address")
    }

    private static func testSingleInstanceLock() {
        let path = URL(fileURLWithPath: NSTemporaryDirectory())
            .appendingPathComponent("notchmuse-self-test-\(UUID().uuidString).lock").path
        var first: SingleInstanceLock? = SingleInstanceLock(path: path)
        check(first != nil, "acquires the first app instance lock")
        check(SingleInstanceLock(path: path) == nil, "rejects a second app instance lock")
        first = nil
        check(SingleInstanceLock(path: path) != nil, "releases the app instance lock on exit")
        try? FileManager.default.removeItem(atPath: path)
    }

    @MainActor private static func testMenuBarSafety() {
        check(AccessibilityManager.requiresAccess(mode: .statusBar, position: .left), "requires accessibility only for the left status bar layout")
        check(!AccessibilityManager.requiresAccess(mode: .statusBar, position: .right), "does not require accessibility for the right status bar layout")
        check(!AccessibilityManager.requiresAccess(mode: .notch, position: .left), "does not require accessibility for Notch Mode")
        check(!MenuBarSafety.isExplicitlyHidden(nil), "treats a missing AXHidden attribute as visible")
        check(!MenuBarSafety.isExplicitlyHidden("unexpected" as CFString), "treats an invalid AXHidden value as visible")
        check(!AccessibilityManager.shouldPrompt(isTrusted: true, hasPrompted: false), "does not prompt after accessibility access is granted")
        check(AccessibilityManager.shouldPrompt(isTrusted: false, hasPrompted: false), "prompts once when accessibility access is required")
        check(!AccessibilityManager.shouldPrompt(isTrusted: false, hasPrompted: true), "does not repeat the accessibility prompt in one launch")
        check(!MenuBarSafety.isExplicitlyHidden(false as NSNumber), "treats AXHidden false as visible")
        check(MenuBarSafety.isExplicitlyHidden(true as NSNumber), "skips explicitly hidden AX elements")
        check(MenuBarSafety.shouldUseCachedMenuGeometry(processID: 1, cachedProcessID: 1, age: 0.49), "reuses recent menu geometry for the same app")
        check(!MenuBarSafety.shouldUseCachedMenuGeometry(processID: 2, cachedProcessID: 1, age: 0.1), "refreshes menu geometry when the frontmost app changes")
        check(!MenuBarSafety.shouldUseCachedMenuGeometry(processID: 1, cachedProcessID: 1, age: 0.5), "refreshes expired menu geometry")
        check(LyricsPosition.allCases == [.left, .right], "exposes only Left and Right status bar positions")
        check(AppPreferences.normalizedPosition("Both") == .right, "migrates the removed Both position to Right")
    }

    private static func testLyricsCache() {
        var cache = LyricsCache(capacity: 100)
        let line = [LyricLine(time: 1, text: "cached")]

        cache.insert([], for: "empty")
        check(cache.value(for: "empty") == nil, "does not cache empty results")

        for index in 0...100 {
            cache.insert(line, for: "track-\(index)")
        }
        check(cache.value(for: "track-0") == nil, "evicts the oldest result over capacity")
        check(cache.value(for: "track-100") == line, "keeps the newest cached result")
        check(cache.value(for: "track-100", bypass: true) == nil, "bypasses cached results on refresh")
    }

    private static func testLyricsHTTP() {
        let response = HTTPURLResponse(url: URL(string: "https://example.com")!, statusCode: 429, httpVersion: nil, headerFields: nil)!
        do {
            _ = try LyricsHTTP.validate(data: Data(), response: response)
            check(false, "rejects a 429 lyrics response")
        } catch let error as LyricsHTTP.StatusError {
            check(error.code == 429 && !LyricsHTTP.isTransient(error), "preserves HTTP 429 and does not retry rate limits")
        } catch {
            check(false, "reports HTTP rate limits with typed status")
        }
    }

    private static func testSmoothScroll() {
        var scroll = ScrollState()
        scroll.reset(at: 100)

        check(scroll.offset(contentWidth: 80, viewportWidth: 100, at: 200) == 0, "does not scroll fitting text")
        check(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 101.1) == 0, "pauses for 1.2 seconds before scrolling")
        check(abs(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 102.2) - 28) < 0.01, "scrolls forward at 28 points per second")
        check(abs(scroll.offset(contentWidth: 156, viewportWidth: 100, speedMultiplier: 0.5, at: 102.2) - 14) < 0.01, "applies the configured animation speed")
        check(abs(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 103.2) - 56) < 0.01, "reaches the scroll endpoint")
        check(abs(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 120) - 56) < 0.01, "stays clamped at the endpoint")
        check(scroll.isFinished(contentWidth: 156, viewportWidth: 100, at: 103.2), "reports completion at the endpoint")
        check(!scroll.isFinished(contentWidth: 156, viewportWidth: 100, at: 102.2), "reports unfinished while scrolling")
        check(scroll.isFinished(contentWidth: 80, viewportWidth: 100, at: 200), "fitting text is already complete")

        scroll.reset(at: 300)
        check(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 301.1) == 0, "reset restarts the initial pause")
        check(abs(scroll.offset(contentWidth: 156, viewportWidth: 100, at: 302.2) - 28) < 0.01, "reset restarts forward scrolling")

        let repeated = [
            LyricLine(time: 1, text: "Again"),
            LyricLine(time: 2, text: "Again")
        ]
        let first = LyricClock.moment(at: 1.5, in: repeated)
        let second = LyricClock.moment(at: 2.1, in: repeated)
        check(first?.text == second?.text, "keeps repeated lyric text unchanged")
        check(first?.identity != second?.identity, "distinguishes repeated lyric lines by identity")
    }

    private static func testOverlayGeometry() {
        let leftSafeArea = NSRect(x: 0, y: 924, width: 646, height: 32)
        let rightSafeArea = NSRect(x: 825, y: 924, width: 645, height: 32)
        let frames = OverlayLaneGeometry.frames(
            screenFrame: NSRect(x: 0, y: 0, width: 1470, height: 956),
            auxiliaryTopLeftArea: leftSafeArea,
            auxiliaryTopRightArea: rightSafeArea,
            statusItemX: 1300,
            foregroundMenuMaxX: 600,
            menuBarHeight: 32
        )
        check(leftSafeArea.contains(frames.left), "keeps the left lyric lane inside the notch-safe area")
        check(rightSafeArea.contains(frames.right), "keeps the right lyric lane inside the notch-safe area")
        check(frames.left.maxX <= 646 && frames.right.minX >= 825, "keeps status bar lanes out of the notch")
        check(frames.left.minX >= 608, "keeps the left lyric lane eight points after foreground menus")
        check(frames.right.maxX <= 1102, "reserves space before status items")
        check(frames.right.maxX == 1102, "does not reserve space for the deleted settings button")
        check(frames.left.width > 0 && frames.right.width > 0, "keeps usable lyric lanes on a notched MacBook")
        check(OverlayMousePolicy.ignoresMouseEvents, "keeps Notch overlays click-through during normal display")

        let coveredLeftLane = OverlayLaneGeometry.frames(
            screenFrame: NSRect(x: 0, y: 0, width: 1470, height: 956),
            auxiliaryTopLeftArea: leftSafeArea,
            auxiliaryTopRightArea: rightSafeArea,
            statusItemX: 1300,
            foregroundMenuMaxX: 700,
            menuBarHeight: 32
        )
        check(coveredLeftLane.left.width == 0, "hides the left lyric lane when foreground menus fill its safe area")

        let hiddenStatusItem = OverlayLaneGeometry.frames(
            screenFrame: NSRect(x: 0, y: 0, width: 1470, height: 956),
            auxiliaryTopLeftArea: leftSafeArea,
            auxiliaryTopRightArea: rightSafeArea,
            statusItemX: 8,
            foregroundMenuMaxX: nil,
            menuBarHeight: 32
        )
        check(hiddenStatusItem.right.width == frames.right.width, "ignores a culled off-screen status item coordinate")

        let fallback = OverlayLaneGeometry.frames(
            screenFrame: NSRect(x: 0, y: 0, width: 1440, height: 900),
            auxiliaryTopLeftArea: nil,
            auxiliaryTopRightArea: nil,
            statusItemX: 1200,
            foregroundMenuMaxX: nil,
            menuBarHeight: 24
        )
        check(fallback.left.maxX <= 720 && fallback.right.minX >= 720, "separates fallback lanes on a non-notched display")
        check(fallback.left.width > 150, "uses available menu bar space on a non-notched display")
    }

    private static func testNotchGeometry() {
        let backgroundBounds = NSRect(x: 0, y: 0, width: 600, height: 40)
        check(NotchGeometry.backgroundRect(in: backgroundBounds, contentWidth: 200, padding: 40).width == 280,
              "fits notch background to lyrics plus per-side padding")
        check(NotchGeometry.backgroundRect(in: backgroundBounds, contentWidth: 200, padding: 80).width == 360,
              "resizes notch background when padding changes")
        check(NotchGeometry.backgroundRect(in: backgroundBounds, contentWidth: 700, padding: 40).width == 600,
              "clips notch background to the lyric window")
        let screen = NSRect(x: 0, y: 0, width: 1470, height: 956)
        let visible = NSRect(x: 0, y: 0, width: 1470, height: 924)
        let compactWidth = WidthGeometry.notchWidth(mode: .compact, availableWidth: visible.width, style: .lyricOnly, customWidth: 500)
        let normalWidth = WidthGeometry.notchWidth(mode: .normal, availableWidth: visible.width, style: .lyricOnly, customWidth: 500)
        let wideWidth = WidthGeometry.notchWidth(mode: .wide, availableWidth: visible.width, style: .lyricOnly, customWidth: 500)
        let compact = NotchGeometry.frame(screenFrame: screen, visibleFrame: visible, style: .lyricOnly, fontSize: 13, width: compactWidth)
        let expanded = NotchGeometry.frame(screenFrame: screen, visibleFrame: visible, style: .expanded, fontSize: 13, width: wideWidth)

        check(compact.midX == screen.midX, "centers Notch Mode on screen")
        check(compact.maxY <= visible.maxY, "keeps Notch Mode below the menu bar")
        check(visible.contains(compact), "keeps Notch Mode inside the visible screen")
        for placement in NotchPlacement.allCases {
            let frame = NotchGeometry.frame(screenFrame: screen, visibleFrame: visible, style: .lyricOnly,
                                            fontSize: 13, width: compactWidth, placement: placement)
            check(visible.contains(frame), "keeps \(placement.rawValue) lyrics inside the visible screen")
            if placement.isVertical { check(frame.height > frame.width, "uses a vertical side panel") }
        }
        check(NotchGeometry.frame(screenFrame: screen, visibleFrame: visible, style: .lyricOnly,
                                  fontSize: 13, width: compactWidth, placement: .bottom).minY < compact.minY,
              "places bottom lyrics above the Dock")
        check(expanded.height > compact.height, "gives Expanded style room for song details")
        check(compactWidth < normalWidth && normalWidth < wideWidth, "makes Notch width presets visibly different")
        check(WidthGeometry.notchWidth(mode: .custom, availableWidth: 600, style: .lyricOnly, customWidth: 900) == 600, "clips custom Notch width to the selected screen")
        check(WidthGeometry.notchWidth(mode: .custom, availableWidth: 600, style: .lyricOnly, customWidth: -40) == 0, "keeps custom Notch width nonnegative")
        check(NotchGeometry.frame(screenFrame: screen, visibleFrame: visible, style: .lyricOnly, fontSize: 13, width: 180).width == 180, "applies the minimum custom Notch width without expanding it")
        check(WidthGeometry.statusBarWidth(mode: .custom, availableWidth: 600, customWidth: -40) == 0, "keeps custom status bar width nonnegative")
        check(WidthGeometry.statusBarWidth(mode: .compact, availableWidth: 400, customWidth: 300) < WidthGeometry.statusBarWidth(mode: .wide, availableWidth: 400, customWidth: 300), "makes status bar width presets visibly different")
        check(WidthGeometry.statusBarWidth(mode: .custom, availableWidth: 600, customWidth: 240) == 240, "applies the selected Custom width to the status bar lane")
        check(WidthGeometry.statusBarWidth(mode: .custom, availableWidth: 600, customWidth: 640) == 600, "clips status bar Custom width to its safe lane")
        let previewScale = WidthGeometry.previewScale(screenWidth: 500)
        let previewSmall = WidthGeometry.notchWidth(mode: .custom, availableWidth: 450, style: .lyricOnly, customWidth: 180 * previewScale)
        let previewLarge = WidthGeometry.notchWidth(mode: .custom, availableWidth: 450, style: .lyricOnly, customWidth: 1000 * previewScale)
        check(previewSmall < previewLarge, "scales custom width values into distinct preview sizes")
        let previewStatusSmall = WidthGeometry.statusBarWidth(mode: .custom, availableWidth: 130, customWidth: 180 * previewScale)
        let previewStatusLarge = WidthGeometry.statusBarWidth(mode: .custom, availableWidth: 130, customWidth: 1000 * previewScale)
        check(previewStatusSmall < previewStatusLarge, "scales status bar custom widths into visibly different preview sizes")
        let previewLeftLane = NSRect(x: 0, y: 0, width: 400 * previewScale, height: 24)
        let preview180 = WidthGeometry.statusBarWidth(mode: .custom, availableWidth: previewLeftLane.width, customWidth: 180 * previewScale)
        let preview400 = WidthGeometry.statusBarWidth(mode: .custom, availableWidth: previewLeftLane.width, customWidth: 400 * previewScale)
        let preview180Frame = WidthGeometry.constrainedFrame(previewLeftLane, width: preview180, alignToTrailingEdge: true)
        check(preview180 < preview400, "shows 180pt and 400pt widths differently in the preview lane")
        check(OverlayLaneGeometry.offsetFrame(preview180Frame, within: previewLeftLane, by: -100 * previewScale).minX < preview180Frame.minX,
              "shows a scaled -100pt offset in the preview lane")
        check(WidthGeometry.previewScale(screenWidth: 500) == 500.0 / 1470, "scales preview offsets with the preview screen")
        check(NotchBackgroundContrast.foreground(on: .white) == .black, "uses dark notch text on a white background")
        check(NotchBackgroundContrast.adjusted([.white], on: .white) == [.black], "keeps white lyric colors readable on white backgrounds")
        check(LyricsColorPreset.solidPresets.count >= 10 && LyricsColorPreset.gradientPresets.count >= 10,
              "offers at least ten solid and gradient lyric colors")
        check(LyricsColorPreset.solidPresets.allSatisfy { !$0.isGradient } &&
              LyricsColorPreset.gradientPresets.allSatisfy(\.isGradient), "separates solid and gradient palettes")
        let gradient = BrandStyle.gradientLyric("ab", colors: [.white, .black], attributes: [:])
        check(gradient.attribute(.foregroundColor, at: 0, effectiveRange: nil) as? NSColor == .white,
              "starts the lyric gradient at its first color")
        check(gradient.attribute(.foregroundColor, at: 1, effectiveRange: nil) as? NSColor == .black,
              "ends the lyric gradient at its second color")
    }

    private static func testNumericInput() {
        check(NumericInput.parse("24", minimum: 10, maximum: 60) == 24, "parses numeric Settings input")
        check(NumericInput.parse(" 0.8 ", minimum: 0.1, maximum: 3) == 0.8, "trims numeric Settings input")
        check(NumericInput.parse("5", minimum: 10, maximum: 100) == 10, "clamps numeric Settings input to its minimum")
        check(NumericInput.parse("1200", minimum: 180, maximum: 1000) == 1000, "clamps Custom Width to its maximum")
        check(NumericInput.parse("wide", minimum: 180, maximum: 1000) == nil, "rejects non-numeric Settings input")

        let suiteName = "app.notchmuse.color-self-test.\(UUID().uuidString)"
        let defaults = UserDefaults(suiteName: suiteName)!
        defer { defaults.removePersistentDomain(forName: suiteName) }
        check(!AppPreferences.showInDock(in: defaults), "new installs stay out of the Dock")
        check(AppPreferences.showMenuBarIcon(in: defaults), "menu bar control stays visible by default")
        defaults.set(true, forKey: AppPreferences.hasShownFirstLaunchGuideKey)
        check(AppPreferences.showInDock(in: defaults), "existing installs keep their Dock behavior")
        defaults.set(false, forKey: AppPreferences.showInDockKey)
        defaults.set(false, forKey: AppPreferences.showMenuBarIconKey)
        check(!AppPreferences.showInDock(in: defaults) && !AppPreferences.showMenuBarIcon(in: defaults),
              "explicit visibility choices persist independently")
        AppPreferences.restorePreviewMenuBarIfNeeded(in: defaults, isPreview: false)
        check(!AppPreferences.showMenuBarIcon(in: defaults), "Preview repair never changes Stable visibility")
        AppPreferences.restorePreviewMenuBarIfNeeded(in: defaults, isPreview: true)
        check(AppPreferences.showMenuBarIcon(in: defaults), "Preview upgrade restores a hidden control icon")
        defaults.set(false, forKey: AppPreferences.showMenuBarIconKey)
        AppPreferences.restorePreviewMenuBarIfNeeded(in: defaults, isPreview: true)
        check(!AppPreferences.showMenuBarIcon(in: defaults), "Preview migration preserves later explicit visibility choices")
        let color = NSColor(calibratedRed: 0.2, green: 0.4, blue: 0.6, alpha: 0.8)
        AppPreferences.setColor(color, forKey: AppPreferences.customLyricsColorKey, in: defaults)
        check(AppPreferences.color(forKey: AppPreferences.customLyricsColorKey, in: defaults) == color, "persists and restores a custom lyric color")
        check(AppPreferences.notchBackgroundMode(in: defaults) == .none, "keeps notch background disabled by default")
        check(AppPreferences.notchBackgroundOpacity(in: defaults) == 0.82, "defaults the notch backdrop opacity independently")
        defaults.set(0.25, forKey: AppPreferences.notchBackgroundOpacityKey)
        check(AppPreferences.notchBackgroundOpacity(in: defaults) == 0.25, "persists the notch backdrop opacity")
        defaults.set(true, forKey: AppPreferences.notchBackgroundEnabledKey)
        check(AppPreferences.notchBackgroundMode(in: defaults) == .black, "keeps legacy enabled backgrounds black by default")
        AppPreferences.setColor(NotchBackgroundPreset.orange.color!, forKey: AppPreferences.notchBackgroundColorKey, in: defaults)
        check(AppPreferences.notchBackgroundPreset(in: defaults) == .orange, "restores a selected notch background preset")
        check(NotchBackgroundPreset.matching(NSColor(calibratedWhite: 0.36, alpha: 1)) == .softGray,
              "recognizes the previous soft gray background preset")
        let customBackground = NSColor(calibratedRed: 0.23, green: 0.41, blue: 0.63, alpha: 1)
        AppPreferences.setColor(customBackground, forKey: AppPreferences.notchBackgroundColorKey, in: defaults)
        check(AppPreferences.notchBackgroundPreset(in: defaults) == .custom, "recognizes a custom notch background color")
    }

    private static func testDisplaySelection() {
        let builtIn = [true, false, false]
        check(ScreenSelection.index(target: .builtIn, builtIn: builtIn, containsPointer: [false, true, false]) == 0, "selects the built-in display")
        check(ScreenSelection.index(target: .external, builtIn: builtIn, containsPointer: [true, false, false]) == 1, "selects an external display")
        check(ScreenSelection.index(target: .auto, builtIn: builtIn, containsPointer: [false, false, true]) == 2, "automatically follows the active display")
        check(ScreenSelection.index(target: .external, builtIn: [true], containsPointer: [true]) == 0, "falls back when no external display is connected")
    }

    private static func testSodaMusicProvider() {
        let source = SodaMusicLyricsSource(deviceID: "7381234567812345678", installID: "7391234567812345678")
        let track = SpotifyTrack(name: "演员", artist: "薛之谦", album: "初学者", duration: 261.3)
        let search = source.searchRequest(for: track)
        check(search.url?.host == "api.qishui.com", "uses the Soda Music API host")
        check(search.url?.path == "/luna/pc/search/track", "uses the Soda Music track search endpoint")
        check(URLComponents(url: search.url!, resolvingAgainstBaseURL: false)?.queryItems?.contains(URLQueryItem(name: "q", value: "演员 薛之谦")) == true, "searches Soda Music by track and artist")

        let searchFixture = Data(#"{"result_groups":[{"data":[{"meta":{"item_type":"track"},"entity":{"track":{"id":"cover","name":"演员 (Cover)","duration":261300,"artists":[{"name":"Other"}],"album":{"name":"Cover"}}}},{"meta":{"item_type":"track"},"entity":{"track":{"id":"6778775241108752385","name":"演员","duration":261277,"artists":[{"name":"薛之谦"}],"album":{"name":"初学者"}}}}]}]}"#.utf8)
        check((try! source.matchingTrackID(in: searchFixture, for: track)) == "6778775241108752385", "strictly matches the correct Soda Music track")

        let detailFixture = Data(#"{"lyric":{"content":"[1000,500]<0,500,0>简单点\n[2000,500]<0,500,0>说话","type":"krc"},"track":{"id":"6778775241108752385","name":"演员","duration":261277,"artists":[{"name":"薛之谦"}]}}"#.utf8)
        check((try! source.parseDetail(detailFixture, for: track)) == [
            LyricLine(time: 1, text: "简单点", endTime: 1.5, segments: [LyricSegment(time: 1, endTime: 1.5, text: "简单点")]),
            LyricLine(time: 2, text: "说话", endTime: 2.5, segments: [LyricSegment(time: 2, endTime: 2.5, text: "说话")])
        ], "parses matched Soda Music KRC lyrics")
    }

    private static func testLRCMuxRequest() {
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "The Album", duration: 201.6)
        let items = URLComponents(url: LRCMuxLyricsSource().request(for: track).url!, resolvingAgainstBaseURL: false)?.queryItems
        check(items?.contains(URLQueryItem(name: "album", value: "The Album")) == true, "sends album to lrcmux")
        check(items?.contains(URLQueryItem(name: "duration", value: "202")) == true, "sends duration to lrcmux in seconds")
        check(items?.contains(URLQueryItem(name: "format", value: "json")) == true, "requests JSON from lrcmux")
    }

    private static func testLRCLIBRequest() {
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        let request = LRCLIBLyricsSource().request(for: track)
        let components = URLComponents(url: request.url!, resolvingAgainstBaseURL: false)
        check(components?.path == "/api/search", "uses LRCLIB search")
        check(components?.queryItems == [
            URLQueryItem(name: "track_name", value: "Song"),
            URLQueryItem(name: "artist_name", value: "Artist")
        ], "sends only official LRCLIB search parameters")
        check(request.timeoutInterval == 8, "uses an eight-second LRCLIB timeout")
        check(request.value(forHTTPHeaderField: "User-Agent") == "NotchMuse/0.3 (macOS)", "sets the LRCLIB user agent")
    }

    private static func testNetEaseRequest() {
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        let source = NetEaseLyricsSource()
        let request = source.searchRequest(for: track)
        check(request.url?.path == "/api/search/get", "uses the plain NetEase search response endpoint")
        let duplicateSearch = Data(#"{"result":{"songs":[{"id":1,"name":"Song","artists":[{"name":"Artist"}],"duration":200000},{"id":2,"name":"song","artists":[{"name":"ARTIST"}],"duration":200000}]}}"#.utf8)
        check((try! source.parseSearch(duplicateSearch)).count == 1, "deduplicates equivalent NetEase recordings")

        let preview = SpotifyTrack(name: "彩券", artist: "薛之谦", album: "天外来物", duration: 60)
        let previewCandidates = [
            TrackMatcher.Candidate(title: "彩券", artists: ["薛之谦"], durationMs: 275_855),
            TrackMatcher.Candidate(title: "彩券（翻唱正式版）", artists: ["零度甜"], durationMs: 275_854)
        ]
        check(source.matchingIndex(for: preview, candidates: previewCandidates) == 0, "matches a unique exact NetEase identity when MediaRemote reports a 60-second preview")
        let shortPreview = SpotifyTrack(name: "彩券", artist: "薛之谦", album: "天外来物", duration: 30)
        check(source.matchingIndex(for: shortPreview, candidates: previewCandidates) == 0, "matches a unique exact NetEase identity when MediaRemote reports a 30-second preview")
        let multiArtistPreview = SpotifyTrack(name: "I Love You 3000 II", artist: "88rising/Stephanie Poetri/王嘉尔", album: "Head in the Clouds II", duration: 30)
        let multiArtistCandidates = [TrackMatcher.Candidate(title: "I Love You 3000 II", artists: ["88rising", "Stephanie Poetri", "王嘉尔"], durationMs: 209_642)]
        check(source.matchingIndex(for: multiArtistPreview, candidates: multiArtistCandidates) == 0, "matches NetEase slash-separated MediaRemote artists")
        let ambiguousPreview = previewCandidates + [
            TrackMatcher.Candidate(title: "彩券", artists: ["薛之谦"], durationMs: 280_000)
        ]
        check(source.matchingIndex(for: preview, candidates: ambiguousPreview) == nil, "rejects ambiguous NetEase preview identities")
        let wrongArtistPreview = [TrackMatcher.Candidate(title: "彩券", artists: ["Other"], durationMs: 275_855)]
        check(source.matchingIndex(for: preview, candidates: wrongArtistPreview) == nil, "rejects a wrong-artist NetEase preview candidate")
    }

    private static func testLRCLIBFixtures() {
        let source = LRCLIBLyricsSource()
        let loveScenario = SpotifyTrack(name: "LOVE SCENARIO", artist: "iKON", album: "Return", duration: 209)
        let conflicting = lrclibJSON([
            ("LOVE SCENARIO", "iKON", "Return", 209, "[00:01.00]사랑을 했다 우리가 만나"),
            ("LOVE SCENARIO", "iKON", "RETURN -KR EDITION-", 217, "[00:01.00]恋に落ちた僕たちは")
        ])
        check((try! source.parse(conflicting, for: loveScenario)).isEmpty, "rejects ambiguous Kana/Hangul LRCLIB versions")

        let conflictOutsideMatching = lrclibJSON([
            ("LOVE SCENARIO", "iKON", "Return", 209, "[00:01.00]사랑을 했다 우리가 만나"),
            ("Unrelated", "Someone Else", "Elsewhere", 180, "[00:01.00]恋に落ちた僕たちは")
        ])
        check((try! source.parse(conflictOutsideMatching, for: loveScenario)).isEmpty, "checks script conflicts across every usable LRCLIB candidate")

        let fairyTale = SpotifyTrack(name: "童话", artist: "光良", album: "童话", duration: 241)
        let fairyTaleSearch = lrclibJSON([
            ("童话镇", "陈一发儿", "童话镇", 241, "[00:01.00]错误歌词"),
            ("童话", "光良", "童话", 241, "[00:01.00]忘了有多久")
        ])
        check((try! source.parse(fairyTaleSearch, for: fairyTale)) == [LyricLine(time: 1, text: "忘了有多久")], "selects the matching 童话 synced lyrics")

        let gangnam = SpotifyTrack(name: "Gangnam Style", artist: "PSY", album: "Psy 6 (Six Rules), Pt. 1", duration: 219)
        let gangnamSearch = lrclibJSON([
            ("Gangnam Style (Live)", "PSY", "Live", 219, "[00:01.00]Everybody dance"),
            ("Gangnam Style", "PSY", "Psy 6 (Six Rules), Pt. 1", 219, "[00:01.00]오빤 강남스타일")
        ])
        check((try! source.parse(gangnamSearch, for: gangnam)) == [LyricLine(time: 1, text: "오빤 강남스타일")], "selects the matching Gangnam Style synced lyrics")

        let japanese = SpotifyTrack(name: "Lemon Japanese ver.", artist: "Kenshi Yonezu", album: "BOOTLEG", duration: 256)
        let japaneseOnly = lrclibJSON([("Lemon Japanese ver.", "Kenshi Yonezu", "BOOTLEG", 256, "[00:01.00]夢ならばどれほどよかったでしょう")])
        check(!(try! source.parse(japaneseOnly, for: japanese)).isEmpty, "keeps explicitly marked Japanese LRCLIB lyrics")

        let romanizedJapanese = lrclibJSON([
            ("Lemon Japanese ver.", "Kenshi Yonezu", "BOOTLEG", 256, "[00:01.00]夢ならばどれほどよかったでしょう"),
            ("Unrelated", "Someone Else", "Elsewhere", 180, "[00:01.00]This is romanized text")
        ])
        check(!(try! source.parse(romanizedJapanese, for: japanese)).isEmpty, "does not treat Kana plus romanized lyrics as a script conflict")

        let unmarkedJapanese = SpotifyTrack(name: "Lemon", artist: "Kenshi Yonezu", album: "BOOTLEG", duration: 256)
        let unmarkedJapaneseOnly = lrclibJSON([("Lemon", "Kenshi Yonezu", "BOOTLEG", 256, "[00:01.00]夢ならばどれほどよかったでしょう")])
        check((try! source.parse(unmarkedJapaneseOnly, for: unmarkedJapanese)).isEmpty, "rejects Kana-dominant lyrics for unmarked Latin Spotify metadata")

        let koreanOnly = lrclibJSON([("Gangnam Style", "PSY", "Psy 6", 219, "[00:01.00]오빤 강남스타일")])
        check(!(try! source.parse(koreanOnly, for: gangnam)).isEmpty, "keeps a single Korean LRCLIB candidate")

        let latin = SpotifyTrack(name: "Hello", artist: "Adele", album: "25", duration: 200)
        let latinOnly = lrclibJSON([("Hello", "Adele", "25", 200, "[00:01.00]Hello from the other side")])
        check(!(try! source.parse(latinOnly, for: latin)).isEmpty, "keeps normal Latin lyrics")

        let missingDuration = try! JSONSerialization.data(withJSONObject: [
            ["id": 1, "trackName": "Hello", "artistName": "Adele", "albumName": "25",
             "duration": NSNull(), "syncedLyrics": "[00:01.00]Incomplete"],
            ["id": 2, "trackName": "Hello", "artistName": "Adele", "albumName": "25",
             "duration": 200, "syncedLyrics": "[00:01.00]Hello from the other side"]
        ])
        check((try? source.parse(missingDuration, for: latin)) == [
            LyricLine(time: 1, text: "Hello from the other side")
        ], "ignores LRCLIB rows without duration")

        let repeatedArtist = try! JSONSerialization.data(withJSONObject: [
            ["id": 1, "trackName": "Wonderwall (Remastered)", "artistName": "Oasis, Oasis",
             "duration": 258.8, "syncedLyrics": "[00:01.00]Today is gonna be the day"],
            ["id": 2, "trackName": "Wonderwall (Remastered)", "artistName": "Oasis",
             "duration": 259, "syncedLyrics": "[00:01.00]Today is gonna be the day"]
        ])
        let wonderwall = SpotifyTrack(name: "Wonderwall (Remastered)", artist: "Oasis", album: "", duration: 259)
        check(!(try! source.parse(repeatedArtist, for: wonderwall)).isEmpty, "deduplicates repeated LRCLIB artist identities")

        let tied = lrclibJSON([
            ("Song", "Artist", "Album", 198, "[00:01.00]First"),
            ("Song (feat. Guest)", "Artist", "Other Album", 202, "[00:01.00]Second")
        ])
        let tiedTrack = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        check((try! source.parse(tied, for: tiedTrack)) == [LyricLine(time: 1, text: "First")], "ranks the exact requested album before ineligible releases")
        let unboundTied = SpotifyTrack(name: "Song", artist: "Artist", album: "", duration: 200)
        check((try! source.parse(tied, for: unboundTied)).isEmpty, "still rejects equal-scoring LRCLIB recordings without album binding")

        let duplicate = lrclibJSON([
            ("Hello!", "ADELE", "25", 200, "[00:01.00]Hello from the other side"),
            ("hello", "Adele", "Deluxe", 201, "[00:01.00]Hello from the other side")
        ])
        check(!(try! source.parse(duplicate, for: latin)).isEmpty, "deduplicates candidates with equivalent normalized metadata")

        let duplicateConflict = lrclibJSON([
            ("LOVE SCENARIO Japanese ver.", "iKON", "Return", 209, "[00:01.00]사랑을 했다 우리가 만나"),
            ("love scenario japanese ver", "IKON", "Return JP", 209, "[00:01.00]恋に落ちた僕たちは")
        ])
        let markedDuplicate = SpotifyTrack(name: "LOVE SCENARIO Japanese ver.", artist: "iKON", album: "Return JP", duration: 209)
        check((try! source.parse(duplicateConflict, for: markedDuplicate)).isEmpty, "checks duplicate metadata for Kana/Hangul conflict before deduplication")
    }

    private static func lrclibJSON(_ rows: [(String, String, String, Double, String)]) -> Data {
        try! JSONSerialization.data(withJSONObject: rows.enumerated().map {
            ["id": $0.offset + 1, "trackName": $0.element.0, "artistName": $0.element.1,
             "albumName": $0.element.2, "duration": $0.element.3, "syncedLyrics": $0.element.4]
        })
    }

    private static func testLRCMuxResponse() {
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        let data = lrcMuxJSON(title: "Song", artist: "Artist", album: "Album", duration: 200, isrc: "USABC1234567", texts: ["Hello", "World"])
        let lines = try! LRCMuxLyricsSource().parse(data, for: track)
        check(lines == [LyricLine(time: 1, text: "Hello", endTime: 2), LyricLine(time: 2, text: "World", endTime: 3)], "parses official lrcmux track/meta/lines JSON")

        let wrongTrack = SpotifyTrack(name: "Different", artist: "Artist", album: "Album", duration: 200)
        check((try! LRCMuxLyricsSource().parse(data, for: wrongTrack)).isEmpty, "reuses track matching for lrcmux metadata")
    }

    private static func testLRCMuxLanguageConflict() {
        let korean = SpotifyTrack(name: "LOVE SCENARIO", artist: "iKON", album: "Return", duration: 209)
        let wrongJapanese = lrcMuxJSON(
            title: "LOVE SCENARIO", artist: "Ikon", album: "Return", duration: 209,
            isrc: "KRA401800015", texts: ["恋に落ちた僕たちは", "消えはしない思い出になる"]
        )
        check((try! LRCMuxLyricsSource().parse(wrongJapanese, for: korean)).isEmpty, "rejects the LOVE SCENARIO Japanese conflict")

        let normalKorean = lrcMuxJSON(
            title: "LOVE SCENARIO", artist: "Ikon", album: "Return", duration: 209,
            isrc: "KRA401800015", texts: ["사랑을 했다 우리가 만나", "지우지 못할 추억이 됐다"]
        )
        check(!(try! LRCMuxLyricsSource().parse(normalKorean, for: korean)).isEmpty, "keeps normal Korean lyrics")

        let japanese = SpotifyTrack(name: "LOVE SCENARIO Japanese ver.", artist: "iKON", album: "JP Edition", duration: 209)
        let validJapanese = lrcMuxJSON(
            title: "LOVE SCENARIO Japanese ver.", artist: "Ikon", album: "JP Edition", duration: 209,
            isrc: "KRA401800015", texts: ["恋に落ちた僕たちは", "消えはしない思い出になる"]
        )
        check(!(try! LRCMuxLyricsSource().parse(validJapanese, for: japanese)).isEmpty, "keeps explicitly marked Japanese lyrics")
    }

    private static func testQQMusicRequests() {
        let source = QQMusicLyricsSource()
        let track = SpotifyTrack(name: "稻香", artist: "周杰伦", album: "魔杰座", duration: 223)
        check(source.searchQueries(for: track) == ["稻香 周杰伦", "稻香"], "falls back from title and artist to title-only QQ search")
        let search = try! source.searchRequest(query: "稻香 周杰伦")
        check(search.httpMethod == "POST", "uses POST for QQ Music search")
        check(search.timeoutInterval == 8, "uses an eight-second QQ Music timeout")
        check(search.value(forHTTPHeaderField: "Referer") == "https://c.y.qq.com/", "sets the QQ Music referer")

        let body = try! JSONSerialization.jsonObject(with: search.httpBody!) as! [String: Any]
        let request = body["req_1"] as! [String: Any]
        check(request["module"] as? String == "music.search.SearchCgiService", "uses the QQ Music search service")
        check(request["method"] as? String == "DoSearchForQQMusicDesktop", "uses the QQ Music desktop search method")

        let lyric = source.lyricRequest(songMID: "003aAYrm3GE0Ac")
        let items = URLComponents(url: lyric.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(items?.contains(URLQueryItem(name: "songmid", value: "003aAYrm3GE0Ac")) == true, "sends the QQ Music song MID")
        check(lyric.timeoutInterval == 8, "uses an eight-second QQ lyric timeout")

        let smartbox = source.smartboxRequest(query: "稻香 周杰伦")
        let smartboxItems = URLComponents(url: smartbox.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(smartboxItems?.contains(URLQueryItem(name: "key", value: "稻香 周杰伦")) == true, "sends the QQ Smartbox query")

        let details = source.songDetailsRequest(songMID: "003aAYrm3GE0Ac")
        let detailsItems = URLComponents(url: details.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(detailsItems?.contains(URLQueryItem(name: "songmid", value: "003aAYrm3GE0Ac")) == true, "requests QQ song details by MID")
    }

    private static func testQQMusicFixtures() {
        let source = QQMusicLyricsSource()
        let track = SpotifyTrack(name: "稻香", artist: "周杰伦", album: "魔杰座", duration: 223)
        let search = try! JSONSerialization.data(withJSONObject: [
            "req_1": ["data": ["body": ["song": ["list": [
                ["id": "string-id", "mid": "wrong", "title": "稻香 (Live)", "singer": [["name": "其他歌手"]], "interval": 223],
                ["mid": "correct", "title": "稻香", "singer": [["name": "周杰伦"]], "interval": 223]
            ]]]]]
        ])
        check((try! source.matchingSongMID(in: search, for: track)) == "correct", "selects the matching QQ Music candidate")

        let wrongArtist = try! JSONSerialization.data(withJSONObject: [
            "req_1": ["data": ["body": ["song": ["list": [
                ["id": 1, "mid": "wrong", "title": "稻香", "singer": [["name": "其他歌手"]], "interval": 223]
            ]]]]]
        ])
        check((try! source.matchingSongMID(in: wrongArtist, for: track)) == nil, "rejects a QQ Music cover by another artist")

        let smartbox = try! JSONSerialization.data(withJSONObject: [
            "data": ["song": ["itemlist": [
                ["mid": "correct", "name": "稻香", "singer": "周杰伦"],
                ["mid": "cover", "name": "稻香", "singer": "其他歌手"]
            ]]]
        ])
        check((try! source.matchingSmartboxSongMID(in: smartbox, for: track)) == "correct", "selects the matching QQ Smartbox candidate")

        func details(interval: Int) -> Data {
            let payload = try! JSONSerialization.data(withJSONObject: [
                "code": 0,
                "data": [["mid": "correct", "title": "稻香", "singer": [["name": "周杰伦"]], "interval": interval]]
            ])
            return Data("getOneSongInfoCallback(\(String(decoding: payload, as: UTF8.self)))".utf8)
        }
        check((try! source.validatedSongMID(in: details(interval: 223), for: track)) == "correct", "validates QQ Smartbox results with real duration")
        check((try! source.validatedSongMID(in: details(interval: 260), for: track)) == nil, "rejects a same-title QQ recording with a different duration")

        let lrc = "[00:01.00]对这个世界如果你有太多的抱怨\n[00:03.00]跌倒了就不敢继续往前走"
        let payload = try! JSONSerialization.data(withJSONObject: [
            "code": 0,
            "lyric": Data(lrc.utf8).base64EncodedString()
        ])
        let jsonp = Data("MusicJsonCallback_lrc(\(String(decoding: payload, as: UTF8.self)))".utf8)
        check((try! source.parseLyrics(jsonp)) == [
            LyricLine(time: 1, text: "对这个世界如果你有太多的抱怨"),
            LyricLine(time: 3, text: "跌倒了就不敢继续往前走")
        ], "decodes QQ Music JSONP and Base64 line lyrics")
        check((try! source.parseLyrics(Data("not jsonp".utf8))).isEmpty, "rejects malformed QQ Music lyric responses")
    }

    private static func testKugouRequests() {
        let source = KugouLyricsSource()
        let track = SpotifyTrack(name: "大鱼", artist: "周深", album: "大鱼", duration: 313)
        let search = source.songSearchRequest(for: track)
        let searchItems = URLComponents(url: search.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(search.url?.host == "mobilecdn.kugou.com", "uses the Kugou song search host")
        check(searchItems?.contains(URLQueryItem(name: "keyword", value: "大鱼 周深")) == true, "sends title and artist to Kugou search")
        check(search.timeoutInterval == 8, "uses an eight-second Kugou search timeout")

        let lyrics = source.lyricsSearchRequest(keyword: "大鱼 周深", duration: 313, hash: "hash")
        let lyricItems = URLComponents(url: lyrics.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(lyricItems?.contains(URLQueryItem(name: "duration", value: "313000")) == true, "sends milliseconds to Kugou lyric search")
        check(lyricItems?.contains(URLQueryItem(name: "hash", value: "hash")) == true, "sends the Kugou song hash")

        let download = source.downloadRequest(id: "123", accessKey: "key")
        let downloadItems = URLComponents(url: download.url!, resolvingAgainstBaseURL: false)?.queryItems
        check(downloadItems?.contains(URLQueryItem(name: "id", value: "123")) == true, "sends the Kugou lyric id")
        check(downloadItems?.contains(URLQueryItem(name: "accesskey", value: "key")) == true, "sends the Kugou lyric access key")
    }

    private static func testKugouFixtures() {
        let source = KugouLyricsSource()
        let track = SpotifyTrack(name: "大鱼", artist: "周深", album: "大鱼", duration: 313)
        let songSearch = try! JSONSerialization.data(withJSONObject: [
            "status": 1,
            "data": ["info": [
                ["hash": "cover", "songname": "大鱼", "singername": "其他歌手", "duration": 313],
                ["hash": "near", "songname": "大鱼", "singername": "周深", "duration": 317],
                ["hash": "parent", "songname": "大鱼 (Live)", "singername": "周深", "duration": 313, "group": [
                    ["hash": "correct", "songname": "大鱼", "singername": "周深", "duration": 313]
                ]]
            ]]
        ])
        check((try! source.matchingSong(in: songSearch, for: track))?.hash == "correct", "selects the closest matching nested Kugou song")

        let duet = SpotifyTrack(name: "打上花火", artist: "DAOKO × 米津玄師", album: "打上花火", duration: 289)
        let duetSearch = try! JSONSerialization.data(withJSONObject: [
            "status": 1,
            "data": ["info": [["hash": "duet", "songname": "打上花火", "singername": "DAOKO、米津玄師", "duration": 289]]]
        ])
        check((try! source.matchingSong(in: duetSearch, for: duet))?.hash == "duet", "matches Kugou ideographic artist separators")

        let lyricSearch = try! JSONSerialization.data(withJSONObject: [
            "status": 200,
            "candidates": [
                ["id": "wrong", "accesskey": "wrong", "singer": "其他歌手", "song": "大鱼", "duration": 313_000],
                ["id": "right", "accesskey": "key", "singer": "周深", "song": "大鱼", "duration": 313_000],
                ["id": "duplicate", "accesskey": "other", "singer": "周深", "song": "大鱼", "duration": 313_100]
            ]
        ])
        check((try! source.matchingLyrics(in: lyricSearch, for: track))?.id == "right", "deduplicates equivalent Kugou lyric uploads")

        let boundaryTrack = SpotifyTrack(name: "AB", artist: "C", album: "Album", duration: 200)
        let boundarySearch = try! JSONSerialization.data(withJSONObject: [
            "status": 200,
            "candidates": [
                ["id": "collision", "accesskey": "wrong", "singer": "BC", "song": "A", "duration": 200_000],
                ["id": "boundary", "accesskey": "right", "singer": "C", "song": "AB", "duration": 200_000]
            ]
        ])
        check((try! source.matchingLyrics(in: boundarySearch, for: boundaryTrack))?.id == "boundary", "keeps title and artist boundaries in Kugou deduplication")

        let encrypted = "a3JjMTjbGsglTQAlwOOCgBP9uCbNoutBagJEl2A0I5z41FTPAPHgqs2PfysRGjnCJwDTNZGBQSLYlGQSt5BRePV0t+kYV7+E9w8oR7sMLx0="
        let krc = try! source.decryptKRC(encrypted)
        let parsedKRC = source.parseKRC(krc)
        check(parsedKRC.map(\.text) == ["你好", "世界"] && parsedKRC.map(\.time) == [1, 3], "decrypts and parses Kugou KRC text/starts")
        check(parsedKRC.allSatisfy { $0.endTime != nil && !$0.segments.isEmpty }, "preserves Kugou KRC ends/segments")
        check((try? source.decryptKRC("not base64")) == nil, "rejects malformed Kugou KRC content")
        check((try? source.decryptKRC(Data("nopepayload".utf8).base64EncodedString())) == nil, "rejects a malformed Kugou KRC header")
        check((try? source.decryptKRC(Data("krc1truncated".utf8).base64EncodedString())) == nil, "rejects truncated Kugou KRC data")
    }

    private static func lrcMuxJSON(title: String, artist: String, album: String, duration: Int, isrc: String, texts: [String]) -> Data {
        let lines = texts.enumerated().map { ["text": $0.element, "start": ($0.offset + 1) * 1000, "end": ($0.offset + 2) * 1000] as [String: Any] }
        return try! JSONSerialization.data(withJSONObject: [
            "track": ["isrc": isrc, "title": title, "artist": artist, "album": album, "duration": duration],
            "meta": ["source": ["id": "test", "name": "Test", "url": "https://example.com"], "level": "line"],
            "lines": lines
        ])
    }

    @MainActor
    private static func testLyricsClient() async {
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "Album", duration: 200)
        let calls = SourceCalls()
        let first = [LyricLine(time: 1, text: "first")]
        let refreshed = [LyricLine(time: 2, text: "refreshed")]
        let client = LyricsClient(sources: [
            { _ in
                _ = await calls.record(0)
                throw NSError(domain: "SelfTests", code: 1)
            },
            { _ in
                _ = await calls.record(1)
                return []
            },
            { _ in
                let count = await calls.record(2)
                return count == 1 ? first : refreshed
            }
        ])

        let fetched = try! await client.syncedLyrics(for: track)
        check(fetched == first, "returns the first non-empty result despite one source failure")
        let selectedProvider = client.selectedProvider
        check(selectedProvider != nil, "records the selected lyrics provider for feedback")
        var counts = await calls.snapshot()
        check(counts == [1, 1, 1], "calls all three configured sources")

        let cached = try! await client.syncedLyrics(for: track)
        check(cached == first, "returns cached lyrics")
        check(client.selectedProvider == selectedProvider, "preserves the selected provider on a cache hit")
        counts = await calls.snapshot()
        check(counts == [1, 1, 1], "cache hit does not call sources")

        let refresh = try! await client.syncedLyrics(for: track, bypassCache: true)
        check(refresh == refreshed, "bypassCache refreshes and updates lyrics")
        counts = await calls.snapshot()
        check(counts == [2, 2, 2], "bypassCache calls all sources again")

        let refreshedCache = try! await client.syncedLyrics(for: track)
        check(refreshedCache == refreshed, "caches refreshed lyrics")
        counts = await calls.snapshot()
        check(counts == [2, 2, 2], "refreshed cache does not call sources")

        let cancellation = CancellationProbe()
        let raced = await LyricsClient.firstNonEmpty([
            { _ in
                await cancellation.recordStarted()
                do {
                    try await Task.sleep(for: .seconds(30))
                } catch is CancellationError {
                    await cancellation.recordCancelled()
                } catch {}
                if Task.isCancelled {
                    await cancellation.recordCancelled()
                }
                return []
            },
            { _ in
                await cancellation.waitUntilStarted()
                return first
            }
        ], for: track, window: 0.05)
        check(raced == first, "returns the first non-empty raced result")
        let wasCancelled = await cancellation.wasCancelled()
        check(wasCancelled, "cancels pending lyric sources at collection deadline")

        let offlineClient = LyricsClient(sources: [
            { _ in throw URLError(.notConnectedToInternet) },
            { _ in throw URLError(.timedOut) }
        ])
        do {
            _ = try await offlineClient.syncedLyrics(for: track)
            check(false, "reports a network failure when every lyric source fails")
        } catch let error as LyricsClientError {
            check(error == .networkFailure, "reports a network failure when every lyric source fails")
        } catch {
            check(false, "uses the lyrics client network error")
        }

        let aggregateHit = await LyricsClient.firstNonEmptyResult([
            { _ in [] },
            { _ in first }
        ], for: track)
        check(aggregateHit.lines == first, "diagnostics preserves first non-empty behavior")
        check(aggregateHit.aggregateReason == "hit", "diagnostics records final hit")
        check(aggregateHit.selectedProvider == "source_2", "diagnostics records selected provider label")

        let aggregateEmpty = await LyricsClient.firstNonEmptyResult([
            { _ in [] },
            { _ in [] }
        ], for: track)
        check(aggregateEmpty.lines.isEmpty, "diagnostics preserves all-empty behavior")
        check(aggregateEmpty.aggregateReason == "empty", "diagnostics records all-empty aggregate")

        let aggregateFailed = await LyricsClient.firstNonEmptyResult([
            { _ in throw URLError(.timedOut) },
            { _ in throw URLError(.notConnectedToInternet) }
        ], for: track)
        check(aggregateFailed.lines.isEmpty, "diagnostics preserves all-failed behavior")
        check(aggregateFailed.aggregateReason == "all_failed", "diagnostics records all-failed aggregate")
    }

    private static func testLRCMuxLive() async {
        let source = LRCMuxLyricsSource()
        let conflict = SpotifyTrack(name: "LOVE SCENARIO", artist: "iKON", album: "Return", duration: 209)
        let conflictLines = try! await source.syncedLyrics(for: conflict)
        check(conflictLines.isEmpty, "rejects the live LOVE SCENARIO conflict")

        let representatives = [
            SpotifyTrack(name: "成都", artist: "赵雷", album: "无法长大", duration: 328),
            SpotifyTrack(name: "Shape of You", artist: "Ed Sheeran", album: "÷", duration: 234)
        ]
        for track in representatives {
            let lines = try! await source.syncedLyrics(for: track)
            check(!lines.isEmpty, "keeps live LRC for \(track.name)")
        }
    }

    private static func testQQMusicLive() async {
        let source = QQMusicLyricsSource()
        let representatives = [
            SpotifyTrack(name: "稻香", artist: "周杰伦", album: "魔杰座", duration: 223),
            SpotifyTrack(name: "如愿", artist: "王菲", album: "如愿", duration: 265),
            SpotifyTrack(name: "光年之外", artist: "G.E.M.邓紫棋", album: "光年之外", duration: 235)
        ]
        for track in representatives {
            let lines = try! await source.syncedLyrics(for: track)
            print("QQ Music live \(track.name): \(lines.count) lines")
            check(!lines.isEmpty, "fetches live QQ Music lyrics for \(track.name)")
        }
    }

    private static func testSodaMusicLive() async {
        let track = SpotifyTrack(name: "演员", artist: "薛之谦", album: "初学者", duration: 261.3)
        do {
            let lines = try await SodaMusicLyricsSource().syncedLyrics(for: track)
            print("Soda Music live \(track.name): \(lines.count) lines")
            check(!lines.isEmpty, "fetches live Soda Music lyrics")
        } catch {
            check(false, "fetches live Soda Music lyrics: \(error)")
        }
    }

    private static func testLRCLIBLive() async {
        let source = LRCLIBLyricsSource()
        do {
            let loveScenario = SpotifyTrack(name: "LOVE SCENARIO", artist: "iKON", album: "Return", duration: 209)
            let conflictLines = try await source.syncedLyrics(for: loveScenario)
            print("LRCLIB live LOVE SCENARIO: \(conflictLines.count) lines")
            check(conflictLines.isEmpty, "rejects a live LRCLIB LOVE SCENARIO conflict window")
        } catch {
            fputs("LRCLIB live LOVE SCENARIO skipped after network failure: \(error)\n", stderr)
        }

        let expected = [
            SpotifyTrack(name: "童话", artist: "光良", album: "童话", duration: 242),
            SpotifyTrack(name: "Gangnam Style", artist: "PSY", album: "Psy 6 (Six Rules), Pt. 1", duration: 219)
        ]
        for track in expected {
            do {
                let lines = try await source.syncedLyrics(for: track)
                print("LRCLIB live \(track.name): \(lines.count) lines")
                check(!lines.isEmpty, "selects live LRCLIB lyrics for \(track.name)")
            } catch {
                fputs("LRCLIB live \(track.name) skipped after network failure: \(error)\n", stderr)
            }
        }
    }

    private static func testTrackMatcher() {
        func track(_ name: String, _ artist: String = "Artist", _ duration: Double = 200) -> SpotifyTrack {
            SpotifyTrack(name: name, artist: artist, album: "Album", duration: duration)
        }

        func candidate(_ title: String, _ artists: [String] = ["Artist"], _ durationMs: Int = 200_000) -> TrackMatcher.Candidate {
            TrackMatcher.Candidate(title: title, artists: artists, durationMs: durationMs)
        }

        let accepted: [(SpotifyTrack, TrackMatcher.Candidate)] = [
            (track("成都", "赵雷", 328), candidate("成都", ["赵雷"], 328_020)),
            (track("演员", "薛之謙", 261), candidate("演员", ["薛之谦"], 261_000)),
            (track("说散就散", "JC", 231), candidate("说散就散", ["JC 陈咏桐"], 231_000)),
            (track("Hello!", "Adele"), candidate("hello", ["ADELE"])),
            (track("Beyonce", "Beyonce"), candidate("Beyonce", ["Beyonce"])),
            (track("Song (feat. Guest)", "Artist, Guest"), candidate("Song", ["Artist", "Guest"])),
            (track("Song(feat.Live)"), candidate("Song")),
            (track("Song - 2011 Remaster"), candidate("Song (Remastered 2011)")),
            (track("Song", "Artist & Guest"), candidate("Song", ["Artist", "Guest"])),
            (track("Song", "Artist & Guest"), candidate("Song", ["Guest", "Artist"])),
            (track("打上花火", "DAOKO × 米津玄師", 289), candidate("打上花火", ["DAOKO", "米津玄師"], 289_000)),
            (track("打上花火", "DAOKO × 米津玄師", 289), candidate("打上花火", ["DAOKO、米津玄師"], 289_000)),
            (track("Cancion", "Jose"), candidate("Canción", ["José"])),
            (track("夜に駆ける", "YOASOBI", 262), candidate("夜に駆ける", ["YOASOBI"], 262_000)),
            (track("봄날", "BTS", 274), candidate("봄날", ["BTS"], 274_000)),
            (track("Song"), candidate("Song", ["Artist"], 208_000))
        ]
        for (source, result) in accepted {
            check(TrackMatcher.score(source, candidate: result) >= TrackMatcher.acceptanceThreshold, "accepts \(source.name) by \(source.artist)")
        }

        let rejected: [(SpotifyTrack, TrackMatcher.Candidate)] = [
            (track("Song", "AB, C"), candidate("Song", ["A", "BC"])),
            (track("Song", "AC/DC"), candidate("Song", ["DC"])),
            (track("Song", "Earth, Wind & Fire"), candidate("Song", ["Fire"])),
            (track("Song", "Artist, Guest"), candidate("Song", ["Guest"])),
            (track("Song", "Artist feat. Guest"), candidate("Song (feat. Guest)", ["Artist"])),
            (track("Song", "Artist, Guest"), candidate("Song", ["Guest", "Other"])),
            (track("成都", "赵雷", 328), candidate("成都", ["其他歌手"], 328_020)),
            (track("Hotel California", "Eagles", 391), candidate("Hotel California", ["Eagles Tribute"], 391_000)),
            (track("乾", "Artist", 200), candidate("幹", ["Artist"], 200_000)),
            (track("成都", "赵雷", 328), candidate("成都", ["赵雷"], 340_001)),
            (track("Song"), candidate("Song", ["Artist"], 208_001)),
            (track("Hello"), candidate("Hello World")),
            (track("Hello World"), candidate("Hello")),
            (track("Song (Live)"), candidate("Song")),
            (track("Song"), candidate("Song (Live)")),
            (track("Song (Remix)"), candidate("Song")),
            (track("Song (Acoustic)"), candidate("Song")),
            (track("Song"), candidate("Song (Instrumental)")),
            (track("Song (Live Acoustic)"), candidate("Song (Live)")),
            (track("Song"), candidate("Different", ["Artist"], 200_000))
        ]
        for (source, result) in rejected {
            check(TrackMatcher.score(source, candidate: result) < TrackMatcher.acceptanceThreshold, "rejects \(source.name) by \(source.artist)")
        }

        let source = track("Song", "Artist", 200)
        let ranked = [
            candidate("Song", ["Artist"], 208_000),
            candidate("Song", ["Artist"], 200_000),
            candidate("Wrong", ["Artist"], 200_000)
        ]
        check(TrackMatcher.bestMatchIndex(for: source, candidates: ranked) == 1, "selects the highest score")

        let ambiguous = [
            candidate("Song", ["Artist"], 200_000),
            candidate("Song", ["Artist"], 204_000)
        ]
        check(TrackMatcher.bestMatchIndex(for: source, candidates: ambiguous) == nil, "rejects ambiguous matches")

        check(TrackMatcher.bestMatchIndex(for: source, candidates: [candidate("Wrong")]) == nil, "rejects a non-match")
    }

    private static func testTrackMatcherDiagnostics() {
        func track(_ name: String, _ artist: String = "Artist", _ duration: Double = 200) -> SpotifyTrack {
            SpotifyTrack(name: name, artist: artist, album: "Album", duration: duration)
        }

        func candidate(_ title: String, _ artists: [String] = ["Artist"], _ durationMs: Int = 200_000) -> TrackMatcher.Candidate {
            TrackMatcher.Candidate(title: title, artists: artists, durationMs: durationMs)
        }

        let source = track("Song")
        let selected = TrackMatcher.diagnostics(for: source, candidates: [
            candidate("Wrong"),
            candidate("Song")
        ])
        check(selected.selectedIndex == 1, "diagnostics records selected candidate")
        check(selected.rejectReason == "selected", "diagnostics records selected reason")
        check(selected.topScore >= TrackMatcher.acceptanceThreshold, "diagnostics records top score")

        let belowThreshold = TrackMatcher.diagnostics(for: source, candidates: [candidate("Wrong")])
        check(belowThreshold.selectedIndex == nil, "diagnostics records no selection below threshold")
        check(belowThreshold.rejectReason == "below_threshold", "diagnostics records below threshold")

        let ambiguous = TrackMatcher.diagnostics(for: source, candidates: [
            candidate("Song", ["Artist"], 200_000),
            candidate("Song", ["Artist"], 204_000)
        ])
        check(ambiguous.selectedIndex == nil, "diagnostics records ambiguous no selection")
        check(ambiguous.rejectReason == "ambiguous_gap", "diagnostics records ambiguity")
        check(ambiguous.ambiguityGap < 6, "diagnostics records ambiguity gap")
    }
}
private actor SourceCalls {
    private(set) var counts = [0, 0, 0]

    func record(_ source: Int) -> Int {
        counts[source] += 1
        return counts[source]
    }

    func snapshot() -> [Int] {
        counts
    }
}

private actor CancellationProbe {
    private var started = false
    private var cancelled = false

    func recordStarted() {
        started = true
    }

    func waitUntilStarted() async {
        while !started {
            await Task.yield()
        }
    }

    func recordCancelled() {
        cancelled = true
    }

    func wasCancelled() -> Bool {
        cancelled
    }
}
#endif
