namespace AgentsToolkit.WinUI.TestEngine.Services.Models;

/// <summary>
///     The test engine's switches. Without <c>--ui-test-control</c> a test build runs like a release one.
/// </summary>
/// <param name="ControlDir">
///     --ui-test-control &lt;folder&gt;: the folder whose channel the engine listens on and where it announces itself
///     (<c>engine.json</c>).
/// </param>
/// <param name="ArtifactsDir">
///     --ui-test-artifacts-dir &lt;folder&gt;: the journal and screenshots; by default the control folder's
///     <c>artifacts</c>.
/// </param>
/// <param name="Native">
///     --ui-test-native: keep the native tray menu, folder picker, dialogs and global shortcuts (a person driving a test
///     build by hand); otherwise the client answers them.
/// </param>
public sealed record EngineOptions(string ControlDir, string ArtifactsDir, bool Native)
{
    public const string ControlSwitch = "--ui-test-control";
    public const string ArtifactsSwitch = "--ui-test-artifacts-dir";
    public const string NativeSwitch = "--ui-test-native";

    /// <summary>The engine's options, or null when the app was not started for a test (no control folder).</summary>
    public static EngineOptions? Parse(IReadOnlyList<string> args)
    {
        if (ValueAfter(args, ControlSwitch) is not { } control) return null;

        var controlDir = Path.GetFullPath(control);
        var artifacts = ValueAfter(args, ArtifactsSwitch) is { } folder
            ? Path.GetFullPath(folder)
            : Path.Combine(controlDir, "artifacts");
        return new EngineOptions(controlDir, artifacts, args.Contains(NativeSwitch));
    }

    private static string? ValueAfter(IReadOnlyList<string> args, string name)
    {
        for (var i = 0; i < args.Count - 1; i++)
            if (args[i] == name && args[i + 1].Length > 0)
                return args[i + 1];

        return null;
    }
}
