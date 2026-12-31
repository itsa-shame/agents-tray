using Traika.Core.Platform;

namespace Traika.Core.Services.Sessions.Processes;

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