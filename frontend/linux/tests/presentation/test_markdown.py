"""The Markdown agents write, read into blocks (the Windows client's MarkdownTests.cs, the same cases)."""

from __future__ import annotations

from agents_toolkit.presentation.markdown import BlockKind, Inline, inlines, parse


def _blocks(text: str) -> list[tuple[BlockKind, int, str, str]]:
    return [(block.kind, block.level, block.marker, block.text) for block in parse(text)]


def test_blocks_are_read_by_their_marks() -> None:
    text = (
        "## Порты\r\none\r\ntwo\r\n\r\n- a\r\n  goes on\r\n  - b\r\n1. c\r\n- [x] done\r\n\r\n> said\r\n\r\n---\r\nend"
    )
    assert _blocks(text) == [
        (BlockKind.HEADING, 2, "", "Порты"),
        (BlockKind.PARAGRAPH, 0, "", "one two"),
        (BlockKind.LIST_ITEM, 0, "•", "a goes on"),
        (BlockKind.LIST_ITEM, 1, "•", "b"),
        (BlockKind.LIST_ITEM, 0, "1.", "c"),
        (BlockKind.LIST_ITEM, 0, "☑", "done"),
        (BlockKind.QUOTE, 0, "", "said"),
        (BlockKind.RULE, 0, "", ""),
        (BlockKind.PARAGRAPH, 0, "", "end"),
    ]


def test_code_keeps_its_lines_and_marks_and_an_open_fence_holds_the_rest() -> None:
    assert _blocks("```sh\n# not a heading\n  **x**\n```\nafter") == [
        (BlockKind.CODE, 0, "", "# not a heading\n  **x**"),
        (BlockKind.PARAGRAPH, 0, "", "after"),
    ]
    assert _blocks("```\na\nb") == [(BlockKind.CODE, 0, "", "a\nb")]


def test_a_table_lines_its_columns_up() -> None:
    (block,) = parse("| Name | Port |\n|---|:-:|\n| site | `8080` |\n| a | 1 |")
    assert block.text == "Name  Port\n────  ────\nsite  8080\na     1"


def test_a_lines_look_is_read_and_names_with_underscores_stay() -> None:
    assert inlines("**Why:** the `a_b **c**` of snake_case_name, 2 * 3 * 4, *slanted* [[other-page]]") == (
        Inline("Why:", is_bold=True),
        Inline(" the "),
        Inline("a_b **c**", is_code=True),
        Inline(" of snake_case_name, 2 * 3 * 4, "),
        Inline("slanted", is_italic=True),
        Inline(" "),
        Inline("other-page", is_italic=True),
    )
    assert inlines("**_both_**") == (Inline("both", is_bold=True, is_italic=True),)


def test_only_web_addresses_lead_anywhere_and_html_is_text() -> None:
    assert inlines("[docs](https://example.com/a) [file](file:///C:/x.exe) https://example.com/b.") == (
        Inline("docs", url="https://example.com/a"),
        Inline(" "),
        Inline("file"),
        Inline(" "),
        Inline("https://example.com/b", url="https://example.com/b"),
        Inline("."),
    )
    assert parse("<script>x</script>")[0].text == "<script>x</script>"
