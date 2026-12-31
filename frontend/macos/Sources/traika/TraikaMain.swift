import AppKit
import TraikaApp

/// The menu-bar app: no Dock icon, no main window; the delegate sets up the status item and the backend.
@main
@MainActor
enum TraikaMain {
    static func main() {
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory)
        withExtendedLifetime(delegate) { app.run() }
    }
}
