import AppKit
import SwiftUI
import UniformTypeIdentifiers

/// Große Island: oben links die Seiten, rechts Akku und Einstellungen, die Notch bleibt in der Mitte frei.
struct ExpandedView: View {
    @ObservedObject private var island = Island.shared
    @ObservedObject private var prefs = Prefs.shared
    @ObservedObject private var power = Power.shared

    var body: some View {
        VStack(spacing: 0) {
            HStack(spacing: 4) {
                ForEach(prefs.enabledPages) { p in
                    Button {
                        Theme.haptic()
                        withAnimation(.spring(response: 0.35, dampingFraction: 0.85)) { island.page = p }
                        island.pin()
                    } label: {
                        Image(systemName: p.symbol)
                            .font(.system(size: 12.5, weight: .semibold))
                            .foregroundColor(island.page == p ? p.color : p.color.opacity(0.55))
                            .frame(width: 26, height: 24)
                            .background(Circle().fill(island.page == p ? Theme.fill2 : .clear))
                    }
                    .buttonStyle(.plain)
                    .help(p.title)
                }
                Spacer(minLength: island.hasNotch ? island.notchWidth + 16 : 16)
                if power.hasBattery {
                    HStack(spacing: 3) {
                        Image(systemName: power.charging || power.onAC ? "bolt.fill" : "battery.75")
                            .font(.system(size: 10, weight: .semibold))
                        Text("\(power.level) %").font(.system(size: 11, weight: .medium).monospacedDigit())
                    }
                    .foregroundColor(power.onAC ? Theme.green : (power.level <= 20 ? Theme.red : Theme.text2))
                }
                Button { AppDelegate.shared?.openSettings() } label: {
                    Image(systemName: "gearshape").font(.system(size: 12, weight: .medium)).foregroundColor(Theme.text3)
                        .frame(width: 26, height: 24)
                }
                .buttonStyle(.plain)
                .help("Einstellungen")
            }
            .padding(.horizontal, 22)
            .frame(height: max(island.notchHeight, 30))

            ZStack {
                switch island.page {
                case .home: HomePage()
                case .player: PlayerPage()
                case .weather: WeatherPage()
                case .calendar: CalendarPage()
                case .timer: TimerPage()
                case .todo: TodoPage()
                case .notes: NotesPage()
                case .shelf: ShelfPage()
                }
            }
            .id(island.page)
            .transition(.opacity)
            .padding(.horizontal, 26)
            .padding(.top, 10)
            .padding(.bottom, 22)
            .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
    }
}

// MARK: - Bausteine

struct Tile<Content: View>: View {
    let content: Content
    init(@ViewBuilder _ c: () -> Content) { content = c() }
    var body: some View {
        content
            .padding(12)
            .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
            .background(RoundedRectangle(cornerRadius: 18, style: .continuous).fill(Theme.fill))
    }
}

struct EmptyState: View {
    var symbol: String
    var color: Color
    var title: String
    var text: String
    var button: String? = nil
    var action: (() -> Void)? = nil

    var body: some View {
        VStack(spacing: 6) {
            ZStack {
                Circle().fill(color.opacity(0.16))
                Image(systemName: symbol).font(.system(size: 18, weight: .semibold)).foregroundColor(color)
            }
            .frame(width: 42, height: 42)
            Text(title).font(.system(size: 15, weight: .semibold))
            Text(text).font(.system(size: 12)).foregroundColor(Theme.text2).multilineTextAlignment(.center).lineLimit(3)
            if let b = button, let a = action {
                Button(action: a) {
                    Text(b).font(.system(size: 12, weight: .semibold)).padding(.horizontal, 14).padding(.vertical, 6)
                        .background(Capsule().fill(color))
                }
                .buttonStyle(.plain)
                .padding(.top, 4)
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
    }
}

struct PressButton: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .scaleEffect(configuration.isPressed ? 0.88 : 1)
            .animation(.spring(response: 0.25, dampingFraction: 0.5), value: configuration.isPressed)
    }
}

// MARK: - Übersicht

struct HomePage: View {
    @ObservedObject private var weather = Weather.shared
    @ObservedObject private var media = MediaCenter.shared
    @ObservedObject private var cal = CalendarStore.shared
    @ObservedObject private var power = Power.shared
    @ObservedObject private var island = Island.shared

