import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// A window of its own for the history or the settings: the system's title bar with only the close button, centred on
/// the menu bar's screen; Esc and Cmd+W close it (a menu-bar app has no menu that would). `name` is what the test engine
/// calls it.
@MainActor
final class PanelWindow: NSWindow, NSWindowDelegate {
    let name: String
    /// Which window of its kind this is: its controls carry it, so the controls of one closed before are not its own.
    let instance: String
    var onClose: (() -> Void)?
    /// Whether Esc and Cmd+W may close it now (Add machine keeps its window while a setup runs; its close button still
    /// closes it, and the run goes on in the backend).
    var keysMayClose: () -> Bool = { true }
    /// Whether the close button may close it now (the memory browser asks about an edit first).
    var mayClose: () -> Bool = { true }
    /// The window got the focus.
    var onFocus: (() -> Void)?

    init<Content: View>(name: String, instance: String, title: String, size: NSSize, content: Content) {
        self.name = name
        self.instance = instance
        super.init(contentRect: NSRect(origin: .zero, size: size), styleMask: [.titled, .closable],
                   backing: .buffered, defer: false)
        self.title = title
        contentView = NSHostingView(rootView: content)
        isReleasedWhenClosed = false
        delegate = self
        setContentSize(size)
        // Only the close button, as the panel windows have on every system: their pages scroll inside.
        standardWindowButton(.miniaturizeButton)?.isHidden = true
        standardWindowButton(.zoomButton)?.isHidden = true
        collectionBehavior = [.moveToActiveSpace, .fullScreenAuxiliary]
        setAccessibilityIdentifier(name)
        center()
    }

    func present() {
        if !isVisible { AppEvents.windowOpened(name) }
        NSApp.activate()
        makeKeyAndOrderFront(nil)
        ClientLog.shared.information("panel window: shown, \(name) \(Int(frame.minX)),\(Int(frame.minY)) "
            + "\(Int(frame.width))×\(Int(frame.height)) (AppKit)")
    }

    override func cancelOperation(_ sender: Any?) {
        if keysMayClose() { close() }
    }

    override func performKeyEquivalent(with event: NSEvent) -> Bool {
        if event.modifierFlags.intersection(.deviceIndependentFlagsMask) == .command,
           event.charactersIgnoringModifiers == "w"
        {
            if keysMayClose() { close() }
            return true
        }
        return super.performKeyEquivalent(with: event)
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        mayClose()
    }

    func windowDidBecomeKey(_ notification: Notification) {
        onFocus?()
    }

    func windowWillClose(_ notification: Notification) {
        AppEvents.windowClosed(name)
        onClose?()
    }
}
