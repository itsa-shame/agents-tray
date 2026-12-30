using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.ServerSessions.Tmux;

/// <summary>
///     The tray's tmux configuration (<c>tmux.conf</c> beside this file, embedded): what the tray's own tmux server on a
///     server reads (docs/remote-agents/measurements/s3-tmux.md says why each line is there). Its first line carries a
///     version; the file is written again whenever the text differs, so a server part of a new build brings its own.
/// </summary>
public static partial class TmuxConfiguration
{
    /// <summary>The configuration as the tray writes it (LF line ends).</summary>
    public static string Text => Loaded.Value;

    /// <summary>The version its first line names; 0 when it names none (a build defect, caught by a test).</summary>
    public static int Version =>
        VersionPattern().Match(Text) is { Success: true } match
            ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
            : 0;

    private const string Resource = "AgentsToolkit.ServerSessions.tmux.conf";

    private static readonly Lazy<string> Loaded = new(Load);

    /// <summary>The file written (0600 in a 0700 folder) when it is missing or holds other text; true when it was written.</summary>
    /// <exception cref="IOException">The folder or the file cannot be made or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder belongs to someone else.</exception>
    public static bool Ensure(TrayTmux tmux)
    {
        PrivateFolder.Ensure(tmux.Folder);
        if (File.Exists(tmux.ConfigFile) && File.ReadAllText(tmux.ConfigFile) == Text) return false;

        PrivateFile.WriteAllText(tmux.ConfigFile, Text);
        return true;
    }

    private static string Load()
    {
        using var stream = typeof(TmuxConfiguration).Assembly.GetManifestResourceStream(Resource) ??
                           throw new InvalidOperationException("The tmux configuration is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    [GeneratedRegex(@"\A# [^\n]*version (\d+)")]
    private static partial Regex VersionPattern();
}
