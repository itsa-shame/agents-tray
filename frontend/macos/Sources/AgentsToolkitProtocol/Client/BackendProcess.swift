import Foundation

/// Starts the backend: its own process, in its own folder, its exit logged. The process objects are kept until their
/// processes end, so each one is reaped.
enum BackendProcess {
    private static let running = RunningProcesses()

    static func start(_ executable: URL, arguments: [String]) throws {
        guard FileManager.default.isExecutableFile(atPath: executable.path) else {
            throw BackendError(.unavailable, "The backend is missing: \(executable.path)")
        }

        let process = Process()
        process.executableURL = executable
        process.arguments = arguments
        process.currentDirectoryURL = executable.deletingLastPathComponent()
        process.standardInput = FileHandle.nullDevice
        process.standardOutput = FileHandle.nullDevice
        process.standardError = FileHandle.nullDevice
        process.terminationHandler = { ended in
            ClientLog.shared.information("backend: pid \(ended.processIdentifier) exited with \(ended.terminationStatus)")
            running.remove(ended)
        }
        running.add(process)
        do {
            try process.run()
        } catch {
            running.remove(process)
            throw BackendError(.unavailable, "The backend did not start: \(error.localizedDescription)")
        }
        ClientLog.shared.information("backend: started \(executable.path) (pid \(process.processIdentifier))")
    }
}

private final class RunningProcesses: @unchecked Sendable {
    private let lock = NSLock()
    private var processes: [ObjectIdentifier: Process] = [:]

    func add(_ process: Process) {
        lock.withLock { processes[ObjectIdentifier(process)] = process }
    }

    func remove(_ process: Process) {
        _ = lock.withLock { processes.removeValue(forKey: ObjectIdentifier(process)) }
    }
}
