import AppKit
import EventKit
import IOBluetooth
import IOKit.ps
import SwiftUI

// MARK: - Timer

final class CountdownTimer: ObservableObject {
    static let shared = CountdownTimer()

    enum State: Equatable { case off, running(end: Date), paused(left: Double) }

    @Published private(set) var state: State = .off
    @Published private(set) var total: Double = 0
    @Published private(set) var tick = 0
    private var timer: Timer?

    var isActive: Bool { state != .off }
    var isRunning: Bool { if case .running = state { return true } else { return false } }
    var left: Double {
        switch state {
        case .off: return 0
        case .running(let end): return max(0, end.timeIntervalSinceNow)
        case .paused(let l): return l
        }
    }

    func start(seconds: Double) {
        total = seconds
        state = .running(end: Date().addingTimeInterval(seconds))
        startTicking()
    }

    func pause() { if case .running = state { state = .paused(left: left); timer?.invalidate() } }
    func resume() { if case .paused(let l) = state { state = .running(end: Date().addingTimeInterval(l)); startTicking() } }

    func add(_ seconds: Double) {
        switch state {
        case .off: start(seconds: seconds)
        case .running(let end): total += seconds; state = .running(end: end.addingTimeInterval(seconds))
        case .paused(let l): total += seconds; state = .paused(left: l + seconds)
        }
    }

    func stop() { timer?.invalidate(); state = .off; total = 0 }

    private func startTicking() {
        timer?.invalidate()
        timer = Timer.scheduledTimer(withTimeInterval: 0.25, repeats: true) { [weak self] _ in
            guard let self = self else { return }
            if self.isRunning && self.left <= 0 { self.finish() } else { self.tick &+= 1 }
        }
    }

    private func finish() {
        let minutes = Int(total / 60)
        stop()
        Island.shared.push(.timerDone(minutes: minutes))
        let sound = NSSound(named: NSSound.Name("Glass"))
        sound?.play()
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) { NSSound(named: NSSound.Name("Glass"))?.play() }
    }
}

// MARK: - Akku

/// Akku des MacBooks über IOKit; meldet Ein- und Ausstecken.
final class Power: ObservableObject {
    static let shared = Power()
    @Published private(set) var level = -1
    @Published private(set) var charging = false
    @Published private(set) var onAC = false
    private var started = false

    var hasBattery: Bool { level >= 0 }

    func start() {
        read(initial: true)
        let cb: IOPowerSourceCallbackType = { _ in DispatchQueue.main.async { Power.shared.read(initial: false) } }
        if let src = IOPSNotificationCreateRunLoopSource(cb, nil)?.takeRetainedValue() {
            CFRunLoopAddSource(CFRunLoopGetMain(), src, .defaultMode)
        }
        started = true
    }

    func read(initial: Bool) {
        guard let info = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
              let list = IOPSCopyPowerSourcesList(info)?.takeRetainedValue() as? [CFTypeRef] else { return }
        var foundBattery = false
        for ps in list {
            guard let d = IOPSGetPowerSourceDescription(info, ps)?.takeUnretainedValue() as? [String: Any] else { continue }
            guard (d["Type"] as? String) == "InternalBattery" else { continue }
            foundBattery = true
            let cur = d["Current Capacity"] as? Int ?? 0
            let maxC = max(1, d["Max Capacity"] as? Int ?? 100)
            let newLevel = cur * 100 / maxC
            let ac = (d["Power Source State"] as? String) == "AC Power"
            let wasAC = onAC
            level = newLevel
            charging = d["Is Charging"] as? Bool ?? false
            onAC = ac
            if !initial && ac != wasAC && Prefs.shared.charging {
                Island.shared.push(.charging(level: newLevel, plugged: ac))
            }
        }
        if !foundBattery { level = -1 }
    }
}

// MARK: - Bluetooth

/// Meldet verbundene und getrennte Bluetooth-Geräte.
final class BluetoothWatcher: NSObject {
    static let shared = BluetoothWatcher()
    private var connectNote: IOBluetoothUserNotification?
    private var startedAt = Date()

