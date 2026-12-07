import AgentsTrayProtocol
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
