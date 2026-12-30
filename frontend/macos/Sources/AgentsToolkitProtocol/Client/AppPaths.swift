import Foundation

/// The app's data folder on macOS and what lives in it, as the backend and the CLI name them (C#'s AppPaths):
/// `~/Library/Application Support/AgentsToolkit`, with the home read from `HOME` first, as .NET reads it, so a test run
/// that moves the home moves every part of the app together.
public struct AppPaths: Sendable, Hashable {
    public static let folderName = "AgentsToolkit"
    /// The folder's name until 0.13.0, when the app was Agents Tray.
    public static let oldFolderName = "AgentsTray"

    public let dataDir: URL

    public init(dataDir: URL) {
        self.dataDir = dataDir
    }

    public init(home: URL) {
        // A folder an older version made is used further (C#'s AppPaths.In says why).
        let place = home.appendingPathComponent("Library/Application Support", isDirectory: true)
        let folder = place.appendingPathComponent(Self.folderName, isDirectory: true)
        let old = place.appendingPathComponent(Self.oldFolderName, isDirectory: true)
        let files = FileManager.default
        dataDir = !files.fileExists(atPath: folder.path) && files.fileExists(atPath: old.path) ? old : folder
    }

    /// The data folder of the user running the app.
    public static func current(environment: [String: String] = ProcessInfo.processInfo.environment) -> AppPaths {
        let home = environment["HOME"].flatMap { $0.isEmpty ? nil : $0 } ?? NSHomeDirectory()
        return AppPaths(home: URL(fileURLWithPath: home, isDirectory: true))
    }

    /// The backend's lock and socket.
    public var backendDir: URL { dataDir.appendingPathComponent(BackendProtocol.instanceFolder, isDirectory: true) }

    public var backendSocket: URL { backendDir.appendingPathComponent(BackendProtocol.socketName) }

    /// Where the app installs the CLI it carries, at a path that outlives app updates.
    public var binDir: URL { dataDir.appendingPathComponent("bin", isDirectory: true) }

    public var installedCli: URL { binDir.appendingPathComponent(Helpers.cliName) }

    public var logDir: URL { dataDir.appendingPathComponent("logs", isDirectory: true) }

    /// The tray app's own single-instance channel (`--show`, `--exit`).
    public var instanceDir: URL { dataDir.appendingPathComponent("instance", isDirectory: true) }
}

/// The programs the app bundle carries in `Contents/Helpers`.
public enum Helpers {
    public static let cliName = "agents-toolkit-cli"
    public static let backendName = "agents-toolkit-backend"

    /// The bundle's helpers folder.
    public static func folder(in bundle: Bundle = .main) -> URL {
        bundle.bundleURL.appendingPathComponent("Contents/Helpers", isDirectory: true)
    }
}
