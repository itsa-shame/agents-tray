"""The Add machine window's flow (the Windows client's AddMachineViewModelTests.cs): the server's values checked as ssh
reads them, the host key, the access step's proposals, the password read for the probe only, refusals, decision 20,
the setup with its steps, Retry, Cancel and closing."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineStep
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    CLEAN_EVERYTHING,
    AgentKind,
    ExistingInstall,
    ExistingInstallKind,
    Language,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    SetupAuth,
    SetupFailure,
    SetupFailureReason,
    SetupRequest,
    SetupStep,
    StepState,
)
from presentation.machines.fakes import FakeMachineActions, ok, turn

EN = texts_for(Language.EN)


class Box:
    """The view's password box: what is typed, read and cleared through attach_password."""

    def __init__(self) -> None:
        self.text = ""

    def read(self) -> str:
        return self.text

    def clear(self) -> None:
        self.text = ""


def form(actions: FakeMachineActions, box: Box, *here: AgentKind) -> AddMachineViewModel:
    model = AddMachineViewModel(actions, EN, here)
    model.address = "203.0.113.10"
    model.login = "admin"
    model.attach_password(box.read, box.clear)
    return model


def at_access(actions: FakeMachineActions, box: Box, password: str = "pw") -> AddMachineViewModel:
    """Server → host key → access, the key and the name as the form proposes them."""
    model = form(actions, box, AgentKind.CLAUDE)
    box.text = password
    model.next()
    model.trust()
    return model


def existing(kind: ExistingInstallKind, build: str | None = None) -> ExistingInstall:
    return ExistingInstall(kind=kind, build=build, user_created=True, packages_added=())


def failed(reason: SetupFailureReason, detail: str = "", step: SetupStep | None = None) -> MachineRunOutcome:
    return MachineRunOutcome(failure=SetupFailure(reason=reason, detail=detail, step=step), kept_packages=())


def test_the_server_step_checks_address_port_login_and_key_file_as_ssh_reads_them() -> None:
    async def scenario() -> None:
        model = form(FakeMachineActions(), Box())
        model.address = "-oProxyCommand=x"
        model.next()
        assert model.error == EN.address_invalid

        model.address = "203.0.113.10"
        model.port_text = "70000"
        model.next()
        assert model.error == EN.port_invalid

        model.port_text = "22"
        model.login = ""
        model.next()
        assert model.error == EN.login_invalid

        model.login = "admin"
        model.choose_auth(SetupAuth.KEY_FILE)
        model.next()
        assert model.error == EN.key_file_missing
        assert model.step is AddMachineStep.SERVER
        assert model.password_label == EN.sudo_password_field

    asyncio.run(scenario())


def test_the_host_key_is_shown_then_trusted_and_a_moved_key_is_shown_again() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        model = form(actions, Box())
        model.next()

        assert model.step is AddMachineStep.HOST_KEY
        assert model.fingerprint == "SHA256:abc"
        assert model.host_key_untrusted

        actions.trust_answers = False
        actions.offer = dataclasses.replace(actions.offer, fingerprint="SHA256:other")
        model.trust()
        assert model.step is AddMachineStep.HOST_KEY
        assert model.host_key_moved
        assert model.fingerprint == "SHA256:other"

        actions.trust_answers = True
        model.trust()
        assert model.step is AddMachineStep.ACCESS

    asyncio.run(scenario())


def test_back_from_access_shows_the_key_just_trusted_as_trusted_and_goes_on_without_asking_again() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        model = form(actions, Box())
        model.next()
        model.trust()
        assert model.step is AddMachineStep.ACCESS

        model.go_back()

        assert model.step is AddMachineStep.HOST_KEY
        assert model.host_key_trusted
        assert not model.host_key_untrusted
        actions.trust_answers = False
        model.trust()
        assert model.step is AddMachineStep.ACCESS

    asyncio.run(scenario())


def test_the_access_step_proposes_the_address_as_name_an_ed25519_key_and_the_agents_used_here() -> None:
    async def scenario() -> None:
        model = at_access(FakeMachineActions(), Box())

        assert model.name == "203.0.113.10"
        assert model.selected_key == "/home/user/.ssh/id_ed25519.pub"
        assert [choice.is_checked for choice in model.agent_choices] == [True, False, False]
        assert [choice.id for choice in model.agent_choices] == [
            "add-machine-agent:Claude",
            "add-machine-agent:Codex",
            "add-machine-agent:Antigravity",
        ]

        model.toggle_agent(AgentKind.CODEX)
        assert model.agent_choices[1].is_checked
        model.new_key()
        assert model.selected_key == "/home/user/.ssh/id_ed25519_agents_toolkit.pub"
        assert len(model.key_options) == 3

    asyncio.run(scenario())


def test_the_password_is_read_for_the_probe_only_and_the_box_is_cleared_after_it() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        box = Box()
        model = at_access(actions, box, "s3cret pass")

        model.check()

        (login,) = actions.logins
        assert login.password == "s3cret pass"
        assert login.auth is SetupAuth.PASSWORD
        assert "s3cret" not in repr(login)
        assert box.text == ""
        assert model.step is AddMachineStep.CHECK
        assert model.can_set_up
        assert any("tmux" in finding.value for finding in model.findings)
        assert all(
            "password" not in name
            or name in ("password_label", "password_again", "is_password_auth", "attach_password")
            for name in dir(model)
            if not name.startswith("_")
        )
        assert all("s3cret" not in repr(value) for value in vars(model).values())

    asyncio.run(scenario())


