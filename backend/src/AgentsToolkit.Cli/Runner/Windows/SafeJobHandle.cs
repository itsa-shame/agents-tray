using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>A job object's handle, closed with CloseHandle.</summary>
[SupportedOSPlatform("windows")]
internal sealed class SafeJobHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
{
    protected override bool ReleaseHandle()
    {
        return RunnerNativeMethods.CloseHandle(handle);
    }
}
