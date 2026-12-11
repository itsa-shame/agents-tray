# Linger for the service user, so its sessions survive an administrator's KillUserProcesses=yes (S6). Where systemd
# does not run (a container) there is no linger: the step says it is unavailable and goes on.

at_step() {
  at_mark step start
  umask 022
  if ! at_has_systemd || ! command -v loginctl > /dev/null 2>&1; then
    at_mark result unavailable
    echo "systemd does not run here: no linger"
    return 0
  fi
  loginctl enable-linger "$AT_USER" || exit 1
  at_record_load || at_refuse broken "the install record does not read" 72
  if [ "$rec_linger" != true ]; then
    rec_linger=true
    at_record_save || exit 1
  fi
  echo "linger is on for $AT_USER"
}

at_main "$@"
