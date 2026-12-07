import Foundation

/// The JSON coders of the protocol. Dates: System.Text.Json writes ISO 8601 with up to seven fractional digits and an
/// offset (`2026-11-17T10:00:00.1234567+03:00`) or `Z`; the client writes UTC with seven digits, which it reads back.
public enum WireJSON {
    public static func decoder() -> JSONDecoder {
        let decoder = JSONDecoder()
        decoder.dateDecodingStrategy = .custom { decoder in
            let container = try decoder.singleValueContainer()
            let text = try container.decode(String.self)
            guard let date = WireDate.parse(text) else {
                throw DecodingError.dataCorruptedError(in: container, debugDescription: "Not an ISO 8601 date: \(text)")
            }
            return date
        }
        return decoder
    }

    public static func encoder() -> JSONEncoder {
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.withoutEscapingSlashes]
        encoder.dateEncodingStrategy = .custom { date, encoder in
            var container = encoder.singleValueContainer()
            try container.encode(WireDate.format(date))
        }
        return encoder
    }
}

/// ISO 8601 dates as .NET writes and reads them, to the tick (100 ns).
public enum WireDate {
    private static let ticksPerSecond = 10_000_000.0

    public static func parse(_ text: String) -> Date? {
        let scalars = Array(text.utf8)
        guard scalars.count >= 19, scalars[4] == 0x2D, scalars[7] == 0x2D, scalars[10] == 0x54 || scalars[10] == 0x20,
              scalars[13] == 0x3A, scalars[16] == 0x3A,
              let year = number(scalars, 0, 4), let month = number(scalars, 5, 2), let day = number(scalars, 8, 2),
              let hour = number(scalars, 11, 2), let minute = number(scalars, 14, 2),
              let second = number(scalars, 17, 2)
        else { return nil }

        var index = 19
        var fraction = 0.0
        if index < scalars.count, scalars[index] == 0x2E {
            index += 1
            var scale = 0.1
            while index < scalars.count, let digit = digit(scalars[index]) {
                fraction += Double(digit) * scale
                scale /= 10
                index += 1
            }
        }

        guard let offset = offsetSeconds(scalars, from: index) else { return nil }

        var components = DateComponents()
        (components.year, components.month, components.day) = (year, month, day)
        (components.hour, components.minute, components.second) = (hour, minute, second)
        guard let whole = utcCalendar.date(from: components) else { return nil }

        let seconds = whole.timeIntervalSince1970 - Double(offset) + fraction
        return Date(timeIntervalSince1970: (seconds * ticksPerSecond).rounded() / ticksPerSecond)
    }

    public static func format(_ date: Date) -> String {
        let ticks = Int64((date.timeIntervalSince1970 * ticksPerSecond).rounded())
        let wholeSeconds = Int64((Double(ticks) / ticksPerSecond).rounded(.down))
        let fraction = ticks - wholeSeconds * Int64(ticksPerSecond)
        let parts = utcCalendar.dateComponents([.year, .month, .day, .hour, .minute, .second],
                                               from: Date(timeIntervalSince1970: Double(wholeSeconds)))
        let clock = String(format: "%04d-%02d-%02dT%02d:%02d:%02d", parts.year ?? 0, parts.month ?? 0, parts.day ?? 0,
                           parts.hour ?? 0, parts.minute ?? 0, parts.second ?? 0)
        return fraction == 0 ? clock + "Z" : clock + String(format: ".%07lldZ", fraction)
    }

    private static let utcCalendar: Calendar = {
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = TimeZone(identifier: "UTC")!
        return calendar
    }()

    /// `Z`, `±hh:mm`, `±hhmm`, or nothing (a time without a zone reads as UTC).
    private static func offsetSeconds(_ scalars: [UInt8], from index: Int) -> Int? {
        if index == scalars.count { return 0 }
        if scalars[index] == 0x5A { return index + 1 == scalars.count ? 0 : nil }
        guard scalars[index] == 0x2B || scalars[index] == 0x2D else { return nil }

        let sign = scalars[index] == 0x2D ? -1 : 1
        let rest = scalars.count - index - 1
        let colon = rest == 5 && scalars[index + 3] == 0x3A
        guard rest == 4 || colon, let hours = number(scalars, index + 1, 2),
              let minutes = number(scalars, index + (colon ? 4 : 3), 2)
        else { return nil }
        return sign * (hours * 3_600 + minutes * 60)
    }

    private static func number(_ scalars: [UInt8], _ start: Int, _ count: Int) -> Int? {
        guard start + count <= scalars.count else { return nil }
        var value = 0
        for index in start..<(start + count) {
            guard let digit = digit(scalars[index]) else { return nil }
            value = value * 10 + digit
        }
        return value
    }

    private static func digit(_ scalar: UInt8) -> Int? {
        (0x30...0x39).contains(scalar) ? Int(scalar - 0x30) : nil
    }
}
