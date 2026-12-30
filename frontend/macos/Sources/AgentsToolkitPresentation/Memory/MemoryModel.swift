import AgentsToolkitProtocol
import Foundation
import Observation

/// Settings › Agents › Memory (docs/shared-memory/PLAN.md): the switch of the shared memory on this computer and the
/// store's facts. The switch saves at once (`memory.setEnabled`): it is no part of the settings' draft, since enabling
/// downloads and starts a program. The state follows `memory.changed` (a download's progress, a start, a failure); the
/// data folder's size is read when the page shows (the Windows client's MemoryViewModel).
@MainActor
@Observable
public final class MemoryModel {
    public private(set) var texts: Texts
    /// The facts as last read or told; nil before the first answer.
    public private(set) var info: MemoryInfo?
    /// What keeps the store from running, or why the backend refused; nil otherwise.
    public private(set) var error: String?
    /// The import of the agents' own notes, worked in its sheet.
    public let importer: MemoryImportModel
    /// Opens a sheet over the settings window (set by the settings).
    public var openSheet: ((any SettingsSheet) -> Void)?
    /// The import's sheet last opened (closing a closed one does nothing).
    public private(set) var importSheet: MemoryImportSheet?

    var busy = false
    /// A clean was done since the store was last switched.
    var isCleaned = false
    /// The data folder's size as `memory.info` last measured it (a change tells none).
    var dataBytes: Int?
    var reads = 0
    let actions: any MemoryActions

    public init(actions: any MemoryActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
        importer = MemoryImportModel(actions: actions, texts: texts)
    }

    /// The facts were read at least once: the page shows them (before that, nothing but the help and the switch).
    public var hasInfo: Bool { info != nil }

    public var isEnabled: Bool { info?.enabled == true }

    /// The switch answers: the facts are known and no change is on its way.
    public var canToggle: Bool { hasInfo && !busy }

    public var stateText: String {
        guard let info else { return "" }
        switch info.state {
        case .downloading:
            if let done = info.downloadedBytes, let total = info.downloadBytes, total > 0 {
                return Texts.format(texts.memoryStateDownloadingOf, Formatting.size(done, texts),
                                    Formatting.size(total, texts))
            }
            return texts.memoryStateDownloading
        case .starting: return texts.memoryStateStarting
        case .running: return texts.memoryStateRunning
        case .failed: return texts.memoryStateFailed
        case .off: return texts.memoryStateOff
        }
    }

    public var stateLevel: StateLevel {
        switch info?.state {
        case .downloading, .starting: .busy
        case .failed: .critical
        default: .normal
        }
    }

    public var isDownloading: Bool { info?.state == .downloading }

    /// The download's share, 0 to 1; 0 while its size is not known.
    public var progress: Double {
        guard let done = info?.downloadedBytes, let total = info?.downloadBytes, total > 0 else { return 0 }
        return min(1, max(0, Double(done) / Double(total)))
    }

    public var versionText: String {
        guard let info else { return "" }
        return info.installed ? info.version : Texts.format(texts.memoryNotDownloaded, info.version)
    }

    public var programText: String { info?.executable ?? "" }

    public var dataFolderText: String { info?.dataFolder ?? "" }

    public var sizeText: String { dataBytes.map { Formatting.size($0, texts) } ?? "" }

    public var addressText: String { info?.url ?? "" }

    public var hasAddress: Bool { !addressText.isEmpty }

    /// A store that failed is tried again by enabling it once more.
    public var canRetry: Bool { info?.state == .failed && !busy }

    /// Clean all is offered where the store is installed: there is something to empty.
    public var showsClean: Bool { info?.installed == true }

    public var canClean: Bool { showsClean && !busy }

    /// The line after a clean; nil before one and once the store is switched.
    public var cleaned: String? { isCleaned ? texts.memoryCleaned : nil }

    /// The store runs: its pages can be browsed.
    public var showsBrowse: Bool { info?.state == .running }

    /// "Browse the memory…": the browser in a window of its own.
    public func browse() {
        actions.openMemoryBrowser()
    }

    /// The store runs: Claude Code's own notes can be looked for and imported.
    public var showsImport: Bool { info?.state == .running }

    /// "Scan for built-in memories…": the import's sheet over the settings, which reads the folders at once; only
    /// while the store runs.
    public func openImport() {
        guard showsImport else { return }
        let sheet = MemoryImportSheet(importer: importer)
        importSheet = sheet
        openSheet?(sheet)
        Task { await sheet.start() }
    }

    public func showTexts(_ next: Texts) {
        texts = next
        importer.showTexts(next)
        if let info { show(info) }
    }

    /// The facts as `memory.info`, `memory.setEnabled` or `memory.changed` gave them.
    public func show(_ next: MemoryInfo) {
        // What was found in the agents' folders belongs to a running store; so does the import's sheet.
        if info?.state == .running, next.state != .running {
            importSheet?.close()
            importer.reset()
        }
        info = next
        if let bytes = next.dataBytes { dataBytes = bytes }
        error = next.state == .failed ? Self.failure(next, texts) : nil
    }

    /// The page shows: the facts are read again, with the data folder's size; of two reads under way the later one's
    /// answer shows.
    public func read() async {
        reads += 1
        let read = reads
        do {
            let next = try await actions.memoryInfo()
            if read == reads { show(next) }
        } catch {
            if read == reads { self.error = "\(texts.actionError): \(error.localizedDescription)" }
        }
    }

    /// The switch, or Try again: saved and started (or stopped) at once.
    public func setEnabled(_ enabled: Bool) async {
        guard !busy else { return }
        busy = true
        isCleaned = false
        error = nil
        defer { busy = false }
        do {
            // A read under way would show the state of before the change.
            reads += 1
            show(try await actions.setMemoryEnabled(enabled))
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// Clean all: after a yes to the question, everything the store holds is removed; what was found for an import
    /// is forgotten with it.
    public func clean() async {
        guard canClean else { return }
        busy = true
        isCleaned = false
        error = nil
        defer { busy = false }
        do {
            reads += 1
            guard let next = try await actions.cleanMemory() else { return }
            importer.reset()
            isCleaned = true
            show(next)
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// "The download failed; … <the system's own words>".
    private static func failure(_ info: MemoryInfo, _ texts: Texts) -> String {
        let detail = info.error?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        return [texts.memoryProblemText(info.problem), detail].filter { !$0.isEmpty }.joined(separator: " ")
    }
}
