import AgentsToolkitPresentation
import AppKit

/// The menu-bar icon: the robot head as a template image (the system colours it), with the session count in a badge
/// that takes the place of the right antenna's ball, a transparent ring around it. A template cannot use colour, so a
/// badge with a working session is a disc with the digits cut out, and one where all sessions wait is a ring.
enum TrayIcon {
    static let size: CGFloat = 18
    static let badgeScale = 0.56

    static func image(sessions: Int, working: Int) -> NSImage {
        let image = NSImage(size: NSSize(width: size, height: size), flipped: true) { _ in
            guard let context = NSGraphicsContext.current?.cgContext else { return false }
            draw(in: context, sessions: sessions, working: working)
            return true
        }
        image.isTemplate = true
        image.accessibilityDescription = "Agents Toolkit"
        return image
    }

    private static func draw(in context: CGContext, sessions: Int, working: Int) {
        context.setFillColor(NSColor.black.cgColor)
        context.addPath(MarkPath.path(Marks.robot, designSize: Marks.robotSize, size: size))
        context.fillPath(using: .winding)
        guard sessions > 0 else { return }

        let diameter = (size * badgeScale).rounded()
        let radius = diameter / 2
        let center = CGPoint(x: size - radius, y: radius)
        let gap = max(1, size / 16)
        context.setBlendMode(.clear)
        context.fillEllipse(in: circle(center, radius + gap / 2))
        context.setBlendMode(.normal)

        let inner = radius - gap / 2
        let glyphs = BadgeGlyphs.strokes(BadgeGlyphs.label(sessions), center: center, diameter: diameter)
        context.setLineCap(.round)
        context.setLineJoin(.round)
        context.setLineWidth(glyphs.width)
        context.setStrokeColor(NSColor.black.cgColor)
        if working > 0 {
            context.fillEllipse(in: circle(center, inner))
            context.setBlendMode(.clear)
        } else {
            let ring = max(1, size / 12)
            context.setLineWidth(ring)
            context.strokeEllipse(in: circle(center, inner - ring / 2))
            context.setLineWidth(glyphs.width)
        }
        context.addPath(glyphs.path)
        context.strokePath()
        context.setBlendMode(.normal)
    }

    private static func circle(_ center: CGPoint, _ radius: CGFloat) -> CGRect {
        CGRect(x: center.x - radius, y: center.y - radius, width: radius * 2, height: radius * 2)
    }
}
