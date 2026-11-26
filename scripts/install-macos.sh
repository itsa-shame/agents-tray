#!/usr/bin/env bash
# Builds Agents tray for macOS (Mac Catalyst) from this clone and installs it with deploy-macos.sh
# (~/Applications, the CLI, status line, start). Needs the .NET 10 SDK, the maui-maccatalyst workload
# and the Xcode version that workload asks for. See README.md.
#
#   scripts/install-macos.sh [--autostart] [--no-statusline] [--no-start]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
case "$(uname -m)" in
  arm64) arch=arm64 ;;
  x86_64) arch=x64 ;;
  *) echo "Unsupported CPU: $(uname -m)" >&2; exit 1 ;;
esac

build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT
bash "$repo/scripts/publish-macos.sh" "$build/stage" "$arch"
bash "$repo/scripts/deploy-macos.sh" --source "$build/stage" "$@"
