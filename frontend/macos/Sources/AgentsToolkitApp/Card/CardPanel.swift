import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// The card's window: a borderless panel under the menu-bar icon, over full-screen apps and on the active Space, left
/// alone by Mission Control; it takes the keyboard (Esc closes it) and goes away when another app or window is clicked.
@MainActor
final class CardPanel: NSPanel {
    /// After the panel closed by itself (Esc, a click elsewhere): a click on the icon that closed it must not reopen it.
    private(set) var closedAt = Date.distantPast

    private let host: NSHostingView<CardView>

    init(model: CardModel) {
        host = NSHostingView(rootView: CardView(model: model))
        super.init(contentRect: NSRect(x: 0, y: 0, width: CardStyle.width, height: 400),
                   styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: true)
        isFloatingPanel = true
        level = .popUpMenu
        collectionBehavior = [.moveToActiveSpace, .stationary, .fullScreenAuxiliary, .ignoresCycle]
        hasShadow = true
        isOpaque = false
        backgroundColor = .clear
        isReleasedWhenClosed = false
        hidesOnDeactivate = false
        animationBehavior = .utilityWindow
        setAccessibilityIdentifier("Card")
        contentView = Self.frame(around: host)
    }

    override var canBecomeKey: Bool { true }

    /// Shows the card with its top under `anchor` (the icon's frame on screen), within `screen`'s visible area.
    func show(under anchor: NSRect, on screen: NSScreen?) {
        fit(under: anchor, on: screen)
        NSApp.activate()
        makeKeyAndOrderFront(nil)
        orderFrontRegardless()
        ClientLog.shared.information("card: shown at \(Int(frame.minX)),\(Int(frame.maxY)) (AppKit, top left) "
            + "\(Int(frame.width))×\(Int(frame.height)), visible \(isVisible ? "True" : "False")")
        AppEvents.cardShown()
    }

    /// Sizes the card to its content again, its top kept under the icon.
    func fit(under anchor: NSRect, on screen: NSScreen?) {
        host.layoutSubtreeIfNeeded()
        let visible = (screen ?? NSScreen.main)?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        let height = min(host.fittingSize.height, visible.height - 8)
        let left = min(max(anchor.midX - CardStyle.width / 2, visible.minX + 4), visible.maxX - CardStyle.width - 4)
        let top = min(anchor.minY - 4, visible.maxY)
        setFrame(NSRect(x: left, y: top - height, width: CardStyle.width, height: height), display: true)
    }

    func hide() {
        guard isVisible else { return }
        closedAt = Date()
        orderOut(nil)
        AppEvents.cardHidden()
    }

    override func cancelOperation(_ sender: Any?) {
        hide()
    }

    override func resignKey() {
        super.resignKey()
        hide()
    }

    /// The card's surface: the menus' material with rounded corners, the content on it.
    private static func frame(around host: NSView) -> NSView {
        let surface = NSVisualEffectView()
        surface.material = .popover
        surface.blendingMode = .behindWindow
        surface.state = .active
        surface.wantsLayer = true
        surface.layer?.cornerRadius = 10
        surface.layer?.masksToBounds = true
        host.translatesAutoresizingMaskIntoConstraints = false
        surface.addSubview(host)
        NSLayoutConstraint.activate([
            host.leadingAnchor.constraint(equalTo: surface.leadingAnchor),
            host.trailingAnchor.constraint(equalTo: surface.trailingAnchor),
            host.topAnchor.constraint(equalTo: surface.topAnchor),
            host.bottomAnchor.constraint(equalTo: surface.bottomAnchor)
        ])
        return surface
    }
}
