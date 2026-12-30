import AgentsToolkitProtocol
import Foundation

/// The texts of the shared memory and of the copy between agents (MemoryTexts.swift; the Windows client's
/// Texts.Memory.cs and Texts.Transfer.cs). The backend gives kinds and raw details; the models word them.
extension Texts {
    public var settingsMemory: String { text("SettingsMemory") }
    public var searchWordsMemory: String { text("SearchWordsMemory") }
    public var memoryHelp: String { text("MemoryHelp") }
    public var memoryEnable: String { text("MemoryEnable") }
    public var memoryStateField: String { text("MemoryStateField") }
    public var memoryStateOff: String { text("MemoryStateOff") }
    public var memoryStateDownloading: String { text("MemoryStateDownloading") }
    public var memoryStateDownloadingOf: String { text("MemoryStateDownloadingOf") }
    public var memoryStateStarting: String { text("MemoryStateStarting") }
    public var memoryStateRunning: String { text("MemoryStateRunning") }
    public var memoryStateFailed: String { text("MemoryStateFailed") }
    public var memoryVersionField: String { text("MemoryVersionField") }
    public var memoryNotDownloaded: String { text("MemoryNotDownloaded") }
    public var memoryProgramField: String { text("MemoryProgramField") }
    public var memoryDataField: String { text("MemoryDataField") }
    public var memorySizeField: String { text("MemorySizeField") }
    public var memoryAddressField: String { text("MemoryAddressField") }
    public var memoryRetry: String { text("MemoryRetry") }
    public var memoryProblemUnsupported: String { text("MemoryProblemUnsupported") }
    public var memoryProblemDownload: String { text("MemoryProblemDownload") }
    public var memoryProblemHashMismatch: String { text("MemoryProblemHashMismatch") }
    public var memoryProblemInstall: String { text("MemoryProblemInstall") }
    public var memoryProblemSetup: String { text("MemoryProblemSetup") }
    public var memoryProblemStart: String { text("MemoryProblemStart") }
    public var memoryConnect: String { text("MemoryConnect") }
    public var memoryConnectHelp: String { text("MemoryConnectHelp") }
    public var memoryConnectOff: String { text("MemoryConnectOff") }
    public var memoryConnectCodex: String { text("MemoryConnectCodex") }
    public var machineMemoryField: String { text("MachineMemoryField") }
    public var machineMemoryConnected: String { text("MachineMemoryConnected") }
    public var machineMemoryUnreachable: String { text("MachineMemoryUnreachable") }
    public var machineMemoryOff: String { text("MachineMemoryOff") }
    public var machineMemoryNone: String { text("MachineMemoryNone") }
    public var memoryClean: String { text("MemoryClean") }
    public var memoryCleanTitle: String { text("MemoryCleanTitle") }
    public var memoryCleanText: String { text("MemoryCleanText") }
    public var memoryCleanAccept: String { text("MemoryCleanAccept") }
    public var memoryCleaned: String { text("MemoryCleaned") }
    public var memoryImportTitle: String { text("MemoryImportTitle") }
    public var memoryImportHelp: String { text("MemoryImportHelp") }
    public var memoryImportFind: String { text("MemoryImportFind") }
    public var memoryImportGroup: String { text("MemoryImportGroup") }
    public var memoryImportAllProjects: String { text("MemoryImportAllProjects") }
    public var memoryImportFilter: String { text("MemoryImportFilter") }
    public var memoryImportSelectAll: String { text("MemoryImportSelectAll") }
    public var memoryImportClear: String { text("MemoryImportClear") }
    public var memoryImportTicked: String { text("MemoryImportTicked") }
    public var memoryImportNoMatch: String { text("MemoryImportNoMatch") }
    public var memoryImportScanning: String { text("MemoryImportScanning") }
    public var memoryImportWorking: String { text("MemoryImportWorking") }
    public var memoryImportNone: String { text("MemoryImportNone") }
    public var memoryImportRun: String { text("MemoryImportRun") }
    public var memoryImportDone: String { text("MemoryImportDone") }
    public var memoryImportFailed: String { text("MemoryImportFailed") }
}
