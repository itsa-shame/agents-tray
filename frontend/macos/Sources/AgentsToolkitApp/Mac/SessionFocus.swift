import AgentsToolkitProtocol
import Foundation

/// Brings a session's terminal tab forward: the process's tty (`ps -o tty=`), then the Terminal tab with that tty, else
/// the iTerm2 session with it (when iTerm2 is installed), through osascript.
enum SessionFocus {
    static let iTermBundle = "/Applications/iTerm.app"

    private static let terminalScript = [
        "on run argv", "set targetTty to item 1 of argv",
        "if application \"Terminal\" is not running then return \"missing\"",
        "tell application \"Terminal\"", "repeat with w in windows", "repeat with t in tabs of w",
        "if tty of t is targetTty then", "set selected of t to true", "set index of w to 1", "activate",
        "return \"ok\"", "end if", "end repeat", "end repeat", "end tell", "return \"missing\"", "end run"
    ]

    private static let iTermScript = [
        "on run argv", "set targetTty to item 1 of argv",
        "if application \"iTerm2\" is not running then return \"missing\"",
        "tell application \"iTerm2\"", "repeat with w in windows", "repeat with t in tabs of w",
        "repeat with s in sessions of t", "if tty of s is targetTty then", "select w", "tell t to select",
        "tell s to select", "activate", "return \"ok\"", "end if", "end repeat", "end repeat", "end repeat",
        "end tell", "return \"missing\"", "end run"
    ]

    /// True when a tab was brought forward.
    static func focus(pid: Int) async -> Bool {
        await Task.detached {
            guard let tty = tty(of: pid) else { return false }
            if run("/usr/bin/osascript", osa(terminalScript, tty)).output == "ok" { return true }
            return FileManager.default.fileExists(atPath: iTermBundle)
                && run("/usr/bin/osascript", osa(iTermScript, tty)).output == "ok"
        }.value
    }

    static func tty(of pid: Int) -> String? {
        let result = run("/bin/ps", ["-o", "tty=", "-p", String(pid)])
        let name = result.output
        guard result.status == 0, !name.isEmpty, !name.contains("?"),
              name.allSatisfy({ $0.isASCII && ($0.isLetter || $0.isNumber || $0 == "/") })
        else { return nil }
        return name.hasPrefix("/dev/") ? name : "/dev/" + name
    }

    private static func osa(_ script: [String], _ argument: String) -> [String] {
        script.flatMap { ["-e", $0] } + [argument]
    }

    /// A helper command run to the end: its exit status and trimmed output.
    static func run(_ path: String, _ arguments: [String]) -> (status: Int32, output: String) {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: path)
        process.arguments = arguments
        let output = Pipe()
        process.standardOutput = output
        process.standardError = FileHandle.nullDevice
        do {
            try process.run()
        } catch {
            ClientLog.shared.error("focus: \(path) did not start: \(error.localizedDescription)")
            return (-1, "")
        }
        let data = output.fileHandleForReading.readDataToEndOfFile()
        process.waitUntilExit()
        return (process.terminationStatus, String(decoding: data, as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines))
    }
}
