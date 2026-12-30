"""The launch apps the Method page tests find: the system's terminal, another terminal, an IDE with the plugin and
one without it."""

from __future__ import annotations

from agents_toolkit.domain import launch_methods
from agents_toolkit.protocol.models import LaunchApp, LaunchAppKind, LaunchAppsSnapshot, LaunchHelperState

APPS = LaunchAppsSnapshot(
    apps=(
        LaunchApp(
            id=launch_methods.LINUX_TERMINAL,
            kind=LaunchAppKind.TERMINAL,
            name="kitty",
            path="/usr/bin/kitty",
            helper=LaunchHelperState.NOT_NEEDED,
        ),
        LaunchApp(
            id="foot",
            kind=LaunchAppKind.TERMINAL,
            name="foot",
            path="/usr/bin/foot",
            helper=LaunchHelperState.NOT_NEEDED,
        ),
        LaunchApp(
            id="vscode",
            kind=LaunchAppKind.VS_CODE,
            name="Visual Studio Code",
            path="/usr/bin/code",
            version="1.106.0",
            helper=LaunchHelperState.INSTALLED,
        ),
        LaunchApp(
            id="webstorm",
            kind=LaunchAppKind.JET_BRAINS,
            name="WebStorm 2026.3",
            path="/opt/webstorm/bin/webstorm",
            version="2026.3",
            helper=LaunchHelperState.MISSING,
        ),
    ),
    system_id=launch_methods.LINUX_TERMINAL,
)
