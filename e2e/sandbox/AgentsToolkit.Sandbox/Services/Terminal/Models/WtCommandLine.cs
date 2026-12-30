namespace AgentsToolkit.Sandbox.Services.Terminal.Models;

/// <summary>
///     What a wt.exe command line asks for: the window (<c>-w</c>), the tab's folder (<c>-d</c>), its title, and the
///     program with its arguments, after the subcommand (<c>new-tab</c> / <c>nt</c>).
/// </summary>
public sealed record WtCommandLine(string? Window, string? Folder, string? Title, string? Program,
    IReadOnlyList<string> Arguments)
{
    private static readonly HashSet<string> Subcommands = ["new-tab", "nt"];

    public static WtCommandLine Parse(IReadOnlyList<string> args)
    {
        string? window = null, folder = null, title = null;
        var i = 0;
        while (i < args.Count)
        {
            var arg = args[i];
            if (Subcommands.Contains(arg))
            {
                i++;
                continue;
            }

            var value = i + 1 < args.Count ? args[i + 1] : null;
            switch (arg)
            {
                case "-w" or "--window":
                    window = value;
                    i += 2;
                    continue;
                case "-d" or "--startingDirectory":
                    folder = value;
                    i += 2;
                    continue;
                case "--title":
                    title = value;
                    i += 2;
                    continue;
            }

            break;
        }

        return i < args.Count
            ? new WtCommandLine(window, folder, title, args[i], args.Skip(i + 1).ToList())
            : new WtCommandLine(window, folder, title, null, []);
    }
}
