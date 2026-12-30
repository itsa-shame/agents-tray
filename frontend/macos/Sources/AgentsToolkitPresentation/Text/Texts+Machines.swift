import AgentsToolkitProtocol
import Foundation

/// The texts of Settings › Machines, the Add machine and Clean windows, a run's steps, why a server is not connected
/// and why a setup failed (docs/remote-agents/ui.md; the Windows client's Texts.Machines.cs). The backend gives kinds
/// and raw details; these word them, each with what to do.
extension Texts {
    public var settingsMachines: String { text("SettingsMachines") }
    public var machinesField: String { text("MachinesField") }
    public var machinesHelp: String { text("MachinesHelp") }
    public var addMachine: String { text("AddMachine") }
    public var removeMachine: String { text("RemoveMachine") }
    public var renameMachine: String { text("RenameMachine") }
    public var columnAddress: String { text("ColumnAddress") }
    public var columnState: String { text("ColumnState") }
    public var thisComputer: String { text("ThisComputer") }
    public var thisComputerOption: String { text("ThisComputerOption") }
    public var thisComputerHelp: String { text("ThisComputerHelp") }
    public var stateConnecting: String { text("StateConnecting") }
    public var stateConnected: String { text("StateConnected") }
    public var stateUnreachable: String { text("StateUnreachable") }
    public var stateNeedsUpdate: String { text("StateNeedsUpdate") }
    public var stateNotChecked: String { text("StateNotChecked") }
    public var machineConnectionField: String { text("MachineConnectionField") }
    public var machineAddressField: String { text("MachineAddressField") }
    public var machineKeyField: String { text("MachineKeyField") }
    public var machineKeyAgent: String { text("MachineKeyAgent") }
    public var machineBuildField: String { text("MachineBuildField") }
    public var machineBuildUnknown: String { text("MachineBuildUnknown") }
    public var retryAt: String { text("RetryAt") }
    public var machineSubscriptionsLink: String { text("MachineSubscriptionsLink") }
    public var machineInstallsLink: String { text("MachineInstallsLink") }
    public var updateMachine: String { text("UpdateMachine") }
    public var cleanMachine: String { text("CleanMachine") }
    public var updateHelp: String { text("UpdateHelp") }
    public var cleanHelp: String { text("CleanHelp") }
    public var removeMachineTitle: String { text("RemoveMachineTitle") }
    public var removeMachineText: String { text("RemoveMachineText") }
    public var removeMachineConfirm: String { text("RemoveMachineConfirm") }
    public var machineNameInvalid: String { text("MachineNameInvalid") }
    public var machineSelectField: String { text("MachineSelectField") }
    public var machineNotConnected: String { text("MachineNotConnected") }
    public var searchWordsMachines: String { text("SearchWordsMachines") }
    public var problemSshMissing: String { text("ProblemSshMissing") }
    public var problemHostKeyUnknown: String { text("ProblemHostKeyUnknown") }
    public var problemHostKeyChanged: String { text("ProblemHostKeyChanged") }
    public var problemAuthenticationFailed: String { text("ProblemAuthenticationFailed") }
    public var problemUnreachable: String { text("ProblemUnreachable") }
    public var problemNotInstalled: String { text("ProblemNotInstalled") }
    public var problemOtherBuild: String { text("ProblemOtherBuild") }
    public var problemFailed: String { text("ProblemFailed") }
    public var machineTip: String { text("MachineTip") }
    public var attachSession: String { text("AttachSession") }
    public var attaching: String { text("Attaching") }
    public var conflictsTip: String { text("ConflictsTip") }
    public var launchCopying: String { text("LaunchCopying") }
    public var launchPreparing: String { text("LaunchPreparing") }
    public var addMachineTitle: String { text("AddMachineTitle") }
    public var stepServer: String { text("StepServer") }
    public var stepHostKey: String { text("StepHostKey") }
    public var stepAccess: String { text("StepAccess") }
    public var stepCheck: String { text("StepCheck") }
    public var stepInstall: String { text("StepInstall") }
    public var addressField: String { text("AddressField") }
    public var addressHint: String { text("AddressHint") }
    public var portField: String { text("PortField") }
    public var loginField: String { text("LoginField") }
    public var loginHelp: String { text("LoginHelp") }
    public var authField: String { text("AuthField") }
    public var authPassword: String { text("AuthPassword") }
    public var authKeyFile: String { text("AuthKeyFile") }
    public var authSshConfig: String { text("AuthSshConfig") }
    public var passwordField: String { text("PasswordField") }
    public var sudoPasswordField: String { text("SudoPasswordField") }
    public var passwordHelp: String { text("PasswordHelp") }
    public var keyFileField: String { text("KeyFileField") }
    public var browse: String { text("Browse") }
    public var next: String { text("Next") }
    public var addressInvalid: String { text("AddressInvalid") }
    public var portInvalid: String { text("PortInvalid") }
    public var loginInvalid: String { text("LoginInvalid") }
    public var keyFileMissing: String { text("KeyFileMissing") }
    public var readingHostKey: String { text("ReadingHostKey") }
    public var hostKeyText: String { text("HostKeyText") }
    public var hostKeyTypeField: String { text("HostKeyTypeField") }
    public var fingerprintField: String { text("FingerprintField") }
    public var hostKeyTrusted: String { text("HostKeyTrusted") }
    public var trustHostKey: String { text("TrustHostKey") }
    public var hostKeyMoved: String { text("HostKeyMoved") }
    public var machineNameField: String { text("MachineNameField") }
    public var publicKeyField: String { text("PublicKeyField") }
    public var publicKeyHelp: String { text("PublicKeyHelp") }
    public var newKeyPair: String { text("NewKeyPair") }
    public var noPublicKeys: String { text("NoPublicKeys") }
    public var keyInAgent: String { text("KeyInAgent") }
    public var agentsToInstallField: String { text("AgentsToInstallField") }
    public var agentsNote: String { text("AgentsNote") }
    public var checkServer: String { text("CheckServer") }
    public var publicKeyRequired: String { text("PublicKeyRequired") }
    public var checking: String { text("Checking") }
    public var findingSystem: String { text("FindingSystem") }
    public var findingRoot: String { text("FindingRoot") }
    public var findingSpace: String { text("FindingSpace") }
    public var findingInstall: String { text("FindingInstall") }
    public var rootRoot: String { text("RootRoot") }
    public var rootSudoNoPassword: String { text("RootSudoNoPassword") }
    public var rootSudoPassword: String { text("RootSudoPassword") }
    public var installPackages: String { text("InstallPackages") }
    public var installServerPart: String { text("InstallServerPart") }
    public var setUp: String { text("SetUp") }
    public var checkRefused: String { text("CheckRefused") }
    public var existingTitle: String { text("ExistingTitle") }
    public var existingCurrent: String { text("ExistingCurrent") }
    public var existingOlder: String { text("ExistingOlder") }
    public var existingIncomplete: String { text("ExistingIncomplete") }
    public var existingNewer: String { text("ExistingNewer") }
    public var existingForeign: String { text("ExistingForeign") }
    public var existingBroken: String { text("ExistingBroken") }
    public var updateInPlace: String { text("UpdateInPlace") }
    public var setUpAgain: String { text("SetUpAgain") }
    public var cleanFirst: String { text("CleanFirst") }
    public var runStepProbe: String { text("RunStepProbe") }
    public var runStepPrepare: String { text("RunStepPrepare") }
    public var runStepPackages: String { text("RunStepPackages") }
    public var runStepServiceUser: String { text("RunStepServiceUser") }
    public var runStepLinger: String { text("RunStepLinger") }
    public var runStepHelper: String { text("RunStepHelper") }
    public var runStepUpload: String { text("RunStepUpload") }
    public var runStepAgent: String { text("RunStepAgent") }
    public var runStepRecord: String { text("RunStepRecord") }
    public var runStepVerify: String { text("RunStepVerify") }
    public var runStepClean: String { text("RunStepClean") }
    public var runStepConfirm: String { text("RunStepConfirm") }
    public var stepSkipped: String { text("StepSkipped") }
    public var stepUnavailable: String { text("StepUnavailable") }
    public var showOutput: String { text("ShowOutput") }
    public var hideOutput: String { text("HideOutput") }
    public var runTakesMinutes: String { text("RunTakesMinutes") }
    public var cancelling: String { text("Cancelling") }
    public var runStopped: String { text("RunStopped") }
    public var retry: String { text("Retry") }
    public var retryNeedsPassword: String { text("RetryNeedsPassword") }
    public var setUpDone: String { text("SetUpDone") }
    public var updateDone: String { text("UpdateDone") }
    public var close: String { text("Close") }
    public var failSshMissing: String { text("FailSshMissing") }
    public var failHostKeyUnknown: String { text("FailHostKeyUnknown") }
    public var failHostKeyChanged: String { text("FailHostKeyChanged") }
    public var failAuthenticationFailed: String { text("FailAuthenticationFailed") }
    public var failPasswordExpired: String { text("FailPasswordExpired") }
    public var failUnreachable: String { text("FailUnreachable") }
    public var failSudoMissing: String { text("FailSudoMissing") }
    public var failSudoPasswordNeeded: String { text("FailSudoPasswordNeeded") }
    public var failWrongPassword: String { text("FailWrongPassword") }
    public var failNotAllowed: String { text("FailNotAllowed") }
    public var failRequireTty: String { text("FailRequireTty") }
    public var failUnsupportedOs: String { text("FailUnsupportedOs") }
    public var failUnsupportedArchitecture: String { text("FailUnsupportedArchitecture") }
    public var failOldGlibc: String { text("FailOldGlibc") }
    public var failLowSpace: String { text("FailLowSpace") }
    public var failServiceUserTaken: String { text("FailServiceUserTaken") }
    public var failForeignInstall: String { text("FailForeignInstall") }
    public var failNewerInstall: String { text("FailNewerInstall") }
    public var failBrokenInstall: String { text("FailBrokenInstall") }
    public var failNotInstalled: String { text("FailNotInstalled") }
    public var failArchiveMissing: String { text("FailArchiveMissing") }
    public var failArchiveDamaged: String { text("FailArchiveDamaged") }
    public var failStepFailed: String { text("FailStepFailed") }
    public var failBuildMismatch: String { text("FailBuildMismatch") }
    public var failVerifyFailed: String { text("FailVerifyFailed") }
    public var failHelperRefused: String { text("FailHelperRefused") }
    public var failSessionExpired: String { text("FailSessionExpired") }
    public var failBusy: String { text("FailBusy") }
    public var failCancelled: String { text("FailCancelled") }
    public var failFailed: String { text("FailFailed") }
    public var cleanTitle: String { text("CleanTitle") }
    public var cleanIntro: String { text("CleanIntro") }
    public var cleanDataField: String { text("CleanDataField") }
    public var cleanSignIns: String { text("CleanSignIns") }
    public var cleanTranscripts: String { text("CleanTranscripts") }
    public var cleanProjects: String { text("CleanProjects") }
    public var cleanAllNote: String { text("CleanAllNote") }
    public var cleanKeepNote: String { text("CleanKeepNote") }
    public var cleanButton: String { text("CleanButton") }
    public var cleanDone: String { text("CleanDone") }
    public var cleanKeptPackages: String { text("CleanKeptPackages") }
    public var cleanDoneContinue: String { text("CleanDoneContinue") }

