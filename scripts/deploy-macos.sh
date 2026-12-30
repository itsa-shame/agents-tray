#!/usr/bin/env bash
# Installs an already published Agents Toolkit for macOS (a folder with "Agents Toolkit.app", its helper inside, as
# install-macos.sh builds it from source): the app into /Applications (sudo only for the steps that write there, when
# the folder or an older copy is not yours), signed with a local code-signing identity ("Agents Toolkit Local Signing",
# made once in your login keychain) so that macOS keeps the app's permission to control Terminal across updates, else
# ad hoc; has macOS ask now whether the app may control Terminal; starts the app as you. The app itself, when it
# starts, copies its helper agents-toolkit-cli to ~/Library/Application Support/AgentsToolkit/bin and points Claude Code's
# status line (and the Antigravity CLI's, when installed) at it. A copy that 0.7.0 put into ~/Applications is quit
# and removed. The release archive holds only the app, without this script. See README.md.
#
#   deploy-macos.sh --source <folder> [--apps <folder>] [--autostart] [--no-start] [--ad-hoc]
#   deploy-macos.sh --uninstall [--apps <folder>] [--remove-signing-identity]
#   deploy-macos.sh --remove-signing-identity
set -euo pipefail

source_dir=""
apps="/Applications"
autostart=0
start=1
uninstall=0
ad_hoc=0
remove_identity=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --source) source_dir="${2:?--source needs a folder}"; shift ;;
    --apps) apps="${2:?--apps needs a folder}"; shift ;;
    --autostart) autostart=1 ;;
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

data="$HOME/Library/Application Support/AgentsToolkit"
# The app was Agents Tray until 0.13.0: its data folder is used further, and an install takes over from its bundle.
old_data="$HOME/Library/Application Support/AgentsTray"
if [[ ! -d "$data" && -d "$old_data" ]]; then data="$old_data"; fi
app="$apps/Agents Toolkit.app"
legacy_app="$HOME/Applications/Agents Tray.app" # where 0.7.0 installed
cli="$data/bin/agents-toolkit-cli" # the app copies its helper there when it starts
bundle_id="app.agentstoolkit.tray" # CFBundleIdentifier: only a bundle carrying it is replaced or removed
launch_agent="$HOME/Library/LaunchAgents/$bundle_id.plist"
old_bundle_id="app.agentstray.tray"
old_app="$apps/Agents Tray.app"
old_launch_agent="$HOME/Library/LaunchAgents/$old_bundle_id.plist"
admin="" # "sudo" once a step in $apps needs it
identity="Agents Toolkit Local Signing"
keychain="$HOME/Library/Keychains/login.keychain-db"
signing_hash="" # SHA-1 of the local identity once it is valid

# The staged bundle and the identity's key files; removed however the script ends. A replacement interrupted half way
# (swap_in) puts the earlier app back first.
work="$(mktemp -d)"
swap=""          # the folder in $apps the new copy is swapped in through
previous_aside=0 # 1 while the earlier app sits in $swap/previous.app
cleanup() {
  if [[ -n "$swap" ]]; then
    if [[ $previous_aside -eq 1 && ! -e "$app" ]]; then in_apps mv "$swap/previous.app" "$app" || true; fi
    in_apps rm -rf "$swap" || true
  fi
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM HUP

# A value from a bundle's Info.plist; empty when there is none.
bundle_value() { /usr/libexec/PlistBuddy -c "Print :$2" "$1/Contents/Info.plist" 2>/dev/null || true; }

# Whether $1 is nothing, or a copy of this app (by its bundle identifier): anything else there is never replaced or
# removed.
ours_or_free() { [[ ! -e "$1" || "$(bundle_value "$1" CFBundleIdentifier)" == "$bundle_id" ]]; }

refuse_foreign() {
  if ! ours_or_free "$1"; then
    echo "$1 is another app (not $bundle_id), so it was left alone: move or rename it, or pass --apps <folder>." >&2
    exit 1
  fi
}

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
# `identifier "app.agentstoolkit.tray" and certificate leaf = H"<certificate hash>"`, the same for every build.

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
# The import gives the key an access list that lets codesign use it without asking, and no partition list (macOS 26),
# so nothing else is set on it: `set-key-partition-list` could not even find it by name, since `security import`
# names a PKCS#12's key "Imported Private Key" (only the certificate gets the friendly name), and that name would
# match other imported keys too.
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
  echo "  macOS now shows a dialog asking for your password to trust this certificate for code signing (your user only)."
  echo "  (Should macOS ever ask whether codesign may use the key, answer Always Allow: it then stops asking.)"
  security add-trusted-cert -r trustRoot -p codeSign "$keys/cert.pem"
)

