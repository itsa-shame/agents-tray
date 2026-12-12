# The packages the server part needs (plan step 5), as a job: apt survives the loss of the ssh session that started
# it, and running the step again follows it to its end. Only missing packages are installed; the record names them.

at_step() {
  at_mark step start
  umask 022
  at_job packages "$job_token"
}

at_job_body() {
  umask 022
  at_ensure_packages
}

at_main "$@"
