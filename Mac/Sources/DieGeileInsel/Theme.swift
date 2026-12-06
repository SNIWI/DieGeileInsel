import AppKit
import SwiftUI

/// Farben wie in der Windows-Version (Systemfarben von Apple).
enum Theme {
    static let green = Color(red: 48 / 255, green: 209 / 255, blue: 88 / 255)
    static let blue = Color(red: 10 / 255, green: 132 / 255, blue: 255 / 255)
    static let orange = Color(red: 1, green: 159 / 255, blue: 10 / 255)
    static let red = Color(red: 1, green: 69 / 255, blue: 58 / 255)
    static let yellow = Color(red: 1, green: 214 / 255, blue: 10 / 255)
    static let purple = Color(red: 191 / 255, green: 90 / 255, blue: 242 / 255)
    static let teal = Color(red: 100 / 255, green: 210 / 255, blue: 1)
    static let text2 = Color(white: 0.6)
    static let text3 = Color(white: 0.4)
    static let fill = Color(white: 0.11)
    static let fill2 = Color(white: 0.17)

    static func batteryColor(_ level: Int) -> Color {
        level <= 20 ? red : (level <= 40 ? yellow : green)
    }

    /// Kräftigste, häufige Farbe eines Bildes, aufgehellt für schwarzen Grund.
    static func accent(of image: NSImage) -> NSColor {
        let fallback = NSColor(red: 48 / 255, green: 209 / 255, blue: 88 / 255, alpha: 1)
        guard let cg = image.cgImage(forProposedRect: nil, context: nil, hints: nil) else { return fallback }
        let size = 24
        var px = [UInt8](repeating: 0, count: size * size * 4)
        let ok: Bool = px.withUnsafeMutableBytes { buf in
            guard let ctx = CGContext(data: buf.baseAddress, width: size, height: size, bitsPerComponent: 8, bytesPerRow: size * 4,
                                      space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return false }
            ctx.interpolationQuality = .medium
            ctx.draw(cg, in: CGRect(x: 0, y: 0, width: size, height: size))
            return true
        }
        guard ok else { return fallback }
        var bins = [CGFloat](repeating: 0, count: 36)
        var sumS = [CGFloat](repeating: 0, count: 36)
        var sumB = [CGFloat](repeating: 0, count: 36)
        for i in 0..<(size * size) {
            let c = NSColor(red: CGFloat(px[i * 4]) / 255, green: CGFloat(px[i * 4 + 1]) / 255, blue: CGFloat(px[i * 4 + 2]) / 255, alpha: 1)
            var h: CGFloat = 0, s: CGFloat = 0, b: CGFloat = 0, a: CGFloat = 0
            c.getHue(&h, saturation: &s, brightness: &b, alpha: &a)
            if b < 0.18 || s < 0.22 { continue }
            let bin = min(35, Int(h * 36))
            let w = s * b
            bins[bin] += w; sumS[bin] += s * w; sumB[bin] += b * w
        }
        var best = -1
        var bestW: CGFloat = 0
        for i in 0..<36 {
            let w = bins[i] + 0.5 * (bins[(i + 35) % 36] + bins[(i + 1) % 36])
            if w > bestW { bestW = w; best = i }
        }
        guard best >= 0, bins[best] > 0 else { return fallback }
        let hue = (CGFloat(best) + 0.5) / 36
        let sat = min(0.85, max(0.45, sumS[best] / bins[best]))
        let bri = max(0.85, sumB[best] / bins[best])
        return NSColor(hue: hue, saturation: sat, brightness: bri, alpha: 1)
    }

    static func haptic() {
        guard Prefs.shared.haptics else { return }
        NSHapticFeedbackManager.defaultPerformer.perform(.alignment, performanceTime: .now)
    }
}

/// Zeitangabe 4:05 bzw. 1:04:05
func timeText(_ seconds: Double) -> String {
    let s = max(0, Int(seconds.rounded(.down)))
    let h = s / 3600, m = (s % 3600) / 60, sec = s % 60
    return h > 0 ? String(format: "%d:%02d:%02d", h, m, sec) : String(format: "%d:%02d", m, sec)
}
