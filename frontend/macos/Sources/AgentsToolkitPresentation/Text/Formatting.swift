import AgentsToolkitProtocol
import Foundation

/// Numbers and spans as the card writes them, the same in every language but the units.
public enum Formatting {
    private static let minutesPerDay = 24 * 60

    /// 412k, 1.2M: rounded to thousands, millions cut to one decimal.
    public static func tokens(_ count: Int) -> String {
        if count >= 1_000_000 {
            let millions = (Double(count) / 100_000).rounded(.down) / 10
            return trimmed(millions) + "M"
        }
        if count >= 1_000 { return String(Int((Double(count) / 1_000).rounded(.toNearestOrAwayFromZero))) + "k" }
        return String(count)
    }

    /// A countdown or an age with at most two units: 3d 4h, 2h 14m, 45m, <1m.
    public static func duration(_ seconds: Double, _ texts: Texts) -> String {
        let totalMinutes = max(0, Int((seconds / 60).rounded(.down)))
        if totalMinutes < 1 { return texts.durationUnderMinute }

        let days = totalMinutes / minutesPerDay
        let hours = totalMinutes % minutesPerDay / 60
        let minutes = totalMinutes % 60
        if days > 0 { return join(Texts.format(texts.durationDays, days), hours > 0 ? Texts.format(texts.durationHours, hours) : nil) }
        if hours > 0 {
            return join(Texts.format(texts.durationHours, hours), minutes > 0 ? Texts.format(texts.durationMinutes, minutes) : nil)
        }
        return Texts.format(texts.durationMinutes, minutes)
    }

    /// The span from `start` to `end`.
    public static func duration(from start: Date, to end: Date, _ texts: Texts) -> String {
        duration(end.timeIntervalSince(start), texts)
    }

    /// A size in the language's units, decimal (MB = 10⁶ bytes, as downloads count): 950 KB, 12.4 MB, 1.2 GB; a comma in
    /// Russian.
    public static func size(_ bytes: Int, _ texts: Texts) -> String {
        let (value, unit): (Double, String) = switch bytes {
        case 1_000_000_000...: (Double(bytes) / 1e9, texts.sizeGigabytes)
        case 1_000_000...: (Double(bytes) / 1e6, texts.sizeMegabytes)
        case 1_000...: (Double(bytes) / 1e3, texts.sizeKilobytes)
        default: (Double(max(0, bytes)), texts.sizeBytes)
        }
        // .NET's Math.Round rounds half to even; one decimal is cut, not rounded (12.49 MB is "12.4 MB").
        let number = value >= 100 || bytes < 1_000
            ? String(Int(value.rounded(.toNearestOrEven)))
            : trimmed((value * 10).rounded(.down) / 10)
        return Texts.format(unit, texts.language == .ru ? number.replacingOccurrences(of: ".", with: ",") : number)
    }

    public static func percent(_ value: Double) -> String {
        String(Int(min(max(value, 0), 100).rounded(.toNearestOrAwayFromZero))) + "%"
    }

    private static func join(_ first: String, _ second: String?) -> String {
        second.map { first + " " + $0 } ?? first
    }

    /// 1.2 → "1.2", 3.0 → "3" (.NET's "0.#").
    private static func trimmed(_ value: Double) -> String {
        value == value.rounded() ? String(Int(value)) : String(format: "%.1f", value)
    }
}
