"""Where one of the app's own menus goes inside its page (UI/Components/Menus/Models/MenuFrame.cs)."""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class MenuFrame:
    """The menu's place and size inside its page, and how tall its list may be (the rest scrolls).

    list_height: the height the list gets inside the frame; less than its content when the menu scrolls.
    """

    left: float
    top: float
    width: float
    height: float
    list_height: float

    def scrolls(self, content_height: float) -> bool:
        return self.list_height < content_height