    /// How a server's link stands, in a word or two (the table's state column).
    public func connectionState(_ state: MachineConnectionState?) -> String {
        switch state {
        case .connecting: stateConnecting
        case .connected: stateConnected
        case .unreachable: stateUnreachable
        case .needsUpdate: stateNeedsUpdate
        case nil: stateNotChecked
        }
    }

    /// Why a server is not connected, with what to do; `build` names another build.
    public func problemText(_ problem: ServerProblem, build: String?) -> String {
        switch problem {
        case .sshMissing: problemSshMissing
        case .hostKeyUnknown: problemHostKeyUnknown
        case .hostKeyChanged: problemHostKeyChanged
        case .authenticationFailed: problemAuthenticationFailed
        case .unreachable: problemUnreachable
        case .notInstalled: problemNotInstalled
        case .otherBuild, .otherProtocol: Texts.format(problemOtherBuild, build ?? "?")
        case .failed: problemFailed
        }
    }

    /// Why a host-key read, a probe or a run failed, with what to do (the detail is shown apart).
    public func failureText(_ reason: SetupFailureReason) -> String {
        switch reason {
        case .sshMissing: failSshMissing
        case .hostKeyUnknown: failHostKeyUnknown
        case .hostKeyChanged: failHostKeyChanged
        case .authenticationFailed: failAuthenticationFailed
        case .passwordExpired: failPasswordExpired
        case .unreachable: failUnreachable
        case .sudoMissing: failSudoMissing
        case .sudoPasswordNeeded: failSudoPasswordNeeded
        case .wrongPassword: failWrongPassword
        case .notAllowed: failNotAllowed
        case .requireTty: failRequireTty
        case .unsupportedOs: failUnsupportedOs
        case .unsupportedArchitecture: failUnsupportedArchitecture
        case .oldGlibc: failOldGlibc
        case .lowSpace: failLowSpace
        case .serviceUserTaken: failServiceUserTaken
        case .foreignInstall: failForeignInstall
        case .newerInstall: failNewerInstall
        case .brokenInstall: failBrokenInstall
        case .notInstalled: failNotInstalled
        case .archiveMissing: failArchiveMissing
        case .archiveDamaged: failArchiveDamaged
        case .stepFailed: failStepFailed
        case .buildMismatch: failBuildMismatch
        case .verifyFailed: failVerifyFailed
        case .helperRefused: failHelperRefused
        case .sessionExpired: failSessionExpired
        case .busy: failBusy
        case .cancelled: failCancelled
        case .failed: failFailed
        }
    }

