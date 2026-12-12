#!/bin/sh
# The container's start (scripts/test-server/Dockerfile): host keys of its own, then sshd in the foreground, its log
# on stderr (docker logs).
set -e
ssh-keygen -A >/dev/null
exec /usr/sbin/sshd -D -e
