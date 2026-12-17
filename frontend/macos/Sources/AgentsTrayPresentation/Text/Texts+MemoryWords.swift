import AgentsTrayProtocol
import Foundation

/// The shared memory's and the copy's kinds in words (the Windows client's Texts.Memory.cs and Texts.Transfer.cs): what
/// keeps the store from running, a check box of the copy form, and each change a preview lists with what the target
/// agent will not honour of it.
extension Texts {
    /// What keeps the store from running, in a sentence; empty for a failure without a kind.
    public func memoryProblemText(_ problem: MemoryProblem?) -> String {
        switch problem {
        case .unsupported: memoryProblemUnsupported
        case .download: memoryProblemDownload
        case .hashMismatch: memoryProblemHashMismatch
        case .install: memoryProblemInstall
        case .setup: memoryProblemSetup
        case .start: memoryProblemStart
        case nil: ""
        }
    }

    /// A check box of the copy form: the kind, the instructions with the two files' names.
    public func transferKindName(_ kind: TransferKind, source: AgentKind, target: AgentKind) -> String {
        switch kind {
        case .skills: transferKindSkills
        case .rules: transferKindRules
        case .servers: transferKindServers
        case .instructions:
            Texts.format(transferKindInstructions, "\(Self.instructionsFile(source)) → \(Self.instructionsFile(target))")
        }
    }

    /// "added · skill review", then a line for each thing the target agent will not honour of it.
    /// - Parameters:
    ///   - target: the agent written to
    ///   - sourceName: a source subscription's name, by its id
    ///   - namesSource: several sources: each line says which one its entry comes from
    public func transferLines(_ change: TransferChange, target: AgentKind, sourceName: (String) -> String,
                              namesSource: Bool) -> [String] {
        let verb = change.skipped ? transferSkipped : change.change == .replaced ? syncReplaced : syncAdded
        var entry = switch change.kind {
        case .skills: Texts.format(transferEntrySkill, change.name)
        case .rules: Texts.format(transferEntryRule, change.name)
        case .servers: Texts.format(transferEntryServer, change.name)
        case .instructions: transferEntryInstructions
        }
        if namesSource { entry = Texts.format(transferFrom, entry, sourceName(change.sourceId)) }
        let agent = target.displayName
        return ["\(verb) · \(entry)"] + change.notes.map { "    " + transferNoteText($0, agent: agent, sourceName: sourceName) }
    }

    private func transferNoteText(_ note: TransferNote, agent: String, sourceName: (String) -> String) -> String {
        switch note.kind {
        case .agentOnlyFields: Texts.format(transferNoteAgentOnlyFields, agent, note.detail ?? "")
        case .shellInjection: Texts.format(transferNoteShellInjection, agent)
        case .agentVariables: Texts.format(transferNoteAgentVariables, agent)
        case .codexMetadata: transferNoteCodexMetadata
        case .scopeLost: Texts.format(transferNoteScopeLost, agent)
        case .tooLarge: Texts.format(transferNoteTooLarge, agent, note.detail ?? "")
        case .shadowed: Texts.format(transferNoteShadowed, sourceName(note.detail ?? ""))
        case .protected: transferNoteProtected
        case .unsupported: Texts.format(transferNoteUnsupported, agent)
        }
    }

    /// The agent's instructions for every project, by the file's name.
    private static func instructionsFile(_ agent: AgentKind) -> String {
        switch agent {
        case .claude: "CLAUDE.md"
        case .codex: "AGENTS.md"
        case .antigravity: "GEMINI.md"
        }
    }
}
