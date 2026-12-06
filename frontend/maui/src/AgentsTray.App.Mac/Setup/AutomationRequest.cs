using System.Runtime.InteropServices;
using System.Text;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Launch;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

namespace AgentsTray.App.Mac.Setup;

/// <summary>
///     <c>--request-automation</c>, which the source installer (deploy-macos.sh) starts through <c>open</c> right after an
///     install, or anyone by hand: macOS asks now whether the app may control Terminal (and iTerm2, when installed),
///     instead
///     of at the first "New agent" or "Go to window". Each answer goes to the app's log and, with
///     <c>--answers &lt;file&gt;</c>, as a
///     line into that file (the installer shows it; stdout cannot carry it, Mac Catalyst sends Console output to the
///     system
///     log), then the process quits without UIKit.
///     <para>
///         The question is asked in this process with AEDeterminePermissionToAutomateTarget: macOS attributes it to the
///         app
///         itself (started by LaunchServices, the app is its own responsible process), no Apple event reaches the
///         terminal, and
///         the call tells granted, denied, undecided and not running apart. It needs the target running; Terminal is not
///         started
///         for it (that would open a window). Where the function cannot be loaded (or gives an unexpected status), an
///         osascript
///         child asks instead (<see cref="AutomationConsent.Probe" />).
///     </para>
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
        // A separate run of the app (the installer asks for the automation permissions): its own logger, closed at the end.
        using var loggers = new SerilogLoggerFactory(AppLogging.Create(paths.LogDir, "app"), true);
        var logger = loggers.CreateLogger(typeof(AutomationRequest));
        var runner = new ProcessCommandRunner(AskTimeout + TimeSpan.FromSeconds(10));
        foreach (var target in AutomationConsent.Targets(Directory.Exists))
        {
            AutomationOutcome outcome;
            try
            {
                outcome = AutomationConsent.Request(target, ask => Determine(target.BundleId, ask), runner, AskTimeout);
            }
            catch (Exception error) when (error is MarshalDirectiveException or SEHException
                                              or InvalidOperationException)
            {
                outcome = new AutomationOutcome(target, AutomationPermission.Failed, null, false,
                    $"{error.GetType().Name}: {error.Message}");
            }

            if (outcome.Permission == AutomationPermission.Failed)
                logger.LogError("{Line}", AutomationConsent.LogLine(outcome));
            else
                logger.LogInformation("{Line}", AutomationConsent.LogLine(outcome));

            Report(answersFile, AutomationConsent.ReportLine(outcome), logger);
        }
    }

    /// <summary>Appends the installer's line for one target, as soon as it is known.</summary>
    private static void Report(string? answersFile, string line, ILogger logger)
    {
        if (answersFile is null) return;

        try
        {
            File.AppendAllText(answersFile, line + "\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "automation: could not write the answers to {AnswersFile}", answersFile);
        }
    }

    /// <summary>AEDeterminePermissionToAutomateTarget for the app with <paramref name="bundleId" />: an OSStatus.</summary>
    private static int Determine(string bundleId, bool askUserIfNeeded)
    {
        var id = Encoding.UTF8.GetBytes(bundleId);
        var created = AECreateDesc(TypeApplicationBundleId, id, id.Length, out var target);
        if (created != AutomationConsent.NoErr) return created;

        try
        {
            return AEDeterminePermissionToAutomateTarget(ref target, TypeWildCard, TypeWildCard,
                askUserIfNeeded ? (byte)1 : (byte)0);
        }
        finally
        {
            AEDisposeDesc(ref target);
        }
    }

    [DllImport(CoreServices)]
    private static extern short AECreateDesc(uint typeCode, byte[] dataPtr, nint dataSize, out AEDesc result);

    [DllImport(CoreServices)]
    private static extern short AEDisposeDesc(ref AEDesc desc);

    [DllImport(CoreServices)]
    private static extern int AEDeterminePermissionToAutomateTarget(ref AEDesc target, uint eventClass, uint eventId,
        byte askUserIfNeeded);

    /// <summary>AEDesc: a DescType (four-character code) and a data handle; 16 bytes on 64-bit.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct AEDesc
    {
        public uint DescriptorType;
        public IntPtr DataHandle;
    }
}