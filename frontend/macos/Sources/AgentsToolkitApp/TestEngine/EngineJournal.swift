#if AGENTS_TOOLKIT_TEST_ENGINE
import Foundation

/// The engine's journal: `ui-actions.jsonl` in the artifacts folder, one object per line (seq, time, origin, kind,
/// action, window, target, elementType, args, before, after), each entry also sent to the connected clients as a
/// `journal` notification.
@MainActor
final class EngineJournal {
    let filePath: String
    private var seq = 0
    private var subscribers: [UUID: @Sendable (String) -> Void] = [:]
    private let handle: FileHandle?
    private let stamp: ISO8601DateFormatter = {
        let formatter = ISO8601DateFormatter()
        formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        return formatter
    }()

    init(artifactsDir: String) {
        try? FileManager.default.createDirectory(atPath: artifactsDir, withIntermediateDirectories: true)
        filePath = (artifactsDir as NSString).appendingPathComponent("ui-actions.jsonl")
        if !FileManager.default.fileExists(atPath: filePath) { FileManager.default.createFile(atPath: filePath, contents: nil) }
        handle = FileHandle(forWritingAtPath: filePath)
        _ = try? handle?.seekToEnd()
    }

    func subscribe(_ id: UUID, _ send: @escaping @Sendable (String) -> Void) {
        subscribers[id] = send
    }

    func unsubscribe(_ id: UUID) {
        subscribers.removeValue(forKey: id)
    }

    /// Appends an entry; its JSON (with seq and time) is returned.
    @discardableResult
    func append(origin: String, kind: String, action: String? = nil, window: String? = nil, target: String? = nil,
                elementType: String? = nil, args: [String: Any]? = nil, before: [String: Any]? = nil,
                after: [String: Any]? = nil) -> [String: Any]
    {
        seq += 1
        var entry: [String: Any] = ["seq": seq, "time": stamp.string(from: Date()), "origin": origin, "kind": kind]
        entry["action"] = action
        entry["window"] = window
        entry["target"] = target
        entry["elementType"] = elementType
        entry["args"] = args
        entry["before"] = before
        entry["after"] = after
        if let data = try? JSONSerialization.data(withJSONObject: entry, options: [.sortedKeys]),
           let line = String(data: data, encoding: .utf8)
        {
            try? handle?.write(contentsOf: Data((line + "\n").utf8))
            let notification = "{\"jsonrpc\":\"2.0\",\"method\":\"journal\",\"params\":\(line)}"
            for send in subscribers.values { send(notification) }
        }
        return entry
    }
}
#endif
