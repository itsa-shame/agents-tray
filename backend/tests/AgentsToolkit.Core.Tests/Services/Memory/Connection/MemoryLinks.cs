using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Connection;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

/// <summary>The store as the entries' tests name it, on Windows and on Linux, and an earlier version's program.</summary>
internal static class MemoryLinks
{
    public const string WindowsRoot = @"C:\Users\user\AppData\Local\AgentsToolkit\memory";
    public const string LinuxRoot = "/home/user/.local/share/AgentsToolkit/memory";

    public static MemoryLink Windows { get; } = new(WindowsRoot, WindowsRoot + @"\3.7.5\ai-memory.exe",
        WindowsRoot + @"\data", HostOs.Windows);

    public static MemoryLink Linux { get; } = new(LinuxRoot, LinuxRoot + "/3.7.5/ai-memory", LinuxRoot + "/data",
        HostOs.Linux);

    /// <summary>The program of a version the tray used before.</summary>
    public static MemoryLink EarlierWindows { get; } = Windows with { Executable = WindowsRoot + @"\3.6.0\ai-memory.exe" };
}
