import AgentsToolkitProtocol
import Foundation

/// A launch on a server on its way: the placeholder it is waited on under until its call returns, and what it asked.
struct LaunchWait: Sendable {
    let placeholder: String
    let request: LaunchRequest
}

/// The card's servers (docs/remote-agents/ui.md, The card): a server's tile names its machine and, while the machine
/// cannot be reached, is drawn faint with "New agent" waiting and saying why; a server's session row names its machine,
/// attaches a terminal to a detached session (busy until a terminal shows it), opens the local folder its copy is of,
/// and opens a folder's conflicts in the settings; a launch on a server shows its folder's first copy on the tile and
/// the launch line until the call returns (the Windows client's CardViewModel.Machines).
extension CardModel {
    /// How long a session waits for its attached terminal before the row stops looking busy.
    static let attachWait: TimeInterval = 45

    /// Where Recent names a server's sessions and resumes them.
    public var places: RecentPlaces { RecentPlaces(folders: folders, machines: machines) }

    /// A launch on a server is on its way (the app tells it): its folder's first copy shows on the tile.
    public func launchWaiting(_ placeholder: String, request: LaunchRequest) {
        guard !MachineIds.isLocal(request.machineId) else { return }
        launchWait = LaunchWait(placeholder: placeholder, request: request)
        show(rows)
    }

    /// The folder mappings changed: the first copy's progress follows them on the tile and the launch line.
    public func foldersChanged() {
        if launchWait != nil { show(rows) }
    }

    /// Resolve on a session row: the settings open on its folder's conflicts.
    public func resolve(_ row: SessionRow) {
        guard let machineId = row.machineId, let local = row.localFolder else { return }
        actions?.showFolder(machineId: machineId, localFolder: local)
    }

    /// A server's mark: Settings › Machines opens on it.
    public func showMachine(_ machineId: String) {
        actions?.showMachine(machineId)
    }

    /// Open folder on a session row: this computer's folder, or the local folder a server's copy is of.
    public func openFolder(of row: SessionRow) {
        if let folder = row.folderToOpen { actions?.openFolder(folder) }
    }

    func machineName(_ machineId: String?) -> String {
        places.machineName(machineId)
    }

    static func attachKey(_ machineId: String?, _ pid: Int) -> String {
        "\(machineId ?? ""):\(pid)"
    }

    /// The row looks busy until a terminal shows the session (or `attachWait` passes).
    func markAttaching(_ row: SessionRow) {
        attaching[Self.attachKey(row.machineId, row.pid)] = Date()
        sessions = sessions.map { item in
            guard item.pid == row.pid && item.machineId == row.machineId else { return item }
            var busy = item
            busy.attaching = true
            return busy
        }
    }

    /// The attaches still waited on: of sessions still detached, not older than `attachWait`.
    func freshAttaches(_ snapshot: SessionsSnapshot, now: Date = Date()) -> [String: Date] {
        let detached = Set(snapshot.sessions.filter(\.isDetached).map { Self.attachKey($0.machineId, $0.pid) })
        return attaching.filter { detached.contains($0.key) && now.timeIntervalSince($0.value) <= Self.attachWait }
    }

    /// The first copy's progress on the tile that launched it: 0 to 100, or nil for none.
    func launchProgress(of row: AccountRow) -> Double? {
        guard let wait = launchWait, SubscriptionKeys.of(wait.request.machineId, wait.request.accountId) == row.key,
              let folder = waitedFolder(), FolderStates.isBeforeFirstPassEnd(folder)
        else { return nil }
        return FolderStates.percent(folder.progress) ?? 0
    }

    /// The launch line's note: a first copy's progress, else why the selected server cannot be reached.
    func showLaunchNote(_ selected: AccountRow?) {
        if let waited = waitedFolder(), FolderStates.isBeforeFirstPassEnd(waited) {
            let name = machineName(waited.machineId)
            let copying = waited.activity == .firstPass
            launchNote = copying
                ? Texts.format(texts.launchCopying, name, FolderStates.progress(waited.progress, texts) ?? texts.folderCopying)
                : Texts.format(texts.launchPreparing, name)
            launchCopyFraction = copying ? FolderStates.percent(waited.progress).map { $0 / 100 } : nil
            isLaunchCopying = true
            return
        }
        isLaunchCopying = false
        launchCopyFraction = nil
        launchNote = selected.map { $0.isAvailable ? "" : $0.unavailableText } ?? ""
    }

    func clearLaunchWait(_ id: String) {
        guard launchWait?.placeholder == id else { return }
        launchWait = nil
        show(rows)
    }

    /// The launch waited on, while its call has not returned and its folder's first copy goes on.
    private func waitedFolder() -> FolderState? {
        guard let request = launchWait?.request, let machine = request.machineId else { return nil }
        return folders.first { $0.machineId == machine && Self.sameFolder($0.localFolder, request.folder) }
    }

    /// The same folder with or without a separator at its end; case ignored, as the Mac's file system ignores it.
    private static func sameFolder(_ first: String, _ second: String) -> Bool {
        func trimmed(_ path: String) -> Substring {
            var end = path[...]
            while let last = end.last, last == "/" || last == "\\", end.count > 1 { end = end.dropLast() }
            return end
        }
        return trimmed(first).caseInsensitiveCompare(trimmed(second)) == .orderedSame
    }
}
