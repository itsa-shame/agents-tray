from __future__ import annotations

import logging
from pathlib import Path

from agents_tray.logs import RETAINED_FILES, RollingFileHandler, SerilogFormatter
from agents_tray.paths import AppPaths


def test_the_data_folder_follows_an_absolute_xdg_data_home_only() -> None:
    home = Path("/home/user")

    assert AppPaths.for_home(home, None).data_dir == Path("/home/user/.local/share/AgentsTray")
    assert AppPaths.for_home(home, "relative/share").data_dir == Path("/home/user/.local/share/AgentsTray")
    assert AppPaths.for_home(home, "/data/xdg").instance_dir == Path("/data/xdg/AgentsTray/instance")
    assert AppPaths.for_home(home, " ").backend_dir == Path("/home/user/.local/share/AgentsTray/backend")


def _record(message: str, level: int = logging.INFO) -> logging.LogRecord:
    return logging.LogRecord("agents_tray.app", level, __file__, 1, message, None, None)


def test_a_line_reads_like_serilog_s() -> None:
    line = SerilogFormatter().format(_record("started on Linux"))

    date, time, offset, level, rest = line.split(" ", 4)
    assert len(date) == 10 and len(time) == 12 and offset[0] in "+-" and offset[3] == ":"
    assert level == "INF"
    assert rest == "agents_tray.app: started on Linux"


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
