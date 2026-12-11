# The probe's second call: the setup login reaches root (directly, by passwordless sudo, or with the password). The
# wrapper's elevation line says how; this says it got there.

at_step() {
  at_mark step start
  at_mark fact "uid=$(id -u)"
}

at_main "$@"
