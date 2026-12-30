using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>
///     The texts of Settings › Machines, the Add machine and Clean windows, a run's steps, why a server is not connected
///     and why a setup failed (docs/remote-agents/ui.md). The backend gives kinds and raw details; these word them, each
///     with what to do.
/// </summary>
public sealed partial class Texts
{
    // The question before an agent starts on a server.
    public string AccessTitle => Get();
    public string AccessIntro => Get();
    public string AccessShared => Get();
    public string AccessServersField => Get();
    public string AccessSecret => Get();
    public string AccessOtherField => Get();
    public string AccessGuides => Get();
    public string AccessMemory => Get();
    public string AccessMemoryDetail => Get();
    public string AccessSessions => Get();
    public string AccessSessionsDetail => Get();
    public string AccessConfirm => Get();

    // Settings › Machines: the page, the table, the selected machine.
    public string SettingsMachines => Get();
    public string MachinesField => Get();
    public string MachinesHelp => Get();
    public string AddMachine => Get();
    public string RemoveMachine => Get();
    public string RenameMachine => Get();
    public string ColumnAddress => Get();
    public string ColumnState => Get();
    public string ThisComputer => Get();
    public string ThisComputerOption => Get();
    public string ThisComputerHelp => Get();
    public string StateConnecting => Get();
    public string StateConnected => Get();
    public string StateUnreachable => Get();
    public string StateNeedsUpdate => Get();
    public string StateNotChecked => Get();
    public string MachineConnectionField => Get();
    public string MachineAddressField => Get();
    public string MachineKeyField => Get();
    public string MachineKeyAgent => Get();
    public string MachineBuildField => Get();
    public string MachineBuildUnknown => Get();
    public string RetryAt => Get();
    public string MachineSubscriptionsLink => Get();
    public string MachineInstallsLink => Get();
    public string UpdateMachine => Get();
    public string UpdateMachineOpen => Get();
    public string UpdateSheetTitle => Get();
    public string UpdateSheetHelp => Get();
    public string CleanMachine => Get();
    public string UpdateHelp => Get();
    public string CleanHelp => Get();
    public string RemoveMachineTitle => Get();
    public string RemoveMachineText => Get();
    public string RemoveMachineConfirm => Get();
    public string MachineNameInvalid => Get();
    public string MachineSelectField => Get();
    public string MachineNotConnected => Get();
    public string SearchWordsMachines => Get();

    // Why a server is not connected (ServerProblem).
    public string ProblemSshMissing => Get();
    public string ProblemHostKeyUnknown => Get();
    public string ProblemHostKeyChanged => Get();
    public string ProblemAuthenticationFailed => Get();
    public string ProblemUnreachable => Get();
    public string ProblemNotInstalled => Get();
    public string ProblemOtherBuild => Get();
    public string ProblemFailed => Get();

    // The card: a server's tile and session rows.
    public string MachineTip => Get();
    public string AttachSession => Get();
    public string Attaching => Get();
    public string ConflictsTip => Get();
    public string LaunchCopying => Get();
    public string LaunchPreparing => Get();

    // Add machine: the window and its steps.
    public string AddMachineTitle => Get();
    public string StepServer => Get();
    public string StepHostKey => Get();
    public string StepAccess => Get();
    public string StepCheck => Get();
    public string StepInstall => Get();
    public string AddressField => Get();
    public string AddressHint => Get();
    public string PortField => Get();
    public string LoginField => Get();
    public string LoginHelp => Get();
    public string AuthField => Get();
    public string AuthPassword => Get();
    public string AuthKeyFile => Get();
    public string AuthSshConfig => Get();
    public string PasswordField => Get();
    public string SudoPasswordField => Get();
    public string PasswordHelp => Get();
    public string KeyFileField => Get();
    public string Browse => Get();
    public string Next => Get();
    public string AddressInvalid => Get();
    public string PortInvalid => Get();
    public string LoginInvalid => Get();
    public string KeyFileMissing => Get();
    public string ReadingHostKey => Get();
    public string HostKeyText => Get();
    public string HostKeyTypeField => Get();
    public string FingerprintField => Get();
    public string HostKeyTrusted => Get();
    public string TrustHostKey => Get();
    public string HostKeyMoved => Get();
    public string MachineNameField => Get();
    public string PublicKeyField => Get();
    public string PublicKeyHelp => Get();
    public string NewKeyPair => Get();
    public string NoPublicKeys => Get();
    public string KeyInAgent => Get();
    public string AgentsToInstallField => Get();

