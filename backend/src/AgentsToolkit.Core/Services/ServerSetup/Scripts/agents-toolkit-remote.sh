#!/bin/sh
# Agents Toolkit's root helper on a server (docs/remote-agents/PLAN.md, decision 12), at
# /usr/local/lib/agents-toolkit-remote/agents-toolkit-remote. The service user runs it as root through its one sudoers rule,
# without a password, for the root parts of an update and of a clean; setup runs the same text with its setup login.
# It is the only root entry point after setup, so its arguments are a closed set, each checked:
#   agents-toolkit-remote update <token>
#   agents-toolkit-remote clean <token> [sign-ins] [transcripts] [projects]
#   agents-toolkit-remote packages <name>...
# (the token, 16 to 64 hex digits, names the tray's run: called again with it, the helper follows that run's job.)
# update installs the tray's packages that are missing and records the build the service user's `current` names; clean
# stops what runs as the service user, removes the server part, the agents' CLIs, the data of the kinds named, linger,
# this helper, its rule and the packages the install added (by the install record); with all three kinds the service
# user, its home and the record go too, else the record stays (state cleaned) so the account left is still this
# install's. Both run as a job that survives the loss of the ssh session that started it. packages is the agents' own:
# it installs packages from the server's repositories by their names only (no apt options, files or addresses), at once
# in the caller's terminal, and records nothing (a clean leaves them).
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
export PATH
# No inherited IFS (unset is the default: space, tab, newline).
unset ENV BASH_ENV CDPATH IFS
umask 022
# @lib
# @args

at_usage() {
  echo "usage: agents-toolkit-remote update <token> | clean <token> [sign-ins] [transcripts] [projects] |" \
    "packages <name>..." >&2
  exit 2
}

# The most names one packages call takes.
AT_PACKAGES_MAX=50

# An agent's packages: each a Debian package name (lower-case letters, digits, + . -, a letter or digit first), which
# apt reads as nothing but a name; then the lists fetched and the packages installed as the setup installs its own.
at_packages() {
  [ $# -ge 1 ] && [ $# -le "$AT_PACKAGES_MAX" ] || at_usage
  for at_p in "$@"; do
    printf '%s' "$at_p" | grep -Eq '^[a-z0-9][a-z0-9+.-]{0,99}$' ||
      { echo "agents-toolkit-remote: not a package name: $at_p" >&2; exit 2; }
  done
  echo "installing: $*"
  at_install "$@" || { echo "agents-toolkit-remote: apt-get could not install: $*" >&2; exit 1; }
  echo "installed: $*"
}

# The data kinds, checked, each once in a fixed order.
at_kinds() {
  at_ks=no at_kt=no at_kp=no
  for at_k in "$@"; do
    case "$at_k" in
      sign-ins) at_ks=yes ;;
      transcripts) at_kt=yes ;;
      projects) at_kp=yes ;;
      *) return 1 ;;
    esac
  done
  [ "$at_ks" = yes ] && printf 'sign-ins '
  [ "$at_kt" = yes ] && printf 'transcripts '
  [ "$at_kp" = yes ] && printf 'projects '
  return 0
}

at_step() {
  at_is_root || { echo "agents-toolkit-remote: it runs as root" >&2; exit 2; }
  at_verb=${1:-}
  if [ "$at_verb" = packages ]; then
    shift
    at_packages "$@"
    exit 0
  fi
  [ $# -ge 2 ] && at_valid_token "$2" || at_usage
  at_token=$2
  shift 2
  case "$at_verb" in
    update)
      [ $# -eq 0 ] || at_usage
      at_mark step start
      at_job update "$at_token" update
      ;;
    clean)
      at_list=$(at_kinds "$@") || at_usage
      at_mark step start
      at_job clean "$at_token" clean $at_list --spare $(at_ancestors $$)
      ;;
    *) at_usage ;;
  esac
}

at_job_body() {
  [ "$(basename "$at_rbase")" = "${1:-}" ] || return 2
  case "$1" in
    update) [ $# -eq 1 ] && at_update ;;
    clean) shift && at_clean "$@" ;;
    *) return 2 ;;
  esac
}

at_update() {
  at_record_load || { echo "agents-toolkit: no install record of the tray here" >&2; return 3; }
  at_ensure_packages || return $?
  at_home_dir=$(at_home)
  [ -n "$at_home_dir" ] || { echo "agents-toolkit: no service user" >&2; return 4; }
  at_build=$(readlink "$at_home_dir/.local/lib/agents-toolkit/current" 2> /dev/null)
  printf '%s' "$at_build" | grep -Eq '^[0-9A-Za-z][0-9A-Za-z.+_-]{0,99}$' ||
    { echo "agents-toolkit: no server part under $at_home_dir" >&2; return 4; }
  at_record_load || return 3
  rec_build=$at_build rec_state=installed
  at_record_save || return 1
  at_mark build "$at_build"
}

