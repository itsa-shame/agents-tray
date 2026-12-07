import Foundation

/// A C# TimeSpan as System.Text.Json writes it: the constant ("c") format, `[-][d.]hh:mm:ss[.fffffff]`.
public struct TimeSpan: Codable, Hashable, Sendable, Comparable {
    public let seconds: Double

    public init(seconds: Double) {
        self.seconds = seconds
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.singleValueContainer()
        let text = try container.decode(String.self)
        guard let seconds = Self.parse(text) else {
            throw DecodingError.dataCorruptedError(in: container, debugDescription: "Not a TimeSpan: \(text)")
        }
        self.seconds = seconds
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.singleValueContainer()
        try container.encode(Self.format(seconds))
    }

    public static func < (left: TimeSpan, right: TimeSpan) -> Bool {
        left.seconds < right.seconds
    }

    static func parse(_ text: String) -> Double? {
        var rest = Substring(text)
        let negative = rest.hasPrefix("-")
        if negative { rest = rest.dropFirst() }

        let parts = rest.split(separator: ":", omittingEmptySubsequences: false)
        guard parts.count == 3, let minutes = Double(parts[1]), let seconds = Double(parts[2]) else { return nil }

        let head = parts[0].split(separator: ".", omittingEmptySubsequences: false)
        guard let hours = Double(head.last ?? ""), head.count <= 2 else { return nil }

        let days = head.count == 2 ? Double(head[0]) : 0
        guard let days else { return nil }

        let total = days * 86_400 + hours * 3_600 + minutes * 60 + seconds
        return negative ? -total : total
    }

    static func format(_ seconds: Double) -> String {
        let ticks = Int64((abs(seconds) * 10_000_000).rounded())
        let fraction = ticks % 10_000_000
        let whole = ticks / 10_000_000
        let days = whole / 86_400
        let clock = String(format: "%02lld:%02lld:%02lld", (whole / 3_600) % 24, (whole / 60) % 60, whole % 60)
        var text = (seconds < 0 ? "-" : "") + (days > 0 ? "\(days)." : "") + clock
        if fraction > 0 { text += String(format: ".%07lld", fraction) }
        return text
    }
}
