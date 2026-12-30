namespace AgentsToolkit.WinUI.TestEngine.Services.Recording;

/// <summary>
///     Marks the stretches where the engine itself acts. The MAUI engine also journals a person's own clicks in a native
///     run (<c>--ui-test-native</c>, for writing specs); this client does not record them, so a native run journals the
///     engine's actions and the app's events only.
/// </summary>
public sealed class InputRecorder
{
    public IDisposable EngineActing()
    {
        return Quiet.Instance;
    }

    private sealed class Quiet : IDisposable
    {
        public static readonly Quiet Instance = new();

        public void Dispose()
        {
        }
    }
}
