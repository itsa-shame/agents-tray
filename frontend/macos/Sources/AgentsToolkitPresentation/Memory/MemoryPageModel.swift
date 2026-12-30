import AgentsToolkitProtocol
import Foundation
import Observation

/// The page open in the memory browser (docs/memory-browser/PLAN.md; the Windows client's MemoryPageViewModel): its
/// facts, its text (as Markdown or as written), its versions and what each changed, and its edit in place.
///
/// A save names the version the edit started from; a page changed meanwhile stays, the edited text stays too, and the
/// user may save it over the newer version, which the page's versions keep.
@MainActor
@Observable
public final class MemoryPageModel {
    public private(set) var texts: Texts
    /// The chosen page; nil: nothing is chosen yet.
    public private(set) var page: MemoryPageInfo?
    /// The page's present text.
    public private(set) var body = ""
    /// The page now, then its versions; empty for a page written once.
    public private(set) var versions: [MemoryVersionRow] = []
    /// The version whose change is shown; nil: the page's text.
    public private(set) var version: String?
    /// What the chosen version changed.
    public private(set) var diff: [MemoryDiffRow] = []
    public private(set) var error: String?
    /// The text is shown as Markdown; false: as it is written. Kept from page to page.
    public private(set) var isMarkdown = true
    public private(set) var isEditing = false
    /// The edited text.
    public var draft = ""
    /// The page was changed since the edit began: Save over is offered.
    public private(set) var isConflict = false

    /// The page has the edited text: the list is read again.
    var onSaved: (() async -> Void)?

    private let actions: any MemoryBrowserActions
    private var versionId = ""
    private var mayEdit = false
    private var diffRead = false
    private var saving = false
    private var ticket = 0

    init(actions: any MemoryBrowserActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
    }

    public var addedText: String {
        page.map { texts.memoryWhenAndWho($0.added, actions.memoryWriterName($0.addedBy)) } ?? ""
    }

    /// Empty for a page never changed since it was added.
    public var changedText: String {
        guard let page, page.versions > 1 else { return "" }
        return texts.memoryWhenAndWho(page.changed, actions.memoryWriterName(page.changedBy))
    }

    /// The session of the agent that wrote it last, else of the one that added it.
    public var sessionText: String { page?.changedBy.sessionId ?? page?.addedBy.sessionId ?? "" }

    /// Not while the text is edited: a version would take its place.
    public var showsVersions: Bool { !versions.isEmpty && !isEditing }

    public var showsDiff: Bool { page != nil && version != nil }

    /// The first version, or one that wrote the same text: there is no line to show.
    public var isDiffEmpty: Bool { showsDiff && diffRead && diff.isEmpty }

    public var showsBody: Bool { page != nil && version == nil && !isEditing }

    public var modeText: String { isMarkdown ? texts.memoryShowSource : texts.memoryShowMarkdown }

    /// The text is here and may be edited.
    public var canEdit: Bool { showsBody && !versionId.isEmpty && mayEdit }

    /// A page the store writes itself: a line says why there is no Edit.
    public var isReadOnly: Bool { showsBody && !versionId.isEmpty && !mayEdit }

    /// While a session's summary is edited: a line says what becomes of the edit when the session goes on.
    public var showsSessionNote: Bool { isEditing && !isConflict && page?.kind == Self.sessionKind }

    /// The store's kind of a session's summary.
    private static let sessionKind = "session"

    /// There is an edit a close or another page would lose.
    public var hasChanges: Bool { isEditing && draft != body }

    public var canSave: Bool { hasChanges && !saving }

    /// Opens the page: its facts at once, its text and versions when they are read.
    public func show(_ next: MemoryPageInfo) async {
        ticket += 1
        let asked = ticket
        page = next
        body = ""
        versions = []
        version = nil
        versionId = ""
        diff = []
        error = nil
        isEditing = false
        isConflict = false
        do {
            let text = try await actions.memoryPage(next)
            if asked == ticket { show(text) }
        } catch {
            if asked == ticket { fail(error) }
        }
    }

    public func showTexts(_ next: Texts) {
        texts = next
    }

    public func toggleMode() {
        isMarkdown.toggle()
    }

    /// What the version changed; nil: the page's text again.
    public func showVersion(_ id: String?) async {
        guard let page else { return }
        ticket += 1
        let asked = ticket
        version = id
        diff = []
        diffRead = false
        error = nil
        guard let id else { return }
        do {
            let lines = try await actions.memoryPageDiff(page, versionId: id)
            guard asked == ticket else { return }
            diff = lines.enumerated().map { MemoryDiffRow($0.offset, $0.element) }
            diffRead = true
        } catch {
            if asked == ticket { fail(error) }
        }
    }

    // The edit.

    public func edit() {
        guard canEdit else { return }
        draft = body
        isEditing = true
        isConflict = false
        error = nil
    }

    /// The edit dropped, the page's text shown again.
    public func endEdit() {
        isEditing = false
        isConflict = false
        error = nil
        draft = ""
    }

    public func save() async {
        guard canSave, let page else { return }
        saving = true
        isConflict = false
        error = nil
        let text = draft
        do {
            let outcome = try await actions.saveMemoryPage(page, versionId: versionId, body: text)
            saving = false
            if outcome == .conflict {
                isConflict = true
                error = texts.memoryEditConflict
                return
            }
        } catch {
            saving = false
            return fail(error)
        }
        body = text
        endEdit()
        await onSaved?()
    }

    /// The edited text over the page's newest version, whatever that is now.
    public func saveOver() async {
        guard isConflict, let page else { return }
        do {
            versionId = try await actions.memoryPage(page).versionId
        } catch {
            return fail(error)
        }
        await save()
    }

    private func show(_ text: MemoryPageText) {
        body = text.body
        versionId = text.versionId
        mayEdit = text.canEdit
        // One version: there is nothing to compare, and the facts above say who wrote it.
        guard text.versions.count > 1 else { return }
        versions = [MemoryVersionRow(versionId: nil, text: texts.memoryVersionNow)] + text.versions.map {
            MemoryVersionRow(versionId: $0.id,
                             text: texts.memoryWhenAndWho($0.time, actions.memoryWriterName($0.writer)))
        }
    }

    private func fail(_ error: any Error) {
        self.error = "\(texts.actionError): \(error.localizedDescription)"
    }
}
