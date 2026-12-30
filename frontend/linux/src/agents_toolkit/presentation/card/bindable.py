"""C#'s ObservableObject.Set / SetList for the view models of the card, the history and the menus
(UI/Common/ObservableObject.cs).

A property `name` keeps its value in the attribute `_name`; `_set(name, value)` replaces it and tells the watchers only
when the new value differs. Lists are tuples here, so `==` compares them item by item, as SetList's SequenceEqual does.
"""

from __future__ import annotations

from agents_toolkit.presentation.observable import Observable


class Bindable(Observable):
    def _set(self, name: str, value: object) -> bool:
        """Stores `value` as the property `name` and raises `changed(name)`; False (and nothing raised) when equal."""
        attribute = "_" + name
        if getattr(self, attribute) == value:
            return False
        setattr(self, attribute, value)
        self.changed(name)
        return True
