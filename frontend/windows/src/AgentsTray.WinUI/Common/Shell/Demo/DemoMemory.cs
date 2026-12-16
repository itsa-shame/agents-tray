using AgentsTray.Domain.Memory;

namespace AgentsTray.WinUI.Common.Shell.Demo;

/// <summary>
///     A made-up shared memory store for <c>--screenshots</c> (docs/shared-memory/PLAN.md): the demo backend keeps none,
///     so the Memory page is shown these facts.
/// </summary>
public static class DemoMemory
{
    /// <summary>Enabled, downloaded and running, with some pages in its data folder.</summary>
    public static MemoryInfo Running(string dataFolder)
    {
        var memory = Path.Combine(dataFolder, "memory");
        return new MemoryInfo("3.7.5")
        {
            Enabled = true,
            State = MemoryState.Running,
            Installed = true,
            Executable = Path.Combine(memory, "3.7.5", "ai-memory.exe"),
            DataFolder = Path.Combine(memory, "data"),
            Url = "http://127.0.0.1:49374",
            DataBytes = 4_812_000
        };
    }
}
