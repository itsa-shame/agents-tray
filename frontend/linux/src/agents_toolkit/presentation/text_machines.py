"""The texts of Settings › Machines, the Add machine and Clean windows, a run's steps, why a server is not connected
and why a setup failed (docs/remote-agents/ui.md; the Windows client's Resources/Texts.Machines.cs). The backend gives
kinds and raw details; these word them, each with what to do."""

from __future__ import annotations

from collections.abc import Mapping
from types import MappingProxyType

from agents_toolkit.domain import agents
from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import (
    AgentKind,
    ExistingInstall,
    ExistingInstallKind,
    MachineConnectionState,
    RootAccess,
    ServerProblem,
    SetupFailureReason,
    SetupStep,
)

_STATES: Mapping[MachineConnectionState, str] = MappingProxyType(
    {
        MachineConnectionState.CONNECTING: "StateConnecting",
        MachineConnectionState.CONNECTED: "StateConnected",
        MachineConnectionState.UNREACHABLE: "StateUnreachable",
        MachineConnectionState.NEEDS_UPDATE: "StateNeedsUpdate",
    }
)

_PROBLEMS: Mapping[ServerProblem, str] = MappingProxyType(
    {
        ServerProblem.SSH_MISSING: "ProblemSshMissing",
        ServerProblem.HOST_KEY_UNKNOWN: "ProblemHostKeyUnknown",
        ServerProblem.HOST_KEY_CHANGED: "ProblemHostKeyChanged",
        ServerProblem.AUTHENTICATION_FAILED: "ProblemAuthenticationFailed",
        ServerProblem.UNREACHABLE: "ProblemUnreachable",
        ServerProblem.NOT_INSTALLED: "ProblemNotInstalled",
    }
)

# Every SetupFailureReason's text is named after it ("Fail" + the reason's C# name); `failed` is the fallback.
_FAILURES: Mapping[SetupFailureReason, str] = MappingProxyType(
    {reason: "Fail" + reason.value[0].upper() + reason.value[1:] for reason in SetupFailureReason}
)

_STEPS: Mapping[SetupStep, str] = MappingProxyType(
    {step: "RunStep" + step.value[0].upper() + step.value[1:] for step in SetupStep}
)

_ROOT: Mapping[RootAccess, str] = MappingProxyType(
    {
        RootAccess.ROOT: "RootRoot",
        RootAccess.SUDO_NO_PASSWORD: "RootSudoNoPassword",
        RootAccess.SUDO_PASSWORD: "RootSudoPassword",
    }
)


