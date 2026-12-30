# Shared by every setup step and by the root helper (docs/remote-agents/PLAN.md, Setting a machine up): the lines the
# tray reads, the install record, the service user's processes, the packages, and long steps run as detached jobs.
# The tray puts this file after each script's preamble; nothing here runs by itself.

AT_USER=agents-toolkit
AT_STATE=/var/lib/agents-toolkit-remote
AT_RECORD=$AT_STATE/install.json
AT_BEFORE=$AT_STATE/packages-before
AT_HELPER_DIR=/usr/local/lib/agents-toolkit-remote
AT_HELPER=$AT_HELPER_DIR/agents-toolkit-remote
AT_SUDOERS=/etc/sudoers.d/agents-toolkit-remote
AT_ROOT_JOBS=/run/agents-toolkit-remote/jobs
AT_JOBS_LOCK=/run/lock/agents-toolkit-remote.lock
AT_PACKAGES='tmux git bubblewrap ca-certificates curl procps libssl3'

# A line the tray reads: agents-toolkit-<kind>: <text>.
at_mark() {
  printf 'agents-toolkit-%s: %s\n' "$1" "$2"
}

# Refuses the step with a reason the tray knows (on stdout) and a sentence (on stderr).
at_refuse() {
  at_mark refused "$1"
  printf 'agents-toolkit: %s\n' "$2" >&2
  exit "${3:-70}"
}

at_is_root() {
  [ "$(id -u)" -eq 0 ]
}

at_has_systemd() {
  [ -d /run/systemd/system ] && command -v systemctl >/dev/null 2>&1
}

at_home() {
  getent passwd "$AT_USER" | cut -d: -f6
}

at_as_user() {
  runuser -u "$AT_USER" -- "$@"
}

# ---- the install record: one key a line, written only by these scripts, so sed reads it back ----

at_record_load() {
  rec_owner='' rec_build='' rec_state='' rec_packages='' rec_user=false rec_linger=false
  [ -f "$AT_RECORD" ] || return 1
  rec_owner=$(at_record_value owner)
  rec_build=$(at_record_value build)
  rec_state=$(at_record_value state)
  rec_user=$(at_record_value userCreated)
  rec_linger=$(at_record_value lingerSet)
  rec_packages=$(sed -n 's/^  "packagesAdded": \[\(.*\)\],$/\1/p' "$AT_RECORD" | tr -d '",')
  printf '%s' "$rec_owner" | grep -Eq '^[0-9a-f]{32}$' || return 2
  for at_p in $rec_packages; do at_valid_package "$at_p" || return 2; done
  return 0
}

at_record_value() {
  sed -n "s/^  \"$1\": \"\{0,1\}\([^\",]*\)\"\{0,1\},\{0,1\}\$/\1/p" "$AT_RECORD" | head -n 1
}

at_record_save() {
  mkdir -p "$AT_STATE" && chmod 755 "$AT_STATE" || return 1
  at_list=''
  for at_p in $rec_packages; do at_list="$at_list${at_list:+, }\"$at_p\""; done
  {
    printf '{\n'
    printf '  "version": 1,\n'
    printf '  "owner": "%s",\n' "$rec_owner"
    printf '  "build": "%s",\n' "$rec_build"
    printf '  "state": "%s",\n' "$rec_state"
    printf '  "packagesAdded": [%s],\n' "$at_list"
    printf '  "userCreated": %s,\n' "$rec_user"
    printf '  "lingerSet": %s,\n' "$rec_linger"
    printf '  "updatedAt": "%s"\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
    printf '}\n'
  } > "$AT_RECORD.tmp" && chmod 644 "$AT_RECORD.tmp" && mv -f "$AT_RECORD.tmp" "$AT_RECORD"
}

# ---- packages ----

at_valid_package() {
  printf '%s' "$1" | grep -Eq '^[a-z0-9][a-z0-9.+-]{0,99}$'
}

# Installed, or left with its configuration files: what a purge would still remove.
at_package_present() {
  case "$(dpkg-query -W -f '${db:Status-Abbrev}' "$1" 2>/dev/null)" in
    i* | rc*) return 0 ;;
    *) return 1 ;;
  esac
}

