import AppKit
import Combine
import SwiftUI

enum IslandPage: String, CaseIterable, Identifiable {
    case home, player, weather, calendar, timer, todo, notes, shelf
    var id: String { rawValue }

    var symbol: String {
        switch self {
        case .home: return "house"
        case .player: return "music.note"
        case .weather: return "cloud.sun"
        case .calendar: return "calendar"
        case .timer: return "timer"
        case .todo: return "checkmark.square"
        case .notes: return "note.text"
        case .shelf: return "tray"
        }
    }

    var color: Color {
        switch self {
        case .home: return Theme.blue
        case .player: return Theme.green
        case .weather: return Theme.yellow
        case .calendar: return Theme.red
        case .timer: return Theme.orange
        case .todo: return Theme.blue
        case .notes: return Theme.yellow
        case .shelf: return Theme.teal
        }
    }

    var title: String {
        switch self {
        case .home: return "Übersicht"
        case .player: return "Player"
        case .weather: return "Wetter"
        case .calendar: return "Kalender"
        case .timer: return "Timer"
        case .todo: return "To Do"
        case .notes: return "Notiz"
        case .shelf: return "Ablage"
        }
    }
}

/// Ein kurzer Hinweis, der unter der Notch aufklappt.
enum BannerKind {
    case song
    case charging(level: Int, plugged: Bool)
    case device(name: String, connected: Bool, headphones: Bool)
    case timerDone(minutes: Int)
    case info(symbol: String, color: Color, title: String, text: String)

    var seconds: Double {
        switch self {
        case .song: return 3.5
        case .charging: return 3
        case .device: return 3.5
        case .timerDone: return 12
        case .info: return 4
        }
    }
}

struct Banner: Identifiable {
    let id = UUID()
    let kind: BannerKind
}

/// Zustand der Insel: Ruhe, Live-Aktivität, Hinweis oder große Island.
final class Island: ObservableObject {
    static let shared = Island()

    enum Mode { case idle, live, banner, expanded }
    enum Live { case none, music, timer }

    @Published private(set) var mode: Mode = .idle
    @Published private(set) var live: Live = .none
    @Published private(set) var banner: Banner?
    @Published var page: IslandPage = .home
    @Published var hovering = false
    @Published var dropTargeted = false

    // Geometrie der Notch, gesetzt vom Fenster
    @Published var notchWidth: CGFloat = 200
    @Published var notchHeight: CGFloat = 32
    @Published var hasNotch = false

    private(set) var openedByHover = false
    private var wantExpanded = false
    private var queue: [Banner] = []
    private var bannerTimer: DispatchWorkItem?
    private var bag = Set<AnyCancellable>()
    private var pausedSince: Date?

    private init() {
        MediaCenter.shared.objectWillChange
            .merge(with: CountdownTimer.shared.$state.map { _ in () }.eraseToAnyPublisher())
            .merge(with: Prefs.shared.objectWillChange)
            .receive(on: DispatchQueue.main)
            .sink { [weak self] _ in DispatchQueue.main.async { self?.update() } }
            .store(in: &bag)
    }

    // MARK: Größen

    struct Geometry: Equatable {
        var width: CGFloat
        var height: CGFloat
        var top: CGFloat     // nach innen gewölbte Ohren oben
        var bottom: CGFloat  // Rundung unten
    }

    var geometry: Geometry {
        let nh = notchHeight
        let idleW = hasNotch ? notchWidth : 190
        switch mode {
        case .idle:
            let w = hovering ? idleW + 24 : idleW
            let h = hovering ? nh + 4 : nh
            return Geometry(width: w, height: h, top: 6, bottom: hasNotch ? 10 : nh / 2)
        case .live:
            let side: CGFloat = hovering ? 68 : 60
            return Geometry(width: (hasNotch ? notchWidth : 120) + side * 2, height: hovering ? nh + 4 : nh, top: 6, bottom: hasNotch ? 12 : nh / 2)
        case .banner:
            return Geometry(width: max(420, notchWidth + 220), height: nh + 66, top: 10, bottom: 24)
        case .expanded:
            return Geometry(width: max(CGFloat(Prefs.shared.expandedWidth), notchWidth + 320), height: nh + 232, top: 14, bottom: 32)
        }
    }

