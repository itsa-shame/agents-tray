import AgentsToolkitProtocol
import Foundation
import Observation

/// A row of Mutagen's sessions: the folder it keeps in step (or that no folder of the tray has it), the server, its
/// status in Mutagen's own word with what holds it back, the cycles that ended well, and a line of details (its name
/// and id, what each side counted, the last error).
public struct MutagenSessionRow: Sendable, Hashable, Identifiable {
    public let name: String
    public let folder: String
    public let server: String
    public let status: String
    public let level: StateLevel
    public let cycles: String
    public let detail: String

    public var id: String { "mutagen-session:" + name }
}

/// Settings › Machines › Mutagen (docs/remote-agents/ui.md): what the tray's own Mutagen is on this computer, as
/// `folders.mutagen` tells it. Its version and whether it is downloaded, its program and data folder, whether its
/// daemon runs, and the daemon's sessions in Mutagen's own words, each with the mapping it keeps in step. Facts only:
/// nothing here starts, stops or changes anything. Read when the page shows and on Refresh (the Windows client's
/// MutagenViewModel).
@MainActor
@Observable
public final class MutagenModel {
    private static let watching = "watching"

    public private(set) var texts: Texts
    /// The facts as last read; nil before the first answer.
    public private(set) var info: MutagenInfo?

    /// Why the backend could not tell (its text); nil when it did.
    var failure: String?
    var machines: [Machine] = []
    var reads = 0
    let actions: any FoldersActions

    public init(actions: any FoldersActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
    }

    /// The facts were read at least once: the page shows them (before that, nothing but the help).
    public var hasInfo: Bool { info != nil }

    public var versionText: String {
        guard let info else { return "" }
        return info.installed ? info.version : Texts.format(texts.mutagenNotDownloaded, info.version)
    }

    public var programText: String { info?.executable ?? "" }

    public var dataFolderText: String { info?.dataFolder ?? "" }

    public var daemonText: String {
        info?.daemonRunning == true ? texts.mutagenDaemonRunning : texts.mutagenDaemonStopped
    }

    /// Why the facts or the sessions could not be read; nil when they were.
    public var error: String? {
        if let failure { return "\(texts.actionError): \(failure)" }
        guard let detail = info?.error?.trimmingCharacters(in: .whitespacesAndNewlines), !detail.isEmpty else { return nil }
        return Texts.format(texts.mutagenError, detail)
    }

    public var rows: [MutagenSessionRow] { (info?.sessions ?? []).map(row) }

    public var hasNoSessions: Bool { hasInfo && rows.isEmpty }

    /// The machines as the backend lists them: a session's server shows by its name.
    public func showMachines(_ next: [Machine]) {
        machines = next
    }

    public func showTexts(_ next: Texts) {
        texts = next
    }

    /// The facts as `folders.mutagen` gave them.
    public func show(_ next: MutagenInfo) {
        info = next
        failure = nil
    }

    /// The page shows, or Refresh was pressed: the facts are read again; of two reads under way the later one's answer
    /// shows.
    public func read() async {
        reads += 1
        let read = reads
        do {
            let next = try await actions.mutagen()
            if read == reads { show(next) }
        } catch {
            if read == reads { failure = error.localizedDescription }
        }
    }

    private func row(_ session: MutagenSessionInfo) -> MutagenSessionRow {
        let (status, level) = status(session)
        let server = machines.first { $0.id == session.machineId }?.name ?? session.machineId ?? ""
        return MutagenSessionRow(name: session.name, folder: session.localFolder ?? texts.mutagenNoMapping,
                                 server: server, status: status, level: level,
                                 cycles: String(session.successfulCycles), detail: detail(session))
    }

    /// Mutagen's word for the status, with what holds the session back; how much it wants the user.
    private func status(_ session: MutagenSessionInfo) -> (String, StateLevel) {
        if session.paused { return (Texts.format(texts.mutagenSessionPaused, session.status), .caution) }
        if !session.serverConnected { return (Texts.format(texts.mutagenServerOff, session.status), .caution) }
        if session.conflicts > 0 { return ("\(session.status), \(texts.conflictCount(session.conflicts))", .critical) }
        if session.lastError?.isEmpty == false { return (session.status, .critical) }
        return (session.status, session.status == Self.watching ? .normal : .busy)
    }

    /// "at-… · sync_… · here: 1204 files, 18.4 MB · server: 1204 files, 18.4 MB · the last error".
    private func detail(_ session: MutagenSessionInfo) -> String {
        var parts = [
            session.name,
            session.identifier,
            Texts.format(texts.mutagenSideHere, session.localFiles, Formatting.size(session.localBytes, texts)),
            Texts.format(texts.mutagenSideServer, session.serverFiles, Formatting.size(session.serverBytes, texts))
        ]
        if let error = session.lastError?.trimmingCharacters(in: .whitespacesAndNewlines), !error.isEmpty {
            parts.append(error)
        }
        return parts.joined(separator: " · ")
    }
}