at_clean() {
  at_cs=no at_ct=no at_cp=no at_spare=''
  while [ $# -gt 0 ]; do
    case "$1" in
      sign-ins) at_cs=yes ;;
      transcripts) at_ct=yes ;;
      projects) at_cp=yes ;;
      --spare)
        shift
        for at_x in "$@"; do case "$at_x" in '' | *[!0-9]*) return 2 ;; esac; done
        at_spare="$*"
        break
        ;;
      *) return 2 ;;
    esac
    shift
  done
  at_full=no
  [ "$at_cs$at_ct$at_cp" = yesyesyes ] && at_full=yes
  at_record_load
  at_loaded=$?
  # The account is the tray's when the record says the tray created it; a record that does not read is a broken
  # install the user asked to clean.
  at_ours=no
  { [ "$at_loaded" -eq 0 ] && [ "$rec_user" = true ]; } || [ "$at_loaded" -eq 2 ] && at_ours=yes
  at_uid=$(id -u "$AT_USER" 2> /dev/null)
  if [ -n "$at_uid" ] && [ "$at_ours" = yes ]; then
    at_stop_user "$at_uid" "$at_spare"
    find /tmp /var/tmp -xdev -mindepth 1 -maxdepth 1 -uid "$at_uid" -exec rm -rf {} + 2> /dev/null
    if [ "$at_full" = no ]; then
      echo "removing the server part and the agents' CLIs"
      sed -n '/^# ---- user clean begin ----$/,/^# ---- user clean end ----$/p' "$0" |
        at_as_user sh -s -- "$(at_home)" $(at_kinds_of "$at_cs" "$at_ct" "$at_cp")
    fi
  fi
  if at_has_systemd && command -v loginctl > /dev/null 2>&1; then
    loginctl disable-linger "$AT_USER" 2> /dev/null && echo "linger is off"
  fi
  rm -f "$AT_SUDOERS"
  rm -rf "$AT_HELPER_DIR"
  echo "removed the helper and its sudoers rule"
  [ "$at_loaded" -eq 0 ] && at_purge_packages $rec_packages
  at_defer_user=no
  if [ "$at_full" = yes ] && [ -n "$at_uid" ] && [ "$at_ours" = yes ]; then
    if at_spares_user "$at_uid"; then
      # The service user's own ssh session asked: it goes once that session has ended (after the status).
      at_defer_user=yes
      at_mark result user-removal-pending
    else
      at_remove_user
    fi
  fi
  if [ "$at_full" = no ] && [ "$at_loaded" -eq 0 ] && [ "$at_ours" = yes ] && [ -n "$at_uid" ]; then
    # The account stays with the data left unticked: the record keeps saying it is this install's, so a later setup
    # reuses it and a later full clean removes it.
    rm -f "$AT_BEFORE" "$AT_BEFORE.token"
    rec_build='' rec_state=cleaned rec_packages='' rec_linger=false
    at_record_save && echo "kept the install record: the account and the data left are this install's"
  else
    rm -rf "$AT_STATE"
    echo "removed the install record"
  fi
}

at_kinds_of() {
  [ "$1" = yes ] && printf 'sign-ins '
  [ "$2" = yes ] && printf 'transcripts '
  [ "$3" = yes ] && printf 'projects '
  return 0
}

# Whether a spared process (the ssh session that asked) runs as the service user.
at_spares_user() {
  for at_x in $at_spare; do
    [ "$(sed -n 's/^Uid:[[:space:]]*\([0-9]*\).*/\1/p' "/proc/$at_x/status" 2> /dev/null)" = "$1" ] && return 0
  done
  return 1
}

at_remove_user() {
  at_ruid=$(id -u "$AT_USER" 2> /dev/null) || return 0
  # Expired first: no new login (a key's neither, through PAM's account check) can start a process between the stop and
  # userdel, which refuses an account still in use.
  usermod -e 1 "$AT_USER" 2> /dev/null
  at_try=1
  while [ "$at_try" -le 3 ]; do
    at_stop_user "$at_ruid" ''
    if at_has_systemd && command -v loginctl > /dev/null 2>&1; then
      loginctl terminate-user "$AT_USER" 2> /dev/null
      loginctl disable-linger "$AT_USER" 2> /dev/null
      sleep 1
    fi
    at_stop_user "$at_ruid" ''
    find /tmp /var/tmp -xdev -mindepth 1 -maxdepth 1 -uid "$at_ruid" -exec rm -rf {} + 2> /dev/null
    userdel -r "$AT_USER" 2>&1 | grep -v 'mail spool'
    getent passwd "$AT_USER" > /dev/null || break
    at_try=$((at_try + 1))
    sleep 1
  done
  if getent passwd "$AT_USER" > /dev/null; then
    echo "agents-toolkit: the account $AT_USER could not be removed" >&2
    return 1
  fi
  getent group "$AT_USER" > /dev/null && groupdel "$AT_USER"
  # The shadow tools' backups would still name the account: they get the files as they are now.
  for at_f in passwd group shadow gshadow subuid subgid; do
    [ -f "/etc/$at_f-" ] && grep -q "^$AT_USER:" "/etc/$at_f-" && cp -p "/etc/$at_f" "/etc/$at_f-"
  done
  echo "removed the account $AT_USER and its home"
  return 0
}

