#!/usr/bin/env bash
# Records one agent's traffic through headless Burp Suite Community and the Agents Toolkit recorder extension, then turns
# the raw recording into a scrubbed fixture (record/import.ts) and deletes the raw file, which holds credentials.
# Linux and macOS; Windows: record.ps1. Setup and notes: docs/testing/harness/README.md, "Recording through Burp".
#
#   record.sh <name> <command…>
#   record.sh claude claude -p 'Reply with exactly one word: ready' --model haiku
#   record.sh codex codex exec --skip-git-repo-check 'Reply with exactly one word: ready'
#   record.sh agy agy -p 'Reply with exactly one word: ready'
#
# Environment: BURP_HOME (the install folder, default ~/BurpSuiteCommunity), BURP_PORT (default 8080), RECORD_DIR
# (where fixtures go, default ~/agents-toolkit-recordings), RECORDER_JAR (default build/agents-toolkit-recorder.jar here),
# RECORD_TIMEOUT (seconds the agent may take, default 180), RECORD_KEEP_RAW (1: keep the raw recording next to the
# fixture, for checking the scrubbing; it holds credentials).
set -euo pipefail

here=$(cd "$(dirname "$0")" && pwd)
e2e=$(cd "$here/../.." && pwd)
burp_home=${BURP_HOME:-$HOME/BurpSuiteCommunity}
port=${BURP_PORT:-8080}
out_dir=${RECORD_DIR:-$HOME/agents-toolkit-recordings}
jar=${RECORDER_JAR:-$here/build/agents-toolkit-recorder.jar}
importer="$e2e/.build/record/import.js"

[ $# -ge 2 ] || { echo "usage: record.sh <name> <command…>" >&2; exit 2; }
name=$1; shift
for file in "$jar" "$importer" "$here/project-options.json"; do
  [ -f "$file" ] || { echo "missing $file (build: node scripts/build-burp-extension.mjs; pnpm exec tsc -p tsconfig.record.json)" >&2; exit 2; }
done
java="$burp_home/jre/bin/java"
[ -x "$java" ] || java="$burp_home/Contents/Resources/jre.bundle/Contents/Home/bin/java"
burp_jar=$(ls "$burp_home"/burpsuite*.jar "$burp_home"/Contents/Resources/app/burpsuite*.jar 2>/dev/null | head -1 || true)
[ -x "$java" ] && [ -n "$burp_jar" ] || { echo "no Burp Suite in $burp_home (set BURP_HOME)" >&2; exit 2; }

mkdir -p "$out_dir"
work=$(mktemp -d)
raw="$work/raw.jsonl"
proxy="http://127.0.0.1:$port"
burp_pid=
cleanup() {
  [ -n "$burp_pid" ] && kill "$burp_pid" 2>/dev/null || true
  rm -rf "$work"
}
trap cleanup EXIT

# The extension, loaded from a user config of its own: Burp's saved user settings stay as they are.
cat > "$work/user-options.json" <<EOF
{"user_options":{"extender":{"extensions":[{"errors":"console","extension_file":"$jar","extension_type":"java",
"loaded":true,"name":"Agents Toolkit recorder","output":"console"}]}}}
EOF
# A first start asks to accept the licence on stdin: "y".
AGENTS_TOOLKIT_RECORD_RAW="$raw" "$java" -Djava.awt.headless=true -jar "$burp_jar" \
  "--user-config-file=$work/user-options.json" "--config-file=$here/project-options.json" --disable-auto-update \
  < <(echo y) > "$work/burp.log" 2>&1 &
burp_pid=$!
for _ in $(seq 1 90); do
  curl -s -o "$work/burp-ca.der" -x "$proxy" http://burp/cert && break
  sleep 1
done
[ -s "$work/burp-ca.der" ] || { echo "Burp did not start; its log:" >&2; tail -20 "$work/burp.log" >&2; exit 1; }

# Burp's CA: on top of Node's own roots (Claude Code) and in a bundle with the system's roots (Codex, Go on Linux).
openssl x509 -inform der -in "$work/burp-ca.der" -out "$work/burp-ca.pem"
system_roots=$(ls /etc/ssl/certs/ca-certificates.crt /etc/pki/tls/certs/ca-bundle.crt /etc/ssl/cert.pem 2>/dev/null | head -1 || true)
[ -n "$system_roots" ] || { echo "no system CA bundle found" >&2; exit 1; }
cat "$system_roots" "$work/burp-ca.pem" > "$work/ca-bundle.pem"

# The agent from a folder of its own (nothing of this checkout in its prompt), its sign-in as it is. Over SSH, agy looks
# for a file token instead of the desktop keyring: the SSH variables go, and the desktop's D-Bus comes in.
mkdir -p "$work/cwd"
bus="/run/user/$(id -u)/bus"
status=0
(cd "$work/cwd" && HTTPS_PROXY=$proxy HTTP_PROXY=$proxy https_proxy=$proxy http_proxy=$proxy NO_PROXY= no_proxy= \
  NODE_EXTRA_CA_CERTS="$work/burp-ca.pem" SSL_CERT_FILE="$work/ca-bundle.pem" \
  DBUS_SESSION_BUS_ADDRESS=${DBUS_SESSION_BUS_ADDRESS:-$([ -S "$bus" ] && echo "unix:path=$bus")} \
  timeout "${RECORD_TIMEOUT:-180}" env -u SSH_CONNECTION -u SSH_CLIENT -u SSH_TTY "$@") || status=$?
echo "$name exited with $status"
# Burp's own output (no exchanges, no credentials) next to the fixture, when a run went wrong.
[ "$status" -eq 0 ] || { cp "$work/burp.log" "$out_dir/$name.burp.log"; echo "Burp's log: $out_dir/$name.burp.log"; }

# The extension writes the proxy history every 2 s: let it catch the last exchanges, then stop Burp.
sleep 5
kill "$burp_pid" 2>/dev/null || true
wait "$burp_pid" 2>/dev/null || true
burp_pid=
[ -s "$raw" ] || { cp "$work/burp.log" "$out_dir/$name.burp.log"; echo "nothing recorded; Burp's log: $out_dir/$name.burp.log" >&2; exit 1; }
node "$importer" "$raw" "$out_dir/$name.jsonl" --keep-raw
if [ "${RECORD_KEEP_RAW:-}" = 1 ]; then
  mv "$raw" "$out_dir/$name.raw.jsonl"
  echo "kept $out_dir/$name.raw.jsonl: it holds credentials, delete it when done" >&2
fi
