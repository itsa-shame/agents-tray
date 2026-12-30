import AgentsToolkitPresentation
import AppKit

/// The menu-bar icon: the robot head as a template image (the system colours it), its face and the lamp on its left
/// antenna telling what the agents do (`TrayLook`), and the session count in a badge that takes the place of the right
/// antenna's ball, a transparent ring around it. A template cannot use colour, so a badge with a working session is a disc
/// with the digits cut out, one without is a ring, and the lamp, the icon's only colour, is drawn over the image by
/// `TrayLampView` in the hole the image leaves for it.
enum TrayIcon {
    static let size: CGFloat = 18
    static let badgeScale = 0.56
    /// The ring around the lamp, in shares of the badge's.
    private static let lampGap = 0.8
    private static let head = CGRect(x: 1, y: 6.2, width: 14, height: 8.8)
    private static let headRadius = 3.2
    private static let ballRadius = 1.9
    private static let balls = [CGPoint(x: 2.8, y: 2.6), CGPoint(x: 13.2, y: 2.6)]
    private static let stems: [[CGPoint]] = [
        [CGPoint(x: 4.168, y: 7.523), CGPoint(x: 2.268, y: 3.223), CGPoint(x: 3.732, y: 2.577), CGPoint(x: 5.632, y: 6.877)],
        [CGPoint(x: 10.368, y: 6.877), CGPoint(x: 12.268, y: 2.577), CGPoint(x: 13.732, y: 3.223), CGPoint(x: 11.832, y: 7.523)]
    ]

    static func image(_ look: TrayLook) -> NSImage {
        let image = NSImage(size: NSSize(width: size, height: size), flipped: true) { _ in
            guard let context = NSGraphicsContext.current?.cgContext else { return false }
            draw(in: context, look)
            return true
        }
        image.isTemplate = true
        image.accessibilityDescription = "Agents Toolkit"
        return image
    }

    /// The lamp's circle in an icon of `side` points (y down): on the ball it replaces, or as close as the edges let it.
    static func lampCircle(_ look: TrayLook, side: CGFloat) -> CGRect {
        let radius = look.lamp * side
        let unit = side / Marks.robotSize
        return circle(CGPoint(x: max(radius, balls[0].x * unit), y: max(radius, balls[0].y * unit)), radius)
    }

    private static func draw(in context: CGContext, _ look: TrayLook) {
        context.setFillColor(NSColor.black.cgColor)
        context.setStrokeColor(NSColor.black.cgColor)
        context.setLineCap(.round)
        context.setLineJoin(.round)
        context.saveGState()
        context.scaleBy(x: size / Marks.robotSize, y: size / Marks.robotSize)
        drawRobot(in: context, look.face)
        context.restoreGState()
        if look.lamp > 0 {
            let gap = max(1, size / 16) * lampGap
            clear(context) { $0.fillEllipse(in: lampCircle(look, side: size).insetBy(dx: -gap, dy: -gap)) }
        }
        if look.sessions > 0 { drawBadge(in: context, sessions: look.sessions, working: look.working) }
    }

    /// The head with the face cut out of it, then the antennas, in the mark's grid.
    private static func drawRobot(in context: CGContext, _ face: RobotFace) {
        context.addPath(CGPath(roundedRect: head, cornerWidth: headRadius, cornerHeight: headRadius, transform: nil))
        context.fillPath()
        let shape = face.shape
        clear(context) { context in
            for stroke in shape.strokes {
                context.setLineWidth(stroke.width)
                context.move(to: CGPoint(x: stroke.from.x, y: stroke.from.y))
                context.addLine(to: CGPoint(x: stroke.to.x, y: stroke.to.y))
                context.strokePath()
            }
            for eye in shape.eyes { context.fillEllipse(in: circle(CGPoint(x: eye.x, y: eye.y), eye.radius)) }
        }
        for eye in shape.eyes where eye.pupilHalf > 0 {
            let half = eye.pupilHalf
            let pupil = CGRect(x: eye.x + eye.pupilX - half, y: eye.y + eye.pupilY - half, width: half * 2, height: half * 2)
            let corner = half * RobotEye.pupilCorner
            context.addPath(CGPath(roundedRect: pupil, cornerWidth: corner, cornerHeight: corner, transform: nil))
            context.fillPath()
        }
        for stem in stems {
            context.addLines(between: stem)
            context.closePath()
            context.fillPath()
        }
        for ball in balls { context.fillEllipse(in: circle(ball, ballRadius)) }
    }

    private static func drawBadge(in context: CGContext, sessions: Int, working: Int) {
        let diameter = (size * badgeScale).rounded()
        let radius = diameter / 2
        let center = CGPoint(x: size - radius, y: radius)
        let gap = max(1, size / 16)
        clear(context) { $0.fillEllipse(in: circle(center, radius + gap / 2)) }

        let inner = radius - gap / 2
        let glyphs = BadgeGlyphs.strokes(BadgeGlyphs.label(sessions), center: center, diameter: diameter)
        context.setLineWidth(glyphs.width)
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

    private static func clear(_ context: CGContext, _ draw: (CGContext) -> Void) {
        context.setBlendMode(.clear)
        draw(context)
        context.setBlendMode(.normal)
    }

    private static func circle(_ center: CGPoint, _ radius: CGFloat) -> CGRect {
        CGRect(x: center.x - radius, y: center.y - radius, width: radius * 2, height: radius * 2)
    }
}
