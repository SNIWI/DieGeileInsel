import AppKit
import SwiftUI

/// Musik aus Spotify und der Musik-App.
/// Titelwechsel kommen als verteilte Mitteilungen (ohne Freigabe); Cover und Steuerung laufen über AppleScript.
final class MediaCenter: ObservableObject {
    static let shared = MediaCenter()

    enum Source: String { case spotify, music }

    @Published private(set) var title = ""
    @Published private(set) var artist = ""
    @Published private(set) var album = ""
    @Published private(set) var artwork: NSImage?
    @Published private(set) var accent: Color = Theme.green
    @Published private(set) var playing = false
    @Published private(set) var duration: Double = 0
    @Published private(set) var source: Source?
    @Published private(set) var skipDirection: CGFloat = 1
    private var position: Double = 0
    private var positionAt = Date()
    private var trackKey = ""

    private let scripts = DispatchQueue(label: "insel.applescript")

    var hasTrack: Bool { source != nil && !title.isEmpty }
    var appName: String { source == .spotify ? "Spotify" : (source == .music ? "Musik" : "") }
    var appIcon: NSImage? {
        guard let id = bundleID, let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { return nil }
        return NSWorkspace.shared.icon(forFile: url.path)
    }

    var positionNow: Double {
        guard playing else { return position }
        let p = position + Date().timeIntervalSince(positionAt)
        return duration > 0 ? min(max(0, p), duration) : p
    }

    private var bundleID: String? {
        switch source {
        case .spotify: return "com.spotify.client"
        case .music: return "com.apple.Music"
        case nil: return nil
        }
    }

    private func isRunning(_ s: Source) -> Bool {
        let id = s == .spotify ? "com.spotify.client" : "com.apple.Music"
        return !NSRunningApplication.runningApplications(withBundleIdentifier: id).isEmpty
    }