    func start() {
        startedAt = Date()
        connectNote = IOBluetoothDevice.register(forConnectNotifications: self, selector: #selector(connected(_:device:)))
    }

    private func isHeadphones(_ d: IOBluetoothDevice) -> Bool { d.deviceClassMajor == 0x04 }  // Audio/Video

    @objc private func connected(_ note: IOBluetoothUserNotification, device: IOBluetoothDevice) {
        device.register(forDisconnectNotification: self, selector: #selector(disconnected(_:device:)))
        // beim Start meldet macOS alle schon verbundenen Geräte: die nicht anzeigen
        guard Date().timeIntervalSince(startedAt) > 4, Prefs.shared.bluetooth else { return }
        let name = device.name ?? "Bluetooth-Gerät"
        DispatchQueue.main.async { Island.shared.push(.device(name: name, connected: true, headphones: self.isHeadphones(device))) }
    }

    @objc private func disconnected(_ note: IOBluetoothUserNotification, device: IOBluetoothDevice) {
        note.unregister()
        guard Prefs.shared.bluetooth else { return }
        let name = device.name ?? "Bluetooth-Gerät"
        DispatchQueue.main.async { Island.shared.push(.device(name: name, connected: false, headphones: self.isHeadphones(device))) }
    }
}

// MARK: - Wetter

/// Wetter von Open-Meteo (ohne Schlüssel), wie in der Windows-Version.
final class Weather: ObservableObject {
    static let shared = Weather()

    struct Hour: Identifiable { let id = UUID(); let label: String; let code: Int; let temp: Int; let night: Bool }
    struct Day: Identifiable { let id = UUID(); let label: String; let code: Int; let max: Int; let min: Int }

    @Published private(set) var city = ""
    @Published private(set) var temp = 0
    @Published private(set) var feels = 0
    @Published private(set) var code = -1
    @Published private(set) var night = false
    @Published private(set) var high = 0
    @Published private(set) var low = 0
    @Published private(set) var wind = 0
    @Published private(set) var rain = 0
    @Published private(set) var hours: [Hour] = []
    @Published private(set) var days: [Day] = []
    @Published private(set) var error = ""
    private var loadedAt = Date.distantPast
    private var loading = false

    var ready: Bool { code >= 0 }

    func refresh(force: Bool = false) {
        if loading { return }
        if !force && Date().timeIntervalSince(loadedAt) < 20 * 60 && city.lowercased() == Prefs.shared.city.lowercased() { return }
        loading = true
        let wanted = Prefs.shared.city
        Task {
            do {
                var comps = URLComponents(string: "https://geocoding-api.open-meteo.com/v1/search")!
                comps.queryItems = [URLQueryItem(name: "count", value: "1"), URLQueryItem(name: "language", value: "de"), URLQueryItem(name: "name", value: wanted)]
                let geo = try await Weather.json(comps.url!)
                guard let r = (geo["results"] as? [[String: Any]])?.first,
                      let lat = r["latitude"] as? Double, let lon = r["longitude"] as? Double else {
                    throw NSError(domain: "Wetter", code: 1, userInfo: [NSLocalizedDescriptionKey: "Ort „\(wanted)“ nicht gefunden"])
                }
                let url = URL(string: "https://api.open-meteo.com/v1/forecast?latitude=\(lat)&longitude=\(lon)" +
                    "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m" +
                    "&hourly=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
                    "&timezone=auto&forecast_days=7")!
                let j = try await Weather.json(url)
                let name = r["name"] as? String ?? wanted
                await MainActor.run { self.parse(j, city: name); self.error = ""; self.loading = false }
            } catch {
                await MainActor.run { self.error = error.localizedDescription; self.loading = false }
            }
        }
    }

    private static func json(_ url: URL) async throws -> [String: Any] {
        let (data, _) = try await URLSession.shared.data(from: url)
        return (try JSONSerialization.jsonObject(with: data)) as? [String: Any] ?? [:]
    }

    private func parse(_ j: [String: Any], city: String) {
        guard let cur = j["current"] as? [String: Any], let d = j["daily"] as? [String: Any], let h = j["hourly"] as? [String: Any] else { return }
        func int(_ v: Any?) -> Int { Int(((v as? Double) ?? Double((v as? Int) ?? 0)).rounded()) }
        self.city = city
        temp = int(cur["temperature_2m"]); feels = int(cur["apparent_temperature"])
        code = cur["weather_code"] as? Int ?? 0
        night = (cur["is_day"] as? Int ?? 1) == 0
        wind = int(cur["wind_speed_10m"])
        let dc = d["weather_code"] as? [Int] ?? []
        let dmax = d["temperature_2m_max"] as? [Any] ?? []
        let dmin = d["temperature_2m_min"] as? [Any] ?? []
        let dt = d["time"] as? [String] ?? []
        let pp = d["precipitation_probability_max"] as? [Any] ?? []
        high = int(dmax.first); low = int(dmin.first); rain = int(pp.first)
        let names = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"]
        let iso = DateFormatter(); iso.dateFormat = "yyyy-MM-dd"; iso.locale = Locale(identifier: "en_US_POSIX")
        days = dc.indices.compactMap { i in
            guard i < dmax.count, i < dmin.count, i < dt.count else { return nil }
            let wd = iso.date(from: dt[i]).map { Calendar(identifier: .gregorian).component(.weekday, from: $0) - 1 } ?? 0
            return Day(label: i == 0 ? "Heute" : names[wd], code: dc[i], max: int(dmax[i]), min: int(dmin[i]))
        }
        let ht = h["time"] as? [String] ?? []
        let hc = h["weather_code"] as? [Int] ?? []
        let htemp = h["temperature_2m"] as? [Any] ?? []
        let hd = h["is_day"] as? [Int] ?? []
        let nowKey = String((cur["time"] as? String ?? "").prefix(13))
        let start = ht.firstIndex(where: { $0.hasPrefix(nowKey) }) ?? 0
        hours = (start..<min(start + 8, ht.count)).compactMap { i in
            guard i < hc.count, i < htemp.count, i < hd.count else { return nil }
            let label = i == start ? "Jetzt" : String(ht[i].dropFirst(11).prefix(2))
            return Hour(label: label, code: hc[i], temp: int(htemp[i]), night: hd[i] == 0)
        }
        loadedAt = Date()
    }

    static func symbol(_ code: Int, night: Bool = false) -> String {
        switch code {
        case 0, 1: return night ? "moon.stars.fill" : "sun.max.fill"
        case 2: return night ? "cloud.moon.fill" : "cloud.sun.fill"
        case 3: return "cloud.fill"
        case 45, 48: return "cloud.fog.fill"
        case 51...57: return "cloud.drizzle.fill"
        case 61...67, 80...82: return "cloud.rain.fill"
        case 71...77, 85, 86: return "cloud.snow.fill"
        case 95...99: return "cloud.bolt.rain.fill"
        default: return "cloud.fill"
        }
    }

    static func text(_ code: Int) -> String {
        switch code {
        case 0: return "Klar"
        case 1: return "Überwiegend klar"
        case 2: return "Teilweise bewölkt"
        case 3: return "Bedeckt"
        case 45, 48: return "Nebel"
        case 51...55: return "Nieselregen"
        case 56, 57: return "Gefrierender Niesel"
        case 61: return "Leichter Regen"
        case 63: return "Regen"
        case 65: return "Starker Regen"
        case 66, 67: return "Gefrierender Regen"
        case 71: return "Leichter Schnee"
        case 73: return "Schnee"
        case 75: return "Starker Schnee"
        case 77: return "Schneegriesel"
        case 80, 81: return "Regenschauer"
        case 82: return "Heftige Schauer"
        case 85, 86: return "Schneeschauer"
        case 95: return "Gewitter"
        case 96, 99: return "Gewitter mit Hagel"
        default: return "–"
        }
    }
}

// MARK: - Kalender

/// Termine aus dem macOS-Kalender (iCloud, Google, Exchange …).
final class CalendarStore: ObservableObject {
    static let shared = CalendarStore()
    private let store = EKEventStore()

    struct Item: Identifiable { let id: String; let title: String; let start: Date; let end: Date; let allDay: Bool; let color: Color; let location: String }

    @Published private(set) var items: [Item] = []
    @Published private(set) var allowed = false
    @Published private(set) var undecided = true
    private var loadedAt = Date.distantPast

    init() {
        NotificationCenter.default.addObserver(forName: .EKEventStoreChanged, object: store, queue: .main) { [weak self] _ in
            self?.refresh(force: true)
        }
    }

    private func status() -> (allowed: Bool, undecided: Bool) {
        let s = EKEventStore.authorizationStatus(for: .event)
        if #available(macOS 14.0, *) {
            return (s == .fullAccess, s == .notDetermined)
        }
        return (s == .authorized, s == .notDetermined)
    }

    func refresh(force: Bool = false) {
        let st = status()
        allowed = st.allowed; undecided = st.undecided
        guard allowed else { items = []; return }
        if !force && Date().timeIntervalSince(loadedAt) < 300 { return }
        loadedAt = Date()
        let start = Calendar.current.startOfDay(for: Date())
        let end = start.addingTimeInterval(3 * 86400)
        let pred = store.predicateForEvents(withStart: start, end: end, calendars: nil)
        let now = Date()
        items = store.events(matching: pred)
            .filter { $0.endDate > now }
            .sorted { $0.startDate < $1.startDate }
            .map { e in
                Item(id: e.eventIdentifier ?? UUID().uuidString, title: e.title ?? "(Ohne Titel)", start: e.startDate, end: e.endDate,
                     allDay: e.isAllDay, color: Color(cgColor: e.calendar.cgColor), location: e.location ?? "")
            }
    }

    func requestAccess() {
        let done: (Bool, Error?) -> Void = { [weak self] _, _ in DispatchQueue.main.async { self?.refresh(force: true) } }
        if #available(macOS 14.0, *) {
            store.requestFullAccessToEvents(completion: done)
        } else {
            store.requestAccess(to: .event, completion: done)
        }
    }

