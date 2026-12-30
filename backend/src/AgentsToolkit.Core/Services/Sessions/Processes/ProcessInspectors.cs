using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

public static class ProcessInspectors
{
    public static IProcessInspector For(HostOs os)
    {
        return os switch
        {
            HostOs.Windows => new WindowsProcessInspector(),
            HostOs.MacOS => new MacProcessInspector(),
            _ => new LinuxProcessInspector()
        };
    }
}