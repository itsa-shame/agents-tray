import Foundation
import Observation

/// A subscription's sheet (docs/settings-sheets/PLAN.md; the Windows client's SubscriptionSheetViewModel), opened by ✎ or
/// a double click on its row: its name and, for one of this computer, its browser profile and its switch of the common
/// memory. Save renames it and sets the switch at once; the profile is drafted like the rest of the page, and Cancel
/// takes back a profile picked here.
@MainActor
@Observable
public final class SubscriptionSheet: SettingsSheet {
    public let tile: AccountRow
    /// The name as typed.
    public var name: String
    public private(set) var connectMemory: Bool
    /// Why the rename or the switch was refused; nil otherwise.
    public private(set) var error: String?
    public var onClose: (() -> Void)?
    @ObservationIgnored private let texts: () -> Texts
    @ObservationIgnored private let save: (String?, Bool?) async -> String?
    @ObservationIgnored private let cancel: () -> Void
    @ObservationIgnored private let memoryHelpText: (Bool) -> String
    private var saving = false
    private var saved = false
    private var closed = false

    /// - Parameters:
    ///   - save: saves a new name and a new switch (nil: unchanged); the refusal in words, or nil.
    ///   - cancel: takes back the browser profile picked in the sheet.
    ///   - memoryHelp: the switch's help for the switch as ticked.
    public init(tile: AccountRow, texts: @escaping () -> Texts, save: @escaping (String?, Bool?) async -> String?,
                cancel: @escaping () -> Void, memoryHelp: @escaping (Bool) -> String)
    {
        self.tile = tile
        name = tile.name
        connectMemory = tile.sharedMemory
        self.texts = texts
        self.save = save
        self.cancel = cancel
        memoryHelpText = memoryHelp
    }

    /// This computer's subscription: a browser runs where the user sits, and the common memory is here.
    public var isLocal: Bool { tile.isLocal }
    public var memoryHelp: String { memoryHelpText(connectMemory) }

    public var id: String { "subscription" }
    public var title: String { Texts.format(texts().subscriptionSheetTitle, tile.name, tile.agent.displayName) }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }
    public var primaryText: String? { texts().saveButton }
    public var primaryId: String { "subscription-save" }
    public var canPrimary: Bool { !saving && !trimmedName.isEmpty }
    public var closeText: String { texts().cancel }
    public var busyText: String? { nil }

    private var trimmedName: String { name.trimmingCharacters(in: .whitespacesAndNewlines) }

    public func toggleMemory() {
        connectMemory.toggle()
    }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        Task { await saveChanges() }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        if !saved { cancel() }
        onClose?()
    }

    /// What changed is saved; a refusal keeps the sheet open with the reason.
    func saveChanges() async {
        let newName = trimmedName != tile.name ? trimmedName : nil
        let memory = isLocal && connectMemory != tile.sharedMemory ? connectMemory : nil
        saving = true
        error = nil
        error = await save(newName, memory)
        saving = false
        guard error == nil else { return }
        saved = true
        close()
    }
}
