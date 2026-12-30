namespace AgentsToolkit.Sandbox.Services.WinGet.Models;

/// <summary>
///     The part of WinGet's command line the app and the harness use: <c>winget --version</c>,
///     <c>winget install|add [--id] &lt;id&gt; [--exact] [--version &lt;v&gt;] [--force]</c> and
///     <c>winget uninstall|remove|rm [--id] &lt;id&gt; [--exact]</c>; agreement and interactivity flags are taken and
///     ignored.
/// </summary>
public sealed record WinGetCommandLine(string Command, string? Id, string? Version, bool Force)
{
    public const string ShowVersion = "--version";
    public const string Install = "install";
    public const string Uninstall = "uninstall";

    public static WinGetCommandLine? Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0) return null;
        if (args[0] is "--version" or "-v") return new WinGetCommandLine(ShowVersion, null, null, false);

        var command = args[0] switch
        {
            "install" or "add" => Install,
            "uninstall" or "remove" or "rm" => Uninstall,
            _ => null
        };
        if (command is null) return null;

        string? id = null;
        string? version = null;
        var force = false;
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg is "--id" && i + 1 < args.Count) id = args[++i];
            else if (arg is "--version" or "-v" && i + 1 < args.Count) version = args[++i];
            else if (arg == "--force") force = true;
            else if (!arg.StartsWith('-') && id is null) id = arg;
        }

        return new WinGetCommandLine(command, id, version, force);
    }
}