    private static let time: DateFormatter = { let f = DateFormatter(); f.dateFormat = "HH:mm"; return f }()
    private static let date: DateFormatter = { let f = DateFormatter(); f.locale = Locale(identifier: "de_DE"); f.dateFormat = "EEEE, d. MMMM"; return f }()

    var body: some View {
        HStack(spacing: 12) {
            TimelineView(.everyMinute) { ctx in
                VStack(alignment: .leading, spacing: 2) {
                    Text(HomePage.time.string(from: ctx.date)).font(.system(size: 50, weight: .thin).monospacedDigit())
                    Text(HomePage.date.string(from: ctx.date)).font(.system(size: 13)).foregroundColor(Theme.text2)
                    Spacer(minLength: 6)
                    if let n = cal.next {
                        Text("Als Nächstes").font(.system(size: 11)).foregroundColor(Theme.text3)
                        Text(n.title).font(.system(size: 13, weight: .medium)).lineLimit(1)
                        Text("\(CalendarStore.dayLabel(n.start)), \(CalendarStore.timeLabel(n))").font(.system(size: 11)).foregroundColor(Theme.text2)
                    }
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
            }

            Button { island.page = .weather; island.pin() } label: {
                Tile {
                    VStack(alignment: .leading, spacing: 2) {
                        Image(systemName: Weather.symbol(weather.code, night: weather.night)).symbolRenderingMode(.multicolor).font(.system(size: 24))
                        Text(weather.ready ? "\(weather.temp)°" : "–°").font(.system(size: 34, weight: .light))
                        Spacer(minLength: 0)
                        Text(weather.ready ? Weather.text(weather.code) : (weather.error.isEmpty ? "Lädt …" : "Kein Wetter")).font(.system(size: 12)).lineLimit(1)
                        Text(weather.ready ? "\(weather.city) · H \(weather.high)° T \(weather.low)°" : Prefs.shared.city)
                            .font(.system(size: 11)).foregroundColor(Theme.text2).lineLimit(1)
                    }
                }
            }
            .buttonStyle(PressButton())

            if media.hasTrack {
                Tile {
                    VStack(alignment: .leading, spacing: 2) {
                        Button { island.page = .player; island.pin() } label: {
                            Artwork(image: media.artwork, size: 46, radius: 10, accent: media.accent)
                        }.buttonStyle(PressButton())
                        Spacer(minLength: 0)
                        Text(media.title).font(.system(size: 13, weight: .semibold)).lineLimit(1)
                        Text(media.artist).font(.system(size: 11)).foregroundColor(Theme.text2).lineLimit(1)
                        HStack {
                            Spacer()
                            Button { media.previous() } label: { Image(systemName: "backward.fill") }.buttonStyle(PressButton())
                            Spacer()
                            Button { media.playPause() } label: { Image(systemName: media.playing ? "pause.fill" : "play.fill").font(.system(size: 17)) }.buttonStyle(PressButton())
                            Spacer()
                            Button { media.next() } label: { Image(systemName: "forward.fill") }.buttonStyle(PressButton())
                            Spacer()
                        }
                        .font(.system(size: 13))
                        .padding(.top, 4)
                    }
                }
            } else {
                Button { island.page = .calendar; island.pin() } label: {
                    Tile {
                        VStack(alignment: .leading, spacing: 6) {
                            Text("Termine").font(.system(size: 12, weight: .semibold)).foregroundColor(Theme.red)
                            if !cal.allowed {
                                Text("Kalender in den Einstellungen erlauben").font(.system(size: 12)).foregroundColor(Theme.text2)
                            } else if cal.items.isEmpty {
                                Text("Keine Termine").font(.system(size: 12)).foregroundColor(Theme.text2)
                            }
                            ForEach(cal.items.prefix(3)) { e in
                                HStack(spacing: 6) {
                                    RoundedRectangle(cornerRadius: 1.5).fill(e.color).frame(width: 3, height: 26)
                                    VStack(alignment: .leading, spacing: 1) {
                                        Text(e.title).font(.system(size: 12, weight: .medium)).lineLimit(1)
                                        Text("\(CalendarStore.dayLabel(e.start)), \(CalendarStore.timeLabel(e))").font(.system(size: 10)).foregroundColor(Theme.text2).lineLimit(1)
                                    }
                                }
                            }
                        }
                    }
                }
                .buttonStyle(PressButton())
            }
        }
    }
}

// MARK: - Player

struct PlayerPage: View {
    @ObservedObject private var media = MediaCenter.shared
    @State private var dragValue: Double? = nil
    @State private var now = Date()
    private let tick = Timer.publish(every: 0.5, on: .main, in: .common).autoconnect()

