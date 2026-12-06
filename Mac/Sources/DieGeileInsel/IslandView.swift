import SwiftUI
import UniformTypeIdentifiers

/// Form der Insel: oben bündig mit dem Bildschirmrand, kleine nach innen gewölbte Ohren, unten gerundet.
struct NotchShape: Shape {
    var top: CGFloat
    var bottom: CGFloat

    var animatableData: AnimatablePair<CGFloat, CGFloat> {
        get { AnimatablePair(top, bottom) }
        set { top = newValue.first; bottom = newValue.second }
    }

    func path(in r: CGRect) -> Path {
        let t = min(top, r.height / 4, r.width / 4)
        let b = max(0, min(bottom, (r.width - 2 * t) / 2, r.height - t))
        var p = Path()
        p.move(to: CGPoint(x: r.minX, y: r.minY))
        p.addQuadCurve(to: CGPoint(x: r.minX + t, y: r.minY + t), control: CGPoint(x: r.minX + t, y: r.minY))
        p.addLine(to: CGPoint(x: r.minX + t, y: r.maxY - b))
        p.addCurve(to: CGPoint(x: r.minX + t + b, y: r.maxY),
                   control1: CGPoint(x: r.minX + t, y: r.maxY - b * 0.45), control2: CGPoint(x: r.minX + t + b * 0.45, y: r.maxY))
        p.addLine(to: CGPoint(x: r.maxX - t - b, y: r.maxY))
        p.addCurve(to: CGPoint(x: r.maxX - t, y: r.maxY - b),
                   control1: CGPoint(x: r.maxX - t - b * 0.45, y: r.maxY), control2: CGPoint(x: r.maxX - t, y: r.maxY - b * 0.45))
        p.addLine(to: CGPoint(x: r.maxX - t, y: r.minY + t))
        p.addQuadCurve(to: CGPoint(x: r.maxX, y: r.minY), control: CGPoint(x: r.maxX - t, y: r.minY))
        p.closeSubpath()
        return p
    }
}

/// Oberste Ebene im Fenster: die Insel oben in der Mitte.
struct IslandRootView: View {
    @ObservedObject private var island = Island.shared
    @ObservedObject private var media = MediaCenter.shared
    @ObservedObject private var prefs = Prefs.shared

    private var glowColor: Color {
        switch island.mode {
        case .banner: return bannerColor
        case .live: return island.live == .timer ? Theme.orange : media.accent
        default: return media.accent
        }
    }

    private var glowOn: Bool {
        guard prefs.glow else { return false }
        switch island.mode {
        case .banner: return true
        case .live: return island.live == .music && media.playing
        default: return false
        }
    }

    private var bannerColor: Color {
        guard let b = island.banner else { return Theme.green }
        switch b.kind {
        case .song: return media.accent
        case .charging(let l, let plugged): return plugged ? Theme.batteryColor(l) : Theme.text2
        case .device: return Theme.blue
        case .timerDone: return Theme.orange
        case .info(_, let c, _, _): return c
        }
    }

    var body: some View {
        let g = island.geometry
        let shape = NotchShape(top: g.top, bottom: g.bottom)
        VStack(spacing: 0) {
            ZStack(alignment: .top) {
                shape
                    .fill(Color.black)
                    .shadow(color: glowColor.opacity(glowOn ? 0.55 : 0), radius: 18, y: 3)
                    .shadow(color: .black.opacity(island.mode == .expanded ? 0.45 : 0), radius: 20, y: 8)
                content
                    .frame(width: g.width, height: g.height, alignment: .top)
                    .clipShape(shape)
            }
            .frame(width: g.width, height: g.height)
            .contentShape(shape)
            .onTapGesture {
                switch island.mode {
                case .idle, .live: island.expand(byHover: false)
                case .expanded: island.pin()
                case .banner: break
                }
            }
            .onDrop(of: [UTType.fileURL], isTargeted: Binding(
                get: { island.dropTargeted },
                set: { on in
                    island.dropTargeted = on
                    if on { island.expand(page: .shelf, byHover: true) }
                })
            ) { providers in
                ShelfDrop.load(providers)
                island.pin()
                return true
            }
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .opacity(island.visible ? 1 : 0)
        .animation(.spring(response: 0.42, dampingFraction: island.mode == .expanded ? 0.76 : 0.86), value: island.layoutKey)
        .animation(.easeInOut(duration: 0.25), value: island.visible)
        .preferredColorScheme(.dark)
    }

    @ViewBuilder private var content: some View {
        ZStack(alignment: .top) {
            switch island.mode {
            case .idle:
                Color.clear
            case .live:
                CompactView()
                    .transition(.opacity.combined(with: .scale(scale: 0.85, anchor: .top)))
            case .banner:
                if let b = island.banner {
                    BannerView(banner: b)
                        .id(b.id)
                        .transition(.opacity.combined(with: .scale(scale: 0.9, anchor: .top)))
                }
            case .expanded:
                ExpandedView()
                    .transition(.opacity.combined(with: .scale(scale: 0.92, anchor: .top)))
            }
        }
    }
}

enum ShelfDrop {
    static func load(_ providers: [NSItemProvider]) {
        for p in providers {
            _ = p.loadObject(ofClass: URL.self) { url, _ in
                if let url = url, url.isFileURL { ShelfStore.shared.add(url) }
            }
        }
    }
}

// MARK: - Kleine Pille

/// Tanzende Balken in der Farbe des Covers.
struct EqualizerBars: View {
    var color: Color
    var playing: Bool
    var bars = 5

