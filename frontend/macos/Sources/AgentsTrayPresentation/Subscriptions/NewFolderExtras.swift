import AgentsTrayProtocol
import Foundation
import Observation

/// A subscription a new one can take skills, rules and MCP servers from: a check box of a new subscription's form.
public struct SourceChoice: Sendable, Hashable, Identifiable {
    /// The subscription's id on its machine.
    public let id: String
    /// "Work (Codex)".
    public let text: String
    public var isChecked = false

    /// The check box's control id: `source:<id>`.
    public var controlId: String { "source:" + id }
}

/// What a new subscription's form has besides the master's items (docs/shared-memory/PLAN.md, T7 and decision 5): the
/// machine's subscriptions as sources of skills, rules and MCP servers, with what the ticked ones would copy, and
/// Connect to common memory (this computer's only, ticked at first). The settings' form and the Add subscription
/// window share it (the Windows client's AddFolderEditor).
@MainActor
@Observable
public final class NewFolderExtras {
    public private(set) var sources: [SourceChoice] = []
    /// What the ticked sources would copy, in lines; nil while none is ticked or the preview failed.
    public private(set) var lines: [String]?
    /// The new subscription is this computer's: it has the switch.
    public private(set) var showsMemory = false
    public private(set) var connectMemory = true

    /// What the ticked sources would copy into a new folder of the agent; nil when the backend refused.
    var preview: (@MainActor (AgentKind, [String]) async -> [String]?)?
    var agent = AgentKind.codex
    var asked = 0

    public init() {}

    public var hasSources: Bool { !sources.isEmpty }

    /// The ticked sources' ids, in the order listed: of two entries of one name the first one's is taken.
    public var chosenSources: [String] { sources.filter(\.isChecked).map(\.id) }

    public var previewText: String { (lines ?? []).joined(separator: "\n") }

    public var hasPreview: Bool { lines?.isEmpty == false }

    /// The preview came, and the ticked sources have nothing to copy.
    public var showsNothing: Bool { lines?.isEmpty == true }

    /// The form opens for an agent: nothing ticked, the switch on.
    func reset(agent: AgentKind, sources: [(id: String, text: String)] = [], showsMemory: Bool = false) {
        self.agent = agent
        self.sources = sources.map { SourceChoice(id: $0.id, text: $0.text) }
        self.showsMemory = showsMemory
        connectMemory = true
        asked += 1
        lines = nil
    }

    public func toggleSource(_ id: String) {
        guard let index = sources.firstIndex(where: { $0.id == id }) else { return }
        sources[index].isChecked.toggle()
        refresh()
    }

    public func toggleMemory() {
        connectMemory.toggle()
    }

    /// The ticked sources' preview, asked again (a tick, or the language changed); of two under way the later shows.
    func refresh() {
        asked += 1
        let request = asked
        let chosen = chosenSources
        guard !chosen.isEmpty, let preview else {
            lines = nil
            return
        }
        let agent = agent
        Task {
            let next = await preview(agent, chosen)
            if request == asked { lines = next }
        }
    }
}
