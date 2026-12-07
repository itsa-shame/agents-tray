import Foundation

/// JSON-RPC 2.0 messages, one per line: requests this client writes, and what it reads of every incoming line first.
enum RpcMessages {
    /// `{"jsonrpc":"2.0","id":…,"method":…,"params":…}` and a line end; no `params` when there are none.
    static func request(id: Int, method: String, params: (any Encodable & Sendable)?, encoder: JSONEncoder) throws
        -> Data
    {
        var line = Data("{\"jsonrpc\":\"2.0\",\"id\":\(id),\"method\":".utf8)
        line.append(try encoder.encode(method))
        if let params {
            line.append(Data(",\"params\":".utf8))
            line.append(try encoder.encode(params))
        }
        line.append(Data("}\n".utf8))
        return line
    }

    /// What says what a line is: an answer (an id, maybe an error) or a notification (a method, no id).
    struct Header: Decodable {
        let id: Int?
        let method: String?
        let error: ErrorBody?

        private enum CodingKeys: String, CodingKey {
            case id, method, error
        }

        init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            id = try? container.decodeIfPresent(Int.self, forKey: .id)
            method = try container.decodeIfPresent(String.self, forKey: .method)
            error = try container.decodeIfPresent(ErrorBody.self, forKey: .error)
        }
    }

    struct ErrorBody: Decodable {
        let code: Int
        let message: String?
        let data: ErrorData?

        /// The backend's refusal with its kind; anything else (a bad request, a crash in a handler) as `failed`.
        var backendError: BackendError {
            let kind = code == RpcErrorCode.backend ? data?.kind.flatMap(BackendErrorCode.init(rawValue:)) : nil
            return BackendError(kind ?? .failed, message ?? "The backend failed.")
        }
    }

    struct ErrorData: Decodable {
        let kind: String?
    }
}
