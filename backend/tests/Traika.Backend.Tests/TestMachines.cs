using Traika.MachineHost;
using Traika.MachineHost.Local;
using Traika.MachineHost.Runners;
using Traika.MachineHost.Sessions;

namespace Traika.Backend.Tests;

/// <summary>This computer as a machine for a test: only the parts the test asks are there.</summary>
internal static class TestMachines
{
    public static LocalMachineHost Local(IMachineScans? scans = null, IMachineSubscriptions? subscriptions = null)
    {
        return new LocalMachineHost(null!, scans!, null!, subscriptions!, null!, null!, null!, null!, null!, null!,
            new NoLaunches());
    }

    /// <summary>A machine whose sessions come from <paramref name="source" />.</summary>
    public static LocalMachineHost Scanning(ISessionSource source, RunnerRegistry? registry = null)
    {
        return Local(new LocalMachineScans(source, registry ?? new RunnerRegistry(_ => null)));
    }
}
