# The Linux end-to-end environment (docs/testing/harness): Ubuntu 26.04 as on GitHub's ubuntu-26.04 runners, the .NET
# SDK (backend, CLI, stand-ins), the Linux client's Python with PyGObject 3.50+, GTK 4 and libadwaita from the
# distribution, Xvfb and a D-Bus session to run it without a desktop, and Node.js 24 with pnpm for Playwright.
# scripts/linux-docker.mjs builds it, copies the working tree in and runs the tests.
FROM mcr.microsoft.com/dotnet/sdk:10.0-resolute

ARG NODE_VERSION=24.22.1
ARG PNPM_VERSION=12.18.0

# HTTPS mirrors, no proxy caching and retries: plain-HTTP index files can arrive stale ("Hash Sum mismatch"). git: the
# folder mappings of remote agents run it, here and on the sandbox's fake servers (docs/testing/harness/remote.md).
RUN sed -i 's|http://\(archive\|security\)\.ubuntu\.com|https://\1.ubuntu.com|g' /etc/apt/sources.list.d/ubuntu.sources \
    && printf 'Acquire::Retries "5";\nAcquire::http::No-Cache "true";\nAcquire::https::No-Cache "true";\n' \
        > /etc/apt/apt.conf.d/80-e2e \
    && apt-get update \
    && apt-get install -y --no-install-recommends \
        python3 python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1 libgl1-mesa-dri libegl1 \
        xvfb xauth dbus dbus-x11 \
        fonts-dejavu-core ca-certificates curl xz-utils procps git \
    && rm -rf /var/lib/apt/lists/*

RUN arch="$(dpkg --print-architecture | sed 's/amd64/x64/')" \
    && curl -fsSL "https://nodejs.org/dist/v${NODE_VERSION}/node-v${NODE_VERSION}-linux-${arch}.tar.xz" \
        | tar -xJ -C /usr/local --strip-components=1 \
    && npm install --global "pnpm@${PNPM_VERSION}" \
    && npm cache clean --force

# The backend, the CLI and the stand-ins are framework-dependent: they find the runtime through DOTNET_ROOT (the
# sandbox passes it on). GTK draws with Cairo on Xvfb's X11, no GPU.
ENV DOTNET_ROOT=/usr/share/dotnet \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    GDK_BACKEND=x11 \
    GSK_RENDERER=cairo \
    LIBGL_ALWAYS_SOFTWARE=1

# The caches' folders exist and belong to tester, so Docker volumes mounted on them start with tester as their owner.
RUN useradd --create-home --shell /bin/bash tester \
    && mkdir -p /home/tester/.nuget /home/tester/.local/share/pnpm \
    && chown -R tester:tester /home/tester
USER tester
# dotnet-stack, for the managed stacks of a test build that stopped answering (dotnet-stack report -p <pid>).
RUN dotnet tool install --global dotnet-stack
ENV PATH="/home/tester/.dotnet/tools:${PATH}"
WORKDIR /home/tester/agents-toolkit
