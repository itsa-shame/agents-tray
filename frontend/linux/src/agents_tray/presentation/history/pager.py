"""The page numbers a pager shows, 0-based: the first, the last, the current one and its neighbours, None for a gap
(UI/Components/History/Helpers/Pager.cs)."""

from __future__ import annotations


def pages(current: int, count: int) -> tuple[int | None, ...]:
    if count <= 1:
        return (0,)

    shown = sorted({0, count - 1, *(page for page in (current - 1, current, current + 1) if 0 <= page < count)})
    result: list[int | None] = []
    previous: int | None = None
    for page in shown:
        if previous is not None and page - previous == 2:
            result.append(previous + 1)
        elif previous is not None and page - previous > 2:
            result.append(None)
        result.append(page)
        previous = page
    return tuple(result)