    /// A run's step by name; an agent's step names its agent.
    public func stepName(_ step: SetupStep, agent: AgentKind?) -> String {
        switch step {
        case .probe: runStepProbe
        case .prepare: runStepPrepare
        case .packages: runStepPackages
        case .serviceUser: runStepServiceUser
        case .linger: runStepLinger
        case .helper: runStepHelper
        case .upload: runStepUpload
        case .agent: Texts.format(runStepAgent, agent?.displayName ?? "?")
        case .record: runStepRecord
        case .verify: runStepVerify
        case .clean: runStepClean
        case .confirm: runStepConfirm
        }
    }

    /// How the setup login reaches root, as the probe found it.
    public func rootAccessText(_ access: RootAccess) -> String {
        switch access {
        case .root: rootRoot
        case .sudoNoPassword: rootSudoNoPassword
        case .sudoPassword: rootSudoPassword
        }
    }

    /// What a server part already there is to this tray (decision 20), with what can be done about it.
    public func existingText(_ existing: ExistingInstall, thisBuild: String) -> String {
        let build = existing.build ?? "?"
        return switch existing.kind {
        case .current: existingCurrent
        case .older: Texts.format(existingOlder, build)
        case .incomplete: existingIncomplete
        case .newer: Texts.format(existingNewer, build, thisBuild)
        case .foreign: existingForeign
        case .broken: existingBroken
        }
    }
}
