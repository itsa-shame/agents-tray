umask 077
n=$1 h=$2 mode=$3
d=$(mktemp -d) || { echo "agents-toolkit-exit:90"; exit 90; }
trap 'rc=$?; rm -rf "$d"; echo "agents-toolkit-exit:$rc"' EXIT
trap 'trap - EXIT; rm -rf "$d"; exit 129' HUP
trap 'trap - EXIT; rm -rf "$d"; exit 130' INT
trap 'trap - EXIT; rm -rf "$d"; exit 141' PIPE
trap 'trap - EXIT; rm -rf "$d"; exit 143' TERM
IFS= read -r pw || { echo "agents-toolkit: no password line" >&2; exit 91; }
head -c "$n" > "$d/step.sh"
[ "$(sha256sum < "$d/step.sh" | cut -d' ' -f1)" = "$h" ] || { echo "agents-toolkit: script damaged in transit" >&2; exit 92; }
if [ "$mode" = user ]; then
  pw=; sh "$d/step.sh" </dev/null
elif [ "$(id -u)" -eq 0 ]; then
  echo "agents-toolkit-elevation: root"
  pw=; sh "$d/step.sh" </dev/null
elif ! command -v sudo >/dev/null 2>&1; then
  echo "agents-toolkit: no sudo" >&2; exit 93
elif sudo -n true 2>/dev/null; then
  echo "agents-toolkit-elevation: sudo-nopasswd"
  pw=; sudo -n sh "$d/step.sh" </dev/null
elif [ -z "$pw" ]; then
  echo "agents-toolkit: sudo needs a password" >&2; exit 94
else
  echo "agents-toolkit-elevation: sudo-password"
  printf '%s\n' "$pw" | sudo -k -S -p '' sh -c 'exec sh "$1" </dev/null' agents-toolkit-step "$d/step.sh"
fi