# Sets signing_hash to a valid local identity: the existing one, or a new one when someone at the Mac can answer the
# trust dialog. Each failure says why and leaves signing_hash empty (ad hoc).
prepare_identity() {
  signing_hash="$(valid_identity)"
  [[ -n "$signing_hash" ]] && return 0
  if ! at_the_mac; then
    echo "Warning: over SSH (or without a terminal) macOS cannot show the keychain dialogs, so the local signing identity" >&2
    echo "  \"$identity\" was not created. Run scripts/install-macos.sh in Terminal on the Mac to create it." >&2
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
    echo "Signed ad hoc (--ad-hoc): macOS may ask again about Terminal after an update."
  else
    echo "Signed ad hoc instead: macOS may ask about Terminal again after an update, until an install run in Terminal on" >&2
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
# The app starts through LaunchServices (`open`) so that macOS names Agents Toolkit in the question (started from this
# shell it would count as Terminal); a new instance (-n) asks about each target not decided yet, writes a line per
# target into the answers file and quits; -W waits for it. Whether macOS asks is known only to the app, so the text
# before it says "if".
request_automation() {
  local answers="$work/automation.txt" targets="Terminal"
  [[ -d /Applications/iTerm.app ]] && targets="Terminal and iTerm2"
  echo
  if ! at_the_mac; then
    echo "Not asking about $targets now (nobody may be at the Mac's screen to answer); macOS asks the first time the app"
    echo "opens Terminal. To ask later, in Terminal on the Mac: open -n -W \"$app\" --args --request-automation"
    return 0
  fi
  echo "Checking whether Agents Toolkit may control $targets (it opens agents there and brings a session's tab to the"
  echo "front). If macOS asks, answer Allow (OK)."
  : > "$answers"
  if open -n -W -g "$app" --args --request-automation --answers "$answers"; then
    if [[ -s "$answers" ]]; then sed 's/^/  /' "$answers"; else echo "  No answer came back; see $data/logs/app.log."; fi
  else
    echo "  Could not ask; macOS asks the first time the app opens Terminal." >&2
  fi
}

# --- Install / uninstall -----------------------------------------------------------------------------------------

# The app's executable name as a bundle's Info.plist gives it (the installed one, the one being installed, 0.7.0's).
executable_name() {
  local bundle name
  for bundle in "$app" "${staged:-}" "$legacy_app"; do
    name="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$bundle/Contents/Info.plist" 2>/dev/null)" || continue
    [[ -n "$name" ]] && { echo "$name"; return 0; }
  done
  echo "agents-toolkit"
}

# Whether a process runs the app from the bundle $1 (also one already deleted). pgrep finds candidates by the
# executable's name; their command line is compared with the path literally (pgrep -f would read the path as a
# regular expression).
runs_from() {
  local name pid
  name="$(executable_name)"
  for pid in $(pgrep -x "$name" 2>/dev/null || true); do
    [[ "$(ps -o command= -p "$pid" 2>/dev/null)" == "$1/Contents/MacOS/$name"* ]] && return 0
  done
  return 1
}

# Waits up to $2 seconds until no process runs the app from the bundle $1; false if one still does.
wait_until_stopped() {
  local tries=$(($2 * 5))
  while runs_from "$1"; do
    ((tries-- > 0)) || return 1
    sleep 0.2
  done
}

# Waits up to $2 seconds until no backend runs from the bundle $1 (it goes with the app: asked to on its exit, else a
# few seconds after its last client); false if one still does.
wait_until_backend_stopped() {
  local tries=$(($2 * 5)) pid running
  while true; do
    running=''
    for pid in $(pgrep -x agents-toolkit-backend 2>/dev/null || true); do
      [[ "$(ps -o command= -p "$pid" 2>/dev/null)" == "$1/Contents/Helpers/agents-toolkit-backend"* ]] && running=1
    done
    [[ -z "$running" ]] && return 0
    ((tries-- > 0)) || return 1
    sleep 0.2
  done
}

