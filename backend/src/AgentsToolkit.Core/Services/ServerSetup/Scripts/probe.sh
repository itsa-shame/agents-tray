# The probe (plan step 3), run as the setup login without elevation: what the server is, nothing changed. Each fact is a
# line "agents-toolkit-fact: <name>=<value>"; the install record, when there is one, follows line by line.

at_fact() {
  at_mark fact "$1=$2"
}

at_os_value() {
  sed -n "s/^$1=//p" /etc/os-release 2>/dev/null | head -n 1 | tr -d '"' | tr -cd '[:print:]'
}

at_step() {
  at_mark step start
  at_fact os-id "$(at_os_value ID)"
  at_fact os-version "$(at_os_value VERSION_ID)"
  at_fact os-name "$(at_os_value PRETTY_NAME)"
  at_fact machine "$(uname -m)"
  at_fact glibc "$(getconf GNU_LIBC_VERSION 2>/dev/null | sed 's/^glibc //')"
  at_folder=/home
  [ -d "$at_folder" ] || at_folder=/
  at_fact free-kb "$(df -Pk "$at_folder" 2>/dev/null | awk 'NR == 2 { print $4 }')"
  if at_has_systemd; then at_fact systemd yes; else at_fact systemd no; fi
  if command -v sudo >/dev/null 2>&1; then at_fact sudo yes; else at_fact sudo no; fi
  if getent passwd "$AT_USER" >/dev/null; then at_fact service-user yes; else at_fact service-user no; fi
  if [ -f /var/lib/agents-tray-remote/install.json ]; then at_fact old-install yes; else at_fact old-install no; fi
  at_need=$AT_PACKAGES
  command -v sudo >/dev/null 2>&1 || at_need="$at_need sudo"
  at_fact missing "$(at_missing_packages $at_need | tr ' ' ',')"
  if [ -f "$AT_RECORD" ]; then
    if [ -r "$AT_RECORD" ]; then
      at_fact record yes
      sed 's/^/agents-toolkit-record: /' "$AT_RECORD"
    else
      at_fact record unreadable
    fi
  else
    at_fact record no
  fi
}

at_main "$@"
