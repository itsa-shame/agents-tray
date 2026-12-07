#!/usr/bin/env bash
# Copies the Linux client (Python on GTK 4, frontend/linux) into a published app folder: the agents_tray package, its
# launcher (agents-tray, agents-tray.py) and the icon the desktop entry names. The backend and the CLI are published
# into the same folder by the caller (package-linux.sh, install-linux.sh; e2e/scripts/build-app.mjs for a test build).
#
# The e2e harness's engine (agents_tray/testengine) goes in only with --test-engine: a release never carries it, so a
# release started with --ui-test-control runs undriven like any other start.
#
#   stage-linux-client.sh [--test-engine] <app folder>
set -euo pipefail

test_engine=false
if [[ "${1:-}" == "--test-engine" ]]; then
  test_engine=true
  shift
fi

repo="$(cd "$(dirname "$0")/.." && pwd)"
dest="${1:?usage: stage-linux-client.sh [--test-engine] <app folder>}"
client="$repo/frontend/linux"

excludes=(--exclude='__pycache__' --exclude='*.pyc')
if [[ "$test_engine" != true ]]; then
  excludes+=(--exclude='agents_tray/testengine')
fi

mkdir -p "$dest"
rm -rf "$dest/agents_tray"
(cd "$client/src" && tar "${excludes[@]}" -cf - agents_tray) | tar -xf - -C "$dest"
cp "$client/launcher/agents-tray" "$client/launcher/agents-tray.py" "$dest/"
chmod +x "$dest/agents-tray"
mkdir -p "$dest/hicolor/scalable/apps"
cp "$repo/assets/appicon.svg" "$dest/hicolor/scalable/apps/agents-tray.svg"
