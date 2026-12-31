umask 077
n=$1 h=$2 mode=$3
d=$(mktemp -d) || { echo "traika-exit:90"; exit 90; }
trap 'rc=$?; rm -rf "$d"; echo "traika-exit:$rc"' EXIT
trap 'trap - EXIT; rm -rf "$d"; exit 129' HUP
trap 'trap - EXIT; rm -rf "$d"; exit 130' INT
trap 'trap - EXIT; rm -rf "$d"; exit 141' PIPE
trap 'trap - EXIT; rm -rf "$d"; exit 143' TERM
IFS= read -r pw || { echo "traika: no password line" >&2; exit 91; }
head -c "$n" > "$d/step.sh"
[ "$(sha256sum < "$d/step.sh" | cut -d' ' -f1)" = "$h" ] || { echo "traika: script damaged in transit" >&2; exit 92; }
if [ "$mode" = user ]; then
  pw=; sh "$d/step.sh" </dev/null
elif [ "$(id -u)" -eq 0 ]; then
  echo "traika-elevation: root"
  pw=; sh "$d/step.sh" </dev/null
elif ! command -v sudo >/dev/null 2>&1; then
  echo "traika: no sudo" >&2; exit 93
elif sudo -n true 2>/dev/null; then
  echo "traika-elevation: sudo-nopasswd"
  pw=; sudo -n sh "$d/step.sh" </dev/null
elif [ -z "$pw" ]; then
  echo "traika: sudo needs a password" >&2; exit 94
else
  echo "traika-elevation: sudo-password"
  printf '%s\n' "$pw" | sudo -k -S -p '' sh -c 'exec sh "$1" </dev/null' traika-step "$d/step.sh"
fi
