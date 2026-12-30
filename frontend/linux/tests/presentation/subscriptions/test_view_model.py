"""The Add subscription window (the Windows client's AddSubscriptionViewModelTests.cs): the machine step and its path,
Claude's token, a sign-in waited for, another folder, an agent installed first, a new server set up inside."""

from __future__ import annotations

import asyncio
from collections.abc import Sequence
from datetime import UTC, datetime

from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineEmbedding
from agents_toolkit.presentation.subscriptions.models import (
    NEW_SERVER,
    NO_FACTS,
    AddSubscriptionStep,
    MachineFacts,
    SubscriptionForm,
)
from agents_toolkit.presentation.subscriptions.view_model import AddSubscriptionViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    BrowserProfileInfo,
    InstalledBrowser,
    InstallMethod,
    Language,
    Machine,
    MachineConnection,
    MachineConnectionState,
    MachineRunOutcome,
    ProcessStartSpec,
    SeedItem,
    ServerProblem,
    ServerScan,
    SessionsSnapshot,
    SshEndpoint,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanRun,
    SwitchPlanUnsupported,
)
from presentation.machines.fakes import FakeMachineActions, settle, turn

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
NOW = datetime(2026, 12, 12, 12, 0, 0, tzinfo=UTC)
BUILD = "build-box"
LAB = "lab"


class FakeSubscriptionActions:
    """The window's calls recorded and answered from what a test sets."""

    def __init__(self) -> None:
        self.add_error: str | None = None
        self.methods: tuple[InstallMethod, ...] = (InstallMethod.NATIVE, InstallMethod.NPM)
        self.seeds: tuple[SeedItem, ...] = (SeedItem(key="codex-skills", relative_path="skills", is_folder=True),)
        self.folders: list[tuple[str | None, AgentKind, str, int]] = []
        self.extras: list[tuple[bool, bool]] = []
        """Connect to common memory and Connect to shared toolkit of each added folder."""
        self.toolkit_on = False
        """The shared toolkit is on: the form shows its switch."""
        self.seeds_beside_toolkit: tuple[SeedItem, ...] = (
            SeedItem(key="codex-config", relative_path="config.toml", is_folder=False),
        )
        """What the master offers a folder to be connected while the toolkit is on."""
        self.seed_asks: list[bool] = []
        """The toolkit switch each seed list was asked with, in order."""
        self.sign_ins: list[tuple[str | None, AgentKind]] = []
        self.renames: list[tuple[str | None, AgentKind, str]] = []
        self.rename_error: str | None = None
        self.installs: list[tuple[str | None, AgentKind, InstallMethod]] = []
        self.browsers = BrowserInventory(
            browsers=(
                InstalledBrowser(
                    browser=BrowserKind.CHROME,
                    profiles=(
                        BrowserProfileInfo(folder="Default", name="Personal", has_claude_extension=False),
                        BrowserProfileInfo(folder="Profile 2", name="Work", has_claude_extension=True),
                    ),
                ),
            )
        )
        self.created: list[tuple[BrowserKind, AgentKind, str]] = []
        self.browser_profiles: list[tuple[AgentKind, str, BrowserProfile]] = []

    async def rename_main(self, machine_id: str | None, agent: AgentKind, name: str) -> str | None:
        self.renames.append((machine_id, agent, name))
        return self.rename_error

    def sign_in(self, machine_id: str | None, agent: AgentKind) -> None:
        self.sign_ins.append((machine_id, agent))

    async def seed_choices(
        self, machine_id: str | None, agent: AgentKind, shared_toolkit: bool = True
    ) -> tuple[SeedItem, ...]:
        self.seed_asks.append(shared_toolkit)
        return self.seeds_beside_toolkit if shared_toolkit and self.toolkit_on else self.seeds

    def toolkit_enabled(self) -> bool:
        return self.toolkit_on

    async def add_folder_account(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: Sequence[SeedItem],
        shared_memory: bool = True,
        shared_toolkit: bool = True,
    ) -> str | None:
        self.folders.append((machine_id, agent, name, len(items)))
        self.extras.append((shared_memory, shared_toolkit))
        return self.add_error

    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        return "Main"

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]:
        return self.methods

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        if method == InstallMethod.NATIVE:
            return SwitchPlanRun(spec=ProcessStartSpec(file_name="sh", arguments=("-c", "install.sh"), environment={}))
        return SwitchPlanUnsupported(reason=SwitchBlock.TOOL_MISSING, tool="npm")

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        self.installs.append((machine_id, agent, method))

    async def list_browsers(self) -> BrowserInventory:
        return self.browsers

    async def create_browser_profile(
        self, browser: BrowserKind, agent: AgentKind, account_id: str
    ) -> BrowserProfile | None:
        self.created.append((browser, agent, account_id))
        return BrowserProfile(browser=browser, folder="AgentsToolkit-" + account_id)

    def local_account_id(self, agent: AgentKind, name: str) -> str | None:
        return name.lower()

    def set_browser_profile(self, agent: AgentKind, name: str, profile: BrowserProfile) -> None:
        self.browser_profiles.append((agent, name, profile))


