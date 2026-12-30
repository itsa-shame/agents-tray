using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     The store's data folder made ready before a start: initialised once by the store's own <c>init</c> (the layout,
///     the token, the default configuration), then its configuration kept as the tray needs it
///     (<see cref="MemoryConfigFile" />). The store's <c>setup</c> is never run: it would register a logon entry and wire
///     every agent it finds (docs/shared-memory/PLAN.md, decision 3).
/// </summary>
public sealed class MemorySetup(MemoryFiles files, ICommandRunner runner)
{
    /// <summary>The port the store is to listen on, written into its configuration.</summary>
    /// <param name="usable">Whether a port can be listened on now.</param>
    /// <param name="pick">A free port, asked for when the configured one is missing or taken.</param>
    /// <exception cref="MemoryException"><see cref="MemoryProblem.Setup" />.</exception>
    public int Prepare(Func<int, bool> usable, Func<int> pick)
    {
        try
        {
            Directory.CreateDirectory(files.HomeDir);
            if (!File.Exists(files.ConfigFile)) Initialise();

            var text = File.ReadAllText(files.ConfigFile);
            var port = MemoryConfigFile.Port(text) is { } configured && usable(configured) ? configured : pick();
            var wanted = MemoryConfigFile.With(text, port);
            if (wanted != text) File.WriteAllText(files.ConfigFile, wanted);
            return port;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new MemoryException(MemoryProblem.Setup, $"{files.DataDir}: {error.Message}", error);
        }
    }

    private void Initialise()
    {
        var result = runner.Run(new ProcessStartSpec(files.Executable, ["--data-dir", files.DataDir, "init"],
            MemoryVariables.For(files), files.Root));
        if (!result.Succeeded)
            throw new MemoryException(MemoryProblem.Setup,
                $"The store's init failed: {Last(result.Error) ?? Last(result.Output) ?? $"exit code {result.ExitCode}"}");
        if (!File.Exists(files.ConfigFile))
            throw new MemoryException(MemoryProblem.Setup, $"The store's init left no {files.ConfigFile}.");
    }

    private static string? Last(string text)
    {
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
    }
}
