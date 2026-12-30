import AgentsToolkitProtocol
import Foundation

/// The shared memory's kinds in words (the Windows client's Texts.Memory.cs): what keeps the store from running.
extension Texts {
    /// What keeps the store from running, in a sentence; empty for a failure without a kind.
    public func memoryProblemText(_ problem: MemoryProblem?) -> String {
        switch problem {
        case .unsupported: memoryProblemUnsupported
        case .download: memoryProblemDownload
        case .hashMismatch: memoryProblemHashMismatch
        case .install: memoryProblemInstall
        case .setup: memoryProblemSetup
        case .start: memoryProblemStart
        case nil: ""
        }
    }
}
