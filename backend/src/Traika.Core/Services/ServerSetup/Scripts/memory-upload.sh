umask 077
n=$1 h=$2 name=$3
dir=$HOME/.cache/traika/memory
mkdir -p "$dir" || { echo "traika-exit:1"; exit 1; }
trap 'rc=$?; [ "$rc" = 0 ] || rm -f "$dir/$name"; echo "traika-exit:$rc"' EXIT
head -c "$n" > "$dir/$name"
[ "$(sha256sum < "$dir/$name" | cut -d' ' -f1)" = "$h" ] || {
  echo "traika-refused: damaged"; echo "traika: the archive was damaged in transit" >&2; exit 92; }
echo "traika-staged:$dir"
