import Foundation

/// What the app's windows did, for the test engine's journal (`shell` card-shown / card-hidden, `window` opened /
/// closed). Nothing listens without the engine.
@MainActor
enum AppEvents {
    static var note: ((_ kind: String, _ action: String, _ window: String?) -> Void)?

    static func cardShown() { note?("shell", "card-shown", "card") }
    static func cardHidden() { note?("shell", "card-hidden", "card") }
    static func windowOpened(_ name: String) { note?("window", "opened", name) }

    static func windowClosed(_ name: String) {
        ControlRegistry.shared.removeAll(window: name)
        note?("window", "closed", name)
    }
}
