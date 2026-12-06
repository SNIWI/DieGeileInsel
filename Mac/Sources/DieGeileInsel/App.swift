import AppKit
import SwiftUI

/// Die Geile Insel für macOS: Insel an der Notch, Symbol in der Menüleiste, kein Dock-Symbol.
@main
struct DieGeileInselApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) private var delegate

    var body: some Scene {
        MenuBarExtra {
            MenuContent()
        } label: {
            Image(systemName: "capsule.fill")
        }
    }
}

struct MenuContent: View {
    @ObservedObject private var prefs = Prefs.shared

    var body: some View {
        Button(prefs.hidden ? "Insel einblenden" : "Insel ausblenden") { prefs.hidden.toggle() }
        Button("Große Island öffnen") { Island.shared.expand(page: .home, byHover: false) }
        Divider()
        Menu("Demos") {
            Button("Songwechsel") { Demo.song() }
            Button("Ladekabel") { Demo.charging() }
            Button("Kopfhörer") { Demo.headphones() }
            Button("Timer 10 Sekunden") { CountdownTimer.shared.start(seconds: 10) }
            Button("Hinweis") { Demo.info() }
        }
        Divider()
        Button("Einstellungen …") { AppDelegate.shared?.openSettings() }
            .keyboardShortcut(",")
        Button("Die Geile Insel beenden") { NSApp.terminate(nil) }
            .keyboardShortcut("q")
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    static weak var shared: AppDelegate?
    private var islandWindow: IslandWindowController?
    private var settingsWindow: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        AppDelegate.shared = self
        NSApp.setActivationPolicy(.accessory)
        islandWindow = IslandWindowController()
        MediaCenter.shared.start()
        Power.shared.start()
        BluetoothWatcher.shared.start()
        CalendarStore.shared.refresh()
        Weather.shared.refresh()
        if !Prefs.shared.welcomed {
            Prefs.shared.welcomed = true
            DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) {
                Island.shared.push(.info(symbol: "sparkles", color: Theme.purple, title: "Die Geile Insel", text: "Fahr über die Notch oder klick drauf"))
            }
        }
    }

    func openSettings() {
        if settingsWindow == nil {
            let w = NSWindow(
                contentRect: NSRect(x: 0, y: 0, width: 600, height: 680),
                styleMask: [.titled, .closable, .miniaturizable, .resizable],
                backing: .buffered, defer: false
            )
            w.title = "Die Geile Insel – Einstellungen"
            w.contentViewController = NSHostingController(rootView: SettingsView())
            w.isReleasedWhenClosed = false
            w.center()
            settingsWindow = w
        }
        Island.shared.collapse()
        NSApp.activate(ignoringOtherApps: true)
        settingsWindow?.makeKeyAndOrderFront(nil)
    }
}
