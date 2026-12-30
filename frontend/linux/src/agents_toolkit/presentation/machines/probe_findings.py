"""What a probe found, as the Add machine window's check lists it (docs/remote-agents/PLAN.md, Setting a machine up,
step 3; the Windows client's Components/Machines/Helpers/ProbeFindings.cs): the system, how the login reaches root, the
free space, and what setup will install — the packages the server lacks, the tray's server part and the agents chosen.
What a probe could not tell is left out."""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.domain import agents
from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.machines.models import ProbeFinding
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentKind, MachineProbe

_BYTES_PER_MEGABYTE = 1024 * 1024


def of(probe: MachineProbe, chosen: Sequence[AgentKind], texts: Texts) -> tuple[ProbeFinding, ...]:
    findings: list[ProbeFinding] = []
    system = system_text(probe)
    if system is not None:
        findings.append(ProbeFinding(texts.finding_system, system))
    if probe.root_access is not None:
        findings.append(ProbeFinding(texts.finding_root, texts.root_access_text(probe.root_access)))
    if probe.free_megabytes > 0:
        space = formatting.size(probe.free_megabytes * _BYTES_PER_MEGABYTE, texts.language)
        findings.append(ProbeFinding(texts.finding_space, space))
    findings.append(ProbeFinding(texts.finding_install, install_text(probe, chosen, texts)))
    return tuple(findings)


def system_text(probe: MachineProbe) -> str | None:
    """ "Ubuntu 26.04 LTS (x86_64)": the release's own name, else its id and version; the processor after it."""
    name = probe.os_name or " ".join(part for part in (probe.os_id, probe.os_version) if part)
    if not name:
        return probe.cpu
    return f"{name} ({probe.cpu})" if probe.cpu else name


def install_text(probe: MachineProbe, chosen: Sequence[AgentKind], texts: Texts) -> str:
    """ "packages: tmux, git; the tray's server part (account agents-toolkit); Claude Code, Codex"."""
    parts: list[str] = []
    if probe.missing_packages:
        parts.append(texts.format_with(texts.install_packages, ", ".join(probe.missing_packages)))
    parts.append(texts.install_server_part)
    if chosen:
        parts.append(", ".join(agents.display_name(agent) for agent in chosen))
    return "; ".join(parts)
