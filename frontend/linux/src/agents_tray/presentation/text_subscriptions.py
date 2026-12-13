"""The texts of the Add subscription window (docs/remote-agents/ui.md, Add subscription; the Windows client's
Resources/Texts.Subscriptions.cs): its steps, the machine choice, the agent's install, the subscription's forms and the
waits. A place ("on this computer", "on build box") is a text of its own, so a sentence reads the same in both
languages."""

from __future__ import annotations

from agents_tray.presentation.text_base import Text, TextsBase
from agents_tray.protocol.models import AgentKind


class SubscriptionTexts(TextsBase):
    __slots__ = ()

    # The steps (Add machine's own come from MachineTexts).
    step_machine = Text("StepMachine")
    step_agent = Text("StepAgent")
    step_subscription = Text("StepSubscription")

    # The machine step.
    machine_step_help = Text("MachineStepHelp")
    new_server_option = Text("NewServerOption")
    new_server_note = Text("NewServerNote")
    agent_there = Text("AgentThere")
    agent_missing = Text("AgentMissing")
    reading_machine = Text("ReadingMachine")
    on_this_computer = Text("OnThisComputer")
    on_machine = Text("OnMachine")
    agent_required_note = Text("AgentRequiredNote")

    # The agent's install.
    install_agent_intro = Text("InstallAgentIntro")
    reading_install_methods = Text("ReadingInstallMethods")
    waiting_for_install = Text("WaitingForInstall")
    install_methods_failed = Text("InstallMethodsFailed")
    install_no_method = Text("InstallNoMethod")

    # The subscription.
    token_on_server_note = Text("TokenOnServerNote")
    sign_in_intro = Text("SignInIntro")
    sign_in_name_help = Text("SignInNameHelp")
    waiting_for_sign_in = Text("WaitingForSignIn")
    signed_in_done = Text("SignedInDone")
    waiting_for_machine = Text("WaitingForMachine")

    def add_subscription_for(self, agent: AgentKind) -> str:
        """The window's title and the menus' tooltip for an agent: "Add Codex subscription"."""
        match agent:
            case AgentKind.CLAUDE:
                return self.text("AddClaudeSubscription")
            case AgentKind.ANTIGRAVITY:
                return self.text("AddAntigravitySubscription")
            case _:
                return self.text("AddCodexSubscription")
