import AgentsToolkitPresentation
import AppKit

/// Shows the app's menus (data from CardMenus) as NSMenus at the pointer; while the test engine drives, a menu goes to
/// it instead (a native menu would block the main thread) and its commands become `menu-item:<id>` controls.
@MainActor
final class MenuPresenter: NSObject {
    static let shared = MenuPresenter()

    /// Set by the engine: a menu goes to it, with the window it opened over.
    var handToEngine: ((String, [MenuEntry]) -> Void)?

    func show(_ entries: [MenuEntry], window: String) {
        if let handToEngine {
            handToEngine(window, entries)
            return
        }
        build(entries).popUp(positioning: nil, at: NSEvent.mouseLocation, in: nil)
    }

    func build(_ entries: [MenuEntry]) -> NSMenu {
        let menu = NSMenu()
        menu.autoenablesItems = false
        for entry in entries { menu.addItem(item(entry)) }
        return menu
    }

    private func item(_ entry: MenuEntry) -> NSMenuItem {
        switch entry {
        case .separator:
            return .separator()
        case .submenu(let title, let entries):
            let item = NSMenuItem(title: title, action: nil, keyEquivalent: "")
            item.submenu = build(entries)
            return item
        case .command(let command):
            let item = NSMenuItem(title: command.text, action: #selector(run(_:)), keyEquivalent: "")
            item.target = self
            item.state = command.isChecked ? .on : .off
            item.isEnabled = command.isEnabled
            item.representedObject = CommandBox(command.run)
            if command.isDefault {
                item.attributedTitle = NSAttributedString(
                    string: command.text, attributes: [.font: NSFont.menuFont(ofSize: 0).bold])
            }
            if let id = command.id { item.setAccessibilityIdentifier("menu-item:\(id)") }
            return item
        }
    }

    @objc private func run(_ sender: NSMenuItem) {
        (sender.representedObject as? CommandBox)?.run()
    }
}

/// An entry's work, kept on its NSMenuItem.
private final class CommandBox: NSObject {
    let run: @MainActor () -> Void

    init(_ run: @escaping @MainActor () -> Void) {
        self.run = run
    }
}

extension NSFont {
    var bold: NSFont { NSFontManager.shared.convert(self, toHaveTrait: .boldFontMask) }
}
