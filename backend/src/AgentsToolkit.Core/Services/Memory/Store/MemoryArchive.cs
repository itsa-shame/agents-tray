using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>One of the store's release archives: for which system, its file name, size and SHA-256 (lower-case hex).</summary>
public sealed record MemoryArchive(HostOs Os, Architecture Architecture, string FileName, long Bytes, string Sha256)
{
    /// <summary>The program's file name at the archive's top and in the install folder.</summary>
    public string Executable => Os == HostOs.Windows ? "ai-memory.exe" : "ai-memory";

    /// <summary>A zip (Windows); the others are tar.gz.</summary>
    public bool IsZip => FileName.EndsWith(".zip", StringComparison.Ordinal);
}
