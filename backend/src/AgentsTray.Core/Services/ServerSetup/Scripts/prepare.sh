# Setup's first root step: the install record of this tray install ($owner), before anything else changes, so a setup
# cut short anywhere is known and can be run again. Refuses a server part of another tray install and an account named
# like the service user that the tray did not create.

at_step() {
  at_mark step start
  umask 022
  if [ -f "$AT_RECORD" ]; then
    at_record_load || at_refuse broken "the install record does not read" 72
    [ "$rec_owner" = "$owner" ] || at_refuse foreign "the server part belongs to another tray install" 70
    echo "the install record is this tray's (build ${rec_build:-none}, $rec_state)"
    return 0
  fi
  if getent passwd "$AT_USER" > /dev/null; then
    at_refuse user-taken "an account named $AT_USER exists and the tray did not create it" 71
  fi
  mkdir -p "$AT_STATE" && chmod 755 "$AT_STATE" || exit 1
  rec_owner=$owner rec_build='' rec_state=installing rec_packages='' rec_user=false rec_linger=false
  at_record_save || exit 1
  echo "wrote the install record"
}

at_main "$@"
