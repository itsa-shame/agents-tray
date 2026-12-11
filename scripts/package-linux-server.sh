#!/usr/bin/env bash
# Builds the server part of Agents tray for Linux (docs/remote-agents/PLAN.md, decision 5):
# agents-tray-server-<version>-linux-<arch>.tar.gz with agents-tray-cli and agents-tray-backend, self-contained (the
# server needs no .NET; Debian 12+ / Ubuntu 22.04+, glibc 2.34), in a folder of that name: no client, no desktop entry,
# no IDE plugins. On a server it belongs to the service user, one folder per build under ~/.local/lib/agents-tray/
# with `current` pointing at the one in use; the backend runs there in server mode, started by `agents-tray-cli relay`
# (docs/protocol/relay.md). The tray's setup sends it through ssh and installs it (docs/remote-agents/PLAN.md, R3).
# The archive's entries belong to uid/gid 0 with modes 0755 (folders and the executables) and 0644 (the rest), whatever
# OS builds it: a Windows file system keeps no executable bits, so GNU tar sets the modes itself (--mode), and elsewhere
# (bsdtar on macOS) the staging folder gets them first.
# The version is <Version> from common/Directory.Build.props; in a GitHub Actions tag run the tag must be linux/<Version>.
#
#   scripts/package-linux-server.sh [out dir] [x64|arm64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$repo/out}"
arch="${2:-x64}"
case "$arch" in x64 | arm64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
[[ -n "$version" ]] || { echo "No <Version> in common/Directory.Build.props" >&2; exit 1; }
if [[ "${GITHUB_REF_TYPE:-}" == tag && "${GITHUB_REF_NAME:-}" != "linux/$version" ]]; then
  echo "Tag ${GITHUB_REF_NAME:-} does not match <Version>$version</Version> in common/Directory.Build.props" >&2
  exit 1
fi

name="agents-tray-server-$version-linux-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
for project in AgentsTray.Cli AgentsTray.BackendHost; do
  dotnet publish "$repo/backend/src/$project/$project.csproj" -c Release -r "linux-$arch" --self-contained true \
    -p:IdePlugins=false -o "$stage/$name" --nologo -v quiet
done

mkdir -p "$out"
archive="$out/$name.tar.gz"
executables=(agents-tray-cli agents-tray-backend createdump)
present=()
for file in "${executables[@]}"; do [[ -f "$stage/$name/$file" ]] && present+=("$name/$file"); done
if tar --version 2>/dev/null | grep -q 'GNU tar'; then
  # Each entry by name with its mode: the folders 0755, the plain files 0644, then the executables 0755 (a file
  # system's own bits are not trusted: Git Bash calls every .dll executable and an ELF file not).
  owner=(--force-local --owner=0 --group=0 --numeric-owner --no-recursion)
  mapfile -t folders < <(cd "$stage" && find "$name" -type d | LC_ALL=C sort)
  mapfile -t files < <(cd "$stage" && find "$name" -type f | LC_ALL=C sort)
  plain=()
  for file in "${files[@]}"; do [[ " ${present[*]} " == *" $file "* ]] || plain+=("$file"); done
  tar -cf "$stage/$name.tar" "${owner[@]}" --mode=0755 -C "$stage" "${folders[@]}"
  tar -rf "$stage/$name.tar" "${owner[@]}" --mode=0644 -C "$stage" "${plain[@]}"
  tar -rf "$stage/$name.tar" "${owner[@]}" --mode=0755 -C "$stage" "${present[@]}"
  gzip -9 -n -c "$stage/$name.tar" > "$archive"
else
  chmod -R u=rwX,go=rX "$stage/$name"
  for file in "${present[@]}"; do chmod 0755 "$stage/$file"; done
  tar --uid 0 --gid 0 --numeric-owner -czf "$archive" -C "$stage" "$name"
fi
echo "Archive: $archive"
