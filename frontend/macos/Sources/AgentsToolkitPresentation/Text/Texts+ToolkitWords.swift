import AgentsToolkitProtocol
import Foundation

/// The shared toolkit's facts in words (the Windows client's ToolkitWords): the counts, an entry, a conflict and its
/// variants, a folder's changes. Folders are named by the caller (`local/work` → "Work (Claude)").
extension Texts {
    /// "skills: 4 · rules: 2 · agents: 1 · MCP servers: 3".
    public func toolkitCountsText(_ counts: [ToolkitCount]) -> String {
        func of(_ kind: ToolkitKind) -> Int { counts.first { $0.kind == kind }?.count ?? 0 }
        return Texts.format(toolkitCounts, of(.skills), of(.rules), of(.agents), of(.servers))
    }

    /// "skill review".
    public func toolkitEntry(_ kind: ToolkitKind, _ name: String) -> String {
        let word = switch kind {
        case .skills: toolkitKindSkill
        case .rules: toolkitKindRule
        case .agents: toolkitKindAgent
        case .servers: toolkitKindServer
        }
        return "\(word) \(name)"
    }

    /// An entry's conflict by its entry; a mass removal by its folder and how many entries it lost.
    public func toolkitConflict(_ conflict: ToolkitConflictInfo, folderName: (String) -> String) -> String {
        if let folder = conflict.removedIn {
            return Texts.format(toolkitMassRemoval, folderName(folder), conflict.keys.count)
        }
        return toolkitEntry(conflict.kind ?? .skills, conflict.name ?? conflict.id)
    }

    /// A variant's label: where its value comes from, or what choosing it does.
    public func toolkitVariant(_ conflict: ToolkitConflictInfo, _ variant: ToolkitVariantInfo,
                               folderName: (String) -> String) -> String {
        switch variant.kind {
        case .removed: conflict.removedIn == nil ? toolkitVariantRemoved : toolkitVariantRemoveAll
        case .restore: Texts.format(toolkitVariantRestore, folderName(conflict.removedIn ?? ""))
        case .value where variant.folders.contains("toolkit"): toolkitVariantToolkit
        case .value: Texts.format(toolkitVariantFrom, variant.folders.map(folderName).joined(separator: ", "))
        }
    }

    /// A folder's changes: its name, then a line each with the reason it is not written there, and the notes under it.
    public func toolkitChangeLines(_ folder: ToolkitFolderChanges, folderName: (String) -> String) -> [String] {
        var lines = [folderName(folder.folder)]
        for change in folder.changes {
            let verb = switch change.change {
            case .added: toolkitChangeAdded
            case .replaced: toolkitChangeReplaced
            case .removed: toolkitChangeRemoved
            }
            let line = "    \(verb) · \(toolkitEntry(change.kind, change.name))"
            lines.append(change.notHere.map { "\(line) — \(toolkitNotHereText($0))" } ?? line)
            lines += change.notes.map { "        " + toolkitNoteText($0) }
        }
        return lines
    }

    public func toolkitNotHereText(_ reason: NotHereReason) -> String {
        switch reason {
        case .unsupported: toolkitNotHereUnsupported
        case .protected: toolkitNotHereProtected
        case .otherOs: toolkitNotHereOtherOs
        }
    }

    public func toolkitNoteText(_ note: ToolkitNote) -> String {
        switch note.kind {
        case .agentOnlyFields: Texts.format(toolkitNoteOwnSettings, note.detail ?? "")
        case .shellInjection: toolkitNoteShellInjection
        case .agentVariables: toolkitNoteAgentVariables
        case .codexMetadata: toolkitNoteCodexMetadata
        case .scopeLost: toolkitNoteScopeLost
        case .tooLarge: Texts.format(toolkitNoteTooLarge, note.detail ?? "")
        case .unsupported: toolkitNotHereUnsupported
        case .protected: toolkitNotHereProtected
        }
    }
}
