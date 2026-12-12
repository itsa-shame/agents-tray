import Foundation

/// Why a backend call failed, as a client tells it (C#'s BackendErrorCode, `data.kind` of the protocol's error).
public enum BackendErrorCode: String, Sendable {
    /// A file or the settings database could not be read or written: the change is not saved.
    case storage
    /// A subscription's token could not be protected (the key ring).
    case tokenProtection
    /// A download (a version list) failed or was cut off.
    case network
    /// The call named something the backend does not know.
    case invalidArgument
    /// Anything else; the message says what.
    case failed
    /// The call named a machine the backend cannot act on (not this computer, not a server it is connected to, or an
    /// id it does not know); nothing was done.
    case machineUnavailable
    /// This backend does not do what the call asked for (a server's backend has no desktop parts; a library the
    /// call needs is missing there); nothing was done.
    case unsupported
    /// The backend could not be reached, or went away before it answered.
    case unavailable
}

/// A failed backend call: the code a client acts on and the backend's message.
public struct BackendError: Error, Sendable, LocalizedError, Equatable {
    public let code: BackendErrorCode
    public let message: String

    public init(_ code: BackendErrorCode, _ message: String) {
        self.code = code
        self.message = message
    }

    public var errorDescription: String? { message }

    static let gone = BackendError(.unavailable, "The backend closed the connection.")
}

/// JSON-RPC's error codes and the protocol's own.
enum RpcErrorCode {
    static let backend = -32000
}
