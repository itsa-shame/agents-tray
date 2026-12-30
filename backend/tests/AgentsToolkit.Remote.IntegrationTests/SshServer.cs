using System.Globalization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A Debian or Ubuntu server in a container: openssh-server, OpenSSL and no desktop; the service user
///     <see cref="ServiceUser" /> with the test's key and the server part hand-installed under its home, the
///     <c>current</c> link pointing at it (docs/remote-agents/PLAN.md, Server layout); and <see cref="PasswordUser" />,
///     who logs in with a password. No procps: the server part must not need ps. Its image and container are removed at
///     the end.
/// </summary>
internal sealed class SshServer : IAsyncDisposable
{
    public string Address => "127.0.0.1";

    public int Port => _container.GetMappedPublicPort(SshPort);

    public const string ServiceUser = "agents-toolkit";

    public const string PasswordUser = "tester";

    public const string DataDir = "/home/agents-toolkit/.local/share/AgentsToolkit";

    private const int SshPort = 22;

    /// <summary>
    ///     The server, by build arguments: the base image and the password. apt is tried again (mirrors fail now and
    ///     then); containers have no loginuid to set, so the PAM session takes pam_loginuid as optional; everything of the
    ///     service user is its own.
    /// </summary>
    private const string Dockerfile =
        """
        ARG BASE
        FROM ${BASE}
        ARG PASSWORD
        ENV DEBIAN_FRONTEND=noninteractive
        RUN for attempt in 1 2 3 4 5; do \
              apt-get update -qq && apt-get install -y -qq --no-install-recommends openssh-server ca-certificates \
                >/dev/null && break; \
              echo "apt failed (attempt $attempt)" >&2; sleep 5; \
            done \
         && test -x /usr/sbin/sshd \
         && (apt-get install -y -qq --no-install-recommends libssl3t64 >/dev/null 2>&1 \
             || apt-get install -y -qq --no-install-recommends libssl3 >/dev/null) \
         && rm -rf /var/lib/apt/lists/* \
         && mkdir -p /run/sshd \
         && sed -i 's/^session\s\+required\s\+pam_loginuid.so/session optional pam_loginuid.so/' /etc/pam.d/sshd \
         && printf 'PasswordAuthentication yes\n' > /etc/ssh/sshd_config.d/10-tests.conf
        RUN useradd -m -u 2001 -s /bin/bash agents-toolkit \
         && useradd -m -u 2002 -s /bin/bash tester \
         && echo "tester:${PASSWORD}" | chpasswd
        COPY authorized_keys /home/agents-toolkit/.ssh/authorized_keys
        COPY server/ /home/agents-toolkit/.local/lib/agents-toolkit/build/
        RUN chmod 700 /home/agents-toolkit/.ssh && chmod 600 /home/agents-toolkit/.ssh/authorized_keys \
         && chmod 755 /home/agents-toolkit/.local/lib/agents-toolkit/build/agents-toolkit-cli \
                      /home/agents-toolkit/.local/lib/agents-toolkit/build/agents-toolkit-server \
         && ln -s build /home/agents-toolkit/.local/lib/agents-toolkit/current \
         && chown -R agents-toolkit:agents-toolkit /home/agents-toolkit
        EXPOSE 22
        CMD ["/usr/sbin/sshd", "-D", "-e"]
        """;

    /// <summary>The pids of the server part's processes, read from /proc (there is no ps).</summary>
    private const string BackendPids =
        "for p in /proc/[0-9]*; do tr '\\0' ' ' < $p/cmdline 2>/dev/null | grep -q '[a]gents-toolkit-server' && echo ${p#/proc/}; done; true";

    private readonly IContainer _container;
    private readonly string _context;
    private readonly IFutureDockerImage _image;

    private SshServer(IFutureDockerImage image, IContainer container, string context)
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
    /// <param name="package">The server part's published folder.</param>
    /// <param name="publicKey">The key the service user accepts.</param>
    /// <param name="password">The password user's password.</param>
    public static async Task<SshServer> StartAsync(string baseImage, string package, string publicKey, string password)
    {
        var context = Path.Combine(Path.GetTempPath(), "att-sshd-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(context);
        await File.WriteAllTextAsync(Path.Combine(context, "Dockerfile"), Dockerfile.ReplaceLineEndings("\n"));
        await File.WriteAllTextAsync(Path.Combine(context, "authorized_keys"), publicKey + "\n");
        Copy(package, Path.Combine(context, "server"));

        var image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(context)
            .WithDockerfile("Dockerfile")
            .WithBuildArgument("BASE", baseImage)
            .WithBuildArgument("PASSWORD", password)
            .WithName($"agents-toolkit-tests-sshd:{Guid.NewGuid():N}")
            .WithCleanUp(true)
            .Build();
        await image.CreateAsync();

        var container = new ContainerBuilder(image)
            .WithPortBinding(SshPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server listening on"))
            .WithCleanUp(true)
            .Build();
        await container.StartAsync();
        return new SshServer(image, container, context);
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

    /// <summary>Whether a shell test succeeds in the container.</summary>
    public async Task<bool> HoldsAsync(string test)
    {
        return (await _container.ExecAsync(["sh", "-c", test])).ExitCode == 0;
    }

    public async Task<IReadOnlyList<int>> BackendPidsAsync()
    {
        return (await RunAsync(BackendPids))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(pid => int.Parse(pid, CultureInfo.InvariantCulture))
            .ToList();
    }

    /// <summary>The server's own fingerprint of its host key of <paramref name="type" /> (ssh-ed25519…).</summary>
    public async Task<string> FingerprintAsync(string type)
    {
        var file = type switch
        {
            "ssh-ed25519" => "/etc/ssh/ssh_host_ed25519_key.pub",
            "ssh-rsa" => "/etc/ssh/ssh_host_rsa_key.pub",
            _ => "/etc/ssh/ssh_host_ecdsa_key.pub"
        };
        return (await RunAsync($"ssh-keygen -l -f {file}")).Split(' ')[1];
    }

    /// <summary>Waits until <paramref name="condition" /> holds; false when it did not within <paramref name="timeout" />.</summary>
    public static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await condition()) return true;

            await Task.Delay(250);
        }

        return await condition();
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (var folder in Directory.GetDirectories(from)) Copy(folder, Path.Combine(to, Path.GetFileName(folder)));
    }
}
