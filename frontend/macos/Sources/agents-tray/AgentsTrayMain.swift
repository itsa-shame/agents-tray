import AgentsTrayApp
import AppKit

/// The menu-bar app: no Dock icon, no main window; the delegate sets up the status item and the backend.
@main
@MainActor
enum AgentsTrayMain {
    static func main() {
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory)
        withExtendedLifetime(delegate) { app.run() }
    }
}