    var body: some View {
        TimelineView(.animation(minimumInterval: 1 / 30, paused: !playing)) { ctx in
            Canvas { g, size in
                let t = ctx.date.timeIntervalSinceReferenceDate
                let bw: CGFloat = 2.6, gap: CGFloat = 2.4
                let total = CGFloat(bars) * bw + CGFloat(bars - 1) * gap
                var x = (size.width - total) / 2
                for i in 0..<bars {
                    let fi = Double(i)
                    let wave = (sin(t * (5.1 + fi * 1.3) + fi * 1.7) * 0.5 + 0.5) * (sin(t * (2.3 + fi * 0.7) + fi) * 0.3 + 0.7)
                    let h = playing ? 3 + (size.height - 3) * CGFloat(wave) : 3
                    let r = CGRect(x: x, y: (size.height - h) / 2, width: bw, height: h)
                    g.fill(Path(roundedRect: r, cornerRadius: bw / 2), with: .color(color))
                    x += bw + gap
                }
            }
        }
    }
}

struct Artwork: View {
    var image: NSImage?
    var size: CGFloat
    var radius: CGFloat
    var accent: Color

    var body: some View {
        Group {
            if let img = image {
                Image(nsImage: img).resizable().aspectRatio(contentMode: .fill)
            } else {
                ZStack {
                    accent.opacity(0.22)
                    Image(systemName: "music.note").font(.system(size: size * 0.45, weight: .semibold)).foregroundColor(accent)
                }
            }
        }
        .frame(width: size, height: size)
        .clipShape(RoundedRectangle(cornerRadius: radius, style: .continuous))
    }
}

struct CompactView: View {
    @ObservedObject private var island = Island.shared
    @ObservedObject private var media = MediaCenter.shared
    @ObservedObject private var timer = CountdownTimer.shared

    var body: some View {
        let h = island.geometry.height
        HStack(spacing: 0) {
            left.frame(width: 44, height: h)
            Spacer(minLength: 0)
            right.frame(width: 46, height: h)
        }
        .padding(.horizontal, 10)
    }

    @ViewBuilder private var left: some View {
        switch island.live {
        case .music:
            Artwork(image: media.artwork, size: max(16, island.notchHeight - 10), radius: 6, accent: media.accent)
        case .timer:
            Image(systemName: "timer").font(.system(size: 14, weight: .semibold)).foregroundColor(timer.isRunning ? Theme.orange : Theme.text2)
        case .none:
            EmptyView()
        }
    }

    @ViewBuilder private var right: some View {
        switch island.live {
        case .music:
            EqualizerBars(color: media.accent, playing: media.playing).frame(width: 30, height: max(10, island.notchHeight * 0.45))
        case .timer:
            Text(timeText(timer.left))
                .font(.system(size: 13, weight: .semibold).monospacedDigit())
                .foregroundColor(timer.isRunning ? Theme.orange : Theme.text2)
                .id(timer.tick)
        case .none:
            EmptyView()
        }
    }
}

// MARK: - Ring

struct Ring: View {
    var value: Double
    var color: Color
    var width: CGFloat = 3.5
    var label: String? = nil
    var labelSize: CGFloat = 11

