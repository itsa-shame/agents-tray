import Foundation

/// Every model the protocol carries: read and written as JSON, compared by value, passed between tasks freely.
public typealias WireModel = Codable & Hashable & Sendable

/// An enum written as its camelCase name, also when it is a dictionary's key (`{"claude": …}`).
public typealias WireEnum = WireModel & CaseIterable & CodingKeyRepresentable

/// A C# [Flags] enum: an option set System.Text.Json writes as its names joined by ", " (`"win, alt"`).
public protocol WireFlags: OptionSet, WireModel where RawValue == Int {
    /// The names on the wire, each with its value; the one of value 0 names the empty set.
    static var wireNames: [(name: String, value: Int)] { get }
}

/// A coding key made from any string: the empty object a model without fields writes.
public struct AnyCodingKey: CodingKey, Sendable {
    public let stringValue: String
    public let intValue: Int?

    public init(stringValue: String) {
        self.stringValue = stringValue
        intValue = nil
    }

    public init(intValue: Int) {
        stringValue = String(intValue)
        self.intValue = intValue
    }
}

/// How a [Flags] value reads and writes: Enum.ToString's spelling, and a number as well (a value with no name).
public enum WireFlagsCoding {
    public static func decode(_ decoder: any Decoder, names: [(name: String, value: Int)], type: String) throws -> Int {
        let container = try decoder.singleValueContainer()
        if let number = try? container.decode(Int.self) { return number }

        let text = try container.decode(String.self)
        var value = 0
        for part in text.split(separator: ",") {
            let name = part.trimmingCharacters(in: .whitespaces)
            if let match = names.first(where: { $0.name.caseInsensitiveCompare(name) == .orderedSame }) {
                value |= match.value
            } else if let number = Int(name) {
                value |= number
            } else {
                throw DecodingError.dataCorruptedError(in: container, debugDescription: "\(type): no flag \(name)")
            }
        }
        return value
    }

    public static func encode(_ value: Int, names: [(name: String, value: Int)], to encoder: any Encoder) throws {
        var container = encoder.singleValueContainer()
        try container.encode(text(of: value, names: names))
    }

    /// The exact name when one has the value, else the flags it holds from the smallest up, else the number.
    public static func text(of value: Int, names: [(name: String, value: Int)]) -> String {
        if let exact = names.first(where: { $0.value == value }) { return exact.name }

        var rest = value
        var parts: [String] = []
        for flag in names.sorted(by: { $0.value > $1.value }) where flag.value != 0 && rest & flag.value == flag.value {
            parts.append(flag.name)
            rest &= ~flag.value
        }
        return rest == 0 ? parts.reversed().joined(separator: ", ") : String(value)
    }
}
