using System.Text.RegularExpressions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>A terminal's output as text: its control sequences (CSI, OSC, charset and other escapes) and bells taken out.</summary>
internal static partial class TerminalText
{
    public static string Plain(string output)
    {
        return Escapes().Replace(output, "");
    }

    [GeneratedRegex(@"\x1b\[[0-?]*[ -/]*[@-~]|\x1b\][^\x07\x1b]*(?:\x07|\x1b\\)|\x1b[()][0-9A-Za-z]|\x1b[=>78DEHMNOc]|\x07")]
    private static partial Regex Escapes();
}
