using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

public static class ProcessProbes
{
    public static IProcessProbe For(HostOs os)
    {
        return os == HostOs.Windows ? new WindowsProcessProbe() : new PortableProcessProbe();
    }
}