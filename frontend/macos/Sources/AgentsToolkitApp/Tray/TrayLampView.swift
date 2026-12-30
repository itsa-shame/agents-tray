import AgentsToolkitPresentation
import AppKit

/// The coloured lamp over the menu-bar icon: a template image has no colour of its own. Orange or yellow while a session
/// waits for the user, green when one has finished; clicks go through to the icon.
final class TrayLampView: NSView {
    var look = TrayLook(sessions: 0) {
        didSet {
            if look.lamp != oldValue.lamp || look.waiting != oldValue.waiting { needsDisplay = true }
        }
    }

    override var isFlipped: Bool { true }

    override func hitTest(_ point: NSPoint) -> NSView? { nil }

    override func draw(_ dirtyRect: NSRect) {
        guard look.lamp > 0 else { return }
        color.setFill()
        NSBezierPath(ovalIn: TrayIcon.lampCircle(look, side: bounds.width)).fill()
    }

    override func viewDidChangeEffectiveAppearance() {
        super.viewDidChangeEffectiveAppearance()
        needsDisplay = true
    }

    /// The Windows client's colours: darker on a light menu bar.
    private var color: NSColor {
        let dark = effectiveAppearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua
        if look.waiting > 0 {
            return dark ? NSColor(srgbRed: 1, green: 0.725, blue: 0, alpha: 1) : NSColor(srgbRed: 0.878, green: 0.478, blue: 0, alpha: 1)
        }
        return dark ? NSColor(srgbRed: 0.424, green: 0.851, blue: 0.494, alpha: 1)
            : NSColor(srgbRed: 0.059, green: 0.541, blue: 0.235, alpha: 1)
    }
}
