import AgentsToolkitProtocol
import Foundation
import Observation

/// What a new subscription's folder form has besides the master's items (docs/shared-memory/PLAN.md, decision 5;
/// docs/shared-toolkit/PLAN.md, K6): Connect to common memory (this computer's only) and Connect to shared toolkit
/// (while the toolkit is on), both ticked at first. A move of the toolkit's switch asks the master's items again: a
/// connected folder gets the toolkit's kinds from the toolkit, not as a copy (the Windows client's AddFolderEditor).
@MainActor
@Observable
public final class NewFolderExtras {
    /// The new subscription is this computer's: it has the common memory's switch.
    public private(set) var showsMemory = false
    public private(set) var connectMemory = true
    /// The shared toolkit is on: the form has its switch.
    public private(set) var showsToolkit = false
    public private(set) var connectToolkit = true

    /// The toolkit's switch moved (set by the window): the master's items are asked again with it.
    var toolkitChanged: (@MainActor (Bool) -> Void)?

    public init() {}

    /// The form opens: both switches ticked.
    func reset(showsMemory: Bool = false, showsToolkit: Bool = false) {
        self.showsMemory = showsMemory
        connectMemory = true
        self.showsToolkit = showsToolkit
        connectToolkit = true
    }

    public func toggleMemory() {
        connectMemory.toggle()
    }

    public func toggleToolkit() {
        connectToolkit.toggle()
        toolkitChanged?(connectToolkit)
    }

    /// What the backend is told: connected unless the switch was shown and unticked.
    var sharedToolkit: Bool { !showsToolkit || connectToolkit }
}
