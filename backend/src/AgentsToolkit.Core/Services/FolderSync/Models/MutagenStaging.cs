namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>A side's receiving: the file in progress, files and bytes so far of the set being staged.</summary>
public sealed record MutagenStaging(string Path, long ReceivedFiles, long ExpectedFiles, long TotalReceivedSize);
