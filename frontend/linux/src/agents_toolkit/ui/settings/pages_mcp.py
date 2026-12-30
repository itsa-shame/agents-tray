"""Settings › Agents › MCP server (WinUI/Components/Mcp/McpPage.xaml, docs/open-session/PLAN.md): what agents may do
with other agents through the tray's own MCP server. The user's tokens for it get their place here
(docs/server-access/PLAN.md, step 3)."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.settings.controls import Binder, Check, OptionRow
from agents_toolkit.ui.settings.layout import HELP_MARGIN, SECTION_MARGIN, caption, match_label, set_match, spaced


class McpPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._help = caption(HELP_MARGIN, name="mcp-help")
        self._field = spaced(match_label("at-body"), SECTION_MARGIN)
        self._open_sessions = OptionRow("agents-open-sessions")
        self._run_headless = OptionRow("agents-run-headless")
        self._sessions_help = caption(HELP_MARGIN, name="agent-sessions-help")
        for child in (
            self._help,
            self._field,
            self._open_sessions.button,
            self._run_headless.button,
            self._sessions_help,
        ):
            self.append(child)
        opens = Check(self._open_sessions.button, lambda: model.agents_open_sessions, model.toggle_agents_open_sessions)
        runs = Check(self._run_headless.button, lambda: model.agents_run_headless, model.toggle_agents_run_headless)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "agents_open_sessions", opens.refresh)
        binder.watch(model, "agents_run_headless", runs.refresh)
        binder.watch(model, "highlight", lambda: set_match(self._field, model.highlight.mcp))

    def _texts(self) -> None:
        t = self._model.t
        self._help.set_label(t.mcp_help)
        self._field.set_label(t.agent_sessions_field)
        self._open_sessions.show(t.agents_open_sessions)
        self._run_headless.show(t.agents_run_headless)
        self._sessions_help.set_label(t.agent_sessions_help)