    var body: some View {
        if !media.hasTrack {
            EmptyState(symbol: "music.note", color: Theme.green, title: "Nichts wird abgespielt",
                       text: "Starte Musik in Spotify oder der Musik-App. Beim ersten Mal fragt macOS, ob die Insel sie steuern darf.")
        } else {
            HStack(spacing: 22) {
                Button { media.openApp() } label: {
                    Artwork(image: media.artwork, size: 150, radius: 20, accent: media.accent)
                        .shadow(color: media.accent.opacity(Prefs.shared.glow ? (media.playing ? 0.55 : 0.25) : 0), radius: media.playing ? 22 : 10, y: media.playing ? 6 : 2)
                        .scaleEffect(media.playing ? 1 : 0.94)
                        .animation(.spring(response: 0.45, dampingFraction: 0.7), value: media.playing)
                }
                .buttonStyle(PressButton())
                .help("\(media.appName) öffnen")

                VStack(alignment: .leading, spacing: 3) {
                    Text(media.title).font(.system(size: 19, weight: .semibold)).lineLimit(1)
                        .id(media.title)
                        .transition(.asymmetric(insertion: .move(edge: media.skipDirection > 0 ? .trailing : .leading).combined(with: .opacity), removal: .opacity))
                    Text(media.artist).font(.system(size: 14)).foregroundColor(Theme.text2).lineLimit(1)
                    HStack(spacing: 5) {
                        if let icon = media.appIcon { Image(nsImage: icon).resizable().frame(width: 14, height: 14) }
                        Text(media.appName).font(.system(size: 12, weight: .medium)).foregroundColor(media.accent)
                    }
                    .padding(.top, 4)

                    seekBar.padding(.top, 10)

                    HStack(spacing: 34) {
                        Spacer(minLength: 0)
                        Button { media.previous() } label: { Image(systemName: "backward.fill").font(.system(size: 20)) }.buttonStyle(PressButton())
                        Button { media.playPause() } label: { Image(systemName: media.playing ? "pause.fill" : "play.fill").font(.system(size: 28)).frame(width: 34) }.buttonStyle(PressButton())
                        Button { media.next() } label: { Image(systemName: "forward.fill").font(.system(size: 20)) }.buttonStyle(PressButton())
                        Spacer(minLength: 0)
                    }
                    .padding(.top, 8)
                }
                .animation(.easeOut(duration: 0.3), value: media.title)
            }
            .onReceive(tick) { d in now = d }
            .onAppear { media.refreshPosition() }
        }
    }

    private var seekBar: some View {
        let _ = now   // jede halbe Sekunde neu zeichnen
        let dur = media.duration
        let pos = dragValue.map { $0 * dur } ?? media.positionNow
        return VStack(spacing: 4) {
            GeometryReader { geo in
                let frac = dur > 0 ? CGFloat(pos / dur) : 0
                ZStack(alignment: .leading) {
                    Capsule().fill(Theme.fill2)
                    Capsule().fill(media.accent).frame(width: max(0, min(geo.size.width, geo.size.width * frac)))
                }
                .frame(height: dragValue == nil ? 5 : 8)
                .frame(maxHeight: .infinity)
                .contentShape(Rectangle())
                .gesture(DragGesture(minimumDistance: 0)
                    .onChanged { v in dragValue = min(1, max(0, Double(v.location.x / max(1, geo.size.width)))) }
                    .onEnded { _ in
                        if let v = dragValue, dur > 0 { media.seek(to: v * dur) }
                        dragValue = nil
                    })
                .animation(.easeOut(duration: 0.15), value: dragValue == nil)
            }
            .frame(height: 14)
            .opacity(dur > 0 ? 1 : 0)
            HStack {
                Text(dur > 0 ? timeText(pos) : (media.playing ? "Livestream" : "")).font(.system(size: 10).monospacedDigit()).foregroundColor(Theme.text2)
                Spacer()
                Text(dur > 0 ? "-" + timeText(dur - pos) : "").font(.system(size: 10).monospacedDigit()).foregroundColor(Theme.text2)
            }
        }
    }
}

// MARK: - Wetter

struct WeatherPage: View {
    @ObservedObject private var w = Weather.shared

