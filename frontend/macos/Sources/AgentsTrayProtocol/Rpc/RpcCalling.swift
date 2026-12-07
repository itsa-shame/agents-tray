import Foundation

/// A channel the generated API calls through: a method by name with its named parameters, the result read as the
/// method's model. The connection itself (`RpcConnection`) and the backend that reconnects (`RemoteBackend`) are ones.
public protocol RpcCalling: Sendable {
    func call<Result: Decodable & Sendable>(_ method: String, params: (any Encodable & Sendable)?) async throws -> Result

    /// A call whose answer is `null`.
    func perform(_ method: String, params: (any Encodable & Sendable)?) async throws
}

/// The answer of a method that returns nothing.
public struct RpcVoid: Decodable, Sendable, RpcNullable {
    public init() {}

    public init(from decoder: any Decoder) throws {}

    public static var nullValue: RpcVoid { RpcVoid() }
}

/// A result type that a `null` (or a missing result) reads as: an optional, or no result.
public protocol RpcNullable {
    static var nullValue: Self { get }
}

extension Optional: RpcNullable {
    public static var nullValue: Wrapped? { nil }
}

/// A response's result read as the call's type.
struct RpcResultEnvelope<Result: Decodable>: Decodable {
    let result: Result

    private enum CodingKeys: String, CodingKey {
        case result
    }

    init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        let isNull = try !container.contains(.result) || container.decodeNil(forKey: .result)
        if isNull {
            guard let nullable = Result.self as? any RpcNullable.Type, let value = nullable.nullValue as? Result else {
                throw DecodingError.valueNotFound(
                    Result.self,
                    .init(codingPath: [CodingKeys.result], debugDescription: "The backend answered null."))
            }
            result = value
        } else {
            result = try container.decode(Result.self, forKey: .result)
        }
    }
}

/// A notification's parameters read as its model.
public struct RpcParamsEnvelope<Params: Decodable>: Decodable {
    public let params: Params
}
