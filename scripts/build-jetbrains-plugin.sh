#!/usr/bin/env bash
# Builds the JetBrains plugin (helpers/jetbrains/build.py -> helpers/jetbrains/build/agents-tray-launcher.jar) before the
# backend is published, so the backend's publish carries it (helpers/ beside it). Without Python or a JDK 21+ the plugin
# is left out with a warning: JetBrains IDEs then cannot get it from this build. Used by package-linux.sh and
# install-linux.sh (the Windows scripts and the macOS bundle build it themselves).
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"

# The first Python that runs: Windows' python3 / python on PATH may be the Store's stub, which only offers to install.
python=""
for candidate in python3 python; do
  if command -v "$candidate" > /dev/null && "$candidate" -c "" 2> /dev/null; then python="$candidate"; break; fi
done
if [[ -z "$python" ]]; then
  echo "warning: no Python: the JetBrains plugin is not built" >&2
  exit 0
fi
"$python" -I "$repo/helpers/jetbrains/build.py" > /dev/null \
  || echo "warning: the JetBrains plugin did not build (a JDK 21+ is needed)" >&2