    /// Größter Platz, den die Insel je braucht (für das Fenster)
    var maxSize: CGSize {
        CGSize(width: max(CGFloat(Prefs.shared.expandedWidth), notchWidth + 320) + 120, height: notchHeight + 232 + 60)
    }

    /// Schlüssel für die Feder-Animation: ändert sich, wenn sich die Form ändern soll
    var layoutKey: String {
        "\(mode)-\(live)-\(banner?.id.uuidString ?? "")-\(hovering)-\(page.rawValue)"
    }

    // MARK: Zustand

    func update() {
        let m = MediaCenter.shared
        var newLive: Live = .none
        if CountdownTimer.shared.isActive {
            newLive = .timer
        } else if Prefs.shared.music && m.hasTrack {
            if m.playing { pausedSince = nil; newLive = .music }
            else {
                // nach dem Pausieren bleibt die Musik noch eine Minute stehen
                if pausedSince == nil { pausedSince = Date() }
                if Date().timeIntervalSince(pausedSince!) < 60 {
                    newLive = .music
                    DispatchQueue.main.asyncAfter(deadline: .now() + 61) { [weak self] in self?.update() }
                }
            }
        }
        let newMode: Mode
        if wantExpanded { newMode = .expanded }
        else if banner != nil { newMode = .banner }
        else if newLive != .none { newMode = .live }
        else { newMode = .idle }
        if newLive != live { live = newLive }
        if newMode != mode { mode = newMode }
    }

    var visible: Bool {
        if Prefs.shared.hidden { return false }
        if mode == .idle && !Prefs.shared.showIdle && !hasNotch && !hovering { return false }
        return true
    }

    func expand(page p: IslandPage? = nil, byHover: Bool) {
        if let p = p { page = p }
        else {
            switch live {
            case .music: page = .player
            case .timer: page = .timer
            case .none: if !Prefs.shared.enabledPages.contains(page) { page = .home }
            }
        }
        if !Prefs.shared.enabledPages.contains(page) { page = Prefs.shared.enabledPages[0] }
        openedByHover = byHover
        if !wantExpanded { Theme.haptic() }
        wantExpanded = true
        update()
        if page == .weather || page == .home { Weather.shared.refresh() }
        CalendarStore.shared.refresh()
    }

    func collapse() {
        guard wantExpanded else { return }
        wantExpanded = false
        openedByHover = false
        update()
    }

    /// Klick auf die Insel macht aus dem Hover-Öffnen ein festes Öffnen
    func pin() { openedByHover = false }

    // MARK: Hinweise

    func push(_ kind: BannerKind) {
        if Prefs.shared.hidden { return }
        let b = Banner(kind: kind)
        if banner == nil { show(b) } else {
            queue.append(b)
            if queue.count > 5 { queue.removeFirst() }
        }
    }

    private func show(_ b: Banner) {
        banner = b
        bannerTimer?.cancel()
        let w = DispatchWorkItem { [weak self] in self?.next() }
        bannerTimer = w
        DispatchQueue.main.asyncAfter(deadline: .now() + b.kind.seconds, execute: w)
        update()
    }

    func dismissBanner() { next() }

    private func next() {
        bannerTimer?.cancel()
        if !queue.isEmpty { show(queue.removeFirst()) } else { banner = nil; update() }
    }
}

enum Demo {
    static func song() {
        Island.shared.push(.song)
    }
    static func charging() { Island.shared.push(.charging(level: max(0, Power.shared.level), plugged: true)) }
    static func headphones() { Island.shared.push(.device(name: "AirPods Pro", connected: true, headphones: true)) }
    static func info() { Island.shared.push(.info(symbol: "sparkles", color: Theme.purple, title: "Die Geile Insel", text: "Alles eingerichtet")) }
}
