using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AgentsTray.Protocol.Models;
using static AgentsTray.Cli.Runner.Windows.RunnerNativeMethods;

namespace AgentsTray.Cli.Runner.Windows;

/// <summary>
///     Brings the runner's own console forward. Windows Terminal owns the pseudo console's window, so its owner is the
///     terminal window; the runner's tab is the one titled like the runner's console. When no tab or several carry that
///     title, the console takes a unique title for a moment and the tab that shows it is the one. Selecting a tab needs no
///     foreground right; bringing the window to the front is the client's (it has the user's click).
/// </summary>
[SupportedOSPlatform("windows")]
internal static class ConsoleTabFocus
{
    private const string TerminalWindowClass = "CASCADIA_HOSTING_WINDOW_CLASS";
    private const string ClassicConsoleClass = "ConsoleWindowClass";

    /// <summary>How long the terminal has to show the console's unique title on its tab.</summary>
    private static readonly TimeSpan MarkWait = TimeSpan.FromMilliseconds(800);

    private static readonly TimeSpan MarkPoll = TimeSpan.FromMilliseconds(40);

    /// <summary>Must run on a thread of its own: it enters the multithreaded COM apartment for UI Automation.</summary>
    public static RunnerFocusResult Focus()
    {
        var console = GetConsoleWindow();
        if (console == 0) return new RunnerFocusResult(false, null);

        var host = GetAncestor(console, GaRootOwner);
        if (host == 0) host = console;

        var hostClass = ClassNameOf(host);
        if (hostClass == TerminalWindowClass) return new RunnerFocusResult(SelectTab(host), host);

        // A classic console window shows only this session; a hidden one (no terminal at all) has nothing to show.
        return hostClass == ClassicConsoleClass && IsWindowVisible(host)
            ? new RunnerFocusResult(false, host)
            : new RunnerFocusResult(false, null);
    }

    private static bool SelectTab(nint window)
    {
        var entered = CoInitializeEx(0, CoinitMultithreaded) >= 0;
        try
        {
            if (UiAutomation.Create() is not { } automation) return false;

            var element = automation.ElementFromHandle(window);
            var title = ConsoleTitle();
            var titled = Titled(UiAutomation.TabsOf(automation, element), title);
            if (titled.Count == 1) return UiAutomation.Select(titled[0]);

            return SelectMarked(automation, element, title);
        }
        catch (COMException)
        {
            // The window or the tab went away meanwhile.
            return false;
        }
        finally
        {
            if (entered) CoUninitialize();
        }
    }

    /// <summary>Gives the console a unique title until its tab shows it, selects that tab, and puts the title back.</summary>
    private static bool SelectMarked(IUIAutomation automation, IUIAutomationElement window, string title)
    {
        var mark = "agents-tray " + Guid.NewGuid().ToString("N")[..12];
        if (!SetConsoleTitle(mark)) return false;

        try
        {
            var deadline = DateTime.UtcNow + MarkWait;
            do
            {
                var marked = UiAutomation.TabsOf(automation, window).FirstOrDefault(tab => tab.CurrentName() == mark);
                if (marked is not null) return UiAutomation.Select(marked);

                Thread.Sleep(MarkPoll);
            } while (DateTime.UtcNow < deadline);

            return false;
        }
        finally
        {
            SetConsoleTitle(title);
        }
    }

    /// <summary>The tabs titled like the console: the same, or its end (a prefix such as "Administrator: " is the console's only).</summary>
    private static List<IUIAutomationElement> Titled(IEnumerable<IUIAutomationElement> tabs, string title)
    {
        return title.Length == 0
            ? []
            : tabs.Where(tab => tab.CurrentName() is { Length: > 0 } name &&
                                (name == title || title.EndsWith(name, StringComparison.Ordinal))).ToList();
    }
}
