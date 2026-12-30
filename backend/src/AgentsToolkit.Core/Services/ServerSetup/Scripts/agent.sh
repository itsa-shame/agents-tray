# One agent's CLI installed by its vendor's own installer, as the service user (plan step 5; the command the tray uses
# on Linux: curl -fsSL $url | $runner), as a job. The dotfiles the installers edit are saved once beforehand, so a clean
# can put them back. $command is the CLI's name in ~/.local/bin, where every installer puts it.

at_step() {
  at_mark step start
  umask 022
  cd "$HOME" || exit 1
  at_saved=.local/lib/agents-toolkit/dotfiles
  mkdir -p "$at_saved" || exit 1
  for at_f in .bashrc .profile; do
    [ -e "$at_saved/$at_f" ] || [ -e "$at_saved/$at_f.absent" ] && continue
    if [ -f "$at_f" ]; then cp -p "$at_f" "$at_saved/$at_f"; else : > "$at_saved/$at_f.absent"; fi
  done
  at_job "agent-$command" "$job_token"
}

at_job_body() {
  umask 022
  cd "$HOME" || return 1
  PATH="$HOME/.local/bin:$PATH"
  CODEX_NON_INTERACTIVE=1
  export PATH CODEX_NON_INTERACTIVE
  # The installers download a large binary: a download cut short ("curl: (18) Transferred a partial file") is tried
  # again, as apt is.
  at_try=1
  while :; do
    echo "running $url with $runner (attempt $at_try)"
    at_rc=0
    timeout 900 sh -c 'curl -fsSL "$1" | "$2"' agents-toolkit-install "$url" "$runner" || at_rc=$?
    [ "$at_rc" -eq 0 ] && [ -x "$HOME/.local/bin/$command" ] && break
    [ "$at_try" -ge 3 ] && { [ "$at_rc" -ne 0 ] && return "$at_rc"; break; }
    at_try=$((at_try + 1))
    sleep 10
  done
  [ -x "$HOME/.local/bin/$command" ] || { echo "agents-toolkit: $command is not in ~/.local/bin" >&2; return 1; }
  at_mark version "$("$HOME/.local/bin/$command" --version 2> /dev/null | head -n 1)"
}

at_main "$@"
