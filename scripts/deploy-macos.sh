#!/usr/bin/env bash
# Installs an already published Agents tray for macOS (a folder with "Agents Tray.app" and
# agents-tray-cli: the app/ folder of a release archive, or what install-macos.sh builds): the app into
# /Applications (sudo only for the steps that write there, when the folder or an older copy is not yours),
# signed with a local code-signing identity ("Agents Tray Local Signing", made once in your login keychain) so
# that macOS keeps the app's permission to control Terminal across updates, else ad hoc; the CLI into
# ~/Library/Application Support/AgentsTray/bin; registers the status-line helper in Claude Code's settings.json
# (and the Antigravity CLI's, when installed); has macOS ask now whether the app may control Terminal; starts the
# app as you. A copy that 0.7.0 put into ~/Applications is quit and removed. In the release archive this script
# is install.sh. See README.md.
#
#   install.sh [--source <folder>] [--apps <folder>] [--autostart] [--no-statusline] [--no-start] [--ad-hoc]
#   install.sh --uninstall [--apps <folder>] [--remove-signing-identity]
#   install.sh --remove-signing-identity
set -euo pipefail

source_dir="$(cd "$(dirname "$0")" && pwd)/app"
apps="/Applications"
autostart=0
statusline=1
start=1
uninstall=0
ad_hoc=0
remove_identity=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --source) source_dir="${2:?--source needs a folder}"; shift ;;
    --apps) apps="${2:?--apps needs a folder}"; shift ;;
    --autostart) autostart=1 ;;
    --no-statusline) statusline=0 ;;
    --no-start) start=0 ;;
    --ad-hoc) ad_hoc=1 ;;
    --uninstall) uninstall=1 ;;
    --remove-signing-identity) remove_identity=1 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
  shift
done

# Everything but the bundle is yours (HOME, the status lines, the app's process): sudo would put it into root's home.
if [[ $(id -u) -eq 0 ]]; then
  echo "Run this script as yourself, not with sudo: it asks for administrator rights only for $apps." >&2
  exit 1
fi

data="$HOME/Library/Application Support/AgentsTray"
app="$apps/Agents Tray.app"
legacy_app="$HOME/Applications/Agents Tray.app" # where 0.7.0 installed
cli="$data/bin/agents-tray-cli"
launch_agent="$HOME/Library/LaunchAgents/app.agentstray.tray.plist"
admin="" # "sudo" once a step in $apps needs it
identity="Agents Tray Local Signing"
keychain="$HOME/Library/Keychains/login.keychain-db"
signing_hash="" # SHA-1 of the local identity once it is valid

# The staged bundle and the identity's key files; removed however the script ends.
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
trap 'exit 130' INT TERM HUP

# The bundle's executable, as its Info.plist names it.
executable() { echo "$1/Contents/MacOS/$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$1/Contents/Info.plist" 2>/dev/null)"; }

# Whether the bundle at $1 can be replaced or removed without sudo: its folder is writable and every file in an
# existing bundle is yours (a bundle installed with sudo belongs to root).
writable_by_me() {
  local folder
  folder="$(dirname "$1")"
  [[ -d "$folder" && -w "$folder" ]] || return 1
  [[ ! -e "$1" ]] && return 0
  [[ -z "$(find "$1" ! -user "$(id -u)" -print -quit 2>/dev/null)" ]]
}

# Asks for administrator rights once (sudo keeps them for the following steps) when $1 is not writable by you.
need_admin_for() {
  [[ -n "$admin" ]] && return 0
  writable_by_me "$1" && return 0
  echo "$2 $(dirname "$1") needs administrator rights: sudo asks for your password."
  if ! sudo -v; then
    echo "No administrator rights, so nothing was changed in $(dirname "$1")." >&2
    exit 1
  fi
  admin=sudo
}

# A step that writes into $apps: as you, or with sudo when need_admin_for said so.
in_apps() { if [[ -n "$admin" ]]; then sudo "$@"; else "$@"; fi; }

# Runs a command with its output held back, shown (indented) only when it fails.
quietly() {
  local output status=0
  output="$("$@" 2>&1)" || status=$?
  if [[ $status -ne 0 ]]; then printf '%s\n' "$output" | sed 's/^/    /' >&2; fi
  return $status
}

# Someone at this Mac can answer macOS's dialogs: this runs in a terminal there, not over SSH (a keychain or trust
# dialog asked from an SSH session fails with "User interaction is not allowed", and nobody may see a question).
at_the_mac() { [[ -t 0 && -z "${SSH_CONNECTION:-}${SSH_CLIENT:-}${SSH_TTY:-}" ]]; }

