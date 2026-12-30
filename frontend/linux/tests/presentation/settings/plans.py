"""The backend's plans the versions page tests need, as the backend makes them (backend: Core/Services/Installations/
Plans/SwitchPlans.cs, InstallPlans.cs; only the cases the tests use)."""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.domain import installations
from agents_toolkit.protocol.models import (
    AgentInstall,
    InstallMethod,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanRun,
    SwitchPlanUnsupported,
)

CLAUDE_METHODS_ON_MACOS: tuple[InstallMethod, ...] = (InstallMethod.NATIVE, InstallMethod.NPM, InstallMethod.HOMEBREW)
"""InstallPlans.Methods(Claude, macOS): its own installer, npm, Homebrew's cask."""


def run(file_name: str, *arguments: str) -> SwitchPlanRun:
    return SwitchPlanRun(spec=installations.process_spec_of(file_name, *arguments))


def switch_on_linux(find_tool: Callable[[str], str | None]) -> Callable[[AgentInstall, str], SwitchPlan]:
    """SwitchPlans.For(install, version, Linux, find_tool) for the methods the tests use."""

    def plan(install: AgentInstall, version: str) -> SwitchPlan:
        match install.method:
            case InstallMethod.NATIVE:
                return run(install.executable, "install", version)
            case InstallMethod.NPM:
                npm = find_tool("npm")
                if npm is None:
                    return SwitchPlanUnsupported(reason=SwitchBlock.TOOL_MISSING, tool="npm")
                prefix = install.executable.rsplit("/", 2)[0]
                return run(npm, "install", "--global", "--prefix", prefix, f"{install.package_id}@{version}")
            case InstallMethod.HOMEBREW:
                return SwitchPlanUnsupported(reason=SwitchBlock.HOMEBREW_KEEPS_NEWEST)
            case InstallMethod.SYSTEM_PACKAGE:
                return SwitchPlanUnsupported(reason=SwitchBlock.SYSTEM_PACKAGE)
            case _:
                return SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)

    return plan


def claude_install_on_macos(find_tool: Callable[[str], str | None]) -> Callable[[InstallMethod], SwitchPlan]:
    """InstallPlans.For(Claude, method, macOS, find_tool)."""

    def with_tool(tool: str, plan: Callable[[str], SwitchPlan]) -> SwitchPlan:
        path = find_tool(tool)
        return plan(path) if path is not None else SwitchPlanUnsupported(reason=SwitchBlock.TOOL_MISSING, tool=tool)

    def plan(method: InstallMethod) -> SwitchPlan:
        match method:
            case InstallMethod.NPM:
                return with_tool("npm", lambda npm: run(npm, "install", "--global", "@anthropic-ai/claude-code"))
            case InstallMethod.HOMEBREW:
                return with_tool("brew", lambda brew: run(brew, "install", "--cask", "claude-code"))
            case InstallMethod.NATIVE:
                return with_tool(
                    "curl",
                    lambda _: with_tool(
                        "bash", lambda _: run("/bin/sh", "-c", "curl -fsSL https://claude.ai/install.sh | bash")
                    ),
                )
            case _:
                return SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)

    return plan
