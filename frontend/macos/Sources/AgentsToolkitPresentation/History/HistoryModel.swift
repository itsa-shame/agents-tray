import AgentsToolkitProtocol
import Foundation
import Observation

/// The session history: a query, the folders' tabs, the selected tab's sessions in pages of `pageSize`; a session
/// resumes from its row, a pin keeps it at the top of the card's Recent.
@MainActor
@Observable
public final class HistoryModel {
    public static let pageSize = 30
    /// How many finished sessions the history reads.
    public static let sessionCount = 500

    public private(set) var texts = Texts.english
    public private(set) var tabs: [SearchTab] = []
    public private(set) var results: [RecentRow] = []
    /// The pager's pages (nil: a gap); empty with one page.
    public private(set) var pages: [Int?] = []
    public private(set) var page = 0
    public private(set) var pageCount = 1
    public private(set) var rangeText = ""
    public private(set) var isLoading = false
    public private(set) var error: String?
    /// Every project folder the history read (the settings' history page offers them).
    public private(set) var folders: [String] = []

    public var query = "" {
        didSet {
            page = 0
            update()
        }
    }

    public var hasNoResults: Bool { !isLoading && error == nil && results.isEmpty }

    private weak var actions: (any CardActions)?
    /// Closes the history window (set by the app): a resumed session closes it.
    public var close: (() -> Void)?
    private var sessions: [RecentSession] = []
    private var folder: String?
    private var historyFolders = HistoryFolders()
    private var pins: PinnedSessions = []
    private var accounts: AccountsState?
    private var now = Date()
    private var showAgent = false
    private var places = RecentPlaces.none

    public init(actions: any CardActions) {
        self.actions = actions
    }

    /// The window opened afresh: nothing read yet.
    public func begin(_ texts: Texts) {
        self.texts = texts
        sessions = []
        folder = nil
        page = 0
        query = ""
        error = nil
        isLoading = true
        update()
    }

    public func load(_ sessions: [RecentSession], texts: Texts, now: Date, showAgent: Bool) {
        self.texts = texts
        self.sessions = sessions
        self.now = now
        self.showAgent = showAgent
        isLoading = false
        var seen = Set<String>()
        folders = sessions.map { HistoryFolders.key($0.cwd) }.filter { seen.insert($0.lowercased()).inserted }
        update()
    }

    public func fail(_ error: String) {
        isLoading = false
        self.error = error
    }

    public func apply(_ state: PublishedState) {
        texts = Texts.for(state.config.language)
        historyFolders = state.config.history
        pins = state.config.pinnedSessions
        accounts = state.accounts
        update()
    }

    /// The servers and folder mappings changed: a server's rows name it and resume in the local folder (U20).
    public func applyPlaces(_ places: RecentPlaces) {
        guard places != self.places else { return }
        self.places = places
        update()
    }

    public func selectTab(_ folder: String?) {
        self.folder = folder
        page = 0
        update()
    }

    public func goToPage(_ page: Int) {
        guard page >= 0, page < pageCount, page != self.page else { return }
        self.page = page
        update()
    }

    public func resume(_ row: RecentRow) {
        actions?.resume(row)
        close?()
    }

    public func togglePinned(_ row: RecentRow) { actions?.togglePinned(row) }

    /// A right click on a folder's tab: its menu's data.
    public func tabMenu(_ folder: String) -> [MenuEntry] {
        guard let actions else { return [] }
        return CardMenus.historyTab(folder, folders: historyFolders, texts: texts, actions: actions)
    }

    /// The tab's menu handed to the app (the engine takes it while it drives).
    public func showTabMenu(_ folder: String) {
        actions?.showMenu(tabMenu(folder), window: "history")
    }

    private func update() {
        let view = SessionSearch.view(sessions, query: query, folder: folder, pageSize: Self.pageSize,
                                      allLabel: texts.searchAll, page: page, folders: historyFolders)
        page = view.page
        pageCount = view.pageCount
        tabs = isLoading ? [] : view.tabs
        results = view.results.map {
            CardRows.recent($0, texts: texts, now: now, showAgent: showAgent, pinned: pins.contains(machineId: $0.machineId, id: $0.sessionId),
                            accounts: accounts, places: places)
        }
        pages = view.pageCount > 1 ? Pager.pages(current: view.page, count: view.pageCount) : []
        rangeText = view.total == 0 || isLoading
            ? ""
            : Texts.format(texts.searchRange, view.page * Self.pageSize + 1,
                           view.page * Self.pageSize + view.results.count, view.total)
    }
}
