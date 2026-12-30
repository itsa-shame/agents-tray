import AgentsToolkitProtocol
import Foundation

/// The app's switches: `--show` (open the card; to a running app: open its card), `--exit` (tell a running app to
/// quit), `--request-automation [--answers <file>]` (ask macOS for the Terminal permissions, then quit), `--demo` (a
/// made-up backend of its own in a temporary folder) and `--screenshots <folder>` (the windows drawn into PNG files over
/// made-up data, then quit). The test engine's switches are read by the engine.
struct StartOptions: Sendable {
    let show: Bool
    let exit: Bool
    let requestAutomation: Bool
    let answersFile: String?
    let demo: Bool
    let screenshots: URL?

    static func parse(_ arguments: [String] = CommandLine.arguments) -> StartOptions {
        func value(after name: String) -> String? {
            arguments.firstIndex(of: name).flatMap { $0 + 1 < arguments.count ? arguments[$0 + 1] : nil }
        }
        let screenshots = value(after: "--screenshots").map { URL(fileURLWithPath: $0, isDirectory: true) }
        let answers = value(after: "--answers").flatMap { $0.hasPrefix("/") ? $0 : nil }
        return StartOptions(show: arguments.contains("--show"), exit: arguments.contains("--exit"),
                            requestAutomation: arguments.contains(AutomationRequest.switchName), answersFile: answers,
                            demo: screenshots != nil || arguments.contains("--demo"), screenshots: screenshots)
    }

    /// Where the client finds or starts its backend.
    func backendOptions(paths: AppPaths) -> BackendClientOptions {
        let executable = AppBuild.backendExecutable(paths: paths)
        let cli = paths.installedCli.path
        guard demo else {
            return BackendClientOptions(backendDir: paths.backendDir, clientName: "agents-toolkit (macOS)",
                                        executable: executable, arguments: ["--cli", cli], build: AppBuild.build)
        }

        let folder = FileManager.default.temporaryDirectory
            .appendingPathComponent("AgentsToolkit-demo-\(ProcessInfo.processInfo.processIdentifier)", isDirectory: true)
        return BackendClientOptions(backendDir: folder, clientName: "agents-toolkit (macOS) --demo", executable: executable,
                                    arguments: ["--demo", "--instance", folder.path, "--cli", cli], build: AppBuild.build)
    }
}
