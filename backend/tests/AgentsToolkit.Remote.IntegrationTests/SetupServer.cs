using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A fresh Debian or Ubuntu server for setup (docs/remote-agents/PLAN.md, R3) in a container: openssh-server, and
///     sudo as <see cref="SudoKind" /> says, nothing of the tray. Its setup logins, each with the run's throwaway
///     password: <see cref="Admin" /> (in the sudo group, and with the test's key), <see cref="NoPass" /> (a NOPASSWD
///     rule), <see cref="Plain" /> (no sudo rights) and root. No package lists (apt has to fetch them, as on a fresh
///     image); no systemd. Its image and container are removed at the end.
/// </summary>
internal sealed class SetupServer : ITestServer, IAsyncDisposable
{
    public string Address => "127.0.0.1";

    public int Port => _container.GetMappedPublicPort(SshPort);

    public const string Admin = "admin";

    public const string NoPass = "nopass";

    public const string Plain = "plain";

    public const string Root = "root";

    private const int SshPort = 22;

    /// <summary>Two CPUs and 2 GiB for a setup server's container.</summary>
    private const long CpuLimit = 2_000_000_000;

    private const long MemoryLimit = 2L * 1024 * 1024 * 1024;

    /// <summary>The server, by build arguments: the base image, the password, which sudo (classic, none, rs).</summary>
    private const string Dockerfile =
        """
        ARG BASE
        FROM ${BASE}
        ARG PASSWORD
        ARG SUDO=classic
        ENV DEBIAN_FRONTEND=noninteractive
        RUN packages=openssh-server; \
            [ "$SUDO" = none ] || packages="$packages sudo"; \
            [ "$SUDO" = rs ] && packages="$packages sudo-rs"; \
            for attempt in 1 2 3 4 5 6 7 8; do \
              apt-get update -qq && apt-get install -y -qq --no-install-recommends $packages >/dev/null && break; \
              echo "apt failed (attempt $attempt)" >&2; rm -rf /var/lib/apt/lists/*; sleep 10; \
            done \
         && test -x /usr/sbin/sshd \
         && { [ "$SUDO" = none ] || command -v sudo >/dev/null; } \
         && { [ "$SUDO" != rs ] || sudo --version | grep -qi sudo-rs; } \
         && rm -rf /var/lib/apt/lists/* \
         && mkdir -p /run/sshd \
         && sed -i 's/^session\s\+required\s\+pam_loginuid.so/session optional pam_loginuid.so/' /etc/pam.d/sshd \
         && printf 'PasswordAuthentication yes\nPermitRootLogin yes\n' > /etc/ssh/sshd_config.d/10-tests.conf
        RUN useradd -m -s /bin/bash admin && useradd -m -s /bin/bash nopass && useradd -m -s /bin/bash plain \
         && printf 'admin:%s\nnopass:%s\nplain:%s\nroot:%s\n' "$PASSWORD" "$PASSWORD" "$PASSWORD" "$PASSWORD" | chpasswd \
         && if [ "$SUDO" != none ]; then usermod -aG sudo admin \
              && printf 'nopass ALL=(ALL) NOPASSWD: ALL\n' > /etc/sudoers.d/nopass && chmod 440 /etc/sudoers.d/nopass; fi \
         && mkdir -p /home/admin/.ssh && chmod 700 /home/admin/.ssh
        COPY authorized_keys /home/admin/.ssh/authorized_keys
        RUN chmod 600 /home/admin/.ssh/authorized_keys && chown -R admin:admin /home/admin/.ssh
        EXPOSE 22
        CMD ["/usr/sbin/sshd", "-D", "-e"]
        """;

    private readonly IContainer _container;
    private readonly string _context;
    private readonly IFutureDockerImage _image;

    private SetupServer(IFutureDockerImage image, IContainer container, string context)
    {
        _image = image;
        _container = container;
        _context = context;
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
        await _image.DisposeAsync();
        Directory.Delete(_context, true);
    }

    /// <param name="baseImage">debian:12-slim, ubuntu:24.04…</param>
    /// <param name="password">Every setup login's password.</param>
    /// <param name="sudo">Which sudo the server has.</param>
    /// <param name="publicKey">A key <see cref="Admin" /> accepts.</param>
    public static async Task<SetupServer> StartAsync(string baseImage, string password, SudoKind sudo, string publicKey)
    {
        var context = Path.Combine(Path.GetTempPath(), "att-setup-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(context);
        await File.WriteAllTextAsync(Path.Combine(context, "Dockerfile"), Dockerfile.ReplaceLineEndings("\n"));
        await File.WriteAllTextAsync(Path.Combine(context, "authorized_keys"), publicKey + "\n");

        var image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(context)
            .WithDockerfile("Dockerfile")
            .WithBuildArgument("BASE", baseImage)
            .WithBuildArgument("PASSWORD", password)
            .WithBuildArgument("SUDO", sudo.ToString().ToLowerInvariant())
            .WithName($"agents-toolkit-tests-setup:{Guid.NewGuid():N}")
            .WithCleanUp(true)
            .Build();
        await image.CreateAsync();

        var container = new ContainerBuilder(image)
            .WithPortBinding(SshPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server listening on"))
            // A server of modest size, as the tray's minimum asks; the machine running the tests keeps the rest.
            .WithCreateParameterModifier(parameters =>
            {
                var host = parameters.HostConfig ??
                           throw new InvalidOperationException("Testcontainers gave the container no host configuration.");
                host.NanoCPUs = CpuLimit;
                host.Memory = MemoryLimit;
            })
            .WithCleanUp(true)
            .Build();
        await container.StartAsync();
        return new SetupServer(image, container, context);
    }

    /// <summary>A shell script run as root in the container; its stdout, or a failure with what it said.</summary>
    public async Task<string> RunAsync(string script)
    {
        // A script written in a source file checked out with CRLF must still reach sh with LF.
        var result = await _container.ExecAsync(["sh", "-c", script.ReplaceLineEndings("\n")]);
        return result.ExitCode == 0
            ? result.Stdout
            : throw new InvalidOperationException($"`{script}` ended with {result.ExitCode}: {result.Stdout}{result.Stderr}");
    }

    public Task<bool> JobsEndedAsync()
    {
        return TestServers.JobsEndedAsync(this);
    }

    /// <summary>The container frozen (every process stopped where it is, the network still up): a server that hangs.</summary>
    public Task PauseAsync()
    {
        return _container.PauseAsync();
    }

    public Task UnpauseAsync()
    {
        return _container.UnpauseAsync();
    }

    /// <summary>A file of this computer copied into the container (root's, mode 0644).</summary>
    public async Task CopyAsync(string localFile, string path)
    {
        await _container.CopyAsync(await File.ReadAllBytesAsync(localFile), path);
    }

    /// <summary>Whether a shell test succeeds in the container.</summary>
    public async Task<bool> HoldsAsync(string test)
    {
        return (await _container.ExecAsync(["sh", "-c", test])).ExitCode == 0;
    }
}
