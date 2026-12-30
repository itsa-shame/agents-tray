// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Processes.ProcessStartSpec
public struct ProcessStartSpec: WireModel {
    public let fileName: String
    public let arguments: [String]
    public let environment: [String: String?]
    public let workingDirectory: String?

    public init(fileName: String, arguments: [String] = [], environment: [String: String?] = [:], workingDirectory: String? = nil) {
        self.fileName = fileName
        self.arguments = arguments
        self.environment = environment
        self.workingDirectory = workingDirectory
    }

    private enum CodingKeys: String, CodingKey {
        case fileName
        case arguments
        case environment
        case workingDirectory
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        fileName = try container.decode(String.self, forKey: .fileName)
        arguments = try container.decodeIfPresent([String].self, forKey: .arguments) ?? []
        environment = try container.decodeIfPresent([String: String?].self, forKey: .environment) ?? [:]
        workingDirectory = try container.decodeIfPresent(String.self, forKey: .workingDirectory)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(fileName, forKey: .fileName)
        try container.encode(arguments, forKey: .arguments)
        try container.encode(environment, forKey: .environment)
        try container.encodeIfPresent(workingDirectory, forKey: .workingDirectory)
    }
}
