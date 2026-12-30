#!/usr/bin/env bash
# Publishes Agents Toolkit for macOS into a folder: "Agents Toolkit.app" (the Swift client from frontend/macos, ad-hoc signed)
# with the backend and the helper agents-toolkit-cli (self-contained single files) inside, in Contents/Helpers; the app
# starts the backend from there and installs the helper into its data folder when it starts. The server part of remote
# agents (both archives, scripts/package-linux-server.sh) is in Contents/Resources/server, sealed by the bundle's
# signature. Used by install-macos.sh and package-macos.sh. Needs Xcode's Swift toolchain (Xcode or its Command Line
# Tools) and the .NET 10 SDK.
#
#   scripts/publish-macos.sh <output folder> [arm64|x64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
output="${1:?usage: publish-macos.sh <output folder> [arm64|x64]}"
arch="${2:-arm64}"
case "$arch" in arm64 | x64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

# The release app: no test engine; the build string (<Version>+<commit>) is the one the app compares with its backend's.
bash "$repo/frontend/macos/scripts/build-app.sh" "$output" release "$arch"
echo "Published into $output"
