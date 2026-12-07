import AppKit

/// The app's questions: an alert, a confirmation, a choice of buttons, a folder to pick. On screen they are NSAlert and
/// NSOpenPanel; while the test engine drives, each waits for the engine's answer instead (`pending`, `dialog.answer`,
/// `picker.answer`).
@MainActor
final class Dialogs {
    static let shared = Dialogs()

    /// A question the engine answers: its kind (`alert`, `confirm`, `choose`), texts and buttons.
    struct Question {
        let kind: String
        let title: String
        let message: String
        let buttons: [String]
    }

    /// Set by the engine: questions and folder picks go to it.
    var engine: DialogAnswering?

    /// An alert with one button.
    func alert(_ title: String, _ message: String, ok: String = "OK") async {
        _ = await ask(Question(kind: "alert", title: title, message: message, buttons: [ok]))
    }

    /// True when `accept` was chosen.
    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool {
        await ask(Question(kind: "confirm", title: title, message: message, buttons: [accept, cancel])) == accept
    }

    /// The chosen button's text; nil when cancelled.
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String? {
        let chosen = await ask(Question(kind: "choose", title: title, message: message, buttons: buttons + [cancel]))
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

    private func ask(_ question: Question) async -> String {
        if let engine { return await engine.answer(question) }

        let alert = NSAlert()
        alert.messageText = question.title
        alert.informativeText = question.message
        for button in question.buttons { alert.addButton(withTitle: button) }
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
}
