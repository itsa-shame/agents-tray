#!/usr/bin/env bash
# Builds "Agents Toolkit.app" from the Swift package: the app (swift build), its Info.plist, the icon, and in
# Contents/Helpers the backend and the CLI (self-contained single files for the same architecture, with the build
# string the app compares); a release also the server part's archives in Contents/Resources/server
# (scripts/package-linux-server.sh, linux-x64 and linux-arm64). Ad-hoc signed, as a local build has no Developer ID.
# Needs Xcode's Swift toolchain and the .NET 10 SDK.
#
#   frontend/macos/scripts/build-app.sh <output folder> [release|debug] [arm64|x64]
#
# The build string is AGENTS_TOOLKIT_BUILD when set, else "<Version>+<commit>" (AGENTS_TOOLKIT_COMMIT where the source has no
# .git, as on a Mac that gets a copy of the tree). AGENTS_TOOLKIT_TEST_BUILD=1 makes the end-to-end harness's test build:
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
test_build="${AGENTS_TOOLKIT_TEST_BUILD:-}"

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
commit="${AGENTS_TOOLKIT_COMMIT:-$(git -C "$repo" rev-parse --short=12 HEAD 2>/dev/null || echo local)}"
build="${AGENTS_TOOLKIT_BUILD:-$version+$commit}"
dotnet_config="$([[ "$config" == release ]] && echo Release || echo Debug)"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Swift: $config, $arch"
swift build --package-path "$package" -c "$config" --arch "$swift_arch" --product agents-toolkit
bin="$(swift build --package-path "$package" -c "$config" --arch "$swift_arch" --show-bin-path)"

mkdir -p "$output"
app="$output/Agents Toolkit.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
install -m 755 "$bin/agents-toolkit" "$app/Contents/MacOS/agents-toolkit"
sed -e "s|__VERSION__|$version|g" -e "s|__BUILD__|$build|g" "$package/Bundle/Info.plist" > "$app/Contents/Info.plist"
if [[ -n "$test_build" ]]; then
  /usr/libexec/PlistBuddy -c 'Delete :AgentsToolkitBuild' "$app/Contents/Info.plist"
else
  # One file each, native SQLite inside: the app copies the CLI to <data>/bin and starts the backend from the bundle.
  mkdir -p "$app/Contents/Helpers"
  for project in AgentsToolkit.Cli AgentsToolkit.BackendHost; do
    echo ".NET: $project"
    dotnet publish "$repo/backend/src/$project/$project.csproj" -c "$dotnet_config" -r "osx-$arch" --self-contained true \
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
      -p:InformationalVersion="$build" -p:IncludeSourceRevisionInInformationalVersion=false \
      -o "$work/$project" --nologo -v quiet
  done
  install -m 755 "$work/AgentsToolkit.Cli/agents-toolkit-cli" "$app/Contents/Helpers/agents-toolkit-cli"
  install -m 755 "$work/AgentsToolkit.BackendHost/agents-toolkit-backend" "$app/Contents/Helpers/agents-toolkit-backend"

  # The IDE plugins the backend installs (scripts/build-ide-plugins.sh; one whose toolchain is missing is left out). In
  # Resources, which the bundle's signature seals: a non-Mach-O file among the helpers would carry its signature in
  # extended attributes, which an archive may drop. The backend looks there (BackendOptions.IdePlugins).
  bash "$repo/scripts/build-ide-plugins.sh"
  for plugin in "$repo/plugins/vscode/build/agents-toolkit-launcher.vsix" \
                "$repo/plugins/jetbrains/build/distributions/agents-toolkit-launcher.zip"; do
    if [[ -f "$plugin" ]]; then
      mkdir -p "$app/Contents/Resources/plugins"
      install -m 644 "$plugin" "$app/Contents/Resources/plugins/"
    else
      echo "Left out of the bundle: $(basename "$plugin")" >&2
    fi
  done
  # The Neovim plugin is its Lua files as they are.
  if [[ -f "$repo/plugins/nvim/VERSION" ]]; then
    nvim_plugin="$app/Contents/Resources/plugins/agents-toolkit-launcher.nvim"
    mkdir -p "$nvim_plugin"
    cp -R "$repo/plugins/nvim/plugin" "$repo/plugins/nvim/lua" "$repo/plugins/nvim/loader" "$repo/plugins/nvim/doc" \
      "$repo/plugins/nvim/VERSION" "$nvim_plugin/"
  fi
  # A release carries the server part of remote agents, both architectures (docs/remote-agents/PLAN.md, decision 23),
  # of this build (the build string setup compares through hello): in Resources, sealed like the plugins; the backend
  # looks there (ServerArchives). A debug bundle has none: setup answers archiveMissing, AGENTS_TOOLKIT_SERVER_PACKAGES
  # names a folder of archives instead.
  if [[ "$config" == release ]]; then
    for server_arch in x64 arm64; do
      AGENTS_TOOLKIT_BUILD="$build" bash "$repo/scripts/package-linux-server.sh" "$app/Contents/Resources/server" "$server_arch"
    done
  fi
fi
bash "$package/scripts/make-icon.sh" "$repo/assets/appicon.svg" "$app/Contents/Resources/AppIcon.icns" || echo "No icon: $?"
plutil -lint "$app/Contents/Info.plist" > /dev/null

# --deep signs the helpers first (nested code in Contents/Helpers), then seals the bundle.
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict "$app"
echo "Built $app (${test_build:+test build, }$build)"