    var body: some View {
        if !w.ready {
            EmptyState(symbol: "cloud.sun", color: Theme.blue, title: w.error.isEmpty ? "Wetter lädt …" : "Kein Wetter",
                       text: w.error.isEmpty ? Prefs.shared.city : w.error, button: "Ort ändern") { AppDelegate.shared?.openSettings() }
                .onAppear { w.refresh() }
        } else {
            HStack(alignment: .top, spacing: 18) {
                VStack(alignment: .leading, spacing: 2) {
                    Text(w.city).font(.system(size: 14, weight: .medium)).foregroundColor(Theme.text2).lineLimit(1)
                    HStack(spacing: 8) {
                        Text("\(w.temp)°").font(.system(size: 52, weight: .thin))
                        Image(systemName: Weather.symbol(w.code, night: w.night)).symbolRenderingMode(.multicolor).font(.system(size: 30))
                    }
                    Text(Weather.text(w.code)).font(.system(size: 14))
                    Text("H \(w.high)°   T \(w.low)°").font(.system(size: 12)).foregroundColor(Theme.text2)
                    Spacer(minLength: 0)
                    Text("Gefühlt \(w.feels)° · Wind \(w.wind) km/h · Regen \(w.rain) %").font(.system(size: 11)).foregroundColor(Theme.text3).lineLimit(2)
                }
                .frame(width: 170, alignment: .leading)
                VStack(spacing: 8) {
                    HStack(spacing: 0) {
                        ForEach(w.hours) { h in
                            VStack(spacing: 4) {
                                Text(h.label).font(.system(size: 10)).foregroundColor(Theme.text2)
                                Image(systemName: Weather.symbol(h.code, night: h.night)).symbolRenderingMode(.multicolor).font(.system(size: 15)).frame(height: 18)
                                Text("\(h.temp)°").font(.system(size: 12, weight: .medium))
                            }
                            .frame(maxWidth: .infinity)
                        }
                    }
                    .padding(.vertical, 8)
                    .background(RoundedRectangle(cornerRadius: 14, style: .continuous).fill(Theme.fill))
                    HStack(spacing: 0) {
                        ForEach(w.days) { d in
                            VStack(spacing: 3) {
                                Text(d.label).font(.system(size: 10)).foregroundColor(Theme.text2)
                                Image(systemName: Weather.symbol(d.code)).symbolRenderingMode(.multicolor).font(.system(size: 15)).frame(height: 18)
                                Text("\(d.max)°").font(.system(size: 12, weight: .medium))
                                Text("\(d.min)°").font(.system(size: 10)).foregroundColor(Theme.text2)
                            }
                            .frame(maxWidth: .infinity)
                        }
                    }
                    .padding(.vertical, 8)
                    .background(RoundedRectangle(cornerRadius: 14, style: .continuous).fill(Theme.fill))
                }
            }
        }
    }
}

// MARK: - Kalender

struct CalendarPage: View {
    @ObservedObject private var cal = CalendarStore.shared

    var body: some View {
        if !cal.allowed {
            EmptyState(symbol: "calendar", color: Theme.red, title: "Kalender",
                       text: cal.undecided ? "Erlaube den Zugriff, damit die Insel deine Termine zeigt." : "Zugriff in den Systemeinstellungen → Datenschutz → Kalender erlauben.",
                       button: cal.undecided ? "Erlauben" : "Systemeinstellungen") {
                if cal.undecided { cal.requestAccess() }
                else if let u = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Calendars") { NSWorkspace.shared.open(u) }
            }
        } else if cal.items.isEmpty {
            EmptyState(symbol: "calendar", color: Theme.red, title: "Keine Termine", text: "Heute und in den nächsten zwei Tagen ist nichts eingetragen.")
        } else {
            ScrollView(showsIndicators: false) {
                VStack(alignment: .leading, spacing: 6) {
                    ForEach(Array(cal.items.enumerated()), id: \.element.id) { i, e in
                        if i == 0 || CalendarStore.dayLabel(cal.items[i - 1].start) != CalendarStore.dayLabel(e.start) {
                            Text(CalendarStore.dayLabel(e.start)).font(.system(size: 11, weight: .semibold)).foregroundColor(Theme.red).padding(.top, i == 0 ? 0 : 6)
                        }
                        HStack(spacing: 10) {
                            RoundedRectangle(cornerRadius: 2).fill(e.color).frame(width: 4, height: 30)
                            VStack(alignment: .leading, spacing: 1) {
                                Text(e.title).font(.system(size: 13, weight: .medium)).lineLimit(1)
                                Text(e.location.isEmpty ? CalendarStore.timeLabel(e) : "\(CalendarStore.timeLabel(e)) · \(e.location)")
                                    .font(.system(size: 11)).foregroundColor(Theme.text2).lineLimit(1)
                            }
                            Spacer()
                        }
                        .padding(8)
                        .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Theme.fill))
                    }
                }
            }
        }
    }
}

