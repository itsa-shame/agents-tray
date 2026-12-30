import Darwin
import Foundation

/// A connected Unix domain socket: whole writes from any task, its lines read on a thread of its own. The reader owns
/// the descriptor: it closes it when the peer goes or `close()` shuts the socket down.
final class UnixSocket: @unchecked Sendable {
    private let lock = NSLock()
    private var descriptor: Int32
    private var isClosed = false

    private init(descriptor: Int32) {
        self.descriptor = descriptor
    }

    /// The socket at `path`, or nil when no one listens there (no file, or the file of a process that ended).
    static func connect(path: String) throws -> UnixSocket? {
        guard FileManager.default.fileExists(atPath: path) else { return nil }

        let descriptor = socket(AF_UNIX, SOCK_STREAM, 0)
        guard descriptor >= 0 else { throw posixError("socket") }

        var noSigpipe: Int32 = 1
        setsockopt(descriptor, SOL_SOCKET, SO_NOSIGPIPE, &noSigpipe, socklen_t(MemoryLayout<Int32>.size))

        var address = sockaddr_un()
        let bytes = Array(path.utf8)
        guard bytes.count < MemoryLayout.size(ofValue: address.sun_path) else {
            Darwin.close(descriptor)
            throw BackendError(.unavailable, "The socket path is too long: \(path)")
        }
        address.sun_family = sa_family_t(AF_UNIX)
        address.sun_len = UInt8(MemoryLayout<sockaddr_un>.size)
        withUnsafeMutableBytes(of: &address.sun_path) { raw in
            raw.copyBytes(from: bytes)
            raw[bytes.count] = 0
        }

        let result = withUnsafePointer(to: &address) { pointer in
            pointer.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                Darwin.connect(descriptor, $0, socklen_t(MemoryLayout<sockaddr_un>.size))
            }
        }
        guard result == 0 else {
            let code = errno
            Darwin.close(descriptor)
            if code == ECONNREFUSED || code == ENOENT { return nil }
            throw posixError("connect", code)
        }
        return UnixSocket(descriptor: descriptor)
    }

    func write(_ data: Data) throws {
        lock.lock()
        defer { lock.unlock() }
        guard !isClosed else { throw BackendError.gone }

        try data.withUnsafeBytes { raw in
            var offset = 0
            while offset < raw.count {
                let written = Darwin.write(descriptor, raw.baseAddress! + offset, raw.count - offset)
                if written < 0 {
                    if errno == EINTR { continue }
                    throw BackendError.gone
                }
                offset += written
            }
        }
    }

    /// The lines as they come, without their line ends; the stream finishes when the peer closes or `close()` is called.
    func lines() -> AsyncStream<Data> {
        AsyncStream { continuation in
            let thread = Thread { [self] in
                readLoop { continuation.yield($0) }
                finishReading()
                continuation.finish()
            }
            thread.name = "agents-toolkit.backend-socket"
            thread.start()
        }
    }

    /// Ends the connection: the reader wakes up, finishes its stream and closes the descriptor.
    func close() {
        lock.lock()
        defer { lock.unlock() }
        guard !isClosed else { return }
        shutdown(descriptor, SHUT_RDWR)
    }

    private func readLoop(_ yield: (Data) -> Void) {
        var pending = Data()
        var chunk = [UInt8](repeating: 0, count: 64 * 1024)
        while true {
            let count = chunk.withUnsafeMutableBytes { Darwin.read(descriptor, $0.baseAddress, $0.count) }
            if count < 0, errno == EINTR { continue }
            if count <= 0 { return }

            pending.append(contentsOf: chunk[0..<count])
            while let end = pending.firstIndex(of: 0x0A) {
                let line = pending[pending.startIndex..<end]
                if !line.isEmpty { yield(Data(line)) }
                pending = Data(pending[pending.index(after: end)...])
            }
        }
    }

    private func finishReading() {
        lock.lock()
        defer { lock.unlock() }
        isClosed = true
        Darwin.close(descriptor)
        descriptor = -1
    }

    private static func posixError(_ call: String, _ code: Int32 = errno) -> BackendError {
        BackendError(.unavailable, "\(call): \(String(cString: strerror(code)))")
    }
}
