"""How much a state wants the user (its colour): nothing, a wait, a look, an action (the Windows client's
Common/StateLevel.cs). The machines' and folders' states carry one; the view picks the colour."""

from __future__ import annotations

import enum


class StateLevel(enum.Enum):
    NORMAL = "normal"
    BUSY = "busy"
    CAUTION = "caution"
    CRITICAL = "critical"
