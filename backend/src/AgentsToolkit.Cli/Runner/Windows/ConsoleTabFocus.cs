using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AgentsToolkit.Protocol.Models;
using static AgentsToolkit.Cli.Runner.Windows.RunnerNativeMethods;

namespace AgentsToolkit.Cli.Runner.Windows;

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

    /// <summary>How far up the process tree a pseudo console's terminal is looked for.</summary>
    private const int MaxAncestors = 3;

    /// <summary>
    ///     Asks the Windows Terminal window that owns the runner's pseudo console to close (WM_CLOSE: the terminal asks
    ///     first when other tabs are open); false when the runner's console is not a Windows Terminal tab.
    /// </summary>
    public static bool CloseTerminalWindow()
    {
        var console = GetConsoleWindow();
        if (console == 0) return false;

        var host = GetAncestor(console, GaRootOwner);
        return host != 0 && ClassNameOf(host) == TerminalWindowClass && PostMessage(host, WmClose, 0, 0);
    }

    /// <summary>Must run on a thread of its own: it enters the multithreaded COM apartment for UI Automation.</summary>
    /// <param name="parentOf">A process's parent, null when it is gone.</param>
    /// <param name="folder">The run's folder: of an IDE's windows, the one whose title names it.</param>
    public static RunnerFocusResult Focus(Func<int, int?> parentOf, string folder)
    {
        var console = GetConsoleWindow();
        if (console == 0) return new RunnerFocusResult(false, null);

        var host = GetAncestor(console, GaRootOwner);
        if (host == 0) host = console;

        var hostClass = ClassNameOf(host);
        if (hostClass == TerminalWindowClass) return new RunnerFocusResult(SelectTab(host), host);

        // A classic console window shows only this session.
        if (hostClass == ClassicConsoleClass && IsWindowVisible(host)) return new RunnerFocusResult(false, host);

        // A terminal on a pseudo console of its own (WezTerm, Alacritty, an IDE's terminal) keeps the console's window
        // hidden and unowned: its own window belongs to the runner's parent (or a process above it).
        return new RunnerFocusResult(false, AncestorWindow(parentOf, Path.GetFileName(folder.TrimEnd('\\', '/'))));
    }

    /// <summary>
    ///     A visible, unowned top-level window of the runner's nearest ancestors; of a process with several (an IDE's
    ///     windows), the one whose title names <paramref name="folder" />. Null when none has one.
    /// </summary>
    private static nint? AncestorWindow(Func<int, int?> parentOf, string folder)
    {
        var pid = Environment.ProcessId;
        for (var depth = 0; depth < MaxAncestors; depth++)
        {
            if (parentOf(pid) is not { } parent || parent <= 0 || parent == pid) return null;

            pid = parent;
            var windows = WindowsOf(pid);
            if (windows.Count > 0)
                return windows.FirstOrDefault(window =>
                    folder.Length > 0 && TitleOf(window).Contains(folder, StringComparison.OrdinalIgnoreCase),
                    windows[0]);
        }

        return null;
    }

    private static List<nint> WindowsOf(int pid)
    {
        var windows = new List<nint>();
        for (var window = FindWindowEx(0, 0, null, null); window != 0; window = FindWindowEx(0, window, null, null))
            if (GetWindowThreadProcessId(window, out var owner) != 0 && owner == pid && IsWindowVisible(window) &&
                GetWindow(window, GwOwner) == 0)
                windows.Add(window);

        return windows;
    }

    private static string TitleOf(nint window)
    {
        var buffer = new char[512];
        var length = GetWindowText(window, buffer, buffer.Length);
        return length > 0 ? new string(buffer, 0, length) : "";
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
        var mark = "agents-toolkit " + Guid.NewGuid().ToString("N")[..12];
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