    var body: some View {
        ZStack {
            Circle().stroke(color.opacity(0.25), lineWidth: width)
            Circle().trim(from: 0, to: CGFloat(min(1, max(0, value))))
                .stroke(color, style: StrokeStyle(lineWidth: width, lineCap: .round))
                .rotationEffect(.degrees(-90))
            if let l = label {
                Text(l).font(.system(size: labelSize, weight: .semibold).monospacedDigit()).foregroundColor(color)
            }
        }
        .padding(width / 2)
    }
}

// MARK: - Hinweise

struct BannerView: View {
    let banner: Banner
    @ObservedObject private var island = Island.shared
    @ObservedObject private var media = MediaCenter.shared

    var body: some View {
        VStack(spacing: 0) {
            Color.clear.frame(height: island.notchHeight)
            HStack(spacing: 12) {
                icon
                VStack(alignment: .leading, spacing: 2) {
                    if let s = subtitle { Text(s).font(.system(size: 11)).foregroundColor(Theme.text2).lineLimit(1) }
                    Text(title).font(.system(size: 14, weight: .semibold)).foregroundColor(.white).lineLimit(1)
                    if let d = detail { Text(d).font(.system(size: 12)).foregroundColor(Theme.text2).lineLimit(1) }
                }
                Spacer(minLength: 8)
                trailing
            }
            .padding(.horizontal, 22)
            .frame(maxHeight: .infinity)
        }
        .contentShape(Rectangle())
        .onTapGesture {
            if case .song = banner.kind { island.expand(page: .player, byHover: false) } else { island.dismissBanner() }
        }
    }

    private func circleIcon(_ symbol: String, _ color: Color) -> some View {
        ZStack {
            Circle().fill(color.opacity(0.18))
            Image(systemName: symbol).font(.system(size: 16, weight: .semibold)).foregroundColor(color)
        }
        .frame(width: 38, height: 38)
    }

    @ViewBuilder private var icon: some View {
        switch banner.kind {
        case .song: Artwork(image: media.artwork, size: 40, radius: 9, accent: media.accent)
        case .charging(_, let plugged): circleIcon("bolt.fill", plugged ? Theme.green : Theme.text2)
        case .device(_, let connected, let phones): circleIcon(phones ? "headphones" : "wave.3.right", connected ? Theme.blue : Theme.text2)
        case .timerDone: circleIcon("timer", Theme.orange)
        case .info(let s, let c, _, _): circleIcon(s, c)
        }
    }

    private var subtitle: String? {
        switch banner.kind {
        case .song: return media.appName
        case .charging: return nil
        case .device(_, let connected, _): return connected ? "Verbunden" : "Getrennt"
        case .timerDone: return "Timer"
        case .info(_, _, let t, _): return t
        }
    }

    private var title: String {
        switch banner.kind {
        case .song: return media.title
        case .charging(_, let plugged): return plugged ? "Lädt" : "Ladekabel getrennt"
        case .device(let name, _, _): return name
        case .timerDone: return "Abgelaufen"
        case .info(_, _, _, let text): return text
        }
    }

    private var detail: String? {
        switch banner.kind {
        case .song: return media.artist
        case .timerDone(let m): return m > 0 ? "\(m) Min. sind um" : "Die Zeit ist um"
        default: return nil
        }
    }

    @ViewBuilder private var trailing: some View {
        switch banner.kind {
        case .song:
            EqualizerBars(color: media.accent, playing: media.playing).frame(width: 30, height: 18)
        case .charging(let level, let plugged):
            if level >= 0 {
                Ring(value: Double(level) / 100, color: plugged ? Theme.batteryColor(level) : Theme.text2, label: "\(level)")
                    .frame(width: 38, height: 38)
            }
        case .timerDone:
            Button {
                CountdownTimer.shared.start(seconds: Double(Prefs.shared.timerMinutes * 60))
                island.dismissBanner()
            } label: {
                Text("Nochmal").font(.system(size: 12, weight: .semibold)).padding(.horizontal, 12).padding(.vertical, 6)
                    .background(Capsule().fill(Theme.fill2))
            }
            .buttonStyle(.plain)
        default:
            EmptyView()
        }
    }
}
