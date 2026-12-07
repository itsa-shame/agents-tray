"""Writes the protocol models, the methods and the JSON fixtures from the C# types, then formats them.

    python tools/gen_models.py [--check]

--check writes into a temporary folder and fails when the committed files differ (CI).
"""

from __future__ import annotations

import filecmp
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

LINUX = Path(__file__).resolve().parent.parent
REPOSITORY = LINUX.parent.parent
CODEGEN = LINUX / "codegen"
OUTPUTS = (
    LINUX / "src" / "agents_tray" / "protocol" / "models.py",
    LINUX / "src" / "agents_tray" / "protocol" / "api.py",
    LINUX / "tests" / "fixtures" / "protocol.json",
)


def _run(*command: str) -> None:
    subprocess.run(command, check=True, cwd=REPOSITORY)


def generate(targets: tuple[Path, ...]) -> None:
    _run("dotnet", "run", "--project", str(CODEGEN), "--", *(str(target) for target in targets))
    python_files = [str(target) for target in targets if target.suffix == ".py"]
    config = ("--config", str(LINUX / "pyproject.toml"))
    ruff = (sys.executable, "-m", "ruff")
    _run(*ruff, "check", "--quiet", "--fix", "--select", "I,F401", *config, *python_files)
    _run(*ruff, "format", "--quiet", *config, *python_files)


def main(arguments: list[str]) -> int:
    if "--check" not in arguments:
        generate(OUTPUTS)
        return 0

    with tempfile.TemporaryDirectory() as folder:
        # The copies sit in a package of the same shape, so ruff sorts their imports the same way.
        targets = tuple(Path(folder) / output.relative_to(LINUX) for output in OUTPUTS)
        for target in targets:
            target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy(LINUX / "pyproject.toml", Path(folder) / "pyproject.toml")
        generate(targets)
        pairs = zip(OUTPUTS, targets, strict=True)
        stale = [str(output) for output, target in pairs if not filecmp.cmp(output, target, shallow=False)]
    if stale:
        print("stale, run tools/gen_models.py:", *stale, sep="\n  ", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