at_package_installed() {
  case "$(dpkg-query -W -f '${db:Status-Abbrev}' "$1" 2>/dev/null)" in
    ii*) return 0 ;;
    *) return 1 ;;
  esac
}

at_installed_list() {
  dpkg-query -W -f '${db:Status-Abbrev} ${Package}\n' 2>/dev/null | awk '$1 ~ /^ii/ { print $2 }' | sort -u
}

# The wanted packages that are not installed; libssl3 counts as there when libssl3t64 is (the name apt picks for it).
at_missing_packages() {
  at_missing=''
  for at_p in "$@"; do
    if [ "$at_p" = libssl3 ] && at_package_installed libssl3t64; then continue; fi
    at_package_installed "$at_p" || at_missing="$at_missing $at_p"
  done
  printf '%s\n' "$at_missing" | sed 's/^ //'
}

at_union() {
  printf '%s\n' $1 $2 | grep -v '^$' | sort -u | tr '\n' ' ' | sed 's/ $//'
}

at_apt() {
  DEBIAN_FRONTEND=noninteractive NEEDRESTART_MODE=a apt-get -q -o DPkg::Lock::Timeout=300 -o Acquire::Retries=3 "$@"
}

# dpkg itself never waits for its lock, as apt does (DPkg::Lock::Timeout): while another package manager runs (the
# daily unattended-upgrade, seen on Ubuntu 26.04 with systemd) it fails at once with "... lock was locked by ...", and
# a purge would take the packages for kept. Runs dpkg again while it says so, up to 5 minutes as apt waits.
# SUDO_FORCE_REMOVE lets a purge of sudo go (the service user's rule is gone by then).
at_dpkg() {
  at_dwaited=0
  while :; do
    at_dsaid=$(SUDO_FORCE_REMOVE=yes DEBIAN_FRONTEND=noninteractive dpkg "$@" 2>&1)
    at_drc=$?
    if [ "$at_drc" -ne 0 ] && [ "$at_dwaited" -lt 300 ] && printf '%s\n' "$at_dsaid" | grep -q 'locked by'; then
      [ "$at_dwaited" -eq 0 ] && echo "dpkg is busy (another package manager runs): waiting for its lock"
      sleep 5
      at_dwaited=$((at_dwaited + 5))
      continue
    fi
    [ -z "$at_dsaid" ] || printf '%s\n' "$at_dsaid" | grep -v '^(Reading database'
    return "$at_drc"
  done
}

# The lists fetched and the packages installed, tried again together: mirrors answer "Hash Sum mismatch" or fail to
# fetch now and then, and a mirror in the middle of a sync serves lists that do not fit together for minutes (seen on
# Ubuntu 26.04: an unsatisfiable dependency until the lists were fetched again); the pauses grow (10, 20, 30, 40 s).
at_install() {
  at_try=1
  while :; do
    at_apt update && at_apt -y --no-install-recommends install "$@" && return 0
    [ "$at_try" -ge 5 ] && return 1
    echo "apt-get failed (attempt $at_try); fetching the lists again"
    sleep $((at_try * 10))
    at_try=$((at_try + 1))
  done
}

# The tray's packages (sudo too when it is missing) installed when missing; the record names every package the install
# added, the dependencies included, so cleaning removes exactly those. What was installed before is listed once per job
# (by its token, so a job that died and starts again keeps the first list): a later run that installs again must not
# count what the administrator installed since the first setup as the tray's.
at_ensure_packages() {
  at_wanted=$AT_PACKAGES
  command -v sudo >/dev/null 2>&1 || at_wanted="$at_wanted sudo"
  at_dpkg --configure -a || return 1
  at_need=$(at_missing_packages $at_wanted)
  if [ -z "$at_need" ]; then
    echo "every package is installed: $at_wanted"
    return 0
  fi
  echo "installing: $at_need"
  at_record_load || return 3
  at_snapshot_before || return 1
  # The names first: a run cut short is still known to have asked for them.
  rec_packages=$(at_union "$rec_packages" "$at_need")
  at_record_save || return 1
  at_install $at_need || return 1
  at_added=$(at_installed_list | comm -13 "$AT_BEFORE" - | tr '\n' ' ')
  at_record_load || return 3
  rec_packages=$(at_union "$rec_packages" "$at_added")
  at_record_save || return 1
  echo "installed: $at_need"
}

