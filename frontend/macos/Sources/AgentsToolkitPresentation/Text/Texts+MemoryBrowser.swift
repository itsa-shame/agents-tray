import AgentsToolkitProtocol
import Foundation

/// How the memory browser words a page (docs/memory-browser/PLAN.md; the Windows client's MemoryWords): who wrote it,
/// when, what it is and where.
extension Texts {
    /// "Claude · Work", "Codex · server build", "import of Claude's notes", "you", "author not recorded".
    ///
    /// - Parameters:
    ///   - account: a subscription's name by its id; nil for one that is not there any more
    ///   - machine: a server's name by its id
    public func memoryWriter(_ writer: MemoryWriter, account: (String) -> String?, machine: (String) -> String)
        -> String
    {
        switch writer.kind {
        case .import:
            return writer.agent.map { Texts.format(memoryWriterImport, $0.displayName) } ?? memoryWriterUnknown
        case .user: return memoryWriterUser
        case .store: return memoryWriterStore
        case .unknown: return memoryWriterUnknown
        case .agent:
            let name = writer.agent?.displayName ?? memoryWriterAgent
            if let id = writer.machineId { return "\(name) · \(Texts.format(memoryWriterServer, machine(id)))" }
            if let id = writer.accountId { return "\(name) · \(account(id) ?? id)" }
            return name
        }
    }

    /// "25.12.2026 20:53 · Claude · Work", this computer's time.
    public func memoryWhenAndWho(_ time: Date, _ writer: String) -> String {
        "\(Self.memoryTime.string(from: time)) · \(writer)"
    }

    public func memoryProject(_ project: String) -> String {
        project == MemoryImportGroup.allProjects ? memoryImportAllProjects : project
    }

    /// The store's kind of a page in words; one the tray does not know as the store spells it.
    public func memoryKind(_ kind: String) -> String {
        switch kind {
        case "fact": memoryKindFact
        case "rule": memoryKindRule
        case "decision": memoryKindDecision
        case "gotcha": memoryKindGotcha
        case "session": memoryKindSession
        case "lint-report": memoryKindReport
        case "": memoryKindNote
        default: kind
        }
    }

    /// Fixed digits, whatever the system's region is; a DateFormatter may be shared once it is set up.
    static let memoryTime: DateFormatter = {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "dd.MM.yyyy HH:mm"
        return formatter
    }()
}
