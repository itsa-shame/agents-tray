import Darwin
import Foundation

/// A listening Unix domain socket for the app's own channels (the single-instance one, the test engine's): the folder
/// made 0700 and the socket 0600, a stale socket file replaced; each client's lines are handed to `serve` on a thread
/// of its own, which writes its answers back through `reply`.
public final class UnixListener: @unchecked Sendable {
    public let path: String
    private let descriptor: Int32
    private let lock = NSLock()
    private var clients: [Int32] = []
    private var stopped = false

    /// Listens at `path`; throws when the socket cannot be made.
    public init(path: String) throws {
        self.path = path
        let folder = (path as NSString).deletingLastPathComponent
        try FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true,
                                                attributes: [.posixPermissions: 0o700])
        unlink(path)
        descriptor = socket(AF_UNIX, SOCK_STREAM, 0)
        guard descriptor >= 0 else { throw BackendError(.unavailable, "socket: \(String(cString: strerror(errno)))") }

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
        let bound = withUnsafePointer(to: &address) { pointer in
            pointer.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                bind(descriptor, $0, socklen_t(MemoryLayout<sockaddr_un>.size))
            }
        }
        guard bound == 0, chmod(path, 0o600) == 0, listen(descriptor, 8) == 0 else {
            let error = String(cString: strerror(errno))
            Darwin.close(descriptor)
            throw BackendError(.unavailable, "Could not listen on \(path): \(error)")
        }
    }

    /// Accepts clients until `stop()`; `serve` gets each line and a way to answer on that connection.
    public func start(serve: @escaping @Sendable (_ line: String, _ connection: UUID, _ reply: @escaping @Sendable (String) -> Void) -> Void) {
        let thread = Thread { [self] in
            while true {
                let client = accept(descriptor, nil, nil)
                if client < 0 {
                    if errno == EINTR { continue }
                    return
                }
                var noSigpipe: Int32 = 1
                setsockopt(client, SOL_SOCKET, SO_NOSIGPIPE, &noSigpipe, socklen_t(MemoryLayout<Int32>.size))
                lock.withLock { clients.append(client) }
                let reader = Thread { [self] in readLines(client, serve) }
                reader.start()
            }
        }
        thread.name = "agents-toolkit.listener"
        thread.start()
    }

    /// Sends one line to the socket at `path`; false when no one listens there.
    public static func send(_ line: String, to path: String) -> Bool {
        guard let socket = try? UnixSocket.connect(path: path) else { return false }
        defer { socket.close() }
        return (try? socket.write(Data((line + "\n").utf8))) != nil
    }

    public func stop() {
        lock.withLock {
            guard !stopped else { return }
            stopped = true
            for client in clients { shutdown(client, SHUT_RDWR) }
            shutdown(descriptor, SHUT_RDWR)
            Darwin.close(descriptor)
        }
        unlink(path)
    }

    private func readLines(_ client: Int32,
                           _ serve: @escaping @Sendable (String, UUID, @escaping @Sendable (String) -> Void) -> Void)
    {
        let writeLock = NSLock()
        let connection = UUID()
        let reply: @Sendable (String) -> Void = { text in
            let data = Array((text + "\n").utf8)
            writeLock.withLock {
                var offset = 0
                while offset < data.count {
                    let written = data[offset...].withUnsafeBytes { write(client, $0.baseAddress, $0.count) }
                    if written <= 0 { return }
                    offset += written
                }
            }
        }
        var pending = Data()
        var chunk = [UInt8](repeating: 0, count: 64 * 1024)
        while true {
            let count = chunk.withUnsafeMutableBytes { read(client, $0.baseAddress, $0.count) }
            if count < 0, errno == EINTR { continue }
            if count <= 0 { break }
            pending.append(contentsOf: chunk[0..<count])
            while let end = pending.firstIndex(of: 0x0A) {
                let line = String(decoding: pending[pending.startIndex..<end], as: UTF8.self)
                pending = Data(pending[pending.index(after: end)...])
                if !line.isEmpty { serve(line, connection, reply) }
            }
        }
        lock.withLock { clients.removeAll { $0 == client } }
        Darwin.close(client)
    }
}
