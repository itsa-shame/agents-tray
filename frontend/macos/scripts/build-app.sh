#!/usr/bin/env bash
# Builds "Agents Tray.app" from the Swift package: the app (swift build), its Info.plist, the icon, and in
# Contents/Helpers the backend and the CLI (self-contained single files for the same architecture, with the build
# string the app compares). Ad-hoc signed, as a local build has no Developer ID. Needs Xcode's Swift toolchain and the
# .NET 10 SDK.
#
#   frontend/macos/scripts/build-app.sh <output folder> [release|debug] [arm64|x64]
#
# The build string is AGENTS_TRAY_BUILD when set, else "<Version>+<commit>" (AGENTS_TRAY_COMMIT where the source has no
# .git, as on a Mac that gets a copy of the tree). AGENTS_TRAY_TEST_BUILD=1 makes the end-to-end harness's test build:
# a debug app with its test engine, no helpers inside and no build string (the harness installs the test builds of the
# CLI and the backend into each sandbox's data folder, and the app takes whichever backend runs there).
set -euo pipefail

package="$(cd "$(dirname "$0")/.." && pwd)"
repo="$(cd "$package/../.." && pwd)"
output="${1:?usage: build-app.sh <output folder> [release|debug] [arm64|x64]}"
config="${2:-release}"
case "$config" in release | debug) ;; *) echo "Unsupported configuration: $config" >&2; exit 2 ;; esac
arch="${3:-$([[ "$(uname -m)" == x86_64 ]] && echo x64 || echo arm64)}"
case "$arch" in arm64) swift_arch=arm64 ;; x64) swift_arch=x86_64 ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac
test_build="${AGENTS_TRAY_TEST_BUILD:-}"

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
commit="${AGENTS_TRAY_COMMIT:-$(git -C "$repo" rev-parse --short=12 HEAD 2>/dev/null || echo local)}"
build="${AGENTS_TRAY_BUILD:-$version+$commit}"
dotnet_config="$([[ "$config" == release ]] && echo Release || echo Debug)"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Swift: $config, $arch"
swift build --package-path "$package" -c "$config" --arch "$swift_arch" --product agents-tray
bin="$(swift build --package-path "$package" -c "$config" --arch "$swift_arch" --show-bin-path)"

mkdir -p "$output"
app="$output/Agents Tray.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
install -m 755 "$bin/agents-tray" "$app/Contents/MacOS/agents-tray"
sed -e "s|__VERSION__|$version|g" -e "s|__BUILD__|$build|g" "$package/Bundle/Info.plist" > "$app/Contents/Info.plist"
if [[ -n "$test_build" ]]; then
  /usr/libexec/PlistBuddy -c 'Delete :AgentsTrayBuild' "$app/Contents/Info.plist"
else
  # One file each, native SQLite inside: the app copies the CLI to <data>/bin and starts the backend from the bundle.
  mkdir -p "$app/Contents/Helpers"
  for project in AgentsTray.Cli AgentsTray.BackendHost; do
    echo ".NET: $project"
    dotnet publish "$repo/backend/src/$project/$project.csproj" -c "$dotnet_config" -r "osx-$arch" --self-contained true \
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
      -p:InformationalVersion="$build" -p:IncludeSourceRevisionInInformationalVersion=false \
      -o "$work/$project" --nologo -v quiet
  done
  install -m 755 "$work/AgentsTray.Cli/agents-tray-cli" "$app/Contents/Helpers/agents-tray-cli"
  install -m 755 "$work/AgentsTray.BackendHost/agents-tray-backend" "$app/Contents/Helpers/agents-tray-backend"

  # The JetBrains plugin the backend installs (Contents/Resources/helpers/agents-tray-launcher.jar), built with the first JDK 21+
  # of JAVAC, JAVA_HOME, a JetBrains IDE's own runtime, the system's JDKs; without one it is left out.
  plugin="$repo/helpers/jetbrains/build/agents-tray-launcher.jar"
  javac=""
  candidates=("${JAVAC:-}" "${JAVA_HOME:+$JAVA_HOME/bin/javac}" /Applications/*.app/Contents/jbr/Contents/Home/bin/javac
              "$HOME"/Applications/*.app/Contents/jbr/Contents/Home/bin/javac
              /Library/Java/JavaVirtualMachines/*/Contents/Home/bin/javac)
  for candidate in "${candidates[@]}"; do
    [[ -n "$candidate" && -x "$candidate" ]] || continue
    major="$("$candidate" -version 2>&1 | sed -nE 's/^javac ([0-9]+).*/\1/p')"
    [[ -n "$major" && "$major" -ge 21 ]] && { javac="$candidate"; break; }
  done
  # build.py wants Python 3.10+; the system's python3 may be older (Xcode's 3.9).
  python=python3
  for candidate in python3 /opt/homebrew/bin/python3 /usr/local/bin/python3; do
    if command -v "$candidate" > /dev/null && "$candidate" -c 'import sys; sys.exit(sys.version_info < (3, 10))'; then
      python="$candidate"
      break
    fi
  done
  if [[ -n "$javac" ]]; then
    echo "JetBrains plugin: $javac ($python)"
    "$python" "$repo/helpers/jetbrains/build.py" --javac "$javac" --out "$plugin" > /dev/null
  fi
  if [[ -f "$plugin" ]]; then
    # In Resources, which the bundle's signature seals: a non-Mach-O file among the helpers would carry its signature in
    # extended attributes, which an archive may drop. The backend looks there (BackendOptions.JetBrainsPlugin).
    mkdir -p "$app/Contents/Resources/helpers"
    install -m 644 "$plugin" "$app/Contents/Resources/helpers/agents-tray-launcher.jar"
  else
    echo "No JDK: the JetBrains plugin is left out of the bundle" >&2
  fi
fi
bash "$package/scripts/make-icon.sh" "$repo/assets/appicon.svg" "$app/Contents/Resources/AppIcon.icns" || echo "No icon: $?"
plutil -lint "$app/Contents/Info.plist" > /dev/null

# --deep signs the helpers first (nested code in Contents/Helpers), then seals the bundle.
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict "$app"
echo "Built $app (${test_build:+test build, }$build)"