    /// <summary>Decision 22: the server is for the user's own agents; the providers' terms apply there too.</summary>
    public string AgentsNote => Get();
    public string AgentsRightsField => Get();
    public string AgentsSudo => Get();
    public string AgentsSudoHelp => Get();

    public string CheckServer => Get();
    public string PublicKeyRequired => Get();
    public string Checking => Get();
    public string FindingSystem => Get();
    public string FindingRoot => Get();
    public string FindingSpace => Get();
    public string FindingInstall => Get();
    public string RootRoot => Get();
    public string RootSudoNoPassword => Get();
    public string RootSudoPassword => Get();
    public string InstallPackages => Get();
    public string InstallServerPart => Get();
    public string SetUp => Get();
    public string CheckRefused => Get();

    // Decision 20: a server part already there.
    public string ExistingTitle => Get();
    public string ExistingCurrent => Get();
    public string ExistingOlder => Get();
    public string ExistingIncomplete => Get();
    public string ExistingNewer => Get();
    public string ExistingForeign => Get();
    public string ExistingBroken => Get();
    public string UpdateInPlace => Get();
    public string SetUpAgain => Get();
    public string CleanFirst => Get();

    // A run's steps (setup, update, clean).
    public string RunStepProbe => Get();
    public string RunStepPrepare => Get();
    public string RunStepPackages => Get();
    public string RunStepServiceUser => Get();
    public string RunStepLinger => Get();
    public string RunStepHelper => Get();
    public string RunStepUpload => Get();
    public string RunStepAgent => Get();
    public string RunStepRecord => Get();
    public string RunStepVerify => Get();
    public string RunStepClean => Get();
    public string RunStepConfirm => Get();
    public string StepSkipped => Get();
    public string StepUnavailable => Get();
    public string ShowOutput => Get();
    public string HideOutput => Get();
    public string CopyOutput => Get();
    public string CopyError => Get();
    public string RunTakesMinutes => Get();
    public string Cancelling => Get();
    public string RunStopped => Get();
    public string Retry => Get();
    public string RetryNeedsPassword => Get();
    public string SetUpDone => Get();
    public string UpdateDone => Get();
    public string Close => Get();

    // Why a setup, an update or a clean failed (SetupFailureReason).
    public string FailSshMissing => Get();
    public string FailHostKeyUnknown => Get();
    public string FailHostKeyChanged => Get();
    public string FailAuthenticationFailed => Get();
    public string FailPasswordExpired => Get();
    public string FailUnreachable => Get();
    public string FailSudoMissing => Get();
    public string FailSudoPasswordNeeded => Get();
    public string FailWrongPassword => Get();
    public string FailNotAllowed => Get();
    public string FailRequireTty => Get();
    public string FailUnsupportedOs => Get();
    public string FailUnsupportedArchitecture => Get();
    public string FailOldGlibc => Get();
    public string FailLowSpace => Get();
    public string FailServiceUserTaken => Get();
    public string FailForeignInstall => Get();
    public string FailNewerInstall => Get();
    public string FailBrokenInstall => Get();
    public string FailNotInstalled => Get();
    public string FailArchiveMissing => Get();
    public string FailArchiveDamaged => Get();
    public string FailStepFailed => Get();
    public string FailBuildMismatch => Get();
    public string FailVerifyFailed => Get();
    public string FailHelperRefused => Get();
    public string FailSessionExpired => Get();
    public string FailBusy => Get();
    public string FailCancelled => Get();
    public string FailFailed => Get();

    // Clean.
    public string CleanTitle => Get();
    public string CleanIntro => Get();
    public string CleanDataField => Get();
    public string CleanSignIns => Get();
    public string CleanTranscripts => Get();
    public string CleanProjects => Get();
    public string CleanAllNote => Get();
    public string CleanKeepNote => Get();
    public string CleanButton => Get();
    public string CleanDone => Get();
    public string CleanKeptPackages => Get();
    public string CleanDoneContinue => Get();

    /// <summary>How a server's link stands, in a word or two (the table's state column).</summary>
    public string ConnectionState(MachineConnectionState? state)
    {
        return state switch
        {
            MachineConnectionState.Connecting => StateConnecting,
            MachineConnectionState.Connected => StateConnected,
            MachineConnectionState.Unreachable => StateUnreachable,
            MachineConnectionState.NeedsUpdate => StateNeedsUpdate,
            _ => StateNotChecked
        };
    }

