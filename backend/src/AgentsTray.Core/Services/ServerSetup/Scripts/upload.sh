umask 022
n=$1 h=$2 build=$3 folder=$4
root=$HOME/.local/lib/agents-tray
mkdir -p "$root/incoming" || { echo "agents-tray-exit:1"; exit 1; }
trap 'rc=$?; rm -rf "$root/incoming"; echo "agents-tray-exit:$rc"' EXIT
head -c "$n" > "$root/incoming/server.tar.gz"
[ "$(sha256sum < "$root/incoming/server.tar.gz" | cut -d' ' -f1)" = "$h" ] || {
  echo "agents-tray-refused: damaged"; echo "agents-tray: the archive was damaged in transit" >&2; exit 92; }
echo "agents-tray-step: start"
mkdir "$root/incoming/x" && tar -xzf "$root/incoming/server.tar.gz" -C "$root/incoming/x" || exit 1
[ -f "$root/incoming/x/$folder/agents-tray-cli" ] && [ -f "$root/incoming/x/$folder/agents-tray-server" ] || {
  echo "agents-tray: the archive holds no $folder/agents-tray-cli" >&2; exit 1; }
rm -rf "${root:?}/$build" && mv "$root/incoming/x/$folder" "$root/$build" || exit 1
for f in agents-tray-cli agents-tray-server createdump; do [ ! -f "$root/$build/$f" ] || chmod 755 "$root/$build/$f"; done
ln -sfn "$build" "$root/current.new" && mv -Tf "$root/current.new" "$root/current" || exit 1
echo "build $build is current"
for p in /proc/[0-9]*; do
  exe=$(readlink "$p/exe" 2>/dev/null) || continue
  case "$exe" in "$root/$build/"*) ;; "$root"/*/agents-tray-server* | "$root"/*/agents-tray-backend*) kill -TERM "${p#/proc/}" && echo "stopped the server part of another build (pid ${p#/proc/})" ;; esac
done
for d in "$root"/*/; do
  name=$(basename "$d")
  case "$name" in "$build" | current | incoming | jobs | dotfiles) ;; *) rm -rf "$d" && echo "removed build $name" ;; esac
done
