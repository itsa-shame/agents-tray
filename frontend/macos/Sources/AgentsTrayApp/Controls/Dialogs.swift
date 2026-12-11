import AppKit

/// The app's questions: an alert, a confirmation, a choice of buttons, a folder or a file to pick. On screen they are
/// NSAlert and NSOpenPanel; while the test engine drives, each waits for the engine's answer instead (`pending`,
/// `dialog.answer`, `picker.answer`).
@MainActor
final class Dialogs {
    static let shared = Dialogs()

    /// A question the engine answers: its kind (`alert`, `confirm`, `choose`), texts and buttons.
    struct Question {
        let kind: String
        let title: String
        let message: String
        let buttons: [String]
        /// The button that destroys something (drawn as such on screen; never the default one).
        var destructive: String?
    }

    /// Set by the engine: questions and picks go to it.
    var engine: DialogAnswering?

    /// An alert with one button.
    func alert(_ title: String, _ message: String, ok: String = "OK") async {
        _ = await ask(Question(kind: "alert", title: title, message: message, buttons: [ok]))
    }

    /// True when `accept` was chosen; `destructive`: accepting destroys something (Remove, Delete).
    func confirm(_ title: String, _ message: String, accept: String, cancel: String, destructive: Bool = false) async
        -> Bool
    {
        await ask(Question(kind: "confirm", title: title, message: message, buttons: [accept, cancel],
                           destructive: destructive ? accept : nil)) == accept
    }

    /// The chosen button's text; nil when cancelled. `destructive` is one of `buttons`.
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String, destructive: String? = nil)
        async -> String?
    {
        let chosen = await ask(Question(kind: "choose", title: title, message: message, buttons: buttons + [cancel],
                                        destructive: destructive))
        return chosen == cancel ? nil : chosen
    }

    /// A folder, or nil when cancelled.
    func pickFolder(title: String) async -> String? {
        if let engine { return await engine.pickFolder(title: title) }

        let panel = NSOpenPanel()
        panel.canChooseDirectories = true
        panel.canChooseFiles = false
        panel.allowsMultipleSelection = false
        panel.canCreateDirectories = true
        panel.message = title
        NSApp.activate()
        return panel.runModal() == .OK ? panel.url?.path : nil
    }

    /// A file (Add machine's private key), starting in `startIn` with hidden files shown (`~/.ssh`); nil when cancelled.
    func pickFile(title: String, startIn: URL) async -> String? {
        if let engine { return await engine.pickFile(title: title) }

        let panel = NSOpenPanel()
        panel.canChooseDirectories = false
        panel.canChooseFiles = true
        panel.allowsMultipleSelection = false
        panel.showsHiddenFiles = true
        panel.directoryURL = startIn
        panel.message = title
        NSApp.activate()
        return panel.runModal() == .OK ? panel.url?.path : nil
    }

    private func ask(_ question: Question) async -> String {
        if let engine { return await engine.answer(question) }

        let alert = NSAlert()
        alert.messageText = question.title
        alert.informativeText = question.message
        for button in question.buttons {
            let added = alert.addButton(withTitle: button)
            if button == question.destructive { added.hasDestructiveAction = true }
        }
        if question.kind == "confirm" { alert.alertStyle = .warning }
        NSApp.activate()
        let response = alert.runModal().rawValue - NSApplication.ModalResponse.alertFirstButtonReturn.rawValue
        return question.buttons.indices.contains(response) ? question.buttons[response] : question.buttons.last ?? ""
    }
}

/// The engine's side of the dialogs.
@MainActor
protocol DialogAnswering: AnyObject {
    func answer(_ question: Dialogs.Question) async -> String
    func pickFolder(title: String) async -> String?
    /// A file pick comes the folder picker's way (`picker.answer`), marked `kind: file`.
    func pickFile(title: String) async -> String?
}
