import AppKit
import Foundation

struct AnnouncementEntry: Codable, Equatable, Sendable {
    let id: String
    let kind: String?
    let date: String?
    let badgeZh: String?
    let badgeEn: String?
    let titleZh: String
    let titleEn: String
    let bodyZh: String
    let bodyEn: String
    let url: String?

    enum CodingKeys: String, CodingKey {
        case id, kind, date, url
        case badgeZh = "badge_zh"
        case badgeEn = "badge_en"
        case titleZh = "title_zh"
        case titleEn = "title_en"
        case bodyZh = "body_zh"
        case bodyEn = "body_en"
    }

    var localizedBadge: String? {
        AppPreferences.language == .simplifiedChinese ? (badgeZh ?? badgeEn) : (badgeEn ?? badgeZh)
    }

    var localizedTitle: String {
        AppPreferences.language == .simplifiedChinese ? titleZh : titleEn
    }

    var localizedBody: String {
        AppPreferences.language == .simplifiedChinese ? bodyZh : bodyEn
    }

    var safeURL: URL? {
        guard let url, let parsed = URL(string: url),
              parsed.scheme?.lowercased() == "https",
              let host = parsed.host?.lowercased(),
              host == "notchmuse.com" || host == "www.notchmuse.com" || host == "github.com" else {
            return nil
        }
        return parsed
    }
}

struct AppAnnouncement: Codable, Equatable, Sendable {
    let id: String
    let titleZh: String
    let titleEn: String
    let url: String
    let enabled: Bool
    let items: [AnnouncementEntry]?

    enum CodingKeys: String, CodingKey {
        case id, url, enabled, items
        case titleZh = "title_zh"
        case titleEn = "title_en"
    }

    var localizedTitle: String {
        AppPreferences.language == .simplifiedChinese ? titleZh : titleEn
    }

    var safeURL: URL? {
        guard let parsed = URL(string: url),
              parsed.scheme?.lowercased() == "https",
              let host = parsed.host?.lowercased(),
              host == "notchmuse.com" || host == "www.notchmuse.com" || host == "github.com" else {
            return nil
        }
        return parsed
    }
}

@MainActor
final class AnnouncementManager {
    static let shared = AnnouncementManager()
    static let notification = Notification.Name("NotchMuseAnnouncementDidChange")
    private static let seenKey = "SeenAnnouncementIDs"
    private static let feedURL = URL(string: "https://notchmuse.com/announcements.json")!
    private static let periodicInterval: TimeInterval = 6 * 3600
    private static let staleInterval: TimeInterval = 30 * 60

    private static let fallbackItems: [AnnouncementEntry] = [
        AnnouncementEntry(
            id: "v0.8.5",
            kind: "release",
            date: "2026-11-20",
            badgeZh: "最新版本",
            badgeEn: "Latest",
            titleZh: "v0.8.5 — 版本号展示与更新交互体验完善",
            titleEn: "v0.8.5 — Version Display & Smoother Update Feedback",
            bodyZh: "• 在设置页「通用」与菜单栏下拉菜单底部清晰展示当前版本号与 Build 号\n• 后台静默下载更新期间点击「检查更新」不再无响应，改为明确提示当前进度\n• 完整包含应用内「更新与公告」中心、定时静默刷新、未读小圆点及统一反馈邮箱 support@notchmuse.com",
            bodyEn: "• Added clear version and build number display in Settings → General and at the bottom of the Menu Bar dropdown\n• Clicking Check for Updates while a background download is running now shows a clear status message instead of ignoring the click\n• Includes the native in-app Updates & Announcements window, quiet background refresh, unread dot, and support@notchmuse.com",
            url: "https://notchmuse.com/releases/v0.8.5/NotchMuse.html"
        ),
        AnnouncementEntry(
            id: "v0.8.4",
            kind: "release",
            date: "2026-11-20",
            badgeZh: "历史版本",
            badgeEn: "Release",
            titleZh: "v0.8.4 — 应用内更新公告中心与统一反馈入口",
            titleEn: "v0.8.4 — In-App Announcements Center & Unified Support",
            bodyZh: "• 点击顶部公告条不再跳转浏览器，改为直接打开原生「更新与公告」窗口查看历史版本与平台公告，且公告条常驻不消失\n• 新增未读小圆点提示与后台定时静默刷新（每 6 小时及打开设置页时按需更新）\n• 更新说明弹窗支持按系统语言自动展示中文/英文并可零延迟一键切换\n• 反馈邮箱统一升级为 support@notchmuse.com，并在公告窗口底部内置直达入口",
            bodyEn: "• Clicking the top announcement bar now opens a native in-app Updates & Announcements window instead of a browser tab, while keeping the banner permanently pinned\n• Added a subtle unread dot for new announcements and quiet background refresh (every 6 hours and when reopening Settings)\n• Release notes now default to your macOS language with instant one-click EN/ZH switching\n• Unified support email to support@notchmuse.com with a direct footer link inside the announcements window",
            url: "https://notchmuse.com/releases/v0.8.4/NotchMuse.html"
        ),
        AnnouncementEntry(
            id: "v0.8.3",
            kind: "release",
            date: "2026-11-20",
            badgeZh: "历史版本",
            badgeEn: "Release",
            titleZh: "v0.8.3 — 四平台歌词命中率提升至 90%",
            titleEn: "v0.8.3 — 90% Lyrics Match Rate Across 4 Players",
            bodyZh: "• Apple Music（43% → 90%）、Spotify（58% → 90%）、网易云音乐（45% → 90%）、汽水音乐（44% → 90%）\n• 恢复酷狗/QQ 音乐直连并支持逐字时间戳解析，消除 <00:12.34> 异常数字串\n• 启动自动静默检查更新 + 设置页独立「自动下载并安装更新」开关\n• 刘海/悬浮毛玻璃质感、0.5pt 描边与胶囊工具条升级",
            bodyEn: "• Apple Music (43% → 90%), Spotify (58% → 90%), NetEase Cloud (45% → 90%), Soda Music (44% → 90%)\n• Restored direct Kugou & QQ Music sources and Enhanced LRC word-timestamp parsing\n• Automatic launch update checks + independent auto download & install toggle\n• Upgraded Notch/Free Floating frosted vibrancy, 0.5pt rim, and capsule hover bar",
            url: "https://notchmuse.com/releases/v0.8.3/NotchMuse.html"
        ),
        AnnouncementEntry(
            id: "v0.8.2",
            kind: "release",
            date: "2026-11-10",
            badgeZh: "历史版本",
            badgeEn: "Release",
            titleZh: "v0.8.2 — 应用内自动更新与播放器识别增强",
            titleEn: "v0.8.2 — Built-in Auto-Updates & Player Detection",
            bodyZh: "• 正式集成 Sparkle 应用内更新机制与 EdDSA 签名校验\n• 增强网易云音乐、QQ 音乐、汽水音乐与 Spotify 的播放状态同步",
            bodyEn: "• Integrated Sparkle in-app updater with EdDSA signature verification\n• Improved playback sync across NetEase Cloud, QQ Music, Soda Music, and Spotify",
            url: "https://notchmuse.com/releases/v0.8.2/NotchMuse.md"
        ),
        AnnouncementEntry(
            id: "v0.8.1",
            kind: "release",
            date: "2026-10-18",
            badgeZh: "历史版本",
            badgeEn: "Release",
            titleZh: "v0.8.1 — 自由悬浮模式与时间轴精准同步",
            titleEn: "v0.8.1 — Free Floating Mode & Precision Timing Sync",
            bodyZh: "• 支持桌面自由悬浮词条、单行/双行切换与手动微调时间偏移\n• 优化菜单栏歌词渲染性能与低功耗表现",
            bodyEn: "• Added Free Floating desktop lyrics, 1/2-line modes, and manual timing offset\n• Optimized menu-bar rendering and low-power idle behavior",
            url: "https://notchmuse.com/releases/v0.8.1/NotchMuse.md"
        )
    ]

