namespace AgentsToolkit.Sandbox.Emulators;

/// <summary>One run of a played program: its exit code; what it prints goes through its logger.</summary>
public interface IEmulator
{
    Task<int> RunAsync();
}
