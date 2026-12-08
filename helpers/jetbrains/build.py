#!/usr/bin/env python3
"""Builds the JetBrains plugin's jar: javac (Java 21 bytecode) against the compile-only stubs, then a zip.

    python3 helpers/jetbrains/build.py [--javac <path>] [--out <jar>]

javac comes from --javac, else $JAVA_HOME/bin, else PATH, else an installed JetBrains IDE's runtime (its jbr carries
javac); any JDK 21 or later.
The jar holds the plugin's classes and META-INF/plugin.xml, never the stubs: the IDE has the real types.
"""

from __future__ import annotations

import argparse
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
DEFAULT_OUT = HERE / "build" / "agents-tray-launcher.jar"


def find_javac(given: str | None) -> str:
    if given:
        return given
    exe = "javac.exe" if os.name == "nt" else "javac"
    home = os.environ.get("JAVA_HOME")
    if home and (Path(home) / "bin" / exe).is_file():
        return str(Path(home) / "bin" / exe)
    found = shutil.which("javac")
    if found:
        return found
    for candidate in ide_runtimes(exe):
        if candidate.is_file():
            return str(candidate)
    sys.exit("javac not found: pass --javac, set JAVA_HOME or put a JDK 21+ on PATH")


def ide_runtimes(exe: str) -> list[Path]:
    """The javac of JetBrains IDEs' bundled runtimes in their usual install folders, newest name first."""
    home = Path.home()
    patterns: list[tuple[Path, str]] = []
    if os.name == "nt":
        local = Path(os.environ.get("LOCALAPPDATA", home / "AppData" / "Local"))
        patterns += [(local / "Programs", f"*/jbr/bin/{exe}"),
                     (Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "JetBrains", f"*/jbr/bin/{exe}")]
    elif sys.platform == "darwin":
        patterns += [(Path("/Applications"), f"*.app/Contents/jbr/Contents/Home/bin/{exe}"),
                     (home / "Applications", f"*.app/Contents/jbr/Contents/Home/bin/{exe}")]
    else:
        patterns += [(home / ".local/share/JetBrains/Toolbox/apps", f"*/jbr/bin/{exe}"),
                     (Path("/opt"), f"*/jbr/bin/{exe}")]
    found: list[Path] = []
    for root, pattern in patterns:
        if root.is_dir():
            found += sorted(root.glob(pattern), reverse=True)
    return found


def sources(folder: Path) -> list[str]:
    return sorted(str(path) for path in folder.rglob("*.java"))


def javac(compiler: str, out: Path, classpath: Path | None, files: list[str]) -> None:
    command = [compiler, "--release", "21", "-encoding", "UTF-8", "-nowarn", "-d", str(out)]
    if classpath is not None:
        command += ["-cp", str(classpath)]
    subprocess.run(command + files, check=True)


def main() -> None:
    parser = argparse.ArgumentParser(description="Builds the JetBrains plugin's jar.")
    parser.add_argument("--javac")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    args = parser.parse_args()
    compiler = find_javac(args.javac)

    with tempfile.TemporaryDirectory(prefix="at-jb-") as temp:
        stubs = Path(temp) / "stubs"
        classes = Path(temp) / "classes"
        javac(compiler, stubs, None, sources(HERE / "stubs"))
        javac(compiler, classes, stubs, sources(HERE / "src"))

        args.out.parent.mkdir(parents=True, exist_ok=True)
        partial = args.out.with_suffix(".tmp")
        with zipfile.ZipFile(partial, "w", zipfile.ZIP_DEFLATED) as jar:
            jar.writestr("META-INF/MANIFEST.MF", "Manifest-Version: 1.0\r\nCreated-By: helpers/jetbrains/build.py\r\n\r\n")
            jar.write(HERE / "src" / "META-INF" / "plugin.xml", "META-INF/plugin.xml")
            for path in sorted(classes.rglob("*.class")):
                jar.write(path, path.relative_to(classes).as_posix())
        partial.replace(args.out)
    print(args.out)


if __name__ == "__main__":
    main()
