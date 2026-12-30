import AgentsToolkitProtocol
import Foundation
import Observation

/// One thing a server may have, with its box.
public struct AccessChoice: Identifiable, Equatable, Sendable {
    /// Its automation id (`access-server:docs`).
    public let id: String
    public let text: String
    /// What to know before it is ticked; empty for none.
    public let detail: String
    public var isChecked: Bool
}

/// The question before an agent starts on a server (docs/server-access/PLAN.md): what of this computer's the server may
/// have for this launch, each MCP server on its own with a word on those that hold a key, the last answer ticked.
/// Confirm gives the answer; the app launches again with it (the Windows client's ServerAccessViewModel).
@MainActor
@Observable
public final class ServerAccessModel {
    public let texts: Texts
    /// The shared toolkit's MCP servers.
    public private(set) var servers: [AccessChoice]
    /// The toolkit's texts, the shared memory, opening other agents: those this computer has on.
    public private(set) var others: [AccessChoice]
    /// The answer; one with nothing ticked lets the server have nothing, and the agent starts.
    public var onConfirmed: ((ServerAccessAnswer) -> Void)?
    /// Cancel: nothing starts (the window's close says the same).
    public var onCancelled: (() -> Void)?

    private static let guides = "access-guides"
    private static let memory = "access-memory"
    private static let sessions = "access-sessions"

    private let machineName: String

    public init(offer: ServerAccessOffer, machineName: String, texts: Texts) {
        self.machineName = machineName
        self.texts = texts
        let last = offer.last
        servers = offer.servers.map { server in
            AccessChoice(id: "access-server:\(server.name)", text: server.name,
                         detail: server.hasSecrets ? texts.accessSecret : "",
                         isChecked: last.servers.contains(server.name))
        }
        others = []
        if offer.guides > 0 {
            others.append(AccessChoice(id: Self.guides, text: Texts.format(texts.accessGuides, offer.guides), detail: "",
                                       isChecked: last.guides))
        }
        if offer.memory {
            others.append(AccessChoice(id: Self.memory, text: texts.accessMemory, detail: texts.accessMemoryDetail,
                                       isChecked: last.memory))
        }
        if offer.agentSessions {
            others.append(AccessChoice(id: Self.sessions, text: texts.accessSessions,
                                       detail: texts.accessSessionsDetail, isChecked: last.agentSessions))
        }
    }

    public var title: String { Texts.format(texts.accessTitle, machineName) }
    public var intro: String { Texts.format(texts.accessIntro, machineName) }

    public func toggle(_ id: String) {
        if let index = servers.firstIndex(where: { $0.id == id }) { servers[index].isChecked.toggle() }
        if let index = others.firstIndex(where: { $0.id == id }) { others[index].isChecked.toggle() }
    }

    public func answer() -> ServerAccessAnswer {
        ServerAccessAnswer(servers: servers.filter(\.isChecked).map(\.text), guides: isTicked(Self.guides),
                           memory: isTicked(Self.memory), agentSessions: isTicked(Self.sessions))
    }

    public func confirm() {
        onConfirmed?(answer())
    }

    public func cancel() {
        onCancelled?()
    }

    private func isTicked(_ id: String) -> Bool {
        others.contains { $0.id == id && $0.isChecked }
    }
}
