import AgentsToolkitProtocol
import Foundation

/// One option of a browser profile select: its value (`browser/folder`, or "" for none) and its text.
public struct BrowserOption: Sendable, Hashable, Identifiable {
    public let value: String
    public let text: String

    public var id: String { value }
}

/// The browser profile select of the Subscriptions page and of the Add subscription window (docs/chrome-profiles/PLAN.md),
/// built from the browsers found and the profile the page shows (drafted or saved). An option's value is
/// `browser/folder`; none is the empty string. The Windows client's BrowserProfilePage.
public enum BrowserProfilePage {
    /// The select's value for no profile.
    public static let none = ""

    public static func keyOf(_ profile: BrowserProfile) -> String {
        profile.browser.rawValue + "/" + profile.folder
    }

    /// The profile an option stands for; nil for none or a value that is not one.
    public static func profileOf(_ key: String?) -> BrowserProfile? {
        guard let key, let slash = key.firstIndex(of: "/"), slash != key.startIndex,
              let browser = BrowserKind(rawValue: String(key[..<slash]))
        else { return nil }
        let folder = String(key[key.index(after: slash)...])
        return BrowserProfile.isFolder(folder) ? BrowserProfile(browser: browser, folder: folder) : nil
    }

    /// None, then each browser's profiles ("Google Chrome · Work (Profile 2)", " · Claude in Chrome" on a Claude
    /// subscription's row where the extension is), then the chosen profile when the browser no longer lists it.
    public static func options(_ browsers: BrowserInventory, chosen: BrowserProfile?, agent: AgentKind?, texts: Texts)
        -> [BrowserOption]
    {
        var options = [BrowserOption(value: none, text: texts.browserProfileNone)]
        for installed in browsers.browsers {
            for profile in installed.profiles {
                options.append(BrowserOption(
                    value: keyOf(BrowserProfile(browser: installed.browser, folder: profile.folder)),
                    text: text(installed.browser, profile, agent)))
            }
        }
        if let chosen, !options.contains(where: { $0.value == keyOf(chosen) }) {
            options.append(BrowserOption(
                value: keyOf(chosen),
                text: "\(chosen.browser.displayName) · \(chosen.folder) (\(texts.browserProfileMissing))"))
        }
        return options
    }

    /// What the profile does for the agent: Claude in Chrome for Claude, only opened for the others.
    public static func help(_ agent: AgentKind?, _ texts: Texts) -> String {
        switch agent {
        case .claude?: texts.browserProfileHelpClaude
        case .codex?: texts.browserProfileHelpCodex
        case .antigravity?: texts.browserProfileHelpAntigravity
        case nil: ""
        }
    }

    private static func text(_ browser: BrowserKind, _ profile: BrowserProfileInfo, _ agent: AgentKind?) -> String {
        let name = profile.name == profile.folder ? profile.name : "\(profile.name) (\(profile.folder))"
        let mark = agent == .claude && profile.hasClaudeExtension ? " · Claude in Chrome" : ""
        return "\(browser.displayName) · \(name)\(mark)"
    }
}

extension BrowserKind {
    /// The name the browser shows for itself.
    public var displayName: String {
        switch self {
        case .chrome: "Google Chrome"
        case .edge: "Microsoft Edge"
        }
    }
}

extension BrowserProfile {
    /// A profile folder's name: one path segment, no separators or control characters, not `.` or `..` (C#'s
    /// BrowserProfile.IsFolder); it goes on the browser's command line and into the store.
    public static func isFolder(_ folder: String?) -> Bool {
        guard let folder, !folder.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty, folder.count <= 100,
              folder == folder.trimmingCharacters(in: .whitespacesAndNewlines), folder != ".", folder != ".."
        else { return false }
        return !folder.unicodeScalars.contains {
            CharacterSet.controlCharacters.contains($0) || ["/", "\\", ":", "\""].contains($0)
        }
    }
}

extension Array where Element == SubscriptionBrowser {
    /// The subscription's profile by its key (`SubscriptionKeys`); nil when it has none.
    public func profile(for key: String) -> BrowserProfile? {
        first { SubscriptionKeys.of($0.machineId, $0.accountId) == key }?.profile
    }

    /// The list with the subscription's profile set, or cleared with nil; a key that is not a subscription's or a folder
    /// that is not a profile's leaves it as it is (C#'s BrowserProfiles.With). Ordered by key like the store.
    public func with(_ key: String, _ profile: BrowserProfile?) -> [SubscriptionBrowser] {
        let others = filter { SubscriptionKeys.of($0.machineId, $0.accountId) != key }
        guard let profile else { return others }
        guard let split = SubscriptionKeys.split(key), BrowserProfile.isFolder(profile.folder) else { return self }
        return (others + [SubscriptionBrowser(accountId: split.accountId, profile: profile, machineId: split.machineId)])
            .sorted { SubscriptionKeys.of($0.machineId, $0.accountId) < SubscriptionKeys.of($1.machineId, $1.accountId) }
    }
}
