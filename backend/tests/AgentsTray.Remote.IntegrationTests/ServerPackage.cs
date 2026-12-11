using System.Diagnostics;

namespace AgentsTray.Remote.IntegrationTests;

/// <summary>
///     The Linux server part (the backend and the CLI, self-contained linux-x64, no IDE plugins: what
///     scripts/package-linux-server.sh packs), published once for the run from this checkout, so its build is the one
///     the local side checks the hello against. <see cref="Variable" /> names an unpacked package to use instead.
/// </summary>
public sealed class ServerPackage : IAsyncLifetime
{
    /// <summary>A folder with a published server part (agents-tray-cli, agents-tray-backend) to test instead.</summary>
    public const string Variable = "AGENTS_TRAY_SERVER_PACKAGE";

    public string Folder { get; private set; } = "";

    private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(10);

    private string? _published;

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } given)
        {
            Folder = given;
            return;
        }

        _published = Path.Combine(Path.GetTempPath(), "att-server-" + Guid.NewGuid().ToString("N")[..12]);
        foreach (var project in new[] { "AgentsTray.Cli", "AgentsTray.BackendHost" })
            await PublishAsync(Path.Combine(Repository(), "backend", "src", project, project + ".csproj"), _published);
        Folder = _published;
    }

    public Task DisposeAsync()
    {
        if (_published is not null && Directory.Exists(_published)) Directory.Delete(_published, true);
        return Task.CompletedTask;
    }

    private static async Task PublishAsync(string project, string output)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in new[]
                 {
                     "publish", project, "-c", "Release", "-r", "linux-x64", "--self-contained", "true",
                     "-p:IdePlugins=false", "-o", output, "--nologo", "-v", "quiet"
                 })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet publish did not start.");
        var said = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(PublishTimeout);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"dotnet publish {project} failed ({process.ExitCode}): {await said}{await errors}");
    }

    /// <summary>The checkout this test was built from: the folder above it that holds common/Directory.Build.props.</summary>
    private static string Repository()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "common", "Directory.Build.props")))
                return folder.FullName;

        throw new InvalidOperationException("The checkout above the test's folder was not found.");
    }
}
