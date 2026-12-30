using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Persistence;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>A plain copy of the encrypted settings database, for a look at what the tray has saved.</summary>
internal sealed class SettingsExportCommand(AppPaths paths) : Command
{
    public override string Name => "settings-export";

    public override string Usage =>
        """
        settings-export <file>
            Writes the settings database, decrypted, to a new file for sqlite3. Delete the copy afterwards: it holds the
            variables of the launch configurations and the agents' tokens as they are.
        """;

    public override CommandWindow Window => CommandWindow.Lines;

    protected override int MaxPositionals => 1;

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        if (arguments.Positionals.Count == 0) throw new CommandFailure($"{Name}: name the new file.", ExitCodes.Usage);

        var target = Path.GetFullPath(arguments.Positionals[0]);
        if (File.Exists(target)) throw new CommandFailure($"{target} exists already.");
        if (!File.Exists(paths.DatabaseFile)) throw new CommandFailure("The tray has saved no settings yet.");

        try
        {
            AppStorage.Export(paths, DatabaseKeys.For(paths), target);
        }
        catch (StorageException error)
        {
            throw new CommandFailure(error.Message, cause: error);
        }

        logger.LogInformation("The settings, decrypted: {File}", target);
        return Task.FromResult(ExitCodes.Ok);
    }
}
