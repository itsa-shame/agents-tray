"""A long list that builds only the rows in sight (the Windows client's ItemsRepeater in the memory browser), over
Gtk.ListView: a widget per row from `build`, made when the row scrolls in and dropped when it scrolls out."""

from __future__ import annotations

from collections.abc import Callable, Sequence

from gi.repository import GObject, Gtk


class RowList[R]:
    def __init__(self, build: Callable[[R], Gtk.Widget], name: str | None = None) -> None:
        self._build = build
        self._rows: tuple[R, ...] = ()
        self._shown: dict[int, Gtk.Widget] = {}
        """The widgets in sight by their row's place."""
        self._places = Gtk.StringList()
        factory = Gtk.SignalListItemFactory()
        factory.connect("bind", self._on_bind)
        factory.connect("unbind", self._on_unbind)
        self.widget = Gtk.ListView(model=Gtk.NoSelection(model=self._places), factory=factory)
        self.widget.add_css_class("at-row-list")
        if name:
            self.widget.set_name(name)

    @property
    def rows(self) -> tuple[R, ...]:
        return self._rows

    def show(self, rows: Sequence[R]) -> None:
        """Other rows: the list is built again."""
        self._rows = tuple(rows)
        self._places.splice(0, self._places.get_n_items(), [str(place) for place in range(len(self._rows))])

    def restyle(self, rows: Sequence[R], show: Callable[[Gtk.Widget, R], None]) -> None:
        """The same rows with another look (which one is chosen): `show` puts it on the widgets in sight, so the list
        keeps its place and no row flashes."""
        self._rows = tuple(rows)
        for place, widget in self._shown.items():
            show(widget, self._rows[place])

    def _on_bind(self, _factory: Gtk.SignalListItemFactory, item: GObject.Object) -> None:
        if not isinstance(item, Gtk.ListItem):
            return
        # The row's own button is what is clicked and focused, not the list's cell around it.
        item.set_activatable(False)
        item.set_focusable(False)
        place = item.get_position()
        widget = self._build(self._rows[place])
        self._shown[place] = widget
        item.set_child(widget)

    def _on_unbind(self, _factory: Gtk.SignalListItemFactory, item: GObject.Object) -> None:
        if not isinstance(item, Gtk.ListItem):
            return
        place = item.get_position()
        if self._shown.get(place) is item.get_child():
            self._shown.pop(place, None)
        item.set_child(None)
