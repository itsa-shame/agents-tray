#!/usr/bin/env bash
# Builds the IDE plugins before the backend is published, so the backend's publish carries them (plugins/ beside it):
#   plugins/vscode    npm ci + npm run package -> build/agents-toolkit-launcher.vsix (Node 22+)
#   plugins/jetbrains gradlew buildPlugin     -> build/distributions/agents-toolkit-launcher.zip (a JDK 17+ runs Gradle;
#                     it compiles with JDK 21, an installed one or one it downloads)
# A plugin whose toolchain is missing is left out with a warning: those IDEs then cannot get it from this build. Used by
# package-linux.sh, install-linux.sh and the macOS bundle's build-app.sh (scripts/build-ide-plugins.ps1 on Windows).
# AGENTS_TOOLKIT_PREBUILT_PLUGINS=1: nothing is built; both files must be there already (CI builds them once a run, on
# Linux, and each OS's package job downloads them), and a missing one is an error, not a warning.
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"

if [[ "${AGENTS_TOOLKIT_PREBUILT_PLUGINS:-}" == 1 ]]; then
  for plugin in "$repo/plugins/vscode/build/agents-toolkit-launcher.vsix" \
                "$repo/plugins/jetbrains/build/distributions/agents-toolkit-launcher.zip"; do
    [[ -f "$plugin" ]] || { echo "error: no prebuilt $plugin (AGENTS_TOOLKIT_PREBUILT_PLUGINS=1)" >&2; exit 1; }
  done
  exit 0
fi

if command -v npm > /dev/null; then
  (cd "$repo/plugins/vscode" && npm ci --no-audit --no-fund --loglevel=error && npm run --silent package) > /dev/null \
    || echo "warning: the VS Code extension did not build (Node 22+ is needed)" >&2
else
  echo "warning: no npm: the VS Code extension is not built" >&2
fi

# Gradle runs on JAVA_HOME, else the java on PATH, else (macOS) a JetBrains IDE's own runtime.
if [[ -z "${JAVA_HOME:-}" ]] && ! command -v java > /dev/null; then
  for home in /Applications/*.app/Contents/jbr/Contents/Home "$HOME"/Applications/*.app/Contents/jbr/Contents/Home; do
    if [[ -x "$home/bin/java" ]]; then export JAVA_HOME="$home"; break; fi
  done
fi
if [[ -n "${JAVA_HOME:-}" ]] || command -v java > /dev/null; then
  # sh, not ./gradlew: a copy of the tree may have lost the script's executable bit.
  sh "$repo/plugins/jetbrains/gradlew" -p "$repo/plugins/jetbrains" --quiet --console=plain --no-daemon buildPlugin > /dev/null \
    || echo "warning: the JetBrains plugin did not build (a JDK 17+ is needed)" >&2
else
  echo "warning: no JDK: the JetBrains plugin is not built" >&2
fi
