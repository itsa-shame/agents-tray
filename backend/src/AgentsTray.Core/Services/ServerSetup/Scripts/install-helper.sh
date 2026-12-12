# The root helper (decision 12) and its one sudoers rule: the service user may run the helper as root, nothing else.
# The helper's text follows the marker line at the end of this script; the rule is checked with visudo before it is put
# in place.

at_step() {
  at_mark step start
  umask 022
  at_record_load || at_refuse broken "the install record does not read" 72
  [ "$rec_owner" = "$owner" ] || at_refuse foreign "the server part belongs to another tray install" 70
  command -v visudo > /dev/null 2>&1 || at_refuse no-visudo "visudo is missing: the sudoers rule cannot be checked" 73
  at_tmp=$(mktemp -d) || exit 1
  sed '1,/^# ==== the helper follows ====$/d' "$0" > "$at_tmp/helper" || exit 1
  [ -s "$at_tmp/helper" ] || { echo "agents-tray: the helper's text is missing" >&2; exit 1; }
  printf '%s ALL=(root) NOPASSWD: %s\n' "$AT_USER" "$AT_HELPER" > "$at_tmp/rule"
  visudo -cf "$at_tmp/rule" || { rm -rf "$at_tmp"; exit 1; }
  mkdir -p "$AT_HELPER_DIR" && chown root:root "$AT_HELPER_DIR" && chmod 755 "$AT_HELPER_DIR" || exit 1
  install -m 755 -o root -g root "$at_tmp/helper" "$AT_HELPER" || exit 1
  install -m 440 -o root -g root "$at_tmp/rule" "$AT_SUDOERS" || exit 1
  rm -rf "$at_tmp"
  echo "installed $AT_HELPER and $AT_SUDOERS"
}

at_main "$@"
exit $?
# ==== the helper follows ====
