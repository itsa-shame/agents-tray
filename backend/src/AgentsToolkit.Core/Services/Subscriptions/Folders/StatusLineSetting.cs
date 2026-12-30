using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Services.Subscriptions.Folders;

/// <summary>The app's status line in a subscription folder's settings file, the other settings kept.</summary>
public static class StatusLineSetting
{
    /// <summary>
    ///     Sets the app's status line where the file has none; a status line of the user's own stays. Throws
    ///     <see cref="IOException" /> for a settings file that is not JSON.
    /// </summary>
    /// <param name="withStatusLine">The agent's editor: the settings with the status line, and what it did.</param>
    public static void Ensure(string settingsFile,
        Func<string?, (string Json, StatusLineOutcome Outcome)> withStatusLine)
    {
        var existing = File.Exists(settingsFile) ? SharedFile.ReadAllText(settingsFile) : null;
        string json;
        StatusLineOutcome outcome;
        try
        {
            (json, outcome) = withStatusLine(string.IsNullOrWhiteSpace(existing) ? null : existing);
        }
        catch (FormatException error)
        {
            throw new IOException($"{settingsFile} is not valid JSON: {error.Message}", error);
        }

        if (outcome != StatusLineOutcome.Added) return;

        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        SharedFile.WriteAllTextAtomic(settingsFile, json);
    }
}