# The installed list before this job's apt run, written once per job token (the job's .token file beside its script).
at_snapshot_before() {
  at_tok=$(at_read "${at_rbase:-}.token")
  if [ -n "$at_tok" ] && [ -f "$AT_BEFORE" ] && [ "$(at_read "$AT_BEFORE.token")" = "$at_tok" ]; then
    return 0
  fi
  at_installed_list > "$AT_BEFORE.tmp" && mv -f "$AT_BEFORE.tmp" "$AT_BEFORE" || return 1
  printf '%s\n' "$at_tok" > "$AT_BEFORE.token"
}

# Purges the packages in passes until none goes: dpkg never removes a package another installed one depends on, so a
# package something else came to need is kept (and named), never taken with it.
at_purge_packages() {
  at_left=''
  for at_p in "$@"; do at_package_present "$at_p" && at_left="$at_left $at_p"; done
  while [ -n "$at_left" ]; do
    echo "purging:$at_left"
    at_dpkg --purge $at_left
    at_still=''
    for at_p in $at_left; do at_package_present "$at_p" && at_still="$at_still $at_p"; done
    [ "$at_still" = "$at_left" ] && break
    at_left=$at_still
  done
  [ -z "$at_left" ] || at_mark kept "$(echo $at_left)"
}

# ---- the service user's processes ----

# The pids whose real user is $1, from /proc (procps may be missing).
at_user_pids() {
  for at_s in /proc/[0-9]*/status; do
    at_uid=$(sed -n 's/^Uid:[[:space:]]*\([0-9]*\).*/\1/p' "$at_s" 2>/dev/null)
    [ "$at_uid" = "$1" ] || continue
    at_pid=${at_s#/proc/}
    echo "${at_pid%/status}"
  done
}

# This process and its parents up to init: what a stop must spare so that the ssh session that asked can report.
at_ancestors() {
  at_p=$1
  at_out=''
  while [ -n "$at_p" ] && [ "$at_p" -gt 1 ] 2>/dev/null; do
    at_out="$at_out $at_p"
    at_p=$(sed 's/.*) //' "/proc/$at_p/stat" 2>/dev/null | cut -d' ' -f2)
  done
  echo $at_out
}

# Ends the service user's processes but those in $2 (pids): TERM, up to 5 s, then KILL.
at_stop_user() {
  at_victims=''
  for at_pid in $(at_user_pids "$1"); do
    case " $2 " in *" $at_pid "*) continue ;; esac
    at_victims="$at_victims $at_pid"
  done
  [ -n "$at_victims" ] || return 0
  echo "stopping:$at_victims"
  kill -TERM $at_victims 2>/dev/null
  at_wait=0
  while [ "$at_wait" -lt 5 ]; do
    at_alive=''
    for at_pid in $at_victims; do kill -0 "$at_pid" 2>/dev/null && at_alive="$at_alive $at_pid"; done
    [ -n "$at_alive" ] || return 0
    sleep 1
    at_wait=$((at_wait + 1))
  done
  kill -KILL $at_alive 2>/dev/null
  return 0
}


# ---- long steps: a detached job with a log and a status, followed until it ends ----
#
# A step that takes long runs as a job: this script again with --job, started detached (a transient systemd unit where
# systemd runs, else setsid), so a lost ssh session leaves it running. The step follows the job's log until its status
# says it ended and exits with its code. Each run of a step names its job with a token: the same step of the same run
# called again follows that job (or reports its end, or starts it again when it died); another run's token starts a new
# job, after one still running has ended. Followers never remove a job's files: an orphaned one could take them from
# the next. Only a finished clean removes root jobs' files, late (agents-toolkit-remote's at_job_after), under the root
# jobs' lock that starting a root job takes too: a run started meanwhile keeps its folder and its files.