    var next: Item? { items.first(where: { !$0.allDay }) ?? items.first }

    static func dayLabel(_ d: Date) -> String {
        let cal = Calendar.current
        if cal.isDateInToday(d) { return "Heute" }
        if cal.isDateInTomorrow(d) { return "Morgen" }
        let f = DateFormatter(); f.locale = Locale(identifier: "de_DE"); f.dateFormat = "EEEE"
        return f.string(from: d)
    }

    static func timeLabel(_ i: Item) -> String {
        if i.allDay { return "Ganztägig" }
        let f = DateFormatter(); f.locale = Locale(identifier: "de_DE"); f.dateFormat = "HH:mm"
        return "\(f.string(from: i.start))–\(f.string(from: i.end))"
    }
}

// MARK: - To Do

final class TodoStore: ObservableObject {
    static let shared = TodoStore()
    struct Item: Identifiable, Codable, Equatable { var id = UUID(); var text: String; var done = false }

    @Published var items: [Item] = [] { didSet { save() } }

    init() {
        if let data = UserDefaults.standard.data(forKey: "todos"), let list = try? JSONDecoder().decode([Item].self, from: data) {
            items = list
        }
    }

    private func save() {
        if let data = try? JSONEncoder().encode(items) { UserDefaults.standard.set(data, forKey: "todos") }
    }

    func add(_ text: String) {
        let t = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if !t.isEmpty { items.insert(Item(text: t), at: 0) }
    }

    func toggle(_ item: Item) {
        if let i = items.firstIndex(where: { $0.id == item.id }) { items[i].done.toggle() }
    }

    func remove(_ item: Item) { items.removeAll { $0.id == item.id } }
    func clearDone() { items.removeAll { $0.done } }
}

// MARK: - Ablage

/// Dateien parken: auf die Insel ziehen, später wieder herausziehen (wie unter Windows).
final class ShelfStore: ObservableObject {
    static let shared = ShelfStore()
    @Published var files: [URL] = [] { didSet { save() } }

    init() {
        files = (UserDefaults.standard.stringArray(forKey: "shelf") ?? [])
            .map { URL(fileURLWithPath: $0) }
            .filter { FileManager.default.fileExists(atPath: $0.path) }
    }

    private func save() { UserDefaults.standard.set(files.map { $0.path }, forKey: "shelf") }

    func add(_ url: URL) {
        DispatchQueue.main.async {
            if !self.files.contains(url) { self.files.insert(url, at: 0) }
        }
    }

    func remove(_ url: URL) { files.removeAll { $0 == url } }
}
