#!/bin/sh
# Downloads an official Neovim release for Linux (x86_64 or arm64) into .tests/ and runs the plugin's tests with it.
#   scripts/ci-linux.sh                  # the latest stable release, unit and integration tests
#   scripts/ci-linux.sh v0.10.4          # a given release (0.10.0 to 0.10.3 exist for x86_64 only)
#   scripts/ci-linux.sh v0.11.7 unit     # arguments after the version go to tests/run.lua
# Needs curl and tar. Exits with the tests' exit code.
set -eu

version="${1:-stable}"
[ "$#" -gt 0 ] && shift
root="$(cd "$(dirname "$0")/.." && pwd)"

case "$(uname -m)" in
  x86_64 | amd64) arch=x86_64 ;;
  aarch64 | arm64) arch=arm64 ;;
  *) echo "No Neovim release for $(uname -m)" >&2; exit 2 ;;
esac

target="$root/.tests/nvim-$version-linux-$arch"
if [ ! -x "$target/bin/nvim" ] || [ "$version" = "stable" ]; then
  rm -rf "$target"
  mkdir -p "$target"
  base="https://github.com/neovim/neovim/releases/download/$version"
  # Releases before 0.10.4 name the x86_64 archive nvim-linux64.tar.gz.
  if ! curl -fsSL "$base/nvim-linux-$arch.tar.gz" -o "$target/nvim.tar.gz"; then
    [ "$arch" = x86_64 ] || exit 1
    curl -fsSL "$base/nvim-linux64.tar.gz" -o "$target/nvim.tar.gz"
  fi
  tar -xzf "$target/nvim.tar.gz" -C "$target" --strip-components=1
  rm -f "$target/nvim.tar.gz"
fi

"$target/bin/nvim" --version | head -n 1
cd "$root"
exec "$target/bin/nvim" --headless --clean -l tests/run.lua "$@"
