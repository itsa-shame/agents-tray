using System.Diagnostics;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A server part of another build without a second publish: the protocol assembly, whose informational version is the
///     build a backend names in its hello (<c>BackendBuild</c>), built again from this checkout under an older-looking
///     build string, into a scratch folder (its own intermediate folder: the checkout's obj is not touched).
/// </summary>
internal static class OlderBuild
{
    public const string Build = "0.9.0+0000000";

    private static readonly TimeSpan BuildTimeout = TimeSpan.FromMinutes(5);

    /// <summary>AgentsToolkit.Protocol.dll of <see cref="Build" />; its path.</summary>
    public static async Task<string> ProtocolAssemblyAsync(string scratch)
    {
        var project = Path.Combine(ServerPackage.Repository(), "common", "AgentsToolkit.Protocol", "AgentsToolkit.Protocol.csproj");
        var output = Path.Combine(scratch, "out");
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in new[]
                 {
                     "build", project, "-c", "Release", "-p:InformationalVersion=" + Build,
                     "-p:IncludeSourceRevisionInInformationalVersion=false", "-o", output,
                     "-p:IntermediateOutputPath=" + Path.Combine(scratch, "obj") + Path.DirectorySeparatorChar,
                     "--nologo", "-v", "quiet"
                 })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet build did not start.");
        var said = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(BuildTimeout);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"dotnet build of the protocol failed ({process.ExitCode}): {await said}{await errors}");

        return Path.Combine(output, "AgentsToolkit.Protocol.dll");
    }
}
