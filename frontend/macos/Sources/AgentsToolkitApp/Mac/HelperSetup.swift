import AgentsToolkitProtocol
import Foundation

/// What the app installs outside its bundle, at every start, in the background: the CLI the bundle carries
/// (`Contents/Helpers/agents-toolkit-cli`) goes to `<data>/bin`, a path terminals and the agents' settings can keep naming
/// when the app is moved or replaced. When that copy was missing or older (the first start, an update), Claude Code's
/// status line, and the Antigravity CLI's when it is there, point at it (`agents-toolkit-cli install-statusline`: someone
/// else's status line stays). A build without the helper inside keeps what is installed.
enum HelperSetup {
    static func start(paths: AppPaths) {
        Task.detached { run(paths: paths) }
    }

    private static func run(paths: AppPaths) {
        let bundled = Helpers.folder().appendingPathComponent(Helpers.cliName)
        let installed = paths.installedCli
        guard FileManager.default.fileExists(atPath: bundled.path) else {
            ClientLog.shared.information("helper: the bundle has none; \(installed.path) "
                + (FileManager.default.fileExists(atPath: installed.path) ? "stays" : "is missing"))
            return
        }
        do {
            guard try refresh(bundled, installed) else { return }
            ClientLog.shared.information("helper: installed \(installed.path)")
        } catch {
            ClientLog.shared.error("helper: could not install \(installed.path): \(error.localizedDescription)")
            return
        }
        statusLine(installed, agent: "claude")
        let home = ProcessInfo.processInfo.environment["HOME"] ?? NSHomeDirectory()
        if FileManager.default.fileExists(atPath: (home as NSString).appendingPathComponent(".gemini/antigravity-cli")) {
            statusLine(installed, agent: "antigravity")
        }
    }

    /// Copies the helper unless the installed one is the same (size and time); true when it copied. The copy is written
    /// beside the target and renamed over it, so agents running the old file keep it.
    static func refresh(_ source: URL, _ target: URL) throws -> Bool {
        let files = FileManager.default
        let bundled = try files.attributesOfItem(atPath: source.path)
        if let installed = try? files.attributesOfItem(atPath: target.path),
           (installed[.size] as? Int) == (bundled[.size] as? Int),
           (installed[.modificationDate] as? Date) == (bundled[.modificationDate] as? Date)
        {
            return false
        }
        try files.createDirectory(at: target.deletingLastPathComponent(), withIntermediateDirectories: true)
        let temporary = target.deletingLastPathComponent().appendingPathComponent(".\(target.lastPathComponent).\(UUID().uuidString)")
        defer { try? files.removeItem(at: temporary) }
        try files.copyItem(at: source, to: temporary)
        try files.setAttributes([.posixPermissions: 0o755, .modificationDate: bundled[.modificationDate] ?? Date()],
                                ofItemAtPath: temporary.path)
        _ = try files.replaceItemAt(target, withItemAt: temporary)
        return true
    }

    private static func statusLine(_ cli: URL, agent: String) {
        let result = SessionFocus.run(cli.path, ["install-statusline", "--agent", agent])
        ClientLog.shared.information("helper: \(agent) status line: exit \(result.status) \(result.output)")
    }
}