class MachineTexts(TextsBase):
    __slots__ = ()

    # Settings › Machines: the page, the table, the selected machine.
    settings_machines = Text("SettingsMachines")
    machines_field = Text("MachinesField")
    machines_help = Text("MachinesHelp")
    add_machine = Text("AddMachine")
    remove_machine = Text("RemoveMachine")
    rename_machine = Text("RenameMachine")
    column_address = Text("ColumnAddress")
    column_state = Text("ColumnState")
    this_computer = Text("ThisComputer")
    this_computer_option = Text("ThisComputerOption")
    this_computer_help = Text("ThisComputerHelp")
    state_connecting = Text("StateConnecting")
    state_connected = Text("StateConnected")
    state_unreachable = Text("StateUnreachable")
    state_needs_update = Text("StateNeedsUpdate")
    state_not_checked = Text("StateNotChecked")
    machine_connection_field = Text("MachineConnectionField")
    machine_address_field = Text("MachineAddressField")
    machine_key_field = Text("MachineKeyField")
    machine_key_agent = Text("MachineKeyAgent")
    machine_build_field = Text("MachineBuildField")
    machine_build_unknown = Text("MachineBuildUnknown")
    retry_at = Text("RetryAt")
    machine_subscriptions_link = Text("MachineSubscriptionsLink")
    machine_installs_link = Text("MachineInstallsLink")
    update_machine = Text("UpdateMachine")
    clean_machine = Text("CleanMachine")
    update_help = Text("UpdateHelp")
    clean_help = Text("CleanHelp")
    remove_machine_title = Text("RemoveMachineTitle")
    remove_machine_text = Text("RemoveMachineText")
    remove_machine_confirm = Text("RemoveMachineConfirm")
    machine_name_invalid = Text("MachineNameInvalid")
    machine_select_field = Text("MachineSelectField")
    machine_not_connected = Text("MachineNotConnected")
    search_words_machines = Text("SearchWordsMachines")
    installs_field_on = Text("InstallsFieldOn")

    # Why a server is not connected (ServerProblem).
    problem_ssh_missing = Text("ProblemSshMissing")
    problem_host_key_unknown = Text("ProblemHostKeyUnknown")
    problem_host_key_changed = Text("ProblemHostKeyChanged")
    problem_authentication_failed = Text("ProblemAuthenticationFailed")
    problem_unreachable = Text("ProblemUnreachable")
    problem_not_installed = Text("ProblemNotInstalled")
    problem_other_build = Text("ProblemOtherBuild")
    problem_failed = Text("ProblemFailed")

    # The card: a server's tile and session rows.
    machine_tip = Text("MachineTip")
    attach_session = Text("AttachSession")
    attaching = Text("Attaching")
    conflicts_tip = Text("ConflictsTip")
    launch_copying = Text("LaunchCopying")
    launch_preparing = Text("LaunchPreparing")

    # Add machine: the window and its steps.
    add_machine_title = Text("AddMachineTitle")
    step_server = Text("StepServer")
    step_host_key = Text("StepHostKey")
    step_access = Text("StepAccess")
    step_check = Text("StepCheck")
    step_install = Text("StepInstall")
    address_field = Text("AddressField")
    address_hint = Text("AddressHint")
    port_field = Text("PortField")
    login_field = Text("LoginField")
    login_help = Text("LoginHelp")
    auth_field = Text("AuthField")
    auth_password = Text("AuthPassword")
    auth_key_file = Text("AuthKeyFile")
    auth_ssh_config = Text("AuthSshConfig")
    password_field = Text("PasswordField")
    sudo_password_field = Text("SudoPasswordField")
    password_help = Text("PasswordHelp")
    key_file_field = Text("KeyFileField")
    browse = Text("Browse")
    next = Text("Next")
    address_invalid = Text("AddressInvalid")
    port_invalid = Text("PortInvalid")
    login_invalid = Text("LoginInvalid")
    key_file_missing = Text("KeyFileMissing")
    reading_host_key = Text("ReadingHostKey")
    host_key_text = Text("HostKeyText")
    host_key_type_field = Text("HostKeyTypeField")
    fingerprint_field = Text("FingerprintField")
    host_key_trusted = Text("HostKeyTrusted")
    trust_host_key = Text("TrustHostKey")
    host_key_moved = Text("HostKeyMoved")
    machine_name_field = Text("MachineNameField")
    public_key_field = Text("PublicKeyField")
    agents_rights_field = Text("AgentsRightsField")
    agents_sudo = Text("AgentsSudo")
    agents_sudo_help = Text("AgentsSudoHelp")
    copy_output = Text("CopyOutput")
    copy_error = Text("CopyError")
    public_key_help = Text("PublicKeyHelp")
    new_key_pair = Text("NewKeyPair")
    no_public_keys = Text("NoPublicKeys")
    key_in_agent = Text("KeyInAgent")
    agents_to_install_field = Text("AgentsToInstallField")
    agents_note = Text("AgentsNote")
    """Decision 22: the server is for the user's own agents; the providers' terms apply there too."""
    check_server = Text("CheckServer")
    public_key_required = Text("PublicKeyRequired")
    checking = Text("Checking")
    finding_system = Text("FindingSystem")
    finding_root = Text("FindingRoot")
    finding_space = Text("FindingSpace")
    finding_install = Text("FindingInstall")
    root_root = Text("RootRoot")
    root_sudo_no_password = Text("RootSudoNoPassword")
    root_sudo_password = Text("RootSudoPassword")
    install_packages = Text("InstallPackages")
    install_server_part = Text("InstallServerPart")
    set_up = Text("SetUp")
    check_refused = Text("CheckRefused")

    # Decision 20: a server part already there.
    existing_title = Text("ExistingTitle")
    existing_current = Text("ExistingCurrent")
    existing_older = Text("ExistingOlder")
    existing_incomplete = Text("ExistingIncomplete")
    existing_newer = Text("ExistingNewer")
    existing_foreign = Text("ExistingForeign")
    existing_broken = Text("ExistingBroken")
    update_in_place = Text("UpdateInPlace")
    set_up_again = Text("SetUpAgain")
    clean_first = Text("CleanFirst")

    # A run's steps (setup, update, clean).
    step_skipped = Text("StepSkipped")
    step_unavailable = Text("StepUnavailable")
    show_output = Text("ShowOutput")
    hide_output = Text("HideOutput")
    run_takes_minutes = Text("RunTakesMinutes")
    cancelling = Text("Cancelling")
    run_stopped = Text("RunStopped")
    retry = Text("Retry")
    retry_needs_password = Text("RetryNeedsPassword")
    set_up_done = Text("SetUpDone")
    update_done = Text("UpdateDone")
    close = Text("Close")

    # Clean.
    clean_title = Text("CleanTitle")
    clean_intro = Text("CleanIntro")
    clean_data_field = Text("CleanDataField")
    clean_sign_ins = Text("CleanSignIns")
    clean_transcripts = Text("CleanTranscripts")
    clean_projects = Text("CleanProjects")
    clean_all_note = Text("CleanAllNote")
    clean_keep_note = Text("CleanKeepNote")
    clean_button = Text("CleanButton")
    clean_done = Text("CleanDone")
    clean_kept_packages = Text("CleanKeptPackages")
    clean_done_continue = Text("CleanDoneContinue")

    # The failure fallback, read on its own where a call failed without a reason (FailFailed).
    fail_failed = Text("FailFailed")

    # Each step's and each failure's own text (step_name and failure_text pick them by kind).
    fail_archive_damaged = Text("FailArchiveDamaged")
    fail_archive_missing = Text("FailArchiveMissing")
    fail_authentication_failed = Text("FailAuthenticationFailed")
    fail_broken_install = Text("FailBrokenInstall")
    fail_build_mismatch = Text("FailBuildMismatch")
    fail_busy = Text("FailBusy")
    fail_cancelled = Text("FailCancelled")
    fail_foreign_install = Text("FailForeignInstall")
    fail_helper_refused = Text("FailHelperRefused")
    fail_host_key_changed = Text("FailHostKeyChanged")
    fail_host_key_unknown = Text("FailHostKeyUnknown")
    fail_low_space = Text("FailLowSpace")
    fail_newer_install = Text("FailNewerInstall")
    fail_not_allowed = Text("FailNotAllowed")
    fail_not_installed = Text("FailNotInstalled")
    fail_old_glibc = Text("FailOldGlibc")
    fail_password_expired = Text("FailPasswordExpired")
    fail_require_tty = Text("FailRequireTty")
    fail_service_user_taken = Text("FailServiceUserTaken")
    fail_session_expired = Text("FailSessionExpired")
    fail_ssh_missing = Text("FailSshMissing")
    fail_step_failed = Text("FailStepFailed")
    fail_sudo_missing = Text("FailSudoMissing")
    fail_sudo_password_needed = Text("FailSudoPasswordNeeded")
    fail_unreachable = Text("FailUnreachable")
    fail_unsupported_architecture = Text("FailUnsupportedArchitecture")
    fail_unsupported_os = Text("FailUnsupportedOs")
    fail_verify_failed = Text("FailVerifyFailed")
    fail_wrong_password = Text("FailWrongPassword")
    run_step_agent = Text("RunStepAgent")
    run_step_clean = Text("RunStepClean")
    run_step_confirm = Text("RunStepConfirm")
    run_step_helper = Text("RunStepHelper")
    run_step_linger = Text("RunStepLinger")
    run_step_packages = Text("RunStepPackages")
    run_step_prepare = Text("RunStepPrepare")
    run_step_probe = Text("RunStepProbe")
    run_step_record = Text("RunStepRecord")
    run_step_service_user = Text("RunStepServiceUser")
    run_step_upload = Text("RunStepUpload")
    run_step_verify = Text("RunStepVerify")

    def connection_state(self, state: MachineConnectionState | None) -> str:
        """How a server's link stands, in a word or two (the table's state column)."""
        key = _STATES.get(state) if state is not None else None
        return self.text(key) if key is not None else self.state_not_checked

    def server_problem_text(self, problem: ServerProblem, build: str | None) -> str:
        """Why a server is not connected, with what to do; `build` names another build (C#: the ProblemText overload
        of ServerProblem)."""
        if problem in (ServerProblem.OTHER_BUILD, ServerProblem.OTHER_PROTOCOL):
            return self.format_with(self.problem_other_build, build if build is not None else "?")
        return self.text(_PROBLEMS.get(problem, "ProblemFailed"))

    def failure_text(self, reason: SetupFailureReason) -> str:
        """Why a host-key read, a probe or a run failed, with what to do (the detail is shown apart)."""
        return self.text(_FAILURES.get(reason, "FailFailed"))

    def step_name(self, step: SetupStep, agent: AgentKind | None) -> str:
        """A run's step by name; an agent's step names its agent."""
        if step == SetupStep.AGENT:
            return self.format_with(self.text("RunStepAgent"), agents.display_name(agent) if agent is not None else "?")
        return self.text(_STEPS[step])

    def root_access_text(self, access: RootAccess) -> str:
        """How the setup login reaches root, as the probe found it."""
        return self.text(_ROOT.get(access, "RootSudoPassword"))

    def existing_text(self, existing: ExistingInstall, this_build: str) -> str:
        """What a server part already there is to this tray (decision 20), with what can be done about it."""
        build = existing.build if existing.build is not None else "?"
        match existing.kind:
            case ExistingInstallKind.CURRENT:
                return self.existing_current
            case ExistingInstallKind.OLDER:
                return self.format_with(self.existing_older, build)
            case ExistingInstallKind.INCOMPLETE:
                return self.existing_incomplete
            case ExistingInstallKind.NEWER:
                return self.format_with(self.existing_newer, build, this_build)
            case ExistingInstallKind.FOREIGN:
                return self.existing_foreign
            case _:
                return self.existing_broken
