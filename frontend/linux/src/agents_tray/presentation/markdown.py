"""The part of Markdown that agents write in their notes, read into blocks to be shown (the Windows client's
Common/Text/Markdown.cs): headings, paragraphs, lists with check boxes, quotes, fenced code, tables, rules; bold,
italic, code and links, the wiki's `[[page]]` among them. Anything else, HTML included, stays the text it is: nothing of
a page is lost or run."""

from __future__ import annotations

import enum
import re
from dataclasses import dataclass, replace
from urllib.parse import urlsplit

_INDENT = 2
"""How many spaces make a list item one deeper."""

_MAX_DEPTH = 6


class BlockKind(enum.Enum):
    PARAGRAPH = "Paragraph"
    HEADING = "Heading"
    LIST_ITEM = "ListItem"
    QUOTE = "Quote"
    CODE = "Code"
    """Lines shown as they are, in the fixed-width font: a fenced block, or a table with its columns lined up."""
    RULE = "Rule"


@dataclass(frozen=True, slots=True)
class Inline:
    """A stretch of a line in one look."""

    text: str
    is_bold: bool = False
    is_italic: bool = False
    is_code: bool = False
    url: str | None = None
    """Where a link leads; None for text that is none."""


@dataclass(frozen=True, slots=True)
class Block:
    kind: BlockKind
    inlines: tuple[Inline, ...] = ()
    level: int = 0
    """A heading's level from 1; a list item's depth from 0."""
    marker: str = ""
    """What stands before a list item: "•", "1.", "☐", "☑"."""

    @property
    def text(self) -> str:
        return "".join(inline.text for inline in self.inlines)


_FENCE = re.compile(r"^\s*(?P<mark>```|~~~)")
_HEADING = re.compile(r"^ {0,3}(?P<marks>#{1,6})\s+(?P<text>.*?)\s*#*\s*$")
_RULE = re.compile(r"^ {0,3}(?:-(?:\s*-){2,}|\*(?:\s*\*){2,}|_(?:\s*_){2,})\s*$")
_QUOTE = re.compile(r"^\s*>\s?(?P<text>.*)$")
_ITEM = re.compile(
    r"^(?P<indent>[ \t]*)(?P<mark>[-*+]|[0-9]{1,4}[.)])\s+(?:\[(?P<box>[ xX])\]\s+)?(?P<text>.*)$",
)
_TABLE_LINE = re.compile(r"^[\s|:-]*-[\s|:-]*$")

# Code first, so nothing inside it is read; an underscore marks only at a word's edge (snake_case stays).
_LOOK = re.compile(
    r"`(?P<code>[^`]+)`"
    r"|\[\[(?P<wiki>[^\[\]]+)\]\]"
    r"|!?\[(?P<label>[^\[\]]+)\]\((?P<url>[^()\s]+)\)"
    r"|(?P<bare>https?://[^\s<>()\[\]`*]+[^\s<>()\[\]`*.,;:!?])"
    r"|\*\*(?P<bold>[^\s*](?:.*?[^\s])?)\*\*"
    r"|(?<!\w)__(?P<bold2>[^\s_](?:.*?[^\s])?)__(?!\w)"
    r"|(?<![\w*])\*(?P<italic>[^\s*](?:[^*]*[^\s*])?)\*(?![\w*])"
    r"|(?<!\w)_(?P<italic2>[^\s_](?:[^_]*[^\s_])?)_(?!\w)"
)


def parse(text: str) -> tuple[Block, ...]:
    lines = text.replace("\r\n", "\n").replace("\r", "\n").split("\n")
    blocks: list[Block] = []
    at = 0
    while at < len(lines):
        line = lines[at]
        if not line.strip():
            at += 1
            continue
        fence = _FENCE.match(line)
        if fence is not None:
            block, at = _fenced(lines, at, fence["mark"])
        elif _is_table(lines, at):
            block, at = _table(lines, at)
        else:
            block = _single(line)
            if block is None:
                more, at = _continued(lines, at + 1)
                block = Block(BlockKind.PARAGRAPH, inlines(line.strip() + more))
            elif block.kind in (BlockKind.LIST_ITEM, BlockKind.QUOTE):
                # A list item or a quote goes on in the lines under it.
                more, at = _continued(lines, at + 1)
                block = replace(block, inlines=inlines(block.text + more))
            else:
                at += 1
        blocks.append(block)
    return tuple(blocks)


