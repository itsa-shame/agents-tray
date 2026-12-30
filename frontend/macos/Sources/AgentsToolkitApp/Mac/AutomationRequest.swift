import AgentsToolkitProtocol
import ApplicationServices
import Foundation

/// `--request-automation [--answers <file>]`, which the installer starts through `open` right after an install: macOS
/// asks now whether the app may control Terminal (and iTerm2, when installed), instead of at the first "New agent" or
/// "Go to window". Each answer goes to the log and, with `--answers`, as a line into that file; then the app quits.
/// The question is asked with AEDeterminePermissionToAutomateTarget, attributed to the app itself; it needs the target
/// running, so a terminal that is not running is reported, not started.
enum AutomationRequest {
    static let switchName = "--request-automation"
    private static let askTimeout: TimeInterval = 120
    private static let whereToChange = "System Settings > Privacy & Security > Automation > Agents Toolkit"

    static func run(answersFile: String?) async {
        var targets = [("Terminal", "com.apple.Terminal")]
        if FileManager.default.fileExists(atPath: SessionFocus.iTermBundle) { targets.append(("iTerm2", "com.googlecode.iterm2")) }
        for (name, bundleId) in targets {
            let (status, asked) = await ask(bundleId)
            let permission = word(status)
            ClientLog.shared.information("automation: \(name) (\(bundleId)): \(permission)\(asked ? ", asked" : ""), OSStatus \(status)")
            if let answersFile { append("\(name): \(report(status, asked: asked))\n", to: answersFile) }
        }
    }

    /// The permission now, and when undecided, the question asked (up to two minutes).
    private static func ask(_ bundleId: String) async -> (OSStatus, Bool) {
        let now = determine(bundleId, askUserIfNeeded: false)
        guard now == OSStatus(errAEEventWouldRequireUserConsent) else { return (now, false) }
        let asked = await withTaskGroup(of: OSStatus?.self) { group in
            group.addTask { await Task.detached { determine(bundleId, askUserIfNeeded: true) }.value }
            group.addTask {
                try? await Task.sleep(for: .seconds(askTimeout))
                return nil
            }
            let first = await group.next() ?? nil
            group.cancelAll()
            return first ?? OSStatus(errAETimeout)
        }
        return (asked, true)
    }

    private static func determine(_ bundleId: String, askUserIfNeeded: Bool) -> OSStatus {
        var target = AEAddressDesc()
        let bytes = Array(bundleId.utf8)
        let created = AECreateDesc(DescType(typeApplicationBundleID), bytes, bytes.count, &target)
        guard created == noErr else { return OSStatus(created) }
        defer { AEDisposeDesc(&target) }
        return AEDeterminePermissionToAutomateTarget(&target, AEEventClass(typeWildCard), AEEventID(typeWildCard),
                                                     askUserIfNeeded)
    }

    private static func word(_ status: OSStatus) -> String {
        switch Int(status) {
        case Int(noErr): "granted"
        case Int(errAEEventNotPermitted): "denied"
        case Int(errAEEventWouldRequireUserConsent): "not determined"
        case Int(procNotFound): "not running"
        case Int(errAETimeout): "no answer"
        default: "failed"
        }
    }

    private static func report(_ status: OSStatus, asked: Bool) -> String {
        switch Int(status) {
        case Int(noErr): asked ? "allowed" : "already allowed"
        case Int(errAEEventNotPermitted): "not allowed; to allow it later: \(whereToChange)"
        case Int(procNotFound): "not running, so not asked; macOS asks the first time the app uses it"
        case Int(errAETimeout): "no answer in time; macOS asks again the first time the app uses it"
        case Int(errAEEventWouldRequireUserConsent): "not decided; macOS asks the first time the app uses it"
        default: "could not ask (see app.log); macOS asks the first time the app uses it"
        }
    }

    private static func append(_ line: String, to file: String) {
        let url = URL(fileURLWithPath: file)
        if let handle = try? FileHandle(forWritingTo: url) {
            defer { try? handle.close() }
            _ = try? handle.seekToEnd()
            try? handle.write(contentsOf: Data(line.utf8))
        } else {
            try? Data(line.utf8).write(to: url)
        }
    }
}
