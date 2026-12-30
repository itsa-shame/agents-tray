using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Services.Terminal.Models;

/// <summary>
///     An <c>osascript -e &lt;line&gt; … [argv…]</c> command line as the app writes it (MacTerminalCommands,
///     AutomationConsent, MacSessionFocus): the script's lines, its arguments, and what the script asks for.
/// </summary>
public sealed record OsaScriptCommandLine(IReadOnlyList<string> Script, IReadOnlyList<string> Argv)
{
    /// <summary>A Terminal window running the first argument (<c>do script (item 1 of argv)</c>).</summary>
    public bool RunsInTerminal => Has("do script");

    /// <summary>The variant that waits for the command to end and closes its window (switch, install, uninstall).</summary>
    public bool ClosesWhenDone => Has("close window");

    /// <summary>The automation permission probe (<c>tell application id … to count windows</c>).</summary>
    public bool ProbesPermission => Has("count windows");

    public static OsaScriptCommandLine Parse(IReadOnlyList<string> args)
    {
        var script = new List<string>();
        var i = 0;
        while (i + 1 < args.Count && args[i] == "-e")
        {
            script.Add(args[i + 1]);
            i += 2;
        }

        return new OsaScriptCommandLine(script, args.Skip(i).ToList());
    }

    /// <summary>
    ///     The folder, program and arguments of the shell command the app hands Terminal —
    ///     <c>[printf '&lt;clear&gt;' &amp;&amp;] cd '&lt;folder&gt;' &amp;&amp; [exec] '&lt;program&gt;' &lt;arguments…&gt;</c>;
    ///     without the <c>cd</c> part the folder is null.
    /// </summary>
    public static (string? Folder, string? Program, IReadOnlyList<string> Arguments) ShellCommand(string command)
    {
        var words = ShellWords.Split(command).ToList();
        if (words.Count >= 3 && words[0] == "printf" && words[2] == "&&") words = words[3..];

        string? folder = null;
        if (words.Count >= 3 && words[0] == "cd" && words[2] == "&&")
        {
            folder = words[1];
            words = words[3..];
        }

        if (words.Count > 0 && words[0] == "exec") words = words[1..];
        return words.Count == 0 ? (folder, null, []) : (folder, words[0], words[1..]);
    }

    private bool Has(string text)
    {
        return Script.Any(line => line.Contains(text, StringComparison.Ordinal));
    }
}
