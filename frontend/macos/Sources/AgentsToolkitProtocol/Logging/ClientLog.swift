import Foundation
import os

/// The client's log: the unified log (Console.app, `log stream`) and, once `open(folder:)` named it, the file the other
/// parts of the app write beside (`<data>/logs/app-yyyyMMdd.log`, the C# app's line format), so one folder tells
/// what the client and the backend did.
public final class ClientLog: @unchecked Sendable {
    public static let shared = ClientLog()

    public enum Level: String, Sendable {
        case debug = "DBG"
        case information = "INF"
        case warning = "WRN"
        case error = "ERR"
    }

    private let system = Logger(subsystem: "agents-toolkit", category: "app")
    private let queue = DispatchQueue(label: "agents-toolkit.log")
    private var folder: URL?
    private let stamp: DateFormatter = {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyy-MM-dd HH:mm:ss.SSS xxx"
        return formatter
    }()

    private let day: DateFormatter = {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyyMMdd"
        return formatter
    }()

    /// Starts writing to the log folder too (made when missing).
    public func open(folder: URL) {
        queue.sync {
            try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            self.folder = folder
        }
    }

    public func information(_ message: String, source: String = "AgentsToolkit") {
        write(.information, message, source: source)
    }

    public func warning(_ message: String, source: String = "AgentsToolkit") {
        write(.warning, message, source: source)
    }

    public func error(_ message: String, source: String = "AgentsToolkit") {
        write(.error, message, source: source)
    }

    public func debug(_ message: String, source: String = "AgentsToolkit") {
        write(.debug, message, source: source)
    }

    private func write(_ level: Level, _ message: String, source: String) {
        switch level {
        case .debug: system.debug("\(source, privacy: .public): \(message, privacy: .public)")
        case .information: system.info("\(source, privacy: .public): \(message, privacy: .public)")
        case .warning: system.warning("\(source, privacy: .public): \(message, privacy: .public)")
        case .error: system.error("\(source, privacy: .public): \(message, privacy: .public)")
        }

        let now = Date()
        queue.async { [self] in
            guard let folder else { return }

            let line = "\(stamp.string(from: now)) \(level.rawValue) \(source): \(message)\n"
            let file = folder.appendingPathComponent("app-\(day.string(from: now)).log")
            append(Data(line.utf8), to: file)
        }
    }

    private func append(_ data: Data, to file: URL) {
        if let handle = try? FileHandle(forWritingTo: file) {
            defer { try? handle.close() }
            _ = try? handle.seekToEnd()
            try? handle.write(contentsOf: data)
        } else {
            try? data.write(to: file)
        }
    }
}
