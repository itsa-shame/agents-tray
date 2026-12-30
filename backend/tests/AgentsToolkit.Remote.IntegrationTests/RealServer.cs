using System.Globalization;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A real Debian or Ubuntu machine with systemd and logind (docs/remote-agents/PLAN.md, R3's real-system run), named
///     by environment variables; without them the tests that need one do nothing. The setup login is a sudo user with a
///     password (what the Add machine form gets); the test also logs in as it with a key of its own to look at the
///     machine as root, through the same wrapper a root step uses (the password fed to sudo only). Host keys go to a
///     scratch file, never to the user's own <c>known_hosts</c>.
/// </summary>
internal sealed class RealServer : ITestServer, IDisposable
{
    /// <summary><c>address</c> or <c>address:port</c> of the machine.</summary>
    public const string AddressVariable = "AGENTS_TOOLKIT_TEST_SERVER";

    /// <summary>The setup login: a member of the sudo group whose sudo asks for its password.</summary>
    public const string LoginVariable = "AGENTS_TOOLKIT_TEST_SERVER_LOGIN";

    /// <summary>The setup login's password.</summary>
    public const string PasswordVariable = "AGENTS_TOOLKIT_TEST_SERVER_PASSWORD";

    /// <summary>A private key the setup login accepts: the test's own look at the machine.</summary>
    public const string KeyVariable = "AGENTS_TOOLKIT_TEST_SERVER_KEY";

    public string Address { get; }

    public int Port { get; }

    public string Login { get; }

    public string Password { get; }

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    private readonly string _key;
    private readonly string _knownHosts;
    private readonly ILogger _logger;
    private readonly string _scratch;
    private readonly string _ssh;

    private RealServer(string address, int port, string login, string password, string key, ILogger logger)
    {
        Address = address;
        Port = port;
        Login = login;
        Password = password;
        _key = key;
        _logger = logger;
        _ssh = SshExecutable.Find("ssh") ?? throw new InvalidOperationException("No ssh here.");
        _scratch = Path.Combine(Path.GetTempPath(), "att-real-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(_scratch);
        _knownHosts = Path.Combine(_scratch, "known_hosts");
    }

    public void Dispose()
    {
        if (Directory.Exists(_scratch)) Directory.Delete(_scratch, true);
    }

    /// <summary>The machine the variables name, or null when they do not name one.</summary>
    public static RealServer? FromEnvironment(ILogger logger)
    {
        var target = Environment.GetEnvironmentVariable(AddressVariable);
        var login = Environment.GetEnvironmentVariable(LoginVariable);
        var password = Environment.GetEnvironmentVariable(PasswordVariable);
        var key = Environment.GetEnvironmentVariable(KeyVariable);
        if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(key))
            return null;

        var colon = target.LastIndexOf(':');
        var port = 22;
        if (colon > 0 && int.TryParse(target.AsSpan(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var given))
        {
            port = given;
            target = target[..colon];
        }

        return new RealServer(target.Trim(), port, login.Trim(), password, key.Trim(), logger);
    }

    public async Task<string> RunAsync(string script)
    {
        var run = await WrappedAsync(Login, _key, script, true);
        return run.ExitCode == 0
            ? Output(run)
            : throw new InvalidOperationException($"`{script}` ended with {run.ExitCode}: {Output(run)}{run.Errors}");
    }

    public async Task<bool> HoldsAsync(string test)
    {
        return (await WrappedAsync(Login, _key, test, true)).ExitCode == 0;
    }

    public Task<bool> JobsEndedAsync()
    {
        return TestServers.JobsEndedAsync(this);
    }

    /// <summary>A script run as the service user, logged in with <paramref name="identityFile" /> (the authorized key).</summary>
    /// <returns>Its exit code and its output.</returns>
    public async Task<(int ExitCode, string Output)> AsServiceUserAsync(string identityFile, string script)
    {
        var run = await WrappedAsync(ServerNames.Current.User, identityFile, script, false);
        return (run.ExitCode, Output(run) + run.Errors);
    }

    /// <summary>One ssh call: the wrapper as the command, the password line (root) and the script on its stdin.</summary>
    private async Task<SshRun> WrappedAsync(string user, string identityFile, string script, bool asRoot)
    {
        var bytes = RootWrapper.Bytes(script);
        var command = RootWrapper.Command(bytes, asRoot);
        string[] arguments =
        [
            "-F", "none", "-T", "-i", identityFile, "-o", "IdentitiesOnly=yes", "-o", "BatchMode=yes",
            "-o", $"UserKnownHostsFile={_knownHosts}", "-o", "StrictHostKeyChecking=accept-new", "-o", "ConnectTimeout=15",
            "-o", "LogLevel=ERROR", "-p", Port.ToString(CultureInfo.InvariantCulture), $"{user}@{Address}", "--",
            command.Text
        ];
        var spec = new ProcessStartSpec(_ssh, arguments, ProcessStartSpec.NoEnvironment, null);
        var run = await SshProcess.RunStreamingAsync(spec, async (stdin, cancel) =>
        {
            var payload = RootWrapper.Payload(asRoot ? Password : null, bytes);
            try
            {
                await stdin.WriteAsync(payload, cancel);
            }
            finally
            {
                Array.Clear(payload);
            }
        }, _ => { }, Timeout, $"test {user}@{Address}", _logger, text => text.Replace(Password, "<password>"),
            CancellationToken.None);
        return run.ExitReported
            ? run
            : throw new InvalidOperationException($"ssh {user}@{Address} reported no exit: {run.Errors}");
    }

    /// <summary>The script's output without the wrapper's elevation line.</summary>
    private static string Output(SshRun run)
    {
        return string.Concat(run.Lines.Where(line => !line.StartsWith("agents-toolkit-elevation:", StringComparison.Ordinal))
            .Select(line => line + "\n"));
    }
}