    /// <summary>Why a server is not connected, with what to do; <paramref name="build" /> names another build.</summary>
    public string ProblemText(ServerProblem problem, string? build)
    {
        return problem switch
        {
            ServerProblem.SshMissing => ProblemSshMissing,
            ServerProblem.HostKeyUnknown => ProblemHostKeyUnknown,
            ServerProblem.HostKeyChanged => ProblemHostKeyChanged,
            ServerProblem.AuthenticationFailed => ProblemAuthenticationFailed,
            ServerProblem.Unreachable => ProblemUnreachable,
            ServerProblem.NotInstalled => ProblemNotInstalled,
            ServerProblem.OtherBuild or ServerProblem.OtherProtocol => Format(ProblemOtherBuild, build ?? "?"),
            _ => ProblemFailed
        };
    }

    /// <summary>Why a host-key read, a probe or a run failed, with what to do (the detail is shown apart).</summary>
    public string FailureText(SetupFailureReason reason)
    {
        return reason switch
        {
            SetupFailureReason.SshMissing => FailSshMissing,
            SetupFailureReason.HostKeyUnknown => FailHostKeyUnknown,
            SetupFailureReason.HostKeyChanged => FailHostKeyChanged,
            SetupFailureReason.AuthenticationFailed => FailAuthenticationFailed,
            SetupFailureReason.PasswordExpired => FailPasswordExpired,
            SetupFailureReason.Unreachable => FailUnreachable,
            SetupFailureReason.SudoMissing => FailSudoMissing,
            SetupFailureReason.SudoPasswordNeeded => FailSudoPasswordNeeded,
            SetupFailureReason.WrongPassword => FailWrongPassword,
            SetupFailureReason.NotAllowed => FailNotAllowed,
            SetupFailureReason.RequireTty => FailRequireTty,
            SetupFailureReason.UnsupportedOs => FailUnsupportedOs,
            SetupFailureReason.UnsupportedArchitecture => FailUnsupportedArchitecture,
            SetupFailureReason.OldGlibc => FailOldGlibc,
            SetupFailureReason.LowSpace => FailLowSpace,
            SetupFailureReason.ServiceUserTaken => FailServiceUserTaken,
            SetupFailureReason.ForeignInstall => FailForeignInstall,
            SetupFailureReason.NewerInstall => FailNewerInstall,
            SetupFailureReason.BrokenInstall => FailBrokenInstall,
            SetupFailureReason.NotInstalled => FailNotInstalled,
            SetupFailureReason.ArchiveMissing => FailArchiveMissing,
            SetupFailureReason.ArchiveDamaged => FailArchiveDamaged,
            SetupFailureReason.StepFailed => FailStepFailed,
            SetupFailureReason.BuildMismatch => FailBuildMismatch,
            SetupFailureReason.VerifyFailed => FailVerifyFailed,
            SetupFailureReason.HelperRefused => FailHelperRefused,
            SetupFailureReason.SessionExpired => FailSessionExpired,
            SetupFailureReason.Busy => FailBusy,
            SetupFailureReason.Cancelled => FailCancelled,
            _ => FailFailed
        };
    }

    /// <summary>A run's step by name; an agent's step names its agent.</summary>
    public string StepName(SetupStep step, AgentKind? agent)
    {
        return step switch
        {
            SetupStep.Probe => RunStepProbe,
            SetupStep.Prepare => RunStepPrepare,
            SetupStep.Packages => RunStepPackages,
            SetupStep.ServiceUser => RunStepServiceUser,
            SetupStep.Linger => RunStepLinger,
            SetupStep.Helper => RunStepHelper,
            SetupStep.Upload => RunStepUpload,
            SetupStep.Agent => Format(RunStepAgent, agent is { } kind ? AgentKinds.DisplayName(kind) : "?"),
            SetupStep.Record => RunStepRecord,
            SetupStep.Verify => RunStepVerify,
            SetupStep.Clean => RunStepClean,
            _ => RunStepConfirm
        };
    }

    /// <summary>How the setup login reaches root, as the probe found it.</summary>
    public string RootAccessText(RootAccess access)
    {
        return access switch
        {
            RootAccess.Root => RootRoot,
            RootAccess.SudoNoPassword => RootSudoNoPassword,
            _ => RootSudoPassword
        };
    }

    /// <summary>What a server part already there is to this tray (decision 20), with what can be done about it.</summary>
    public string ExistingText(ExistingInstall existing, string thisBuild)
    {
        var build = existing.Build ?? "?";
        return existing.Kind switch
        {
            ExistingInstallKind.Current => ExistingCurrent,
            ExistingInstallKind.Older => Format(ExistingOlder, build),
            ExistingInstallKind.Incomplete => ExistingIncomplete,
            ExistingInstallKind.Newer => Format(ExistingNewer, build, thisBuild),
            ExistingInstallKind.Foreign => ExistingForeign,
            _ => ExistingBroken
        };
    }
}
