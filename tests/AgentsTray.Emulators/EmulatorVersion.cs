namespace AgentsTray.Emulators;

/// <summary>
///     The version an installed emulator plays: the text of <c>&lt;executable&gt;.version</c> beside it, which the
///     harness's installers write as the real installers leave their version behind; else the role's default.
/// </summary>
public static class EmulatorVersion
{
    public static string Of(string fallback)
    {
        var file = Environment.ProcessPath + ".version";
        try
        {
            return File.Exists(file) && File.ReadAllText(file).Trim() is { Length: > 0 } version ? version : fallback;
        }
        catch (IOException)
        {
            return fallback;
        }
    }
}