    private let defaults: UserDefaults
    private var hasStarted = false
    private var lastFetchedAt: Date?
    private var periodicTimer: Timer?

    private(set) var current: AppAnnouncement? = AppAnnouncement(
        id: "v0.8.5",
        titleZh: "v0.8.5 已发布：版本号展示与更新体验完善，点击查看详情",
        titleEn: "v0.8.5 Released: Version display & smoother update feedback — View",
        url: "https://notchmuse.com/releases/v0.8.5/NotchMuse.html",
        enabled: true,
        items: AnnouncementManager.fallbackItems
    )

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
    }

    var activeAnnouncement: AppAnnouncement? {
        guard let current, current.enabled else { return nil }
        return current
    }

    var hasUnread: Bool {
        guard let active = activeAnnouncement else { return false }
        return !seenIDs.contains(active.id)
    }

    var historyItems: [AnnouncementEntry] {
        if let items = current?.items, !items.isEmpty {
            return items
        }
        return Self.fallbackItems
    }

    private var seenIDs: Set<String> {
        Set(defaults.stringArray(forKey: Self.seenKey) ?? [])
    }

    func refreshIfNeeded() {
        guard !hasStarted else { return }
        hasStarted = true
        refreshNow()
        schedulePeriodicRefresh()
    }

    func refreshIfStale() {
        if let lastFetchedAt, Date().timeIntervalSince(lastFetchedAt) < Self.staleInterval {
            return
        }
        refreshNow()
    }

    func refreshNow() {
        lastFetchedAt = Date()
        Task {
            await fetchRemote()
        }
    }

    private func schedulePeriodicRefresh() {
        periodicTimer?.invalidate()
        periodicTimer = Timer.scheduledTimer(withTimeInterval: Self.periodicInterval, repeats: true) { [weak self] _ in
            Task { @MainActor [weak self] in
                self?.refreshNow()
            }
        }
    }

    private func fetchRemote() async {
        var request = URLRequest(url: Self.feedURL)
        request.timeoutInterval = 4
        request.cachePolicy = .reloadIgnoringLocalCacheData
        guard let (data, response) = try? await URLSession.shared.data(for: request),
              (response as? HTTPURLResponse)?.statusCode == 200,
              let decoded = try? JSONDecoder().decode(AppAnnouncement.self, from: data) else {
            return
        }
        if decoded != current {
            current = decoded
            NotificationCenter.default.post(name: Self.notification, object: nil)
        }
    }

    func markCurrentSeen() {
        guard let id = current?.id else { return }
        var ids = seenIDs
        if ids.insert(id).inserted {
            defaults.set(Array(ids).sorted(), forKey: Self.seenKey)
            NotificationCenter.default.post(name: Self.notification, object: nil)
        }
    }

    func openActive() {
        AppAnalytics.shared.capture("announcement_opened")
        markCurrentSeen()
        refreshNow()
        AnnouncementWindowController.shared.show()
    }
}