# After a clean's status: a full clean asked by the service user's own session removes the account once that session
# has ended, unless a setup has claimed the server meanwhile (its install record is there again: the account is that
# setup's now); then, once the step had time to read the status, the jobs' files go (at_job_tidy: this clean's and
# those of jobs that ended before it, never a newer run's, the folders only when empty).
at_job_after() {
  [ "$(basename "$at_rbase")" = clean ] || return 0
  if [ "${at_defer_user:-no}" = yes ]; then
    # Only the service user's own processes among the spared ones count: the ancestry also holds root's sshd
    # listener, which never ends.
    at_wuid=$(id -u "$AT_USER" 2> /dev/null)
    at_w=0
    while [ -n "$at_wuid" ] && [ "$at_w" -lt 60 ]; do
      at_any=no
      for at_x in $at_spare; do
        [ "$(sed -n 's/^Uid:[[:space:]]*\([0-9]*\).*/\1/p' "/proc/$at_x/status" 2> /dev/null)" = "$at_wuid" ] &&
          at_any=yes
      done
      [ "$at_any" = no ] && break
      sleep 1
      at_w=$((at_w + 1))
    done
    if [ -e "$AT_RECORD" ]; then
      echo "a setup has started meanwhile: the account $AT_USER stays"
    else
      at_remove_user
    fi
  fi
  sleep 20
  at_job_locked at_job_tidy "$at_rbase" "$at_rtoken"
  return 0
}

at_main "$@"
exit $?

# What a clean removes as the service user itself (never root inside its home), when the user stays: the server part,
# the agents' CLIs, the dotfiles their installers changed put back, and the data of the kinds named.
# ---- user clean begin ----
cd "$1" || exit 1
shift
s=no t=no p=no
for k in "$@"; do
  case "$k" in
    sign-ins) s=yes ;;
    transcripts) t=yes ;;
    projects) p=yes ;;
  esac
done
saved=.local/lib/agents-toolkit/dotfiles
for f in .bashrc .profile; do
  if [ -f "$saved/$f.absent" ]; then
    rm -f "$f"
  elif [ -f "$saved/$f" ]; then
    cp -p "$saved/$f" "$f"
  fi
done
rm -rf .local/lib/agents-toolkit .local/bin/claude .local/share/claude .local/state/claude .local/bin/codex .codex/packages \
  .local/bin/agy .cache .npm
data=.local/share/AgentsToolkit
if [ -d "$data" ]; then
  for e in "$data"/* "$data"/.[!.]*; do
    [ -e "$e" ] || continue
    case "${e#"$data"/}" in
      settings.db | settings.db-wal | settings.db-shm | settings.key | settings.lock | agents-tray.db | agents-tray.db-wal | agents-tray.db-shm | token.key | codex | agy) [ "$s" = yes ] && rm -rf "$e" ;;
      status | launches | antigravity) [ "$t" = yes ] && rm -rf "$e" ;;
      *) rm -rf "$e" ;;
    esac
  done
  rmdir "$data" 2> /dev/null
fi
signins=".claude/.credentials.json .claude.json .codex/auth.json .gemini/antigravity-cli/antigravity-oauth-token"
[ "$s" = yes ] && rm -f $signins
if [ "$t" = yes ]; then
  keep=$(mktemp -d .agents-toolkit-keep.XXXXXX) || exit 1
  for f in $signins; do
    [ -e "$f" ] || continue
    mkdir -p "$keep/$(dirname "$f")" && mv "$f" "$keep/$f"
  done
  rm -rf .claude .codex .gemini
  (cd "$keep" && find . -type f) | while IFS= read -r f; do
    mkdir -p "$(dirname "$f")" && mv "$keep/$f" "$f"
  done
  rm -rf "$keep"
fi
[ "$p" = yes ] && rm -rf projects
for f in .local/bin .local/share .local/lib .local/state .local; do rmdir "$f" 2> /dev/null; done
echo "the service user's files are cleaned"
# ---- user clean end ----
