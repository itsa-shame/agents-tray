# The service user (decision 11) and the public key the tray logs in with afterwards ($key). The account is created
# only when missing, and the record says so before it is; an account of that name the tray did not create is refused.
# The key is written by the service user itself, never by root inside a home that user owns.

at_step() {
  at_mark step start
  umask 022
  at_record_load || at_refuse broken "the install record does not read" 72
  [ "$rec_owner" = "$owner" ] || at_refuse foreign "the server part belongs to another tray install" 70
  if ! getent passwd "$AT_USER" > /dev/null; then
    if [ "$rec_user" != true ]; then
      rec_user=true
      at_record_save || exit 1
    fi
    useradd -m -s /bin/bash "$AT_USER" || exit 1
    echo "created the account $AT_USER"
  elif [ "$rec_user" != true ]; then
    at_refuse user-taken "an account named $AT_USER exists and the tray did not create it" 71
  else
    echo "the account $AT_USER is there"
  fi
  at_as_user sh -c '
    cd "$1" || exit 1
    umask 077
    mkdir -p .ssh && chmod 700 .ssh || exit 1
    touch .ssh/authorized_keys && chmod 600 .ssh/authorized_keys || exit 1
    grep -qxF -- "$2" .ssh/authorized_keys || printf "%s\n" "$2" >> .ssh/authorized_keys
  ' agents-toolkit-key "$(at_home)" "$key" || exit 1
  echo "the key is authorized"
}

at_main "$@"
