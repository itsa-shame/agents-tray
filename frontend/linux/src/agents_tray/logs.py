"""The client's log file, written like the C# processes' Serilog files (Core/Logging/AppLogging.cs).

`<data>/logs/app-YYYYMMDD.log`, a new file each day and after 1 MB (`app-YYYYMMDD_001.log`…), 7 kept; one
line per event, `yyyy-MM-dd HH:mm:ss.fff zzz LVL source: message`, an exception's stack after it. Information and up.
"""

from __future__ import annotations

import logging
import re
from datetime import datetime
from pathlib import Path
from typing import override

FILE_SIZE_LIMIT = 1_000_000
RETAINED_FILES = 7

_LEVELS = {
    logging.DEBUG: "DBG",
    logging.INFO: "INF",
    logging.WARNING: "WRN",
    logging.ERROR: "ERR",
    logging.CRITICAL: "FTL",
}


class SerilogFormatter(logging.Formatter):
    @override
    def format(self, record: logging.LogRecord) -> str:
        moment = datetime.fromtimestamp(record.created).astimezone()
        offset = moment.strftime("%z")
        stamp = f"{moment:%Y-%m-%d %H:%M:%S}.{moment.microsecond // 1000:03d} {offset[:3]}:{offset[3:]}"
        level = _LEVELS.get(record.levelno, "VRB")
        line = f"{stamp} {level} {record.name}: {record.getMessage()}"
        if record.exc_info:
            line += "\n" + self.formatException(record.exc_info)
        return line


class RollingFileHandler(logging.Handler):
    """Serilog's rolling file: by day and by size, the oldest beyond RETAINED_FILES deleted."""

    def __init__(self, folder: Path, name: str, size_limit: int = FILE_SIZE_LIMIT) -> None:
        super().__init__()
        self._folder = folder
        self._name = name
        self._size_limit = size_limit
        self._pattern = re.compile(rf"^{re.escape(name)}-(\d{{8}})(?:_(\d{{3}}))?\.log$")

    def path_for(self, day: str, sequence: int) -> Path:
        suffix = f"_{sequence:03d}" if sequence else ""
        return self._folder / f"{self._name}-{day}{suffix}.log"

    def _current(self, day: str, incoming: int) -> Path:
        sequence = 0
        while True:
            path = self.path_for(day, sequence)
            if not path.exists() or path.stat().st_size + incoming <= self._size_limit or path.stat().st_size == 0:
                return path
            sequence += 1

    def _order(self, path: Path) -> tuple[str, int] | None:
        """A log file's day and sequence, None for another file."""
        match = self._pattern.match(path.name)
        return (match.group(1), int(match.group(2) or 0)) if match else None

    def _prune(self) -> None:
        logs = sorted((order, path) for path in self._folder.iterdir() if (order := self._order(path)) is not None)
        for _, old in logs[:-RETAINED_FILES]:
            old.unlink(missing_ok=True)

    @override
    def emit(self, record: logging.LogRecord) -> None:
        try:
            text = self.format(record) + "\n"
            data = text.encode("utf-8")
            self._folder.mkdir(parents=True, exist_ok=True)
            path = self._current(datetime.now().strftime("%Y%m%d"), len(data))
            created = not path.exists()
            with path.open("ab") as file:
                file.write(data)
            if created:
                self._prune()
        except Exception:
            self.handleError(record)


def configure(log_dir: Path, name: str = "app") -> RollingFileHandler:
    """Sends every logger's Information and up to the rolling file; returns the handler (closed at exit)."""
    handler = RollingFileHandler(log_dir, name)
    handler.setFormatter(SerilogFormatter())
    root = logging.getLogger()
    root.setLevel(logging.INFO)
    root.addHandler(handler)
    return handler
