namespace AgentsTray.Core.Services.Settings.Models;

/// <summary>
///     The Linux terminal emulator typed in the settings: <see cref="App" />, or null to pick one automatically
///     (<see cref="Launch.Terminals.LinuxTerminals.Resolve" />).
/// </summary>
public sealed record TerminalAppChoice(string? App)
{
    public const int MaxLength = 260;

    /// <summary>The text as typed: trimmed, empty as automatic, longer than <see cref="MaxLength" /> cut.</summary>
    public static TerminalAppChoice From(string? text)
    {
        var trimmed = text?.Trim();
        return new TerminalAppChoice(trimmed is { Length: > 0 } ? trimmed[..Math.Min(trimmed.Length, MaxLength)] : null);
    }
}