class Box:
    """A new server's password box: what is typed, read and cleared through attach_password."""

    def __init__(self) -> None:
        self.text = ""

    def read(self) -> str:
        return self.text

    def clear(self) -> None:
        self.text = ""


def connected(machine: Machine) -> Machine:
    return Machine(
        id=machine.id,
        name=machine.name,
        endpoint=machine.endpoint,
        connection=MachineConnection(state=MachineConnectionState.CONNECTED, since=NOW),
    )


def facts(
    here: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX),
    here_signed_in: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX),
    server_signed_in: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX),
    extra: Machine | None = None,
    extra_scan: ServerScan | None = None,
) -> MachineFacts:
    """This computer ("host"), build box (connected, Claude and Codex installed) and lab (unreachable); the scan with
    what is installed and signed in here and on build box."""
    build = connected(
        Machine(id=BUILD, name="build box", endpoint=SshEndpoint(address="203.0.113.10", port=22, user="admin"))
    )
    lab = Machine(
        id=LAB,
        name="lab",
        endpoint=SshEndpoint(address="198.51.100.7", port=22, user="admin"),
        connection=MachineConnection(
            state=MachineConnectionState.UNREACHABLE, since=NOW, problem=ServerProblem.UNREACHABLE
        ),
    )
    machines = (Machine(id="local", name="host"), build, lab, *((extra,) if extra is not None else ()))
    servers = (
        ServerScan(
            machine_id=BUILD,
            read_at=NOW,
            installed=(AgentKind.CLAUDE, AgentKind.CODEX),
            signed_in=server_signed_in,
        ),
        *((extra_scan,) if extra_scan is not None else ()),
    )
    scan = SessionsSnapshot(
        sessions=(),
        usage={},
        recent=(),
        recent_folders=(),
        detailed=False,
        now=NOW,
        installed=here,
        signed_in=here_signed_in,
        servers=servers,
    )
    return MachineFacts(machines, scan)


class Wizard:
    def __init__(self, agent: AgentKind, start: MachineFacts) -> None:
        self.actions = FakeSubscriptionActions()
        self.machines = FakeMachineActions()
        self.box = Box()
        self.closed = 0
        self.model = AddSubscriptionViewModel(agent, self.actions, EN, self._server)
        self.model.close_requested.connect(self._close)
        self.model.show(start)

    def choose(self, value: str) -> None:
        self.model.choose_machine(value)

    def path(self) -> list[AddSubscriptionStep]:
        return [item.step for item in self.model.steps]

    def _server(self, embedding: AddMachineEmbedding) -> AddMachineViewModel:
        form = AddMachineViewModel(self.machines, EN, (AgentKind.CLAUDE,), embedding)
        form.address = "203.0.113.10"
        form.login = "admin"
        form.attach_password(self.box.read, self.box.clear)
        return form

    def _close(self) -> None:
        self.closed += 1


def test_the_machine_step_offers_this_computer_the_servers_and_a_new_one_saying_where_the_agent_is() -> None:
    async def scenario() -> None:
        options = Wizard(AgentKind.CODEX, facts(here=(AgentKind.CLAUDE,))).model.machine_options

        assert [option.id for option in options] == [
            "add-subscription-machine:local",
            "add-subscription-machine:" + BUILD,
            "add-subscription-machine:" + LAB,
            "add-subscription-new-server",
        ]
        assert options[0].text == "This computer (host)"
        assert options[0].detail == "Codex is not installed: the next step installs it"
        assert options[1].detail == "admin@203.0.113.10 · Codex is installed"
        assert not options[2].is_enabled
        assert "lab is not connected" in options[2].detail
        # The first machine that has the agent is chosen until the person picks one.
        assert options[1].is_checked

    asyncio.run(scenario())


