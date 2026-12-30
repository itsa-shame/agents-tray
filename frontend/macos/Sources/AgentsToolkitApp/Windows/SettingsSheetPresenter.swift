import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// Shows the settings' sheet (SettingsModel.sheet) as a sheet of the settings window (docs/settings-sheets/PLAN.md,
/// decision 1): it begins when a page opens one and ends the moment the model drops it. AppKit's own `beginSheet` /
/// `endSheet` are used rather than SwiftUI's `.sheet`, whose window stayed up after its binding turned false; here the
/// end is explicit, and the sheet's view goes with its window, so its controls leave the test engine at once. Its edges
/// make it bigger, up to the settings window; each sheet comes back at the size it was left at until the app quits.
@MainActor
final class SettingsSheetPresenter {
    private static let opening = NSSize(width: SheetFrame.width, height: SheetFrame.height)

    private let settings: SettingsModel
    private weak var parent: PanelWindow?
    private var window: SheetWindow?
    private var shown: (any SettingsSheet)?
    /// The size each sheet was left at, by its id.
    private var sizes: [String: NSSize] = [:]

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
        let room = parent.contentLayoutRect.size
        let largest = NSSize(width: max(Self.opening.width, room.width), height: max(Self.opening.height, room.height))
        let left = sizes[next.id] ?? Self.opening
        let size = NSSize(width: min(left.width, largest.width), height: min(left.height, largest.height))
        let sheetWindow = SheetWindow(content: content, size: size, least: Self.opening, largest: largest)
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
        if let ending { sizes[ending.id] = window.contentLayoutRect.size }
        parent?.endSheet(window)
        window.orderOut(nil)
        window.contentView = nil
        ClientLog.shared.information("settings: sheet \(ending?.id ?? "?") ended")
    }
}

/// The window a settings sheet is drawn in: Esc closes the sheet as Cancel does; its edges resize it between `least`
/// and `largest`.
@MainActor
final class SheetWindow: NSWindow {
    var onCancel: (() -> Void)?

    init(content: some View, size: NSSize, least: NSSize, largest: NSSize) {
        super.init(contentRect: NSRect(origin: .zero, size: size), styleMask: [.titled, .resizable],
                   backing: .buffered, defer: false)
        contentView = NSHostingView(rootView: content)
        isReleasedWhenClosed = false
        contentMinSize = least
        contentMaxSize = largest
        setContentSize(size)
    }

    override func cancelOperation(_ sender: Any?) {
        onCancel?()
    }
}
