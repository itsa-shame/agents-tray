// The browsers' methods (docs/protocol/methods.md, Browsers), kept in step with C#'s IBrowsersApi by hand, beside
// BackendAPI.swift. Always this computer's browsers: no machine id.

/// AgentsToolkit.Protocol.Api.IBrowsersApi: Chrome and Edge on this computer and their profiles; a subscription's profile
/// itself is a setting (AppConfig.browsers, changed through `settings.apply`).
public struct BrowsersAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// browsers.list: the browsers installed here, each with its profiles and where Claude in Chrome is installed
    public func list() async throws -> BrowserInventory {
        try await rpc.call(BackendMethod.browsersList, params: nil)
    }

    /// browsers.open: the browser started on a profile (a folder that is not there yet is made by the browser)
    public func open(profile: BrowserProfile) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.browsersOpen, params: BrowsersOpenParams(profile: profile))
    }

    /// browsers.create: the browser started on a new profile for a subscription (`AgentsToolkit-<accountId>`); the client
    /// then drafts it as the subscription's profile
    public func create(browser: BrowserKind, agent: AgentKind, accountId: String) async throws -> NewBrowserProfile {
        try await rpc.call(BackendMethod.browsersCreate,
                           params: BrowsersCreateParams(browser: browser, agent: agent, accountId: accountId))
    }
}

private struct BrowsersOpenParams: Encodable, Sendable {
    let profile: BrowserProfile

    enum CodingKeys: String, CodingKey {
        case profile
    }
}

private struct BrowsersCreateParams: Encodable, Sendable {
    let browser: BrowserKind
    let agent: AgentKind
    let accountId: String

    enum CodingKeys: String, CodingKey {
        case browser
        case agent
        case accountId
    }
}
