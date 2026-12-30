import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// A launch method's icon: the app's own (a bundle's from the workspace, an image file such as a JetBrains IDE's SVG),
/// its kind's symbol when there is none. Icons are read once per path and kept.
struct AppIconView: View {
    let app: LaunchApp
    var size: CGFloat = 16

    var body: some View {
        if let image = AppIcons.image(for: app) {
            Image(nsImage: image).resizable().interpolation(.high).frame(width: size, height: size)
        } else {
            Image(systemName: AppIcons.symbol(app.kind)).resizable().scaledToFit()
                .foregroundStyle(.secondary).frame(width: size, height: size)
        }
    }
}

/// The apps' icons, by the file a client reads them from: an app bundle's own icon first (the workspace draws it at any
/// size; a JetBrains IDE's SVG beside it is the same picture), else `LaunchApp.icon`, else its path.
@MainActor
enum AppIcons {
    private static var cache: [String: NSImage?] = [:]

    static func image(for app: LaunchApp) -> NSImage? {
        let path = app.path.hasSuffix(".app") ? app.path : app.icon ?? app.path
        if let cached = cache[path] { return cached }

        let image = read(path)
        cache[path] = image
        return image
    }

    static func symbol(_ kind: LaunchAppKind) -> String {
        switch kind {
        case .vsCode: "chevron.left.forwardslash.chevron.right"
        case .jetBrains: "square.bottomhalf.filled"
        case .neovim: "chevron.left.forwardslash.chevron.right"
        case .terminal: "terminal"
        }
    }

    private static func read(_ path: String) -> NSImage? {
        guard path.hasPrefix("/"), FileManager.default.fileExists(atPath: path) else { return nil }
        if path.hasSuffix(".app") || path.hasSuffix(".app/") { return NSWorkspace.shared.icon(forFile: path) }
        if let image = NSImage(contentsOfFile: path), image.isValid { return image }
        return NSWorkspace.shared.icon(forFile: path)
    }
}
