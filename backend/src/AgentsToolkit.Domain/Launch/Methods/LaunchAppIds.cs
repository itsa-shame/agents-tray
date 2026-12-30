using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>
///     The codes of the launch methods (<see cref="LaunchApp.Id" />): lower-case words joined by dashes. An app has one
///     code on every system (<c>wezterm</c>, <c>vscode</c>, <c>rider</c>); the settings keep a code whatever the scan
///     finds, and a launch with a code of an app that is gone says so.
/// </summary>
public static partial class LaunchAppIds
{
    public const int MaxLength = 40;

    public const string WindowsTerminal = "windows-terminal";
    public const string Console = "console";
    public const string MacTerminal = "mac-terminal";
    public const string Iterm2 = "iterm2";
    public const string Ghostty = "ghostty";
    public const string WezTerm = "wezterm";
    public const string Kitty = "kitty";
    public const string Alacritty = "alacritty";

    /// <summary>Linux: the terminal of Launch › Terminal (typed there, else picked automatically).</summary>
    public const string LinuxTerminal = "linux-terminal";

    public const string VsCode = "vscode";
    public const string VsCodeInsiders = "vscode-insiders";
    public const string VsCodium = "vscodium";
    public const string Cursor = "cursor";

    public const string Neovim = "neovim";

    /// <summary>The prefix of a JetBrains IDE whose product code has no name here: <c>jetbrains-xx</c>.</summary>
    public const string JetBrainsPrefix = "jetbrains-";

    private static readonly IReadOnlyDictionary<string, string> JetBrainsProducts = new Dictionary<string, string>
    {
        ["RD"] = "rider",
        ["IU"] = "idea",
        ["IC"] = "idea",
        ["IE"] = "idea",
        ["WS"] = "webstorm",
        ["PY"] = "pycharm",
        ["PC"] = "pycharm",
        ["PE"] = "pycharm",
        ["CL"] = "clion",
        ["GO"] = "goland",
        ["PS"] = "phpstorm",
        ["RM"] = "rubymine",
        ["RR"] = "rustrover",
        ["DB"] = "datagrip",
        ["DS"] = "dataspell",
        ["QA"] = "aqua"
    };

    public static bool IsId(string? id)
    {
        return id is { Length: > 0 and <= MaxLength } && Pattern().IsMatch(id);
    }

    /// <summary>The code of a JetBrains IDE by its product code (product-info.json's <c>productCode</c>): one per product, whatever its edition or version.</summary>
    public static string? JetBrains(string? productCode)
    {
        var code = productCode?.Trim().ToUpperInvariant();
        if (code is not { Length: > 0 } || !code.All(char.IsAsciiLetterOrDigit)) return null;

        return JetBrainsProducts.TryGetValue(code, out var name) ? name : JetBrainsPrefix + code.ToLowerInvariant();
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex Pattern();
}
