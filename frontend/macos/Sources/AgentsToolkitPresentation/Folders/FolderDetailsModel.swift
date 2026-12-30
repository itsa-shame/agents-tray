import AgentsToolkitProtocol
import Foundation
import Observation

/// A file conflict, or a branch or tag that moved on both sides: its path or ref, what happened, and the two ways to
/// resolve it.
public struct ConflictRow: Sendable, Hashable, Identifiable {
    /// The path of a file conflict; nil for a diverged ref.
    public let path: String?
    /// The diverged ref (`refs/heads/main`); nil for a file conflict.
    public let ref: String?
    public let name: String
    public let text: String

    /// The control id: `conflict:<path>` or `diverged:<ref>`.
    public var id: String { ref.map { "diverged:" + $0 } ?? "conflict:" + (path ?? "") }
    public var isRef: Bool { ref != nil }

    func resolution(_ keep: FolderKeep) -> FolderResolution {
        FolderResolution(keep: keep, path: path, ref: ref)
    }
}

/// A mapping's problem in words with what to do, and the raw text behind it (Mutagen's or git's).
public struct ProblemRow: Sendable, Hashable, Identifiable {
    public let kind: FolderProblemKind
    public let text: String
    public let detail: String

    public var id: String { "folder-problem:" + kind.rawValue.prefix(1).uppercased() + kind.rawValue.dropFirst() }
    public var hasDetail: Bool { !detail.isEmpty }
}

/// The selected mapping on Settings › Machines › Folder sync: its state and progress; its facts (the copy's path, when
/// the files were last synchronized and from which side, when the git history last moved and from which side, the line
/// endings); its conflicts and diverged branches with "keep this computer's" / "keep the server's"; its problems
/// worded with their raw detail; how many own patterns it has, edited in their sheet (PatternsSheet) and saved with
/// `folders.setIgnores`, with git's rules shown there; Sync now. Rebuilt from each `folders.changed`; what is being typed is kept until it is saved (the Windows client's
/// FolderDetailsViewModel).
@MainActor
@Observable
public final class FolderDetailsModel {
    public private(set) var texts: Texts
    public private(set) var folder: FolderState?
    public private(set) var status = FolderStatus("", .normal)
    /// A pass's or a download's progress as a bar, 0 to 100; nil without a known total.
    public private(set) var percent: Double?
    /// The copy's folder on the server.
    public private(set) var serverFolder = ""
    /// When the files were last synchronized, and from which side the changes came.
    public private(set) var filesText = ""
    /// When branches and tags last moved and from which side, and when the history was last checked.
    public private(set) var historyText = ""
    /// What the review did about the line endings; "" when it did nothing.
    public private(set) var lineEndingsText = ""
    public private(set) var conflicts: [ConflictRow] = []
    public private(set) var problems: [ProblemRow] = []
    /// The own patterns as typed, one a line.
    public var ignores = "" { didSet { if ignores != oldValue { ignoresError = nil } } }
    public private(set) var ignoresError: String?

    private let actions: any FoldersActions

    public init(actions: any FoldersActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
    }

    public var hasFolder: Bool { folder != nil }

    /// What is typed differs from the saved patterns: Save is enabled.
    public var ignoresChanged: Bool {
        guard let folder else { return false }
        return IgnoreLines.patterns(ignores) != folder.ignores
    }

    public var gitRulesText: String {
        guard let folder, !folder.gitIgnores.isEmpty else { return texts.gitRulesNone }
        return folder.gitIgnores.joined(separator: "\n")
    }

    public var hasGitRules: Bool { folder?.repository == true }

    /// "3 own patterns", under the facts beside "Own patterns…".
    public var ignoresSummary: String { Texts.format(texts.ignoresCount, folder?.ignores.count ?? 0) }

    /// The mapping as last told (nil: none selected); typed patterns stay while they differ from the saved ones.
    public func show(_ next: FolderState?, texts: Texts, now: Date, zone: TimeZone = .current) {
        let typed = next.map { incoming in
            folder.map { $0.machineId == incoming.machineId && $0.localFolder == incoming.localFolder } == true
        } == true && ignoresChanged
        self.texts = texts
        folder = next
        guard let next else {
            conflicts = []
            problems = []
            serverFolder = ""
            filesText = ""
            historyText = ""
            lineEndingsText = ""
            percent = nil
            return
        }
        status = FolderStates.status(next, texts)
        percent = FolderStates.isBeforeFirstPassEnd(next) ? FolderStates.percent(next.progress) : nil
        serverFolder = next.serverFolder
        filesText = FolderTimes.files(next, texts, now: now, zone: zone)
        historyText = FolderTimes.history(next, texts, now: now, zone: zone)
        lineEndingsText = switch next.lineEndings {
        case .lf: texts.lineEndingsLf
        case .crlf: texts.lineEndingsCrlf
        default: ""
        }
        conflicts = next.conflicts.map(conflictRow) + next.problems.filter(Self.isDivergedRef).map(divergedRow)
        problems = next.problems.filter { !Self.isDivergedRef($0) }.map {
            ProblemRow(kind: $0.kind, text: texts.folderProblemText($0),
                       detail: $0.detail.trimmingCharacters(in: .whitespacesAndNewlines))
        }
        if !typed { ignores = IgnoreLines.text(next.ignores) }
    }

    public func keepLocal(_ row: ConflictRow) async { await resolve(row, .local) }

    public func keepServer(_ row: ConflictRow) async { await resolve(row, .server) }

    /// The sheet's Save: the typed patterns checked, then saved; false with the reason in `ignoresError`.
    @discardableResult
    public func saveIgnores() async -> Bool {
        guard let folder else { return false }
        let patterns = IgnoreLines.patterns(ignores)
        if let invalid = IgnoreLines.firstInvalid(patterns) {
            ignoresError = Texts.format(texts.ignoreInvalid, invalid)
            return false
        }
        ignoresError = await actions.setIgnores(folder, patterns)
        return ignoresError == nil
    }

    /// Cancel in the patterns' sheet: what was typed goes, the saved patterns show again.
    public func resetIgnores() {
        ignores = folder.map { IgnoreLines.text($0.ignores) } ?? ""
        ignoresError = nil
    }

    public func exchange() async {
        if let folder { await actions.exchange(folder) }
    }

    public func unmap() async {
        if let folder { await actions.unmap(folder) }
    }

    public func openLocal() {
        if let folder { actions.openFolder(folder.localFolder) }
    }

    private func resolve(_ row: ConflictRow, _ keep: FolderKeep) async {
        guard let folder else { return }
        await actions.resolve(folder, row.resolution(keep))
    }

    private static func isDivergedRef(_ problem: FolderProblem) -> Bool {
        problem.kind == .diverged && problem.ref != nil
    }

    private func conflictRow(_ conflict: FolderConflict) -> ConflictRow {
        ConflictRow(path: conflict.path, ref: nil, name: conflict.path, text: texts.conflictText(conflict.kind))
    }

    private func divergedRow(_ problem: FolderProblem) -> ConflictRow {
        let name = Texts.refName(problem.ref)
        let serverCopy = "refs/agents-tray/\(folder?.machineId ?? "")/heads/\(name)"
        return ConflictRow(path: nil, ref: problem.ref, name: name,
                           text: Texts.format(texts.divergedText, name, serverCopy))
    }
}
