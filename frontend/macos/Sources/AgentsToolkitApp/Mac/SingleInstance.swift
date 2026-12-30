import AgentsToolkitProtocol
import Darwin
import Foundation

/// One tray app per user and data folder: the first instance holds an exclusive lock on `<data>/instance/app.lock` and
/// listens on `app.sock` beside it; a later start sends "show" (open the card) or "exit" and ends. The same lock and
/// words as the other clients, so an old and a new app never run together.
final class SingleInstance: @unchecked Sendable {
    enum Message: String, Sendable { case show, exit }

    private let lockDescriptor: Int32
    private let listener: UnixListener?

    private init(lockDescriptor: Int32, listener: UnixListener?) {
        self.lockDescriptor = lockDescriptor
        self.listener = listener
    }

    /// This instance, or nil when another one runs (then `message` was handed to it).
    static func acquire(paths: AppPaths, message: Message,
                        deliver: @escaping @Sendable (Message) -> Void) -> SingleInstance?
    {
        let folder = paths.instanceDir
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        let lockPath = folder.appendingPathComponent("app.lock").path
        let socketPath = folder.appendingPathComponent("app.sock").path
        let descriptor = open(lockPath, O_RDWR | O_CREAT, 0o600)
        guard descriptor >= 0, flock(descriptor, LOCK_EX | LOCK_NB) == 0 else {
            if descriptor >= 0 { close(descriptor) }
            send(message, to: socketPath)
            return nil
        }
        do {
            let listener = try UnixListener(path: socketPath)
            listener.start { line, _, _ in
                if let message = Message(rawValue: line.trimmingCharacters(in: .whitespaces)) { deliver(message) }
            }
            return SingleInstance(lockDescriptor: descriptor, listener: listener)
        } catch {
            ClientLog.shared.error("instance: \(error.localizedDescription)")
            return SingleInstance(lockDescriptor: descriptor, listener: nil)
        }
    }

    func release() {
        listener?.stop()
        flock(lockDescriptor, LOCK_UN)
        close(lockDescriptor)
    }

    private static func send(_ message: Message, to path: String) {
        if UnixListener.send(message.rawValue, to: path) {
            ClientLog.shared.information("instance: handed \(message.rawValue) to the running app")
        } else {
            ClientLog.shared.warning("instance: another app holds the lock but does not answer on \(path)")
        }
    }
}
