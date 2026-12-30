#!/usr/bin/env bash
# Builds the server part of Agents Toolkit for Linux (docs/remote-agents/PLAN.md, decision 5):
# agents-toolkit-server-<version>-linux-<arch>.tar.gz with agents-toolkit-cli and agents-toolkit-server, self-contained (the
# server needs no .NET; Debian 12+ / Ubuntu 22.04+, glibc 2.34), in a folder of that name: no client, no desktop entry,
# no IDE plugins. On a server it belongs to the service user, one folder per build under ~/.local/lib/agents-toolkit/
# with `current` pointing at the one in use; agents-toolkit-server runs there, started by `agents-toolkit-cli relay`
# (docs/protocol/relay.md). The tray's setup sends it through ssh and installs it (docs/remote-agents/PLAN.md, R3).
# Every package of the tray carries both architectures' archives (decision 23: server/ beside the backend; in the macOS
# bundle Contents/Resources/server): the publish and package scripts of each OS call this script, from the same checkout
# as the tray, so the server part's build is the tray's own (setup compares them through hello). On Windows they run it
# through Git for Windows' bash: this script is the one place the archive's layout, modes and owner are written.
# The archive's entries belong to uid/gid 0 with modes 0755 (folders and the executables) and 0644 (the rest), whatever
# OS builds it: a Windows file system keeps no executable bits, so GNU tar sets the modes itself (--mode), and elsewhere
# (bsdtar on macOS) the staging folder gets them first, and no macOS metadata (AppleDouble files, extended attributes,
# ACLs) goes in.
# The version is <Version> from common/Directory.Build.props; in a GitHub Actions tag run the tag must be
# <os>/<Version> (win, linux or mac: each OS's package carries the archives). AGENTS_TOOLKIT_BUILD, when set, is the build
# string the backend and the CLI report (InformationalVersion), as the macOS bundle's build-app.sh sets it for its own
# helpers; else the SDK's (<Version>+<commit>, as the other OSes' publish scripts get it too).
#
#   scripts/package-linux-server.sh [out dir] [x64|arm64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$repo/out}"
arch="${2:-x64}"
case "$arch" in x64 | arm64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
[[ -n "$version" ]] || { echo "No <Version> in common/Directory.Build.props" >&2; exit 1; }
if [[ "${GITHUB_REF_TYPE:-}" == tag ]]; then
  case "${GITHUB_REF_NAME:-}" in
    "win/$version" | "linux/$version" | "mac/$version") ;;
    *) echo "Tag ${GITHUB_REF_NAME:-} does not match <Version>$version</Version> in common/Directory.Build.props" >&2
       exit 1 ;;
  esac
fi

build_args=()
if [[ -n "${AGENTS_TOOLKIT_BUILD:-}" ]]; then
  build_args=(-p:InformationalVersion="$AGENTS_TOOLKIT_BUILD" -p:IncludeSourceRevisionInInformationalVersion=false)
fi

name="agents-toolkit-server-$version-linux-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
for project in AgentsToolkit.Cli AgentsToolkit.ServerHost; do
  dotnet publish "$repo/backend/src/$project/$project.csproj" -c Release -r "linux-$arch" --self-contained true \
    -p:IdePlugins=false ${build_args[@]+"${build_args[@]}"} -o "$stage/$name" --nologo -v quiet
done

mkdir -p "$out"
archive="$out/$name.tar.gz"
executables=(agents-toolkit-cli agents-toolkit-server createdump)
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
  # bsdtar (macOS): the modes set on the staging folder first, each kind exactly (a runtime pack's native library may
  # come out of NuGet's extraction executable); COPYFILE_DISABLE and the --no-* switches keep the files' macOS metadata
  # (com.apple.provenance and the like) out, which Linux's tar would warn about or unpack as ._ files.
  find "$stage/$name" -type d -exec chmod 0755 {} +
  find "$stage/$name" -type f -exec chmod 0644 {} +
  for file in "${present[@]}"; do chmod 0755 "$stage/$file"; done
  metadata=()
  [[ "$(uname -s)" == Darwin ]] && metadata=(--no-mac-metadata --no-xattrs --no-acls --no-fflags)
  COPYFILE_DISABLE=1 tar --uid 0 --gid 0 --numeric-owner ${metadata[@]+"${metadata[@]}"} -czf "$archive" -C "$stage" "$name"
fi
echo "Archive: $archive"
