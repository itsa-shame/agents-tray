// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Config.Browsers.BrowserKind
public enum BrowserKind: String, WireEnum {
    case chrome
    case edge
}

/// AgentsToolkit.Domain.Config.Browsers.BrowserProfile
public struct BrowserProfile: WireModel {
    public let browser: BrowserKind
    /// The profile's folder under the browser's user data folder (`--profile-directory`).
    public let folder: String

    public init(browser: BrowserKind, folder: String) {
        self.browser = browser
        self.folder = folder
    }

    private enum CodingKeys: String, CodingKey {
        case browser
        case folder
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        browser = try container.decode(BrowserKind.self, forKey: .browser)
        folder = try container.decode(String.self, forKey: .folder)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(browser, forKey: .browser)
        try container.encode(folder, forKey: .folder)
    }
}

/// AgentsToolkit.Domain.Config.Browsers.SubscriptionBrowser
public struct SubscriptionBrowser: WireModel {
    public let accountId: String
    public let profile: BrowserProfile
    /// The subscription's machine; nil for this computer's.
    public let machineId: String?

    public init(accountId: String, profile: BrowserProfile, machineId: String? = nil) {
        self.accountId = accountId
        self.profile = profile
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case accountId
        case profile
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        accountId = try container.decode(String.self, forKey: .accountId)
        profile = try container.decode(BrowserProfile.self, forKey: .profile)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(accountId, forKey: .accountId)
        try container.encode(profile, forKey: .profile)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Config.Browsers.BrowserProfileInfo
public struct BrowserProfileInfo: WireModel {
    public let folder: String
    public let name: String
    /// Claude in Chrome is installed in it (its sign-in cannot be read).
    public let hasClaudeExtension: Bool

    public init(folder: String, name: String, hasClaudeExtension: Bool) {
        self.folder = folder
        self.name = name
        self.hasClaudeExtension = hasClaudeExtension
    }

    private enum CodingKeys: String, CodingKey {
        case folder
        case name
        case hasClaudeExtension
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folder = try container.decode(String.self, forKey: .folder)
        name = try container.decode(String.self, forKey: .name)
        hasClaudeExtension = try container.decode(Bool.self, forKey: .hasClaudeExtension)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(folder, forKey: .folder)
        try container.encode(name, forKey: .name)
        try container.encode(hasClaudeExtension, forKey: .hasClaudeExtension)
    }
}

/// AgentsToolkit.Domain.Config.Browsers.InstalledBrowser
public struct InstalledBrowser: WireModel {
    public let browser: BrowserKind
    public let profiles: [BrowserProfileInfo]

    public init(browser: BrowserKind, profiles: [BrowserProfileInfo]) {
        self.browser = browser
        self.profiles = profiles
    }

    private enum CodingKeys: String, CodingKey {
        case browser
        case profiles
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        browser = try container.decode(BrowserKind.self, forKey: .browser)
        profiles = try container.decode([BrowserProfileInfo].self, forKey: .profiles)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(browser, forKey: .browser)
        try container.encode(profiles, forKey: .profiles)
    }
}

/// AgentsToolkit.Domain.Config.Browsers.BrowserInventory
public struct BrowserInventory: WireModel {
    /// Chrome, then Edge; none when neither is installed.
    public let browsers: [InstalledBrowser]

    public static let none = BrowserInventory(browsers: [])

    public init(browsers: [InstalledBrowser]) {
        self.browsers = browsers
    }

    private enum CodingKeys: String, CodingKey {
        case browsers
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        browsers = try container.decode([InstalledBrowser].self, forKey: .browsers)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(browsers, forKey: .browsers)
    }
}

/// AgentsToolkit.Domain.Config.Browsers.NewBrowserProfile: a profile made for a subscription (`browsers.create`).
public struct NewBrowserProfile: WireModel {
    /// The profile the browser was started with; nil when it could not start.
    public let profile: BrowserProfile?
    public let outcome: LaunchOutcome

    public init(profile: BrowserProfile? = nil, outcome: LaunchOutcome) {
        self.profile = profile
        self.outcome = outcome
    }

    private enum CodingKeys: String, CodingKey {
        case profile
        case outcome
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        profile = try container.decodeIfPresent(BrowserProfile.self, forKey: .profile)
        outcome = try container.decode(LaunchOutcome.self, forKey: .outcome)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(profile, forKey: .profile)
        try container.encode(outcome, forKey: .outcome)
    }
}
