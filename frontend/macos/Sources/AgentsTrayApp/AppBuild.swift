import AgentsTrayProtocol
import Foundation

/// What the app was built as: the product version and the build the bundle script wrote into `Info.plist`
/// (`AgentsTrayBuild`: the version and the commit, the same string the bundled backend reports). A build run straight
/// from the package has neither.
public enum AppBuild {
    public static let buildKey = "AgentsTrayBuild"

    public static var version: String {
        Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "dev"
    }

    public static var build: String? {
        Bundle.main.object(forInfoDictionaryKey: buildKey) as? String
    }

    /// The backend to start: the bundle's own, else (a package build) the one beside the installed CLI.
    public static func backendExecutable(paths: AppPaths) -> URL {
        let bundled = Helpers.folder().appendingPathComponent(Helpers.backendName)
        if FileManager.default.isExecutableFile(atPath: bundled.path) { return bundled }
        return paths.binDir.appendingPathComponent(Helpers.backendName)
    }
}