# --- Local code-signing identity --------------------------------------------------------------------------------
# macOS keeps "may control Terminal" (TCC) per app and checks it against the app's designated requirement. Signed ad
# hoc, that requirement is the build's hash, so every update asks again; signed with this certificate it is
# `identifier "app.agentstray.tray" and certificate leaf = H"<certificate hash>"`, the same for every build.

# SHA-1 of the valid (trusted, unexpired) code-signing identity named $identity in the login keychain, if any.
valid_identity() {
  { security find-identity -v -p codesigning "$keychain" 2>/dev/null || true; } |
    awk -v name="\"$identity\"" '$1 ~ /^[0-9]+\)$/ && index($0, name) { print $2; exit }'
}

# SHA-1 hashes of every certificate named exactly $identity in the login keychain, valid or not.
certificate_hashes() {
  { security find-certificate -a -Z -c "$identity" "$keychain" 2>/dev/null || true; } |
    awk -v label="\"labl\"<blob>=\"$identity\"" '/^SHA-1 hash:/ { hash = $3 } index($0, label) { print hash }'
}

# Deletes the certificates of certificate_hashes with their keys and, where macOS lets it, their trust setting.
delete_identity() {
  local hash failed=0
  for hash in $(certificate_hashes); do
    security delete-identity -Z "$hash" -t "$keychain" >/dev/null 2>&1 ||
      security delete-identity -Z "$hash" "$keychain" >/dev/null 2>&1 ||
      security delete-certificate -Z "$hash" "$keychain" >/dev/null 2>&1 ||
      { echo "Could not delete the certificate $hash: delete \"$identity\" in Keychain Access (login, My Certificates)." >&2; failed=1; }
  done
  return $failed
}

# A self-signed code-signing certificate and its key, made by LibreSSL (/usr/bin/openssl: its PKCS#12 defaults are
# what `security import` reads; a Homebrew OpenSSL 3 writes AES that it may refuse), imported into the login keychain
# for codesign (the key cannot be exported again). The key never leaves the temporary folder, which only you can read.
create_identity() (
  umask 077
  local keys="$work/keys" pass
  mkdir "$keys"
  cat > "$keys/cert.cnf" <<CNF
[req]
distinguished_name = dn
x509_extensions = ext
prompt = no
[dn]
CN = $identity
[ext]
basicConstraints = critical, CA:FALSE
keyUsage = critical, digitalSignature
extendedKeyUsage = critical, codeSigning
subjectKeyIdentifier = hash
CNF
  quietly /usr/bin/openssl req -x509 -newkey rsa:2048 -nodes -sha256 -days 3650 -config "$keys/cert.cnf" \
    -keyout "$keys/key.pem" -out "$keys/cert.pem" || return 1
  pass="$(/usr/bin/openssl rand -hex 16)"
  AT_P12_PASS="$pass" quietly /usr/bin/openssl pkcs12 -export -name "$identity" -inkey "$keys/key.pem" \
    -in "$keys/cert.pem" -passout env:AT_P12_PASS -out "$keys/identity.p12" || return 1
  rm -f "$keys/key.pem"
  # The file's random password is on this command line for a moment; `security import` takes it no other way
  # without a dialog, and the file is deleted right after.
  quietly security import "$keys/identity.p12" -k "$keychain" -f pkcs12 -x -P "$pass" -T /usr/bin/codesign || return 1
  rm -f "$keys/identity.p12"
  # Without Apple's tools in the key's partition list codesign would ask for the key on every install.
  echo "  Next: the password of your login keychain (usually your login password), so codesign may use the key without"
  echo "  asking on every install."
  if ! security set-key-partition-list -S apple-tool:,apple: -s -l "$identity" "$keychain" >/dev/null; then
    echo "  The key's access list was not changed: when macOS asks whether codesign may use the key, answer Always Allow." >&2
  fi
  echo "  macOS now shows a dialog asking for your password to trust this certificate for code signing (your user only)."
  security add-trusted-cert -r trustRoot -p codeSign "$keys/cert.pem"
)

