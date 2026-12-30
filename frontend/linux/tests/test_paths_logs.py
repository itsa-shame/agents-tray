from __future__ import annotations

import logging
from pathlib import Path

from agents_toolkit.logs import RETAINED_FILES, RollingFileHandler, SerilogFormatter
from agents_toolkit.paths import AppPaths


def test_the_data_folder_follows_an_absolute_xdg_data_home_only(tmp_path: Path) -> None:
    home, xdg = tmp_path / "user", tmp_path / "xdg"

    assert AppPaths.for_home(home, None).data_dir == home / ".local/share/AgentsToolkit"
    assert AppPaths.for_home(home, "relative/share").data_dir == home / ".local/share/AgentsToolkit"
    assert AppPaths.for_home(home, str(xdg)).instance_dir == xdg / "AgentsToolkit/instance"
    assert AppPaths.for_home(home, " ").backend_dir == home / ".local/share/AgentsToolkit/backend"


def test_an_older_version_s_folder_is_used_until_there_is_a_new_one(tmp_path: Path) -> None:
    (tmp_path / "AgentsTray").mkdir()
    assert AppPaths.for_home(tmp_path, str(tmp_path)).data_dir == tmp_path / "AgentsTray"

    (tmp_path / "AgentsToolkit").mkdir()
    assert AppPaths.for_home(tmp_path, str(tmp_path)).data_dir == tmp_path / "AgentsToolkit"


def _record(message: str, level: int = logging.INFO) -> logging.LogRecord:
    return logging.LogRecord("agents_toolkit.app", level, __file__, 1, message, None, None)


def test_a_line_reads_like_serilog_s() -> None:
    line = SerilogFormatter().format(_record("started on Linux"))

    date, time, offset, level, rest = line.split(" ", 4)
    assert len(date) == 10 and len(time) == 12 and offset[0] in "+-" and offset[3] == ":"
    assert level == "INF"
    assert rest == "agents_toolkit.app: started on Linux"


def test_the_file_rolls_by_size_and_keeps_the_newest(tmp_path: Path) -> None:
    for day in range(10):
        (tmp_path / f"app-202611{day + 10:02d}.log").write_text("old\n")
    handler = RollingFileHandler(tmp_path, "app", size_limit=60)
    handler.setFormatter(SerilogFormatter())

    for _ in range(3):
        handler.emit(_record("x" * 20))

    logs = sorted(path.name for path in tmp_path.iterdir())
    assert len(logs) == RETAINED_FILES
    assert any(name.endswith("_001.log") for name in logs)
    assert "app-20261110.log" not in logs
