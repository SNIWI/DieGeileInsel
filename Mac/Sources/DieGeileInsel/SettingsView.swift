import AppKit
import EventKit
import SwiftUI

/// Einstellungen – wie das Einstellungsfenster der Windows-Version, nur kürzer.
struct SettingsView: View {
    @ObservedObject private var prefs = Prefs.shared
    @ObservedObject private var cal = CalendarStore.shared
    @ObservedObject private var weather = Weather.shared
    @State private var city = Prefs.shared.city
    @State private var login = Prefs.shared.launchAtLogin

    var body: some View {
        Form {
            Section {
                HStack(spacing: 14) {
                    ZStack {
                        Capsule().fill(Color.black).frame(width: 74, height: 26)
                            .shadow(color: Theme.green.opacity(0.5), radius: 8)
                        HStack(spacing: 2) {
                            ForEach(Array([CGFloat(8), 13, 6, 11].enumerated()), id: \.offset) { _, h in
                                Capsule().fill(Theme.green).frame(width: 2.5, height: h)
                            }
                        }
                        .offset(x: 20)
                    }
                    VStack(alignment: .leading, spacing: 2) {
                        Text("Die Geile Insel").font(.system(size: 18, weight: .bold))
                        Text("Dynamic Island für deinen Mac · Version \(Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "2.0")")
                            .font(.system(size: 12)).foregroundColor(.secondary)
                    }
                }
                .padding(.vertical, 4)
                Toggle("Insel anzeigen", isOn: Binding(get: { !prefs.hidden }, set: { prefs.hidden = !$0 }))
                Toggle("Beim Anmelden starten", isOn: Binding(get: { login }, set: { prefs.launchAtLogin = $0; login = prefs.launchAtLogin }))
            }

            Section("Bedienung") {
                Toggle("Öffnen beim Drüberfahren", isOn: $prefs.hoverOpen)
                Toggle("Haptik auf dem Trackpad", isOn: $prefs.haptics)
                Picker("Bildschirm", selection: $prefs.screenChoice) {
                    Text("Automatisch (mit Notch)").tag(0)
                    Text("Hauptbildschirm").tag(1)
                }
            }

            Section("Aussehen") {
                Toggle("Ruhende Pille ohne Notch zeigen", isOn: $prefs.showIdle)
                Toggle("Leuchten in der Farbe des Covers", isOn: $prefs.glow)
                LabeledContent("Breite der großen Island") {
                    HStack {
                        Slider(value: $prefs.expandedWidth, in: 520...900, step: 20).frame(width: 200)
                        Text("\(Int(prefs.expandedWidth)) pt").monospacedDigit().foregroundColor(.secondary).frame(width: 52, alignment: .trailing)
                    }
                }
            }

            Section("Live-Aktivitäten und Hinweise") {
                Toggle("Musik (Spotify und Musik-App)", isOn: $prefs.music)
                Toggle("Hinweis beim Songwechsel", isOn: $prefs.songAlert)
                Toggle("Ladekabel ein- und ausstecken", isOn: $prefs.charging)
                Toggle("Bluetooth-Geräte verbinden", isOn: $prefs.bluetooth)
            }

            Section("Seiten der großen Island") {
                ForEach(Prefs.allPages) { p in
                    Toggle(isOn: Binding(
                        get: { prefs.pages.contains(p.rawValue) },
                        set: { on in
                            var set = Set(prefs.pages)
                            if on { set.insert(p.rawValue) } else { set.remove(p.rawValue) }
                            prefs.pages = Prefs.allPages.map { $0.rawValue }.filter { set.contains($0) }
                        })) {
                        Label(p.title, systemImage: p.symbol)
                    }
                }
            }

            Section("Wetter") {
                HStack {
                    TextField("Ort", text: $city, onCommit: applyCity)
                    Button("Übernehmen", action: applyCity)
                }
                if !weather.error.isEmpty {
                    Text(weather.error).font(.system(size: 12)).foregroundColor(.red)
                } else if weather.ready {
                    Text("\(weather.city): \(weather.temp)°, \(Weather.text(weather.code))").font(.system(size: 12)).foregroundColor(.secondary)
                }
            }

            Section("Berechtigungen") {
                LabeledContent("Kalender") {
                    if cal.allowed { Text("✓ Erlaubt").foregroundColor(.green) }
                    else if cal.undecided { Button("Erlauben") { cal.requestAccess() } }
                    else { Button("Systemeinstellungen öffnen") { open("x-apple.systempreferences:com.apple.preference.security?Privacy_Calendars") } }
                }
                LabeledContent("Musik steuern") {
                    Button("Automation öffnen") { open("x-apple.systempreferences:com.apple.preference.security?Privacy_Automation") }
                }
                Text("Beim ersten Titel fragt macOS, ob die Insel Spotify bzw. die Musik-App steuern darf. Ohne Erlaubnis fehlen Cover und Knöpfe, Titel und Interpret erscheinen trotzdem.")
                    .font(.system(size: 11)).foregroundColor(.secondary)
            }

            Section("Ausprobieren") {
                HStack {
                    Button("Songwechsel") { Demo.song() }
                    Button("Ladekabel") { Demo.charging() }
                    Button("Kopfhörer") { Demo.headphones() }
                    Button("Timer 10 s") { CountdownTimer.shared.start(seconds: 10) }
                    Button("Große Island") { Island.shared.expand(page: .home, byHover: false) }
                }
                Text("Bedienung: über die Notch fahren oder klicken öffnet die große Island. Klick daneben oder Maus wegbewegen schließt sie. Dateien auf die Insel ziehen legt sie in der Ablage ab.")
                    .font(.system(size: 11)).foregroundColor(.secondary)
            }
        }
        .formStyle(.grouped)
        .frame(minWidth: 520, minHeight: 560)
        .onAppear { cal.refresh(force: true); login = prefs.launchAtLogin }
    }

    private func applyCity() {
        let t = city.trimmingCharacters(in: .whitespaces)
        guard !t.isEmpty else { return }
        prefs.city = t
        weather.refresh(force: true)
    }

    private func open(_ s: String) {
        if let u = URL(string: s) { NSWorkspace.shared.open(u) }
    }
}
