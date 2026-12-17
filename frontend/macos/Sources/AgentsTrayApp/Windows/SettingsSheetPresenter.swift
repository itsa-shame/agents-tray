import AgentsTrayPresentation
import AgentsTrayProtocol
import AppKit
import SwiftUI

/// Shows the settings' sheet (SettingsModel.sheet) as a sheet of the settings window (docs/settings-sheets/PLAN.md,
/// decision 1): it begins when a page opens one and ends the moment the model drops it. AppKit's own `beginSheet` /
/// `endSheet` are used rather than SwiftUI's `.sheet`, whose window stayed up after its binding turned false; here the
/// end is explicit, and the sheet's view goes with its window, so its controls leave the test engine at once.
@MainActor
final class SettingsSheetPresenter {
    private let settings: SettingsModel
    private weak var parent: PanelWindow?
    private var window: SheetWindow?
    private var shown: (any SettingsSheet)?

    init(settings: SettingsModel) {
        self.settings = settings
        watch()
    }

    /// The settings window opened: a sheet the model holds shows on it.
    func attach(_ parent: PanelWindow) {
        self.parent = parent
        update()
    }

    /// The settings window is closing: its sheet goes first.
    func detach() {
        end()
        parent = nil
    }

    /// Follows `settings.sheet`: each change shows the new sheet, or ends the one shown.
    private func watch() {
        withObservationTracking {
            _ = settings.sheet
        } onChange: { [weak self] in
            Task { @MainActor in
                self?.update()
                self?.watch()
            }
        }
    }

    private func update() {
        let next = settings.sheet
        guard next !== shown || (next != nil && window == nil) else { return }
        end()
        guard let next, let parent else { return }
        let content = SheetFrame(sheet: next, model: settings).controlWindow("settings", instance: parent.instance)
        let sheetWindow = SheetWindow(content: content, size: NSSize(width: SheetFrame.width, height: SheetFrame.height))
        sheetWindow.onCancel = { [weak next] in next?.close() }
        shown = next
        window = sheetWindow
        parent.beginSheet(sheetWindow)
        ClientLog.shared.information("settings: sheet \(next.id) shown")
    }

    private func end() {
        let ending = shown
        shown = nil
        guard let window else { return }
        self.window = nil
        parent?.endSheet(window)
        window.orderOut(nil)
        window.contentView = nil
        ClientLog.shared.information("settings: sheet \(ending?.id ?? "?") ended")
    }
}

/// The window a settings sheet is drawn in: Esc closes the sheet as Cancel does.
@MainActor
final class SheetWindow: NSWindow {
    var onCancel: (() -> Void)?

    init(content: some View, size: NSSize) {
        super.init(contentRect: NSRect(origin: .zero, size: size), styleMask: [.titled], backing: .buffered,
                   defer: false)
        contentView = NSHostingView(rootView: content)
        isReleasedWhenClosed = false
        setContentSize(size)
    }

    override func cancelOperation(_ sender: Any?) {
        onCancel?()
    }
}
