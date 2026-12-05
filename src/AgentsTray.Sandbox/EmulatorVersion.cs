using System.Text;
using System.Text.RegularExpressions;

namespace AgentsTray.Sandbox;

/// <summary>
///     The version an installed emulator plays, read from its own file the way a real build carries its version: every
///     copy the hub serves for a version ends with <c>#sandbox-emulator version=&lt;version&gt;</c> after a few padding
///     bytes, so two versions also differ in size as real builds do (tests/e2e/lib/net/emulatorBuilds.ts). A copy without
///     it — the plain build, a stand-in the harness copied — plays the role's default.
/// </summary>
public static partial class EmulatorVersion
{
    public const string Marker = "#sandbox-emulator version=";
    private const int TailBytes = 128;

    /// <summary>The running executable's version (through a link, its target's), else <paramref name="fallback" />.</summary>
    public static string Of(string fallback)
    {
        return Read(Environment.ProcessPath) ?? fallback;
    }

    /// <summary>The version a file carries at its end; null for none or an unreadable file.</summary>
    public static string? Read(string? file)
    {
        if (string.IsNullOrEmpty(file)) return null;

        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var length = (int)Math.Min(TailBytes, stream.Length);
            var tail = new byte[length];
            stream.Seek(-length, SeekOrigin.End);
            stream.ReadExactly(tail);
            return Parse(tail);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The version in the last bytes of a file; null when they carry none.</summary>
    public static string? Parse(ReadOnlySpan<byte> tail)
    {
        var match = Trailer().Match(Encoding.ASCII.GetString(tail));
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex(@"#sandbox-emulator version=([0-9A-Za-z.+-]{1,40})\n\z")]
    private static partial Regex Trailer();
}