# Mutagen's daemon (folder mappings) goes with the backend; one a killed backend left is ended here. Only the tray's own:
# its executable lives in the tray's data folder.
stop_mutagen() {
  local pid
  for pid in $(pgrep -x mutagen 2>/dev/null || true); do
    [[ "$(ps -o command= -p "$pid" 2>/dev/null)" == "$data/mutagen/"* ]] &&
      kill "$pid" 2>/dev/null || true
  done
}

# Waits up to $1 seconds until the installed app runs.
wait_until_running() {
  local tries=$(($1 * 5))
  until runs_from "$app"; do
    ((tries-- > 0)) || return 1
    sleep 0.2
  done
}

# Asks a running copy to quit (it removes its menu-bar icon) and waits until it has; any copy's executable reaches the
# running one.
quit_running() {
  local bundle
  for bundle in "$legacy_app" "$app"; do
    if [[ -d "$bundle" && -x "$(executable "$bundle")" ]]; then
      "$(executable "$bundle")" --exit || true
      wait_until_stopped "$legacy_app" 10 && wait_until_stopped "$app" 10 ||
        echo "Warning: the running copy has not quit within 10 seconds." >&2
      wait_until_backend_stopped "$app" 10 ||
        echo "Warning: the backend of the running copy has not quit within 10 seconds." >&2
      stop_mutagen
      return 0
    fi
  done
}

is_old_app() { [[ "$(bundle_value "$1" CFBundleIdentifier)" == "$old_bundle_id" ]]; }

# Asks Agents Tray, this app until 0.13.0, to quit, and waits until it and its backend have.
quit_old() {
  local bundle tries
  for bundle in "$legacy_app" "$old_app"; do
    [[ -d "$bundle" ]] && is_old_app "$bundle" || continue
    "$(executable "$bundle")" --exit || true
    tries=50
    while pgrep -f "^$bundle/Contents/(MacOS/agents-tray|Helpers/agents-tray-backend)" > /dev/null 2>&1; do
      ((tries-- > 0)) || { echo "Warning: Agents Tray has not quit within 10 seconds." >&2; break; }
      sleep 0.2
    done
  done
}

# Agents Tray's bundle and login item, once the new app is in place. Its data folder stays: the new app goes on in it.
remove_old() {
  if [[ -d "$old_app" ]] && is_old_app "$old_app"; then
    need_admin_for "$old_app" "Removing the older app from"
    in_apps rm -rf "$old_app"
    echo "Removed Agents Tray: $old_app"
  fi
  rm -f "$old_launch_agent"
}

# Starts the installed app as you. Right after a copy has exited (the --request-automation one, or the copy asked to
# quit), LaunchServices may still count it as running and hand the open to it: `open` then fails with -600
# (procNotFound) and nothing starts. So the open waits until no copy runs, and is repeated while none comes up.
start_app() {
  local attempt
  if ! wait_until_stopped "$legacy_app" 10 || ! wait_until_stopped "$app" 10; then
    echo "Warning: an earlier copy still runs, so the new one may not start: quit Agents Toolkit from its menu, then open" >&2
    echo "  \"$app\"." >&2
  fi
  for attempt in 1 2 3 4 5; do
    if open "$app" 2>"$work/open.txt" && wait_until_running 5; then
      echo "Started. It lives in the menu bar (the robot icon at the top right), not in the Dock."
      return 0
    fi
    sleep 1
  done
  echo "The app did not start ($(tr '\n' ' ' < "$work/open.txt")). Open it from Spotlight or Launchpad, or: open \"$app\"" >&2
}

# The copy 0.7.0 put into ~/Applications: one copy only, the one in $apps.
remove_legacy() {
  if [[ -d "$legacy_app" && "$legacy_app" != "$old_app" ]] && is_old_app "$legacy_app"; then
    if rm -rf "$legacy_app"; then
      echo "Removed the older copy $legacy_app"
    else
      echo "Could not remove the older copy $legacy_app; delete it by hand." >&2
    fi
  fi
}

