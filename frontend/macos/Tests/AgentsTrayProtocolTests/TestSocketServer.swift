import Darwin
import Foundation

/// A stand-in backend for the connection tests: a Unix socket in the temporary folder that takes one client and
/// answers each request line through `respond` (nil: no answer), and can push lines or hang up.
final class TestSocketServer: @unchecked Sendable {
    let path: String

    private let listener: Int32
    private let lock = NSLock()
    private var client: Int32 = -1

    init() throws {
        path = NSTemporaryDirectory() + "at-test-\(UUID().uuidString.prefix(8)).sock"
        listener = socket(AF_UNIX, SOCK_STREAM, 0)
        var address = sockaddr_un()
        address.sun_family = sa_family_t(AF_UNIX)
        address.sun_len = UInt8(MemoryLayout<sockaddr_un>.size)
        let bytes = Array(path.utf8)
        withUnsafeMutableBytes(of: &address.sun_path) { raw in
            raw.copyBytes(from: bytes)
            raw[bytes.count] = 0
        }
        let bound = withUnsafePointer(to: &address) { pointer in
            pointer.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                bind(listener, $0, socklen_t(MemoryLayout<sockaddr_un>.size))
            }
        }
        guard bound == 0, listen(listener, 1) == 0 else {
            throw POSIXError(.EADDRINUSE)
        }
    }

    deinit {
        Darwin.close(listener)
        unlink(path)
    }

    /// Takes the client on a thread of its own and answers its requests.
    func serve(_ respond: @escaping @Sendable (_ request: [String: Any]) -> String?) {
        let thread = Thread { [self] in
            let accepted = accept(listener, nil, nil)
            guard accepted >= 0 else { return }

            lock.withLock { client = accepted }
            var pending = Data()
            var chunk = [UInt8](repeating: 0, count: 4096)
            while true {
                let count = chunk.withUnsafeMutableBytes { read(accepted, $0.baseAddress, $0.count) }
                if count <= 0 { return }

                pending.append(contentsOf: chunk[0..<count])
                while let end = pending.firstIndex(of: 0x0A) {
                    let line = Data(pending[pending.startIndex..<end])
                    pending = Data(pending[pending.index(after: end)...])
                    let request = (try? JSONSerialization.jsonObject(with: line)) as? [String: Any] ?? [:]
                    if let answer = respond(request) { push(answer) }
                }
            }
        }
        thread.start()
    }

    /// Writes a line to the client, once it has been taken (a connect returns before the server's accept).
    func push(_ line: String) {
        let data = Array((line + "\n").utf8)
        let deadline = Date().addingTimeInterval(5)
        while lock.withLock({ client < 0 }), Date() < deadline { usleep(1_000) }
        lock.withLock { _ = data.withUnsafeBytes { write(client, $0.baseAddress, $0.count) } }
    }

    func hangUp() {
        lock.withLock {
            shutdown(client, SHUT_RDWR)
            Darwin.close(client)
            client = -1
        }
    }
}