def inlines(text: str) -> tuple[Inline, ...]:
    """The line's stretches by their look."""
    return tuple(_read(text, False, False))


def _read(text: str, bold: bool, italic: bool) -> list[Inline]:
    into: list[Inline] = []
    at = 0
    for match in _LOOK.finditer(text):
        if match.start() > at:
            into.append(Inline(text[at : match.start()], bold, italic))
        at = match.end()
        if match["code"] is not None:
            into.append(Inline(match["code"], bold, italic, True))
        elif match["wiki"] is not None:
            into.append(Inline(match["wiki"], bold, True))
        elif match["url"] is not None:
            into.append(Inline(match["label"], bold, italic, url=_safe(match["url"])))
        elif match["bare"] is not None:
            into.append(Inline(match["bare"], bold, italic, url=_safe(match["bare"])))
        elif (strong := match["bold"] or match["bold2"]) is not None:
            into.extend(_read(strong, True, italic))
        else:
            into.extend(_read(match["italic"] or match["italic2"], bold, True))
    if at < len(text):
        into.append(Inline(text[at:], bold, italic))
    return into


def _safe(url: str) -> str | None:
    """The address when it is a web page's; a link to anything else is shown and leads nowhere."""
    try:
        parts = urlsplit(url)
    except ValueError:
        return None
    return url if parts.scheme in ("http", "https") and parts.netloc else None


def _single(line: str) -> Block | None:
    """A block a line starts by itself; None for a paragraph's line."""
    heading = _HEADING.match(line)
    if heading is not None:
        return Block(BlockKind.HEADING, inlines(heading["text"]), len(heading["marks"]))
    if _RULE.match(line):
        return Block(BlockKind.RULE)
    quote = _QUOTE.match(line)
    if quote is not None:
        return Block(BlockKind.QUOTE, (Inline(quote["text"]),))
    item = _ITEM.match(line)
    if item is None:
        return None
    mark, box = item["mark"], item["box"]
    marker = mark if mark[0].isdigit() else "•"
    if box is not None:
        marker = "☐" if box == " " else "☑"
    depth = len(item["indent"].replace("\t", "  ")) // _INDENT
    return Block(BlockKind.LIST_ITEM, (Inline(item["text"]),), min(depth, _MAX_DEPTH), marker)


def _continued(lines: list[str], at: int) -> tuple[str, int]:
    """The lines that belong to the block above: up to an empty one or one that starts a block."""
    more = ""
    while (
        at < len(lines)
        and lines[at].strip()
        and not _FENCE.match(lines[at])
        and not _is_table(lines, at)
        and _single(lines[at]) is None
    ):
        more += " " + lines[at].strip()
        at += 1
    return more, at


def _fenced(lines: list[str], at: int, mark: str) -> tuple[Block, int]:
    at += 1
    start = at
    # One that never closes holds the rest of the text.
    while at < len(lines) and not lines[at].lstrip().startswith(mark):
        at += 1
    return _code(lines[start:at]), at + 1


def _is_table(lines: list[str], at: int) -> bool:
    return (
        "|" in lines[at]
        and at + 1 < len(lines)
        and "|" in lines[at + 1]
        and _TABLE_LINE.match(lines[at + 1]) is not None
    )


def _table(lines: list[str], at: int) -> tuple[Block, int]:
    """A table as fixed-width lines with its columns lined up; the line under its header stays."""
    rows = [_cells(lines[at])]
    at += 2
    while at < len(lines) and "|" in lines[at]:
        rows.append(_cells(lines[at]))
        at += 1
    widths = [
        max(len(row[column]) if column < len(row) else 0 for row in rows) for column in range(max(map(len, rows)))
    ]
    shown = ["  ".join(cell.ljust(width) for cell, width in zip(row, widths, strict=False)).rstrip() for row in rows]
    shown.insert(1, "  ".join("─" * max(1, width) for width in widths))
    return _code(shown), at


def _cells(line: str) -> list[str]:
    """The words of a table's cells: bold and code have no look in the fixed-width lines."""
    return ["".join(inline.text for inline in inlines(cell.strip())) for cell in line.strip().strip("|").split("|")]


def _code(lines: list[str]) -> Block:
    return Block(BlockKind.CODE, (Inline("\n".join(lines), is_code=True),))