# The app's path goes in through plutil, which escapes it: a folder named with & or < would break a hand-written plist.
write_launch_agent() {
  mkdir -p "$(dirname "$launch_agent")"
  cat > "$work/launch.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key><string>$bundle_id</string>
  <key>ProgramArguments</key><array><string>/usr/bin/open</string><string>-a</string></array>
  <key>RunAtLoad</key><true/>
</dict>
</plist>
PLIST
  # Appended, not replaced: on macOS 26 "plutil -replace" at an array index inserts, which left an empty fourth
  # argument after the path when the template carried a placeholder.
  plutil -insert ProgramArguments.2 -string "$app" "$work/launch.plist"
  if [[ "$(plutil -extract ProgramArguments raw -o - "$work/launch.plist")" != 3 ]]; then
    echo "The launch agent's arguments are not the three expected ones: $work/launch.plist" >&2
    exit 1
  fi
  mv -f "$work/launch.plist" "$launch_agent"
  echo "Autostart: $launch_agent"
}

# Puts the staged bundle at $app: a copy next to it first, then two renames in the same folder; the earlier app is
# moved aside and brought back when the second rename fails or the script is interrupted (cleanup). So a failed copy
# never leaves the folder without an app, as removing the old copy before copying the new one could.
swap_in() {
  swap="$(in_apps mktemp -d "$apps/.agents-toolkit-install.XXXXXX")"
  in_apps ditto "$staged" "$swap/Agents Toolkit.app"
  if [[ -e "$app" ]]; then
    in_apps mv "$app" "$swap/previous.app"
    previous_aside=1
  fi
  in_apps mv "$swap/Agents Toolkit.app" "$app"
  previous_aside=0
  in_apps rm -rf "$swap"
  swap=""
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
  refuse_foreign "$app"
  if [[ -d "$app" ]]; then
    need_admin_for "$app" "Removing the app from"
    in_apps rm -rf "$app"
    echo "Removed $app"
  fi
  remove_legacy
  rm -f "$launch_agent" "$cli"
  echo "Agents Toolkit is uninstalled. Its settings and logs stay in $data; delete that folder to remove them too."
  if [[ $remove_identity -eq 1 ]]; then
    remove_signing_identity || true
  elif [[ -n "$(certificate_hashes)" ]]; then
    echo "The local signing identity \"$identity\" stays in your login keychain for a later install. To remove it:"
    echo "  bash \"$0\" --remove-signing-identity     (or: security delete-identity -t -c \"$identity\")"
  fi
  exit 0
fi

if [[ -z "$source_dir" ]]; then
  echo "Which build to install: --source <folder with \"Agents Toolkit.app\"> (scripts/install-macos.sh builds one)." >&2
  exit 2
fi
if [[ ! -x "$source_dir/Agents Toolkit.app/Contents/Helpers/agents-toolkit-cli" ||
      ! -x "$source_dir/Agents Toolkit.app/Contents/Helpers/agents-toolkit-backend" ]]; then
  echo "No \"Agents Toolkit.app\" with its helpers (Contents/Helpers/agents-toolkit-cli, agents-toolkit-backend) in $source_dir" >&2
  exit 1
fi

# The bundle is made ready in a folder of yours first: a quarantine mark (a build copied from a download) is dropped,
# since the app carries no Developer ID and Gatekeeper would refuse to open it (files never quarantined have nothing to
# drop); then it is signed as you, helper included, which also works when only sudo may write $apps (copies keep their
# signature).
refuse_foreign "$app"

staged="$work/Agents Toolkit.app"
ditto "$source_dir/Agents Toolkit.app" "$staged"
xattr -dr com.apple.quarantine "$staged" 2>/dev/null || true
sign_bundle "$staged"

quit_old
quit_running
mkdir -p "$apps" 2>/dev/null || true
need_admin_for "$app" "Installing into"
swap_in
if ! quietly codesign --verify --deep "$app"; then
  echo "Warning: the installed copy's signature does not verify (above); signing it ad hoc where it lives." >&2
  in_apps codesign --force --deep --sign - "$app"
fi
remove_legacy

# A login item from an earlier install still points at the old place: write it again for the new one.
if [[ $autostart -eq 1 || -f "$launch_agent" || -f "$old_launch_agent" ]]; then
  write_launch_agent
fi
remove_old

echo
echo "Installed Agents Toolkit: $app"
echo "When it starts, the app copies its helper (status line, agents) to $cli and sets the status lines up."
if [[ $start -eq 1 ]]; then
  request_automation
  start_app
else
  echo "Not started (--no-start)."
fi
echo "To open it later: Spotlight or Launchpad, \"Agents Toolkit\"; or open \"$app\"."