// MARK: - Timer

struct TimerPage: View {
    @ObservedObject private var timer = CountdownTimer.shared
    @ObservedObject private var prefs = Prefs.shared
    private let presets = [1, 3, 5, 10, 15, 20, 30, 45, 60]

    var body: some View {
        HStack(spacing: 26) {
            let active = timer.isActive
            Ring(value: active ? (timer.total > 0 ? timer.left / timer.total : 0) : 1,
                 color: active && !timer.isRunning ? Theme.text2 : Theme.orange, width: 7,
                 label: active ? timeText(timer.left) : timeText(Double(prefs.timerMinutes * 60)), labelSize: 28)
                .frame(width: 150, height: 150)
                .id(timer.tick)
            VStack(spacing: 8) {
                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 3), spacing: 8) {
                    ForEach(presets, id: \.self) { m in
                        Button {
                            prefs.timerMinutes = m
                            if timer.isActive { timer.start(seconds: Double(m * 60)) }
                        } label: {
                            Text(m < 60 ? "\(m) Min" : "1 Std").font(.system(size: 12, weight: .medium))
                                .foregroundColor(prefs.timerMinutes == m ? Theme.orange : .white)
                                .frame(maxWidth: .infinity).frame(height: 28)
                                .background(Capsule().fill(prefs.timerMinutes == m ? Theme.orange.opacity(0.22) : Theme.fill))
                        }
                        .buttonStyle(PressButton())
                    }
                }
                HStack(spacing: 8) {
                    Button {
                        if timer.isRunning { timer.pause() } else if timer.isActive { timer.resume() } else { timer.start(seconds: Double(prefs.timerMinutes * 60)) }
                    } label: {
                        Text(timer.isRunning ? "Pause" : (timer.isActive ? "Weiter" : "Start")).font(.system(size: 13, weight: .semibold))
                            .foregroundColor(timer.isRunning ? Theme.orange : Theme.green)
                            .frame(maxWidth: .infinity).frame(height: 32)
                            .background(Capsule().fill((timer.isRunning ? Theme.orange : Theme.green).opacity(0.25)))
                    }
                    .buttonStyle(PressButton())
                    Button { timer.add(60) } label: {
                        Text("+1 Min").font(.system(size: 13, weight: .semibold)).frame(maxWidth: .infinity).frame(height: 32).background(Capsule().fill(Theme.fill2))
                    }
                    .buttonStyle(PressButton())
                    Button { timer.stop() } label: {
                        Text("Stopp").font(.system(size: 13, weight: .semibold)).frame(maxWidth: .infinity).frame(height: 32).background(Capsule().fill(Theme.fill2))
                    }
                    .buttonStyle(PressButton())
                    .opacity(timer.isActive ? 1 : 0.4)
                    .disabled(!timer.isActive)
                }
            }
        }
    }
}

// MARK: - To Do

struct TodoPage: View {
    @ObservedObject private var store = TodoStore.shared
    @State private var text = ""