def test_the_header_shows_the_path_the_choice_takes() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts(here=(AgentKind.CLAUDE,)))
        assert wizard.path() == [AddSubscriptionStep.MACHINE, AddSubscriptionStep.SUBSCRIPTION]

        wizard.choose("local")
        assert wizard.path() == [
            AddSubscriptionStep.MACHINE,
            AddSubscriptionStep.AGENT,
            AddSubscriptionStep.SUBSCRIPTION,
        ]
        assert wizard.model.steps[1].name == "Install Codex"

        wizard.choose(NEW_SERVER)
        assert len(wizard.model.steps) == 7
        assert next(item.id for item in wizard.model.steps if item.is_current) == "add-subscription-step:Machine"

        # A server that is not connected cannot be chosen.
        wizard.choose(LAB)
        assert wizard.model.machine_options[-1].is_checked

    asyncio.run(scenario())


def test_claude_starts_with_a_folder_form_that_copies_from_the_master() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CLAUDE, facts())
        wizard.choose("local")
        wizard.model.next()
        await settle()

        assert wizard.model.show_folder_form and wizard.model.show_add_button
        assert wizard.model.add_text == wizard.model.t.codex_add_button
        assert "the master Claude subscription" in wizard.model.folder.copy_field
        assert [choice.is_checked for choice in wizard.model.folder.choices] == [True]
        wizard.model.folder.name = "Team"
        wizard.model.add()
        await settle()

        # This computer's subscription goes on to its browser profile.
        assert wizard.actions.folders == [(None, AgentKind.CLAUDE, "Team", 1)]
        assert wizard.model.show_browser_form and wizard.closed == 0

    asyncio.run(scenario())


async def _added_here(agent: AgentKind = AgentKind.CLAUDE) -> Wizard:
    """A subscription "Team" added on this computer: the window is on its browser profile."""
    wizard = Wizard(agent, facts())
    wizard.choose("local")
    wizard.model.next()
    await settle()
    wizard.model.folder.name = "Team"
    wizard.model.add()
    await settle()
    return wizard


def test_a_subscription_added_here_chooses_its_browser_profile_and_done_saves_it() -> None:
    async def scenario() -> None:
        wizard = await _added_here()
        model = wizard.model

        assert model.show_browser_form and model.show_add_button and not model.show_folder_form
        assert not model.can_go_back
        assert model.add_text == EN.browser_step_done and model.close_text == EN.close
        assert "Team" in model.browser_intro and "CLAUDE_CODE_ENABLE_CFC" in model.browser_help
        assert [option.value for option in model.browser_options] == ["", "chrome/Default", "chrome/Profile 2"]
        assert model.browser_options[2].text.endswith("Claude in Chrome")
        model.choose_browser_profile("chrome/Profile 2")
        assert model.selected_browser_option == "chrome/Profile 2"
        model.add()

        profile = BrowserProfile(browser=BrowserKind.CHROME, folder="Profile 2")
        assert wizard.actions.browser_profiles == [(AgentKind.CLAUDE, "Team", profile)]
        assert wizard.closed == 1

    asyncio.run(scenario())


def test_closing_on_the_browser_profile_skips_it_and_done_with_none_saves_nothing() -> None:
    async def scenario() -> None:
        wizard = await _added_here()
        wizard.model.close()
        assert wizard.closed == 1 and wizard.actions.browser_profiles == []

        again = await _added_here()
        again.model.add()
        assert again.closed == 1 and again.actions.browser_profiles == []

    asyncio.run(scenario())


def test_new_profile_is_made_in_the_browser_and_chosen_for_the_subscription() -> None:
    async def scenario() -> None:
        wizard = await _added_here()

        wizard.model.new_browser_profile()
        await settle()

        assert wizard.actions.created == [(BrowserKind.CHROME, AgentKind.CLAUDE, "team")]
        assert wizard.model.selected_browser_option == "chrome/AgentsToolkit-team"
        assert wizard.model.can_create_browser_profile and wizard.model.can_add

    asyncio.run(scenario())


def test_without_browsers_the_note_shows_and_codex_gets_its_own_help() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts())
        wizard.actions.browsers = BrowserInventory()
        wizard.choose("local")
        wizard.model.next()
        await settle()
        wizard.model.folder.name = "Second"
        wizard.model.add()
        await settle()

        assert wizard.model.show_browser_form and wizard.model.has_no_browsers
        assert not wizard.model.can_create_browser_profile
        assert wizard.model.browser_help.startswith("The tray only opens this profile.")

    asyncio.run(scenario())


