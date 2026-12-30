umask 077
n=$1 h=$2 name=$3
dir=$HOME/.cache/agents-toolkit/memory
mkdir -p "$dir" || { echo "agents-toolkit-exit:1"; exit 1; }
trap 'rc=$?; [ "$rc" = 0 ] || rm -f "$dir/$name"; echo "agents-toolkit-exit:$rc"' EXIT
head -c "$n" > "$dir/$name"
[ "$(sha256sum < "$dir/$name" | cut -d' ' -f1)" = "$h" ] || {
  echo "agents-toolkit-refused: damaged"; echo "agents-toolkit: the archive was damaged in transit" >&2; exit 92; }
echo "agents-toolkit-staged:$dir"
