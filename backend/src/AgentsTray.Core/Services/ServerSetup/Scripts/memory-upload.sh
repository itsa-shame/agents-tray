umask 077
n=$1 h=$2 name=$3
dir=$HOME/.cache/agents-tray/memory
mkdir -p "$dir" || { echo "agents-tray-exit:1"; exit 1; }
trap 'rc=$?; [ "$rc" = 0 ] || rm -f "$dir/$name"; echo "agents-tray-exit:$rc"' EXIT
head -c "$n" > "$dir/$name"
[ "$(sha256sum < "$dir/$name" | cut -d' ' -f1)" = "$h" ] || {
  echo "agents-tray-refused: damaged"; echo "agents-tray: the archive was damaged in transit" >&2; exit 92; }
echo "agents-tray-staged:$dir"