at_job_dir() {
  if at_is_root; then echo "$AT_ROOT_JOBS"; else echo "$HOME/.local/lib/agents-toolkit/jobs"; fi
}

# at_job_locked <command> [args…]: as root, the command while holding the root jobs' lock; as the service user, as it
# is (nothing removes its jobs late).
at_job_locked() {
  if at_is_root && command -v flock > /dev/null 2>&1 && mkdir -p "${AT_JOBS_LOCK%/*}"; then
    { flock 9 && "$@"; } 9> "$AT_JOBS_LOCK"
    return
  fi
  "$@"
}

# at_job_files <base> <token>: the files that start a job, its folder made first (again, when a finished clean has just
# taken it away empty).
at_job_files() {
  mkdir -p "${1%/*}" && chmod 700 "${1%/*}" || return 1
  cp "$0" "$1.sh" || return 1
  rm -f "$1.pid"
  : > "$1.log"
  printf '%s\n' "$2" > "$1.token"
  echo starting > "$1.status"
}

# at_job_tidy <base> <token>: under the lock, after a finished job (a clean): its own files unless another run of its
# name has taken them, the files of jobs that ended before it started, then the folder and the one above it if nothing
# else is left in them. A job started since keeps its files.
at_job_tidy() {
  at_tbase=$1 at_ttoken=$2
  at_tdir=${at_tbase%/*}
  for at_tstatus in "$at_tdir"/*.status; do
    [ -f "$at_tstatus" ] || continue
    at_tb=${at_tstatus%.status}
    [ "$at_tb" != "$at_tbase" ] || continue
    [ "$at_tstatus" -nt "$at_tbase.token" ] && continue
    case "$(at_read "$at_tstatus")" in done\ *) ;; *) continue ;; esac
    rm -f "$at_tb.sh" "$at_tb.log" "$at_tb.status" "$at_tb.status.tmp" "$at_tb.pid" "$at_tb.token"
  done
  if [ "$(at_read "$at_tbase.token")" = "$at_ttoken" ]; then
    rm -f "$at_tbase.sh" "$at_tbase.log" "$at_tbase.status" "$at_tbase.status.tmp" "$at_tbase.pid" "$at_tbase.token"
  fi
  rmdir "$at_tdir" 2> /dev/null && rmdir "${at_tdir%/*}" 2> /dev/null && rm -f "$AT_JOBS_LOCK"
  return 0
}

at_read() {
  [ -f "$1" ] && cat "$1" 2> /dev/null
  return 0
}

at_valid_token() {
  printf '%s' "$1" | grep -Eq '^[0-9a-f]{16,64}$'
}

# at_job <name> <token> [args…]: start (unless running) and follow; the script's at_job_body runs the job with the args.
at_job() {
  at_jname=$1 at_jtoken=$2
  shift 2
  at_valid_token "$at_jtoken" || { echo "agents-toolkit: not a job token" >&2; return 2; }
  at_jdir=$(at_job_dir)
  mkdir -p "$at_jdir" && chmod 700 "$at_jdir" || return 1
  at_base=$at_jdir/$at_jname
  if [ "$(at_read "$at_base.token")" != "$at_jtoken" ]; then
    if at_job_running "$at_base"; then
      at_mark job waiting
      at_job_follow "$at_base" no
    fi
    at_job_start "$at_base" "$at_jtoken" "$@" || return 1
    at_mark job started
  else
    case "$(at_read "$at_base.status")" in
      done\ *) at_mark job finished ;;
      *)
        if at_job_alive "$at_base"; then
          at_mark job following
        else
          at_job_start "$at_base" "$at_jtoken" "$@" || return 1
          at_mark job restarted
        fi
        ;;
    esac
  fi
  at_job_follow "$at_base" yes "$at_jtoken" "$@"
}

at_job_running() {
  case "$(at_read "$1.status")" in
    running | starting) at_job_alive "$1" ;;
    *) return 1 ;;
  esac
}

at_job_start() {
  at_sbase=$1 at_stoken=$2
  shift 2
  at_job_locked at_job_files "$at_sbase" "$at_stoken" || return 1
  at_unit="agents-toolkit-$(basename "$at_sbase")-$$"
  if at_is_root && at_has_systemd && command -v systemd-run > /dev/null 2>&1 &&
    systemd-run --quiet --collect --unit "$at_unit" sh "$at_sbase.sh" --job "$at_sbase" "$@" > /dev/null 2>&1; then
    return 0
  fi
  if ! at_is_root && at_has_systemd && command -v systemd-run > /dev/null 2>&1 &&
    systemd-run --user --quiet --collect --unit "$at_unit" sh "$at_sbase.sh" --job "$at_sbase" "$@" > /dev/null 2>&1; then
    return 0
  fi
  setsid sh "$at_sbase.sh" --job "$at_sbase" "$@" < /dev/null > /dev/null 2>&1 &
  return 0
}

at_job_alive() {
  at_apid=$(at_read "$1.pid")
  if [ -z "$at_apid" ]; then
    # Started, its pid not written yet: give it 30 s.
    [ "$(at_read "$1.status")" = starting ] &&
      [ $(($(date +%s) - $(stat -c %Y "$1.status" 2> /dev/null || echo 0))) -lt 30 ]
    return
  fi
  kill -0 "$at_apid" 2> /dev/null && tr '\0' ' ' < "/proc/$at_apid/cmdline" 2> /dev/null | grep -qF -- "$1.sh"
}

# at_job_follow <base> <restart: yes|no> [token args…]: prints the log as it grows, returns the job's code.
at_job_follow() {
  at_fbase=$1 at_frestart=$2
  shift 2
  at_off=0
  at_lost=0
  at_restarts=0
  while :; do
    at_state=$(at_read "$at_fbase.status")
    at_size=0
    [ -f "$at_fbase.log" ] && at_size=$(wc -c < "$at_fbase.log")
    if [ "$at_size" -gt "$at_off" ]; then
      tail -c +"$((at_off + 1))" "$at_fbase.log" | head -c "$((at_size - at_off))"
      at_off=$at_size
    fi
    case "$at_state" in done\ *) return "${at_state#done }" ;; esac
    if at_job_alive "$at_fbase"; then
      at_lost=0
    else
      at_lost=$((at_lost + 1))
      if [ "$at_lost" -ge 3 ]; then
        [ "$at_frestart" = yes ] && [ "$at_restarts" -lt 1 ] ||
          { echo "agents-toolkit: the job ended without a status" >&2; return 98; }
        at_job_start "$at_fbase" "$@" || return 1
        at_mark job restarted
        at_restarts=1 at_lost=0 at_off=0
      fi
    fi
    sleep 1
  done
}

# The job itself: its pid and status written, its output to the log, its end as "done <code>". Only a job of this
# user's job folder, by a plain name, that a step has just started: the helper runs as root for whoever may call it.
at_job_run() {
  at_rbase=$2
  shift 2
  case "$at_rbase" in "$(at_job_dir)"/*) ;; *) exit 2 ;; esac
  case "${at_rbase##*/}" in '' | *[!a-z0-9-]*) exit 2 ;; esac
  [ "$(at_read "$at_rbase.status")" = starting ] || exit 2
  # The run's token, for what this job removes late (another run of its name writes its own).
  at_rtoken=$(at_read "$at_rbase.token")
  echo $$ > "$at_rbase.pid"
  echo running > "$at_rbase.status"
  exec >> "$at_rbase.log" 2>&1 < /dev/null
  at_rc=0
  at_job_body "$@" || at_rc=$?
  echo "done $at_rc" > "$at_rbase.status.tmp" && mv -f "$at_rbase.status.tmp" "$at_rbase.status"
  # What runs after the status (a full clean removes the service user once its ssh session has ended).
  if command -v at_job_after > /dev/null 2>&1; then at_job_after "$@"; fi
  exit "$at_rc"
}

# Every script ends with this: the job when started as one, else the step.
at_main() {
  if [ "${1:-}" = --job ]; then
    at_job_run "$@"
  else
    at_step "$@"
  fi
}
