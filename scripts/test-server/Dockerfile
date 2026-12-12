# A fresh Debian or Ubuntu server for trying remote agents by hand (scripts/test-server.ps1): openssh-server and sudo,
# nothing of the tray, no package lists (apt fetches them, as on a fresh image), no systemd. No host keys and no login
# in the image: each container makes its own keys at start, the script adds the login with its password.
ARG BASE=ubuntu:24.04
FROM ${BASE}
ENV DEBIAN_FRONTEND=noninteractive
RUN for attempt in 1 2 3 4 5; do \
      apt-get update -qq && apt-get install -y -qq --no-install-recommends openssh-server sudo >/dev/null && break; \
      echo "apt failed (attempt $attempt)" >&2; rm -rf /var/lib/apt/lists/*; sleep 5; \
    done \
 && test -x /usr/sbin/sshd && command -v sudo >/dev/null \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /run/sshd \
 && sed -i 's/^session\s\+required\s\+pam_loginuid.so/session optional pam_loginuid.so/' /etc/pam.d/sshd \
 && printf 'PasswordAuthentication yes\n' > /etc/ssh/sshd_config.d/10-test-server.conf \
 && rm -f /etc/ssh/ssh_host_*
COPY start.sh /usr/local/sbin/start-test-server
RUN chmod 755 /usr/local/sbin/start-test-server
EXPOSE 22
CMD ["/usr/local/sbin/start-test-server"]
