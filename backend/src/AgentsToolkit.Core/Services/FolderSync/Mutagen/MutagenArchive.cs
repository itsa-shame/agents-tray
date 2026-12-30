using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>One of Mutagen's official archives: for which system, its file name, size and SHA-256 (lower-case hex).</summary>
public sealed record MutagenArchive(HostOs Os, Architecture Architecture, string FileName, long Bytes, string Sha256)
{
    /// <summary>The CLI's file name in the archive and in the install folder.</summary>
    public string Executable => Os == HostOs.Windows ? "mutagen.exe" : "mutagen";
}
