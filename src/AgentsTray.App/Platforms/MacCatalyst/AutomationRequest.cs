using System.Runtime.InteropServices;
using System.Text;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;

namespace AgentsTray.App.Mac;

/// <summary>
/// <c>--request-automation</c>, which the source installer (deploy-macos.sh) starts through <c>open</c> right after an
/// install, or anyone by hand: macOS asks now whether the app may control Terminal (and iTerm2, when installed), instead
/// of at the first "New agent" or "Go to window". Each answer goes to app.log and, with <c>--answers &lt;file&gt;</c>, as a
/// line into that file (the installer shows it; stdout cannot carry it, Mac Catalyst sends Console output to the system
/// log), then the process quits without UIKit.
/// <para>
/// The question is asked in this process with AEDeterminePermissionToAutomateTarget: macOS attributes it to the app
/// itself (started by LaunchServices, the app is its own responsible process), no Apple event reaches the terminal, and
/// the call tells granted, denied, undecided and not running apart. It needs the target running; Terminal is not started
/// for it (that would open a window). Where the function cannot be loaded (or gives an unexpected status), an osascript
/// child asks instead (<see cref="AutomationConsent.Probe"/>).
/// </para>
/// </summary>
internal static class AutomationRequest
{
    private const string CoreServices = "/System/Library/Frameworks/CoreServices.framework/CoreServices";
    private const uint TypeApplicationBundleId = 0x62756E64; // 'bund'
    private const uint TypeWildCard = 0x2A2A2A2A; // '****': any event of any class

    /// <summary>How long one question may stay on screen before the installer moves on.</summary>
    private static readonly TimeSpan AskTimeout = TimeSpan.FromMinutes(2);

    public static void Run(AppPaths paths, string? answersFile)
    {
        var log = new FileLog(Path.Combine(paths.LogDir, "app.log"));
        var runner = new ProcessCommandRunner(AskTimeout + TimeSpan.FromSeconds(10));
        foreach (var target in AutomationConsent.Targets(Directory.Exists))
        {
            AutomationOutcome outcome;
            try
            {
                outcome = AutomationConsent.Request(target, ask => Determine(target.BundleId, ask), runner, AskTimeout);
            }
            catch (Exception error) when (error is MarshalDirectiveException or SEHException or InvalidOperationException)
            {
                outcome = new AutomationOutcome(target, AutomationPermission.Failed, null, Asked: false, $"{error.GetType().Name}: {error.Message}");
            }

            if (outcome.Permission == AutomationPermission.Failed)
            {
                log.Error(AutomationConsent.LogLine(outcome));
            }
            else
            {
                log.Info(AutomationConsent.LogLine(outcome));
            }

            Report(answersFile, AutomationConsent.ReportLine(outcome), log);
        }
    }

    /// <summary>Appends the installer's line for one target, as soon as it is known.</summary>
    private static void Report(string? answersFile, string line, FileLog log)
    {
        if (answersFile is null)
        {
            return;
        }

        try
        {
            File.AppendAllText(answersFile, line + "\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("automation: could not write the answers to " + answersFile, error);
        }
    }

    /// <summary>AEDeterminePermissionToAutomateTarget for the app with <paramref name="bundleId"/>: an OSStatus.</summary>
    private static int Determine(string bundleId, bool askUserIfNeeded)
    {
        var id = Encoding.UTF8.GetBytes(bundleId);
        var created = AECreateDesc(TypeApplicationBundleId, id, id.Length, out var target);
        if (created != AutomationConsent.NoErr)
        {
            return created;
        }

        try
        {
            return AEDeterminePermissionToAutomateTarget(ref target, TypeWildCard, TypeWildCard, askUserIfNeeded ? (byte)1 : (byte)0);
        }
        finally
        {
            AEDisposeDesc(ref target);
        }
    }

    /// <summary>AEDesc: a DescType (four-character code) and a data handle; 16 bytes on 64-bit.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct AEDesc
    {
        public uint DescriptorType;
        public IntPtr DataHandle;
    }

    [DllImport(CoreServices)]
    private static extern short AECreateDesc(uint typeCode, byte[] dataPtr, nint dataSize, out AEDesc result);

    [DllImport(CoreServices)]
    private static extern short AEDisposeDesc(ref AEDesc desc);

    [DllImport(CoreServices)]
    private static extern int AEDeterminePermissionToAutomateTarget(ref AEDesc target, uint eventClass, uint eventId, byte askUserIfNeeded);
}