def test_a_refused_login_goes_back_to_the_server_step_with_what_to_do() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.probe_answer = MachineProbe(
            failure=SetupFailure(reason=SetupFailureReason.AUTHENTICATION_FAILED, detail="Permission denied"),
            free_megabytes=0,
            systemd=False,
            missing_packages=(),
        )
        model = at_access(actions, Box())

        model.check()

        assert model.step is AddMachineStep.SERVER
        assert model.error == EN.failure_text(SetupFailureReason.AUTHENTICATION_FAILED)
        assert model.error_detail == "Permission denied"
        assert model.password_again

    asyncio.run(scenario())


def test_a_server_that_cannot_be_set_up_stays_on_the_check_with_its_refusal() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.probe_answer = MachineProbe(
            session="s",
            failure=SetupFailure(reason=SetupFailureReason.UNSUPPORTED_OS, detail="debian 11"),
            os_name="Debian 11",
            free_megabytes=0,
            systemd=True,
            missing_packages=(),
        )
        model = at_access(actions, Box())

        model.check()

        assert model.step is AddMachineStep.CHECK
        assert model.refusal_text == EN.failure_text(SetupFailureReason.UNSUPPORTED_OS)
        assert not model.can_set_up

    asyncio.run(scenario())


def test_an_older_part_of_this_install_is_updated_in_place() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        old = existing(ExistingInstallKind.OLDER, "0.9.0+old")
        actions.probe_answer = dataclasses.replace(actions.probe_answer, existing=old)
        model = at_access(actions, Box())

        model.check()

        assert model.set_up_text == EN.update_in_place
        assert model.can_set_up
        assert model.can_clean_first
        assert "0.9.0+old" in model.existing_text

    asyncio.run(scenario())


def test_another_install_s_part_is_cleaned_first_through_the_session_then_set_up() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.probe_answer = dataclasses.replace(
            actions.probe_answer,
            failure=SetupFailure(reason=SetupFailureReason.FOREIGN_INSTALL, detail="owner"),
            existing=existing(ExistingInstallKind.FOREIGN),
        )
        model = at_access(actions, Box())
        model.check()
        assert not model.can_set_up

        model.clean_first()
        clean = model.clean
        assert clean is not None
        assert clean.removes_account
        clean.clean()

        (_machine, session, data) = actions.cleans[0]
        assert (session, data) == ("session-1", CLEAN_EVERYTHING)
        assert model.can_set_up
        assert model.set_up_text == EN.set_up

    asyncio.run(scenario())


def test_the_setup_sends_name_key_and_agents_reports_its_steps_and_ends_its_session() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        model = at_access(actions, Box())
        model.name = "  build box "
        model.check()
        added: list[str] = []
        model.machine_added.connect(lambda machine: added.append(machine.id))

        model.set_up()
        (run, session, request) = actions.set_ups[0]
        actions.report(MachineProgress(run=run, step=SetupStep.PREPARE, state=StepState.DONE))

        assert model.step is AddMachineStep.INSTALL
        assert session == "session-1"
        assert request == SetupRequest(
            name="build box", public_key="/home/user/.ssh/id_ed25519.pub", agents=(AgentKind.CLAUDE,)
        )
        assert request.agents_sudo is None
        assert model.run.is_running
        assert model.run.rows[0].is_done

        actions.run.set_result(ok())
        await turn()
        assert model.succeeded
        assert model.done_text == "build box is set up."
        assert not model.can_retry
        model.closed()
        assert actions.ended == []
        assert added == []

    asyncio.run(scenario())


def test_a_failed_setup_retries_from_the_server_step_with_the_password_typed_again() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        model = at_access(actions, Box())
        model.check()
        model.set_up()

        actions.run.set_result(failed(SetupFailureReason.STEP_FAILED, "apt", SetupStep.PACKAGES))
        await turn()
        assert model.can_retry
        model.retry()

        assert model.step is AddMachineStep.SERVER
        assert model.password_again
        assert model.error == EN.retry_needs_password

    asyncio.run(scenario())


def test_closing_ends_an_unused_session_and_empties_the_box() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        box = Box()
        model = at_access(actions, box)
        model.check()
        box.text = "typed again"

        model.closed()

        assert actions.ended == ["session-1"]
        assert box.text == ""

    asyncio.run(scenario())


def test_a_cancel_asks_the_backend_and_waits_for_the_run_s_answer() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        model = at_access(actions, Box())
        model.check()
        model.set_up()

        model.cancel_run()

        assert len(actions.cancelled) == 1
        assert model.run.is_cancelling
        actions.run.set_result(failed(SetupFailureReason.CANCELLED))
        await turn()
        assert model.run.failure_title == EN.failure_text(SetupFailureReason.CANCELLED)

    asyncio.run(scenario())


def test_back_steps_through_the_flow_but_not_from_the_server_or_the_install() -> None:
    async def scenario() -> None:
        model = at_access(FakeMachineActions(), Box())
        model.check()
        assert model.can_go_back

        model.go_back()
        assert model.step is AddMachineStep.ACCESS
        model.go_back()
        assert model.step is AddMachineStep.HOST_KEY
        model.go_back()
        assert model.step is AddMachineStep.SERVER
        assert not model.can_go_back
        assert [item.is_current for item in model.steps] == [True, False, False, False, False]

    asyncio.run(scenario())


def test_full_sudo_for_the_agents_is_asked_only_when_ticked() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        model = at_access(actions, Box())
        assert not model.agents_sudo

        model.toggle_agents_sudo()
        model.check()
        model.set_up()

        assert model.agents_sudo
        assert actions.set_ups[0][2].agents_sudo is True
        actions.run.set_result(ok())
        await turn()

    asyncio.run(scenario())
