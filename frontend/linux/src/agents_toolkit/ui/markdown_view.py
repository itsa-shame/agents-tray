"""A Markdown text as a person reads it (presentation/markdown.py; the Windows client's
Common/Controls/MarkdownView.cs), in one selectable flow. The text view's own words are the blocks'; a web
link opens in the browser on a click."""

from __future__ import annotations

import logging

from gi.repository import Gdk, Gio, GLib, Gtk, Pango

from agents_toolkit.presentation import markdown
from agents_toolkit.presentation.markdown import Block, BlockKind, Inline

_log = logging.getLogger(__name__)

_LIST_INDENT = 18
_BLOCK_GAP = 8
_HEADING_SCALES = (1.55, 1.35, 1.15, 1.07, 1.0, 1.0)
"""A heading's size against the body's, from the first level down."""
_RULE = "─" * 24


class MarkdownView(Gtk.TextView):
    def __init__(self, name: str | None = None) -> None:
        super().__init__(
            editable=False,
            cursor_visible=False,
            wrap_mode=Gtk.WrapMode.WORD_CHAR,
            left_margin=4,
            right_margin=12,
            top_margin=2,
            bottom_margin=2,
        )
        self.add_css_class("at-body")
        self.add_css_class("at-markdown")
        if name:
            self.set_name(name)
        self._shown: str | None = None
        self._links: dict[Gtk.TextTag, str] = {}
        click = Gtk.GestureClick()
        click.connect("released", self._on_click)
        self.add_controller(click)
        motion = Gtk.EventControllerMotion()
        motion.connect("motion", self._on_motion)
        self.add_controller(motion)

    def show_markdown(self, text: str) -> None:
        if text == self._shown:
            return
        self._shown = text
        self._links = {}
        buffer = Gtk.TextBuffer()
        blocks = markdown.parse(text)
        for index, block in enumerate(blocks):
            start = buffer.get_char_count()
            self._add(buffer, block, index == len(blocks) - 1)
            # A code block's lines stand close together, its last one too: what follows it keeps the distance.
            if index > 0 and blocks[index - 1].kind is BlockKind.CODE:
                after = _tag(buffer, "after-code", pixels_above_lines=_BLOCK_GAP)
                buffer.apply_tag(after, buffer.get_iter_at_offset(start), buffer.get_iter_at_offset(start + 1))
        self.set_buffer(buffer)

    def _add(self, buffer: Gtk.TextBuffer, block: Block, last: bool) -> None:
        tag = _block_tag(buffer, block)
        if block.kind is BlockKind.LIST_ITEM:
            self._insert(buffer, Inline(f"{block.marker}\u2002"), tag)
        elif block.kind is BlockKind.RULE:
            self._insert(buffer, Inline(_RULE), tag)
        for inline in block.inlines:
            self._insert(buffer, inline, tag)
        if not last:
            _append(buffer, "\n", [tag])

    def _insert(self, buffer: Gtk.TextBuffer, inline: Inline, block: Gtk.TextTag) -> None:
        tags = [block]
        if inline.is_bold:
            tags.append(_tag(buffer, "bold", weight=Pango.Weight.SEMIBOLD))
        if inline.is_italic:
            tags.append(_tag(buffer, "italic", style=Pango.Style.ITALIC))
        if inline.is_code:
            tags.append(_tag(buffer, "code", family="monospace", scale=0.88))
        if inline.url is not None:
            link = buffer.create_tag(None, underline=Pango.Underline.SINGLE)
            self._links[link] = inline.url
            tags.append(link)
        _append(buffer, inline.text, tags)

    def _link_at(self, x: float, y: float) -> str | None:
        at_x, at_y = self.window_to_buffer_coords(Gtk.TextWindowType.WIDGET, int(x), int(y))
        found, place = self.get_iter_at_location(at_x, at_y)
        if not found:
            return None
        return next((self._links[tag] for tag in place.get_tags() if tag in self._links), None)

    def _on_click(self, _gesture: Gtk.GestureClick, _presses: int, x: float, y: float) -> None:
        # The end of a selection over a link is no click on it.
        if self.get_buffer().get_has_selection():
            return
        url = self._link_at(x, y)
        if url is not None:
            root = self.get_root()
            Gtk.UriLauncher(uri=url).launch(root if isinstance(root, Gtk.Window) else None, None, _launched)

    def _on_motion(self, _motion: Gtk.EventControllerMotion, x: float, y: float) -> None:
        self.set_cursor(Gdk.Cursor.new_from_name("pointer" if self._link_at(x, y) is not None else "text"))


def _launched(launcher: Gtk.UriLauncher | None, result: Gio.AsyncResult) -> None:
    try:
        if launcher is not None:
            launcher.launch_finish(result)
    except GLib.Error as error:
        _log.warning("a page's link did not open: %s", error.message)


def _append(buffer: Gtk.TextBuffer, text: str, tags: list[Gtk.TextTag]) -> None:
    start = buffer.get_char_count()
    buffer.insert(buffer.get_end_iter(), text)
    for tag in tags:
        buffer.apply_tag(tag, buffer.get_iter_at_offset(start), buffer.get_end_iter())


def _tag(buffer: Gtk.TextBuffer, name: str, **look: object) -> Gtk.TextTag:
    """The buffer's tag of that name, made once."""
    known = buffer.get_tag_table().lookup(name)
    return known if known is not None else buffer.create_tag(name, **look)


def _block_tag(buffer: Gtk.TextBuffer, block: Block) -> Gtk.TextTag:
    match block.kind:
        case BlockKind.HEADING:
            level = min(max(block.level, 1), len(_HEADING_SCALES))
            return _tag(
                buffer,
                f"heading-{level}",
                scale=_HEADING_SCALES[level - 1],
                weight=Pango.Weight.SEMIBOLD,
                pixels_above_lines=_BLOCK_GAP // 2,
                pixels_below_lines=_BLOCK_GAP,
            )
        case BlockKind.LIST_ITEM:
            return _tag(
                buffer,
                f"list-{block.level}",
                left_margin=_LIST_INDENT * (block.level + 1),
                indent=-_LIST_INDENT,
                pixels_below_lines=_BLOCK_GAP // 2,
            )
        case BlockKind.QUOTE:
            return _tag(
                buffer, "quote", left_margin=_LIST_INDENT, style=Pango.Style.ITALIC, pixels_below_lines=_BLOCK_GAP
            )
        case BlockKind.CODE:
            return _tag(buffer, "code-block", left_margin=_LIST_INDENT // 2)
        case _:
            return _tag(buffer, "paragraph", pixels_below_lines=_BLOCK_GAP)