def test_codex_not_signed_in_there_signs_its_main_subscription_in_and_waits_for_the_scan_to_see_it() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts(server_signed_in=(AgentKind.CLAUDE,)))
        wizard.choose(BUILD)
        wizard.model.next()

        assert wizard.model.show_sign_in
        assert not wizard.model.show_add_button
        assert "not signed in on build box" in wizard.model.sign_in_intro
        wizard.model.sign_in()
        assert wizard.actions.sign_ins == [(BUILD, AgentKind.CODEX)]
        assert wizard.model.busy_text == EN.waiting_for_sign_in
        assert wizard.model.close_text == EN.cancel

        wizard.model.show(facts(server_signed_in=(AgentKind.CLAUDE, AgentKind.CODEX)))

        assert wizard.model.signed_in
        assert wizard.model.done_text == "Codex is signed in on build box."
        assert wizard.model.close_text == EN.close
        assert not wizard.model.is_busy
        assert not wizard.model.can_sign_in

    asyncio.run(scenario())


def test_a_name_typed_for_the_main_subscription_is_given_before_the_sign_in_and_a_refusal_stops_it() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts(server_signed_in=(AgentKind.CLAUDE,)))
        wizard.choose(BUILD)
        wizard.model.next()
        assert wizard.model.sign_in_name_hint == "Main"

        # Left empty: the name stays, the sign-in starts.
        wizard.model.sign_in()
        assert wizard.actions.renames == []
        assert len(wizard.actions.sign_ins) == 1

        wizard.actions.rename_error = EN.err_name_taken
        wizard.model.sign_in_name = " Work "
        wizard.model.sign_in()
        await asyncio.sleep(0)
        assert wizard.actions.renames == [(BUILD, AgentKind.CODEX, "Work")]
        assert wizard.model.sign_in_error == EN.err_name_taken
        assert len(wizard.actions.sign_ins) == 1

        wizard.actions.rename_error = None
        wizard.model.sign_in_name = "Work 2"
        assert not wizard.model.has_sign_in_error
        wizard.model.sign_in()
        await asyncio.sleep(0)
        assert wizard.actions.renames[-1][2] == "Work 2"
        assert len(wizard.actions.sign_ins) == 2

    asyncio.run(scenario())


def test_codex_signed_in_there_adds_another_subscription_with_a_folder_of_its_own() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts())
        wizard.choose(BUILD)
        wizard.model.next()
        await settle()

        assert wizard.model.show_folder_form
        assert wizard.model.add_text == EN.codex_add_button
        assert len(wizard.model.folder.choices) == 1
        wizard.model.folder.name = "Second"
        wizard.model.add()
        await settle()

        assert wizard.actions.folders == [(BUILD, AgentKind.CODEX, "Second", 1)]
        assert wizard.closed == 1

    asyncio.run(scenario())


def test_the_toolkit_switch_shows_while_on_asks_the_items_again_and_goes_with_the_new_subscription() -> None:
    async def scenario() -> None:
        off = Wizard(AgentKind.CODEX, facts())
        off.choose(BUILD)
        off.model.next()
        await settle()
        assert not off.model.folder.show_toolkit

        on = Wizard(AgentKind.CODEX, facts())
        on.actions.toolkit_on = True
        on.choose(BUILD)
        on.model.next()
        await settle()
        folder = on.model.folder
        assert folder.show_toolkit
        assert folder.connect_toolkit
        # Connected, the folder gets the toolkit's kinds from the toolkit: the master offers only the rest.
        assert [choice.item.key for choice in folder.choices] == ["codex-config"]

        folder.toggle_toolkit()
        await settle()
        # Not connected, the skills can be copied again.
        assert [choice.item.key for choice in folder.choices] == ["codex-skills"]
        assert on.actions.seed_asks == [True, False]

        folder.name = "Third"
        on.model.add()
        await settle()
        assert on.actions.extras == [(True, False)]

    asyncio.run(scenario())


