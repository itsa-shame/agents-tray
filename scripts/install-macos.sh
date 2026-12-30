#!/usr/bin/env bash
# Builds Agents Toolkit for macOS (the Swift client) from this clone and installs it with deploy-macos.sh
# (/Applications, asking for sudo only when that folder or an older copy is not yours; the local signing
# identity; the Terminal permission question, start; the app installs its helper and the status lines when it
# starts). Needs Xcode's Swift toolchain (Xcode or its Command Line Tools) and the .NET 10 SDK. See README.md.
#
#   scripts/install-macos.sh [--apps <folder>] [--autostart] [--no-start] [--ad-hoc]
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
