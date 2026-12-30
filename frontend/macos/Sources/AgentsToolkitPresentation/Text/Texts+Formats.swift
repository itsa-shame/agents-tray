import AgentsToolkitProtocol
import Foundation

/// The texts that take values: .NET's composite format (`{0}`, `{1}`) and the plural forms.
extension Texts {
    /// `pattern` with `{0}`, `{1}`… replaced by the values, as .NET's string.Format writes them (invariant culture).
    public static func format(_ pattern: String, _ values: any CustomStringConvertible...) -> String {
        var result = pattern
        for (index, value) in values.enumerated() {
            result = result.replacingOccurrences(of: "{\(index)}", with: value.description)
        }
        return result
    }

    public func sessionCount(_ count: Int) -> String {
        "\(count) \(Plural.pick(language, count, one: sessionsOne, few: sessionsFew, many: sessionsMany))"
    }

    /// The menu-bar icon's tip: "Agents · 3 sessions · 1 working · 1 waiting for you · 1 finished".
    public func tooltip(_ look: TrayLook) -> String {
        if look.sessions == 0 { return "\(appTitle) · \(noSessionsShort)" }
        var parts = [appTitle, sessionCount(look.sessions)]
        if look.working > 0 { parts.append("\(look.working) \(working)") }
        if look.waiting > 0 {
            let words = Plural.pick(language, look.waiting, one: trayWaitingOne, few: trayWaitingFew, many: trayWaitingMany)
            parts.append("\(look.waiting) \(words)")
        }
        if look.finished > 0 {
            let words = Plural.pick(language, look.finished, one: trayFinishedOne, few: trayFinishedFew, many: trayFinishedMany)
            parts.append("\(look.finished) \(words)")
        }
        return parts.joined(separator: " · ")
    }

    /// The card's title strip: "2 working · 1 idle", each part only when there are such sessions.
    public func sessionSummary(working: Int, idle: Int) -> String {
        var parts: [String] = []
        if working > 0 { parts.append("\(working) \(Plural.pick(language, working, one: workingOne, few: workingFew, many: workingMany))") }
        if idle > 0 { parts.append("\(idle) \(Plural.pick(language, idle, one: idleOne, few: idleFew, many: idleMany))") }
        return parts.joined(separator: " · ")
    }

    /// A subscription's name: the main one in the app's language unless it was renamed.
    public func accountName(_ account: Account) -> String {
        account.isMain && account.name == Account.defaultMainName ? mainAccountName : account.name
    }

    public func viewName(_ view: TileMode) -> String {
        switch view {
        case .twoRows: viewIcons
        case .list: viewList
        default: viewTiles
        }
    }

    public func errorText(_ error: AccountError) -> String {
        switch error {
        case .nameRequired: errNameRequired
        case .nameTooLong: errNameTooLong
        case .nameTaken: errNameTaken
        case .notFound: errNotFound
        case .mainImmutable: errMainImmutable
        }
    }
}