def test_a_missing_agent_is_installed_with_the_recommended_method_then_the_window_goes_on_once_it_is_found() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts(here=(AgentKind.CLAUDE,)))
        wizard.choose("local")
        wizard.model.next()
        await settle()

        model = wizard.model
        assert model.step == AddSubscriptionStep.AGENT
        assert [option.id for option in model.method_options] == [
            "add-subscription-method:Native",
            "add-subscription-method:Npm",
        ]
        assert model.method_options[0].text == "native installer (recommended)"
        assert model.method_options[0].is_checked
        assert "sh -c install.sh" in model.install_help
        assert "not installed on this computer" in model.install_intro

        model.choose_method(InstallMethod.NPM)
        await settle()
        assert not model.can_install
        model.choose_method(InstallMethod.NATIVE)
        model.install()

        assert wizard.actions.installs == [(None, AgentKind.CODEX, InstallMethod.NATIVE)]
        assert model.busy_text == "Waiting for Codex to appear on this computer…"

        model.show(facts(here=(AgentKind.CLAUDE, AgentKind.CODEX), here_signed_in=(AgentKind.CLAUDE,)))

        assert model.step == AddSubscriptionStep.SUBSCRIPTION
        assert model.show_sign_in

    asyncio.run(scenario())


def test_a_new_server_runs_add_machine_inside_with_the_agent_ticked_and_goes_on_to_the_subscription() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts())
        model = wizard.model
        wizard.choose(NEW_SERVER)
        model.next()

        server = model.server
        assert server is not None
        assert model.is_server_steps
        assert not server.shows_step_header
        assert model.step == AddSubscriptionStep.SERVER
        assert server.can_go_back
        server.go_back()
        assert model.step == AddSubscriptionStep.MACHINE

        model.next()
        assert model.server is server
        wizard.box.text = "pw"
        server.next()
        await turn()
        server.trust()
        await turn()
        assert model.step == AddSubscriptionStep.ACCESS
        codex = next(choice for choice in server.agent_choices if choice.agent == AgentKind.CODEX)
        assert codex.is_checked and codex.is_locked
        server.toggle_agent(AgentKind.CODEX)
        assert next(choice for choice in server.agent_choices if choice.agent == AgentKind.CODEX).is_checked
        assert server.required_agent_note == "Codex stays ticked: the new subscription needs it."

        stored = Machine(id="new-box", name="new box", endpoint=SshEndpoint(address="203.0.113.20", port=22, user="u"))
        wizard.machines.run = asyncio.get_running_loop().create_future()
        server.check()
        await turn()
        server.set_up()
        await turn()
        assert model.is_running
        wizard.machines.run.set_result(MachineRunOutcome(machine=stored, kept_packages=()))
        await turn()

        assert AgentKind.CODEX in wizard.machines.set_ups[0][2].agents
        assert server.can_continue
        server.go_on()

        assert model.step == AddSubscriptionStep.SUBSCRIPTION
        assert model.form == SubscriptionForm.WAITING
        assert model.busy_text == "Waiting for new box to connect…"
        assert all(item.is_done for item in model.steps if item.step != AddSubscriptionStep.SUBSCRIPTION)

        new_scan = ServerScan(
            machine_id="new-box",
            read_at=NOW,
            installed=(AgentKind.CLAUDE, AgentKind.CODEX),
            signed_in=(AgentKind.CLAUDE,),
        )
        model.show(facts(extra=connected(stored), extra_scan=new_scan))
        assert model.show_sign_in

    asyncio.run(scenario())


def test_closing_the_window_ends_a_new_server_s_setup_session_and_empties_the_password_box() -> None:
    async def scenario() -> None:
        wizard = Wizard(AgentKind.CODEX, facts())
        wizard.choose(NEW_SERVER)
        wizard.model.next()
        server = wizard.model.server
        assert server is not None
        wizard.box.text = "pw"
        server.next()
        await turn()
        server.trust()
        await turn()
        server.check()
        await settle()

        wizard.model.closed()

        assert wizard.machines.ended == ["session-1"]
        assert wizard.box.text == ""

    asyncio.run(scenario())


def test_nothing_can_go_on_before_the_scan_says_what_is_installed() -> None:
    async def scenario() -> None:
        model = Wizard(AgentKind.CODEX, NO_FACTS).model

        assert model.machine_options[0].text == "This computer"
        assert model.machine_options[0].detail == EN.reading_machine
        assert not model.can_next

    asyncio.run(scenario())


def test_the_texts_follow_the_language() -> None:
    async def scenario() -> None:
        model = Wizard(AgentKind.ANTIGRAVITY, facts()).model

        model.show_texts(RU)

        assert model.title == "Добавить подписку Antigravity"
        assert model.steps[0].name == "Машина"
        assert model.machine_options[-1].text == "Новый сервер…"

    asyncio.run(scenario())