    func start() {
        let dnc = DistributedNotificationCenter.default()
        dnc.addObserver(forName: NSNotification.Name("com.spotify.client.PlaybackStateChanged"), object: nil, queue: .main) { [weak self] n in
            self?.handle(n.userInfo ?? [:], from: .spotify)
        }
        dnc.addObserver(forName: NSNotification.Name("com.apple.Music.playerInfo"), object: nil, queue: .main) { [weak self] n in
            self?.handle(n.userInfo ?? [:], from: .music)
        }
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didTerminateApplicationNotification, object: nil, queue: .main) { [weak self] n in
            guard let self = self, let app = n.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication else { return }
            if app.bundleIdentifier == self.bundleID { self.clear() }
        }
        // Beim Start nachsehen, ob schon etwas läuft
        for s in [Source.spotify, .music] where isRunning(s) { poll(s) }
    }

    private func clear() {
        source = nil; title = ""; artist = ""; album = ""; artwork = nil; playing = false; duration = 0
    }

    private func handle(_ info: [AnyHashable: Any], from s: Source) {
        let state = info["Player State"] as? String ?? ""
        if state == "Stopped" {
            if source == s { clear() }
            return
        }
        let isPlaying = state == "Playing"
        // eine pausierte Quelle verdrängt keine spielende
        if source != nil && source != s && playing && !isPlaying { return }
        let name = info["Name"] as? String ?? ""
        let art = info["Artist"] as? String ?? ""
        let key = (info["Track ID"] as? String) ?? "\(name)|\(art)"
        var dur: Double = 0
        if s == .spotify, let d = info["Duration"] as? NSNumber { dur = d.doubleValue / 1000 }
        if s == .music, let d = info["Total Time"] as? NSNumber { dur = d.doubleValue / 1000 }
        if s == .spotify, let p = info["Playback Position"] as? NSNumber { position = p.doubleValue; positionAt = Date() }
        apply(source: s, title: name, artist: art, album: info["Album"] as? String ?? "", duration: dur, playing: isPlaying, key: key)
        if s == .music || info["Playback Position"] == nil { refreshPosition() }
    }

    private func apply(source s: Source, title t: String, artist a: String, album al: String, duration d: Double, playing p: Bool, key: String) {
        let changed = key != trackKey || s != source
        source = s
        title = t; artist = a; album = al
        if d > 0 { duration = d }
        if p != playing { if !p { position = positionNow }; positionAt = Date() }
        playing = p
        if changed {
            trackKey = key
            artwork = nil
            accent = Theme.green
            loadArtwork(s)
            if p && Prefs.shared.songAlert && Island.shared.mode != .expanded {
                // kurzer Hinweis zum neuen Titel, sobald das Cover da ist
                DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { Island.shared.push(.song) }
            }
        }
    }

    // MARK: AppleScript

    private func run(_ source: String, _ done: ((NSAppleEventDescriptor?) -> Void)? = nil) {
        scripts.async {
            var err: NSDictionary?
            let result = NSAppleScript(source: source)?.executeAndReturnError(&err)
            if let err = err { NSLog("AppleScript: \(err)") }
            DispatchQueue.main.async { done?(err == nil ? result : nil) }
        }
    }

    private func app(_ s: Source) -> String { s == .spotify ? "Spotify" : "Music" }

    private static func number(_ d: NSAppleEventDescriptor?) -> Double {
        // AppleScript formatiert Zahlen mit dem Komma der Systemsprache
        Double((d?.stringValue ?? "").replacingOccurrences(of: ",", with: ".")) ?? 0
    }

    private func poll(_ s: Source) {
        let script = """
        tell application "\(app(s))"
            set t to current track
            return {name of t, artist of t, album of t, (duration of t) as string, (player position) as string, (player state) as string}
        end tell
        """
        run(script) { [weak self] r in
            guard let self = self, let r = r, r.numberOfItems >= 6 else { return }
            let state = r.atIndex(6)?.stringValue ?? ""
            if state == "stopped" { return }
            var dur = MediaCenter.number(r.atIndex(4))
            if s == .spotify { dur /= 1000 }
            self.position = MediaCenter.number(r.atIndex(5)); self.positionAt = Date()
            let name = r.atIndex(1)?.stringValue ?? ""
            let art = r.atIndex(2)?.stringValue ?? ""
            if self.source != nil && self.source != s && self.playing && state != "playing" { return }
            self.apply(source: s, title: name, artist: art, album: r.atIndex(3)?.stringValue ?? "", duration: dur, playing: state == "playing", key: "\(name)|\(art)")
        }
    }

    func refreshPosition() {
        guard let s = source, isRunning(s) else { return }
        run("tell application \"\(app(s))\" to return (player position) as string") { [weak self] r in
            guard let self = self, r != nil else { return }
            self.position = MediaCenter.number(r); self.positionAt = Date()
            self.objectWillChange.send()
        }
    }

    private func loadArtwork(_ s: Source) {
        guard isRunning(s) else { return }
        let key = trackKey
        if s == .spotify {
            run("tell application \"Spotify\" to return artwork url of current track") { [weak self] r in
                guard let str = r?.stringValue, let url = URL(string: str) else { return }
                URLSession.shared.dataTask(with: url) { data, _, _ in
                    guard let data = data, let img = NSImage(data: data) else { return }
                    DispatchQueue.main.async { self?.setArtwork(img, key: key) }
                }.resume()
            }
        } else {
            run("tell application \"Music\" to tell artwork 1 of current track to return raw data") { [weak self] r in
                guard let data = r?.data, let img = NSImage(data: data) else { return }
                self?.setArtwork(img, key: key)
            }
        }
    }

    private func setArtwork(_ img: NSImage, key: String) {
        guard key == trackKey else { return }
        artwork = img
        accent = Color(nsColor: Theme.accent(of: img))
    }

    // MARK: Steuerung

    func playPause() {
        guard let s = source else { return }
        Theme.haptic()
        playing.toggle(); if !playing { position = positionNow }; positionAt = Date()
        run("tell application \"\(app(s))\" to playpause")
    }

    func next() {
        guard let s = source else { return }
        Theme.haptic(); skipDirection = 1
        run("tell application \"\(app(s))\" to next track")
    }

    func previous() {
        guard let s = source else { return }
        Theme.haptic(); skipDirection = -1
        // wie bei Apple: nach drei Sekunden zurück an den Liedanfang
        if positionNow > 3 { seek(to: 0) } else { run("tell application \"\(app(s))\" to previous track") }
    }

    func seek(to seconds: Double) {
        guard let s = source else { return }
        position = seconds; positionAt = Date()
        objectWillChange.send()
        run("tell application \"\(app(s))\" to set player position to \(String(format: "%.2f", seconds).replacingOccurrences(of: ",", with: "."))")
    }

    func openApp() {
        guard let id = bundleID, let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { return }
        NSWorkspace.shared.openApplication(at: url, configuration: NSWorkspace.OpenConfiguration())
    }
}
