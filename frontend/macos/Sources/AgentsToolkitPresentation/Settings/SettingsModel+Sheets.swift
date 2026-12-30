import Foundation

/// The sheet over the settings window (docs/settings-sheets/PLAN.md): one at a time; a page, or a page's own model
/// (Memory, Machines, Folder sync), opens it, and it goes when it closes itself or the settings close.
extension SettingsModel {
    public var hasSheet: Bool { sheet != nil }

    /// Opens a sheet over the window; one already open closes first, as Cancel would close it.
    public func openSheet(_ next: any SettingsSheet) {
        sheet?.close()
        next.onClose = { [weak self, weak next] in
            guard let self, let next, self.sheet === next else { return }
            self.sheet = nil
        }
        sheet = next
    }

    /// The settings closed under an open sheet (or Esc reached the window): it goes as Cancel would close it.
    public func closeSheet() {
        sheet?.close()
    }
}