# Sets signing_hash to a valid local identity: the existing one, or a new one when someone at the Mac can answer the
# keychain password prompt and the trust dialog. Each failure says why and leaves signing_hash empty (ad hoc).
prepare_identity() {
  signing_hash="$(valid_identity)"
  [[ -n "$signing_hash" ]] && return 0
  if ! at_the_mac; then
    echo "Warning: over SSH (or without a terminal) macOS cannot show the keychain dialogs, so the local signing identity" >&2
    echo "  \"$identity\" was not created. Run install.sh in Terminal on the Mac to create it." >&2
    return 1
  fi
  if [[ ! -f "$keychain" ]]; then
    echo "Warning: no login keychain at $keychain, so no local signing identity." >&2
    return 1
  fi
  if [[ -n "$(certificate_hashes)" ]]; then
    echo "Replacing the earlier \"$identity\", which is not trusted for code signing (or has expired)."
    delete_identity || return 1
  fi
  echo "Creating the code-signing identity \"$identity\" in your login keychain (once: every later install reuses it,"
  echo "so macOS keeps the app's permission to control Terminal across updates)."
  if ! create_identity; then
    echo "Warning: the identity could not be created or trusted." >&2
    return 1
  fi
  signing_hash="$(valid_identity)"
  if [[ -z "$signing_hash" ]]; then
    sleep 1 # trust settings reach the identity search a moment later
    signing_hash="$(valid_identity)"
  fi
  if [[ -z "$signing_hash" ]]; then
    echo "Warning: \"$identity\" is in the keychain but not valid for code signing (was the trust dialog cancelled?)." >&2
    return 1
  fi
}

# Signs the staged bundle $1 as you (the identity lives in your keychain, which sudo cannot use): with the local
# identity when there is a valid one, else ad hoc (Apple silicon runs only signed code).
sign_bundle() {
  if [[ $ad_hoc -eq 0 ]] && prepare_identity &&
    quietly codesign --force --deep --timestamp=none --keychain "$keychain" --sign "$signing_hash" "$1"; then
    echo "Signed with \"$identity\"."
    return 0
  fi
  [[ -n "$signing_hash" ]] && echo "Warning: signing with \"$identity\" failed (above)." >&2
  codesign --force --deep --sign - "$1"
  if [[ $ad_hoc -eq 1 ]]; then
    echo "Signed ad hoc (--ad-hoc): macOS asks again about Terminal after every update."
  else
    echo "Signed ad hoc instead: macOS asks about Terminal again after each update, until an install run in Terminal on" >&2
    echo "  the Mac sets up the local signing identity." >&2
  fi
}

remove_signing_identity() {
  if [[ -z "$(certificate_hashes)" ]]; then
    echo "No \"$identity\" in $keychain."
    return 0
  fi
  echo "Removing the local signing identity \"$identity\" and its trust setting (macOS may ask for your password)."
  delete_identity && echo "Removed. The next install creates a new one, and macOS asks once more about Terminal."
}

# --- Terminal permission -----------------------------------------------------------------------------------------
# macOS asks now whether the app may control Terminal (and iTerm2), not at the first "New agent" or "Go to window".
# The app starts through LaunchServices (`open`) so that macOS names Agents Tray in the question (started from this
# shell it would count as Terminal); a new instance (-n) asks, prints the answers and quits; -W waits for it.
request_automation() {
  local answers="$work/automation.txt" targets="Terminal"
  [[ -d /Applications/iTerm.app ]] && targets="Terminal and iTerm2"
  echo
  if ! at_the_mac; then
    echo "Not asking about $targets now (nobody may be at the Mac's screen to answer); macOS asks the first time the app"
    echo "opens Terminal. To ask later, in Terminal on the Mac: open -n -W \"$app\" --args --request-automation"
    return 0
  fi
  echo "macOS now asks whether Agents Tray may control $targets (it opens agents there and brings a session's tab to"
  echo "the front): answer Allow (OK)."
  : > "$answers"
  if open -n -W -g --stdout "$answers" "$app" --args --request-automation; then
    if [[ -s "$answers" ]]; then sed 's/^/  /' "$answers"; else echo "  No answer came back; see $data/logs/app.log."; fi
  else
    echo "  Could not ask; macOS asks the first time the app opens Terminal." >&2
  fi
}

# --- Install / uninstall -----------------------------------------------------------------------------------------

# Asks a running copy to quit (it removes its menu-bar icon); any copy's executable reaches the running one.
quit_running() {
  local bundle
  for bundle in "$legacy_app" "$app"; do
    if [[ -d "$bundle" && -x "$(executable "$bundle")" ]]; then
      "$(executable "$bundle")" --exit || true
      sleep 1
      return 0
    fi
  done
}

