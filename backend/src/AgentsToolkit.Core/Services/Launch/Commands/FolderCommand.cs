using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Commands;

/// <summary>Opens a folder in the platform's file manager.</summary>
public static class FolderCommand
{
    public static ProcessStartSpec For(HostOs os, string folder)
    {
        return os switch
        {
            HostOs.Windows => ProcessStartSpec.Of("explorer.exe", folder),
            HostOs.MacOS => ProcessStartSpec.Of("/usr/bin/open", folder),
            _ => ProcessStartSpec.Of("xdg-open", folder)
        };
    }
}