import Foundation
import ServiceManagement

/// Einstellungen, gespeichert in UserDefaults.
final class Prefs: ObservableObject {
    static let shared = Prefs()
    private let d = UserDefaults.standard

    @Published var hidden: Bool { didSet { d.set(hidden, forKey: "hidden") } }
    @Published var hoverOpen: Bool { didSet { d.set(hoverOpen, forKey: "hoverOpen") } }
    @Published var showIdle: Bool { didSet { d.set(showIdle, forKey: "showIdle") } }
    @Published var glow: Bool { didSet { d.set(glow, forKey: "glow") } }
    @Published var haptics: Bool { didSet { d.set(haptics, forKey: "haptics") } }
    @Published var expandedWidth: Double { didSet { d.set(expandedWidth, forKey: "expandedWidth") } }
    @Published var screenChoice: Int { didSet { d.set(screenChoice, forKey: "screenChoice") } }   // 0 automatisch, 1 Hauptbildschirm
    @Published var music: Bool { didSet { d.set(music, forKey: "music") } }
    @Published var songAlert: Bool { didSet { d.set(songAlert, forKey: "songAlert") } }
    @Published var charging: Bool { didSet { d.set(charging, forKey: "charging") } }
    @Published var bluetooth: Bool { didSet { d.set(bluetooth, forKey: "bluetooth") } }
    @Published var city: String { didSet { d.set(city, forKey: "city") } }
    @Published var pages: [String] { didSet { d.set(pages, forKey: "pages") } }
    @Published var timerMinutes: Int { didSet { d.set(timerMinutes, forKey: "timerMinutes") } }
    @Published var note: String { didSet { d.set(note, forKey: "note") } }
    var welcomed: Bool { get { d.bool(forKey: "welcomed") } set { d.set(newValue, forKey: "welcomed") } }

    static let allPages: [IslandPage] = [.home, .player, .weather, .calendar, .timer, .todo, .notes, .shelf]

    private init() {
        d.register(defaults: [
            "hoverOpen": true, "showIdle": true, "glow": true, "haptics": true, "expandedWidth": 640.0,
            "music": true, "songAlert": true, "charging": true, "bluetooth": true, "city": "Berlin",
            "pages": Prefs.allPages.map { $0.rawValue }, "timerMinutes": 5,
        ])
        hidden = d.bool(forKey: "hidden")
        hoverOpen = d.bool(forKey: "hoverOpen")
        showIdle = d.bool(forKey: "showIdle")
        glow = d.bool(forKey: "glow")
        haptics = d.bool(forKey: "haptics")
        expandedWidth = d.double(forKey: "expandedWidth")
        screenChoice = d.integer(forKey: "screenChoice")
        music = d.bool(forKey: "music")
        songAlert = d.bool(forKey: "songAlert")
        charging = d.bool(forKey: "charging")
        bluetooth = d.bool(forKey: "bluetooth")
        city = d.string(forKey: "city") ?? "Berlin"
        pages = d.stringArray(forKey: "pages") ?? Prefs.allPages.map { $0.rawValue }
        timerMinutes = d.integer(forKey: "timerMinutes")
        note = d.string(forKey: "note") ?? ""
    }

    var enabledPages: [IslandPage] {
        let list = Prefs.allPages.filter { pages.contains($0.rawValue) }
        return list.isEmpty ? [.home] : list
    }

    // Beim Anmelden starten (geht nur aus einem fertigen .app-Paket)
    var launchAtLogin: Bool {
        get { SMAppService.mainApp.status == .enabled }
        set {
            objectWillChange.send()
            do { if newValue { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() } }
            catch { NSLog("Anmeldeobjekt: \(error)") }
        }
    }
}
