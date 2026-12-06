#!/usr/bin/env bash
# Builds Agents tray for Linux (GTK4 backend) from this clone and installs it with deploy-linux.sh
# (into ~/.local/lib/agents-tray, desktop entry, status line, start). Needs the .NET 10 SDK and GTK 4;
# the tray icon needs a StatusNotifierItem host. See README.md.
#
#   scripts/install-linux.sh [--autostart] [--no-statusline] [--no-start]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
case "$(uname -m)" in
  x86_64) rid=linux-x64 ;;
  aarch64 | arm64) rid=linux-arm64 ;;
  *) echo "Unsupported CPU: $(uname -m)" >&2; exit 1 ;;
esac

build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT
dotnet publish "$repo/frontend/maui/src/AgentsTray.App.Linux/AgentsTray.App.Linux.csproj" -c Release -r "$rid" --self-contained false \
  -o "$build" --nologo -v quiet
dotnet publish "$repo/backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "$rid" --self-contained false \
  -o "$build" --nologo -v quiet
dotnet publish "$repo/backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj" -c Release -r "$rid" \
  --self-contained false -o "$build" --nologo -v quiet
bash "$repo/scripts/deploy-linux.sh" --source "$build" "$@"
