namespace AgentsToolkit.Sandbox.Emulators;

/// <summary>The emulator's own exit codes; a played program exits with the real one's codes.</summary>
public static class ExitCodes
{
    /// <summary>The file's name plays no program (EX_USAGE).</summary>
    public const int UnknownRole = 64;

    /// <summary>Not in a test sandbox: nothing is written (EX_DATAERR).</summary>
    public const int OutsideSandbox = 65;
}