    var body: some View {
        VStack(spacing: 8) {
            HStack(spacing: 8) {
                TextField("Neue Aufgabe", text: $text, onCommit: add)
                    .textFieldStyle(.plain)
                    .padding(.horizontal, 12).frame(height: 30)
                    .background(Capsule().fill(Theme.fill))
                Button(action: add) {
                    Image(systemName: "plus").font(.system(size: 13, weight: .bold)).frame(width: 30, height: 30).background(Circle().fill(Theme.blue))
                }
                .buttonStyle(PressButton())
                Button { store.clearDone() } label: {
                    Image(systemName: "trash").font(.system(size: 12)).foregroundColor(Theme.text2).frame(width: 30, height: 30).background(Circle().fill(Theme.fill))
                }
                .buttonStyle(PressButton())
                .help("Erledigte löschen")
            }
            if store.items.isEmpty {
                Text("Nichts zu tun. Schreib oben eine Aufgabe hinein.").font(.system(size: 12)).foregroundColor(Theme.text2)
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
            } else {
                ScrollView(showsIndicators: false) {
                    VStack(alignment: .leading, spacing: 2) {
                        ForEach(store.items.sorted { !$0.done && $1.done }) { item in
                            HStack(spacing: 10) {
                                Image(systemName: item.done ? "checkmark.circle.fill" : "circle")
                                    .font(.system(size: 16)).foregroundColor(item.done ? Theme.blue : Theme.text3)
                                Text(item.text).font(.system(size: 13)).foregroundColor(item.done ? Theme.text3 : .white)
                                    .strikethrough(item.done).lineLimit(2)
                                Spacer()
                            }
                            .padding(.vertical, 5)
                            .contentShape(Rectangle())
                            .onTapGesture { Theme.haptic(); withAnimation(.spring(response: 0.3)) { store.toggle(item) } }
                            .contextMenu { Button("Löschen") { store.remove(item) } }
                        }
                    }
                }
            }
        }
    }

    private func add() {
        store.add(text)
        text = ""
    }
}

// MARK: - Notiz

struct NotesPage: View {
    @ObservedObject private var prefs = Prefs.shared

    var body: some View {
        TextEditor(text: $prefs.note)
            .font(.system(size: 13))
            .scrollContentBackground(.hidden)
            .padding(10)
            .background(RoundedRectangle(cornerRadius: 16, style: .continuous).fill(Theme.fill))
            .overlay(alignment: .topLeading) {
                if prefs.note.isEmpty {
                    Text("Schnell etwas aufschreiben …").font(.system(size: 13)).foregroundColor(Theme.text3).padding(.leading, 15).padding(.top, 10).allowsHitTesting(false)
                }
            }
    }
}

// MARK: - Ablage

struct ShelfPage: View {
    @ObservedObject private var shelf = ShelfStore.shared
    @ObservedObject private var island = Island.shared

    var body: some View {
        if shelf.files.isEmpty {
            EmptyState(symbol: "tray.and.arrow.down", color: Theme.teal, title: island.dropTargeted ? "Loslassen zum Ablegen" : "Ablage",
                       text: "Zieh Dateien auf die Insel, um sie hier zu parken. Später einfach wieder herausziehen.")
        } else {
            VStack(spacing: 6) {
                HStack {
                    Text(island.dropTargeted ? "Loslassen zum Ablegen" : "\(shelf.files.count) \(shelf.files.count == 1 ? "Datei" : "Dateien") · zum Herausziehen anfassen")
                        .font(.system(size: 11)).foregroundColor(Theme.text2)
                    Spacer()
                    Button("Alle entfernen") { withAnimation { shelf.files.removeAll() } }
                        .buttonStyle(.plain).font(.system(size: 11, weight: .medium)).foregroundColor(Theme.text2)
                }
                ScrollView(.horizontal, showsIndicators: false) {
                    HStack(spacing: 10) {
                        ForEach(shelf.files, id: \.self) { url in
                            VStack(spacing: 4) {
                                Image(nsImage: NSWorkspace.shared.icon(forFile: url.path)).resizable().frame(width: 56, height: 56)
                                Text(url.lastPathComponent).font(.system(size: 10)).lineLimit(2).multilineTextAlignment(.center).frame(width: 84)
                            }
                            .padding(8)
                            .background(RoundedRectangle(cornerRadius: 14, style: .continuous).fill(Theme.fill))
                            .onDrag { NSItemProvider(contentsOf: url) ?? NSItemProvider() }
                            .onTapGesture(count: 2) { NSWorkspace.shared.open(url) }
                            .contextMenu {
                                Button("Öffnen") { NSWorkspace.shared.open(url) }
                                Button("Im Finder zeigen") { NSWorkspace.shared.activateFileViewerSelecting([url]) }
                                Button("Aus der Ablage entfernen") { shelf.remove(url) }
                            }
                        }
                    }
                }
                .frame(maxHeight: .infinity)
            }
            .background(RoundedRectangle(cornerRadius: 16).stroke(Theme.teal.opacity(island.dropTargeted ? 0.8 : 0), lineWidth: 2))
        }
    }
}
