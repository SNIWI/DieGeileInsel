import AppKit
import Combine
import SwiftUI

/// Rahmenloses Fenster über allem, auch über Vollbild-Apps und auf allen Schreibtischen.
final class IslandPanel: NSPanel {
    init() {
        super.init(contentRect: NSRect(x: 0, y: 0, width: 800, height: 400),
                   styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isFloatingPanel = true
        level = NSWindow.Level(rawValue: NSWindow.Level.mainMenu.rawValue + 3)
        collectionBehavior = [.canJoinAllSpaces, .stationary, .fullScreenAuxiliary, .ignoresCycle]
        backgroundColor = .clear
        isOpaque = false
        hasShadow = false
        isMovable = false
        hidesOnDeactivate = false
        animationBehavior = .none
        ignoresMouseEvents = true
    }

    override var canBecomeKey: Bool { true }   // für Notiz und To Do
    override var canBecomeMain: Bool { false }
}

/// Erster Klick zählt sofort, auch wenn das Fenster nicht aktiv ist.
final class IslandHostingView<Content: View>: NSHostingView<Content> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}

/// Setzt die Insel an die Notch, verfolgt die Maus und schaltet das Durchklicken.
final class IslandWindowController {
    private let panel = IslandPanel()
    private let island = Island.shared
    private var mouseTimer: Timer?
    private var hoverSince: Date?
    private var outsideSince: Date?
    private var clickMonitor: Any?
    private var bag = Set<AnyCancellable>()

    init() {
        let host = IslandHostingView(rootView: IslandRootView())
        host.frame = panel.contentRect(forFrameRect: panel.frame)
        panel.contentView = host
        place()
        panel.orderFrontRegardless()

        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification, object: nil, queue: .main) { [weak self] _ in
            self?.place()
        }
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.activeSpaceDidChangeNotification, object: nil, queue: .main) { [weak self] _ in
            self?.panel.orderFrontRegardless()
        }
        Prefs.shared.$screenChoice.dropFirst().receive(on: DispatchQueue.main).sink { [weak self] _ in
            DispatchQueue.main.async { self?.place() }
        }.store(in: &bag)
        Prefs.shared.$expandedWidth.dropFirst().receive(on: DispatchQueue.main).sink { [weak self] _ in
            DispatchQueue.main.async { self?.place() }
        }.store(in: &bag)

        mouseTimer = Timer.scheduledTimer(withTimeInterval: 1.0 / 30, repeats: true) { [weak self] _ in self?.trackMouse() }
        // Klick außerhalb schließt die große Island (globale Mausklicks brauchen keine Bedienungshilfen-Freigabe)
        clickMonitor = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { [weak self] _ in
            guard let self = self else { return }
            if self.island.mode == .expanded && !self.islandRect(padding: 0).contains(NSEvent.mouseLocation) {
                self.island.collapse()
            }
        }
    }

    /// Bildschirm mit Notch bevorzugen, sonst den Hauptbildschirm.
    private var screen: NSScreen? {
        if Prefs.shared.screenChoice == 1 { return NSScreen.main ?? NSScreen.screens.first }
        return NSScreen.screens.first(where: { $0.safeAreaInsets.top > 0 }) ?? NSScreen.main ?? NSScreen.screens.first
    }

    private func place() {
        guard let s = screen else { return }
        let f = s.frame
        let inset = s.safeAreaInsets.top
        if inset > 0, let left = s.auxiliaryTopLeftArea, let right = s.auxiliaryTopRightArea {
            island.hasNotch = true
            island.notchHeight = inset
            island.notchWidth = max(120, f.width - left.width - right.width)
        } else {
            island.hasNotch = false
            let bar = f.maxY - s.visibleFrame.maxY
            island.notchHeight = bar > 10 ? min(bar, 38) : 28
            island.notchWidth = 190
        }
        let size = island.maxSize
        panel.setFrame(NSRect(x: f.midX - size.width / 2, y: f.maxY - size.height, width: size.width, height: size.height), display: true)
    }

    /// Fläche der Insel in Bildschirmkoordinaten
    private func islandRect(padding: CGFloat) -> NSRect {
        let g = island.geometry
        let f = panel.frame
        return NSRect(x: f.midX - g.width / 2 - padding, y: f.maxY - g.height - padding, width: g.width + 2 * padding, height: g.height + padding)
    }

    private func trackMouse() {
        let p = NSEvent.mouseLocation
        let dragging = NSEvent.pressedMouseButtons & 1 != 0
        let inside = islandRect(padding: island.mode == .expanded ? 6 : 2).contains(p)
        // Durchklicken außerhalb der Insel
        let ignore = !inside && !island.dropTargeted
        if panel.ignoresMouseEvents != ignore { panel.ignoresMouseEvents = ignore }

        if island.hovering != inside && island.mode != .expanded && island.mode != .banner {
            island.hovering = inside
            if inside { Theme.haptic() }
        }
        if island.mode == .expanded && island.hovering { island.hovering = false }

        // Drüberfahren öffnet nach kurzer Pause
        if inside && (island.mode == .idle || island.mode == .live) && Prefs.shared.hoverOpen && !dragging && !Prefs.shared.hidden {
            if hoverSince == nil { hoverSince = Date() }
            if Date().timeIntervalSince(hoverSince!) > 0.28 { hoverSince = nil; island.expand(byHover: true) }
        } else if !inside { hoverSince = nil }

        // Per Drüberfahren geöffnet: beim Verlassen wieder schließen
        if island.mode == .expanded && island.openedByHover && !inside && !island.dropTargeted {
            if outsideSince == nil { outsideSince = Date() }
            if Date().timeIntervalSince(outsideSince!) > 0.45 { outsideSince = nil; island.collapse() }
        } else { outsideSince = nil }
    }
}
