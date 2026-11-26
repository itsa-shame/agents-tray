using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Platform;

namespace AgentsTray.UI.Shell;

/// <summary>Starts terminals and file managers without waiting for them.</summary>
public sealed class ProcessLauncher(HostOs os, FileLog log)
{
    /// <summary>Returns the error message, or null when the process started.</summary>
    public string? Start(ProcessStartSpec spec)
    {
        var info = new ProcessStartInfo(spec.FileName) { UseShellExecute = false, WorkingDirectory = spec.WorkingDirectory ?? "" };
        foreach (var argument in spec.Arguments)
        {
            info.ArgumentList.Add(argument);
        }

        // Windows Terminal hands this environment to the new tab; a parent Claude session's markers must not travel along.
        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(os, info.Environment.Keys.ToList()));
        ProcessEnvironment.Apply(info, spec.Environment);
        try
        {
            Process.Start(info)?.Dispose();
            log.Info($"started {Path.GetFileName(spec.FileName)} with {spec.Arguments.Count} arguments");
            return null;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            log.Error($"start: {spec.FileName}", error);
            return error.Message;
        }
    }
}