# The copy 0.7.0 put into ~/Applications: one copy only, the one in $apps.
remove_legacy() {
  if [[ -d "$legacy_app" && "$legacy_app" != "$app" ]]; then
    if rm -rf "$legacy_app"; then
      echo "Removed the older copy $legacy_app"
    else
      echo "Could not remove the older copy $legacy_app; delete it by hand." >&2
    fi
  fi
}

write_launch_agent() {
  mkdir -p "$(dirname "$launch_agent")"
  cat > "$launch_agent" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key><string>app.agentstray.tray</string>
  <key>ProgramArguments</key><array><string>/usr/bin/open</string><string>-a</string><string>$app</string></array>
  <key>RunAtLoad</key><true/>
</dict>
</plist>
PLIST
  echo "Autostart: $launch_agent"
}

if [[ $uninstall -eq 0 && $remove_identity -eq 1 ]]; then
  remove_signing_identity
  exit $?
fi

if [[ $uninstall -eq 1 ]]; then
  quit_running
  if [[ -x "$cli" ]]; then
    "$cli" uninstall-statusline || echo "The status line was not removed (exit code $?)." >&2
    "$cli" uninstall-statusline --agent antigravity || echo "The Antigravity status line was not removed (exit code $?)." >&2
  fi
  if [[ -d "$app" ]]; then
    need_admin_for "$app" "Removing the app from"
    in_apps rm -rf "$app"
    echo "Removed $app"
  fi
  remove_legacy
  rm -f "$launch_agent" "$cli"
  echo "Agents tray is uninstalled. Its settings and logs stay in $data; delete that folder to remove them too."
  if [[ $remove_identity -eq 1 ]]; then
    remove_signing_identity || true
  elif [[ -n "$(certificate_hashes)" ]]; then
    echo "The local signing identity \"$identity\" stays in your login keychain for a later install. To remove it:"
    echo "  bash \"$0\" --remove-signing-identity     (or: security delete-identity -t -c \"$identity\")"
  fi
  exit 0
fi

if [[ ! -d "$source_dir/Agents Tray.app" || ! -f "$source_dir/agents-tray-cli" ]]; then
  echo "No \"Agents Tray.app\" and agents-tray-cli in $source_dir" >&2
  exit 1
fi

# The bundle is made ready in a folder of yours first: a downloaded archive marks what it holds as quarantined and the
# app carries no Developer ID, so Gatekeeper would refuse to open it (files never quarantined have nothing to drop);
# then it is signed as you, which also works when only sudo may write $apps (copies keep their signature).
staged="$work/Agents Tray.app"
cp -R "$source_dir/Agents Tray.app" "$staged"
xattr -dr com.apple.quarantine "$staged" 2>/dev/null || true
sign_bundle "$staged"

quit_running
mkdir -p "$apps" 2>/dev/null || true
need_admin_for "$app" "Installing into"
in_apps rm -rf "$app"
in_apps cp -R "$staged" "$app"
if ! quietly codesign --verify --deep "$app"; then
  echo "Warning: the installed copy's signature does not verify (above); signing it ad hoc where it lives." >&2
  in_apps codesign --force --deep --sign - "$app"
fi
remove_legacy

# The CLI runs under Claude Code (status line) and in Terminal (agents). Running agents keep the old
# file open; replacing it by rename leaves them undisturbed.
mkdir -p "$data/bin"
cp "$source_dir/agents-tray-cli" "$cli.new"
chmod +x "$cli.new"
xattr -d com.apple.quarantine "$cli.new" 2>/dev/null || true
mv -f "$cli.new" "$cli"

if [[ $statusline -eq 1 ]]; then
  "$cli" install-statusline || echo "The status line was not installed (exit code $?)." >&2
  # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
  if [[ -d "$HOME/.gemini/antigravity-cli" || -x "$HOME/.local/bin/agy" ]] || command -v agy >/dev/null 2>&1; then
    "$cli" install-statusline --agent antigravity || echo "The Antigravity status line was not installed (exit code $?)." >&2
  fi
fi

# A login item from an earlier install still points at the old place: write it again for the new one.
if [[ $autostart -eq 1 || -f "$launch_agent" ]]; then
  write_launch_agent
fi

echo
echo "Installed Agents Tray: $app"
echo "Helper (status line, agents): $cli"
if [[ $start -eq 1 ]]; then
  request_automation
  open "$app"
  echo "Started. It lives in the menu bar (the robot icon at the top right), not in the Dock."
else
  echo "Not started (--no-start)."
fi
echo "To open it later: Spotlight or Launchpad, \"Agents Tray\"; or open \"$app\"."
