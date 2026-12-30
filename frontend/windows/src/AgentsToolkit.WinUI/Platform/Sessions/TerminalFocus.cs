using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AgentsToolkit.WinUI.Platform.Interop;
using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Sessions;

/// <summary>
///     Brings forward a session that has no runner (started outside the tray); a session the tray started is brought
///     forward by its runner, and only its window activated here (<see cref="Activate" />). The session's console tells
///     which window hosts it (Windows Terminal owns the pseudo-console window) and its title, which is also the title of
///     the terminal tab; UI Automation then selects that tab. When no tab or several carry that title (agents name their
///     tabs alike), the console takes a unique title for a moment and the tab that shows it is the one.
/// </summary>
internal static class TerminalFocus
{
    private const string TerminalWindowClass = "CASCADIA_HOSTING_WINDOW_CLASS";
    private const string TerminalProcess = "WindowsTerminal";
    private static readonly Lock ConsoleGate = new();

    /// <summary>How long the terminal has to show the console's unique title on its tab.</summary>
    private static readonly TimeSpan MarkWait = TimeSpan.FromMilliseconds(800);

    private static readonly TimeSpan MarkPoll = TimeSpan.FromMilliseconds(40);

    /// <summary>Must run off the UI thread (UI Automation calls back into the caller's process).</summary>
    public static bool Focus(int pid)
    {
        var (consoleWindow, title) = ReadConsole(pid);
        var host = consoleWindow == IntPtr.Zero ? IntPtr.Zero : GetAncestor(consoleWindow, GA_ROOTOWNER);
        if (host != IntPtr.Zero && ClassNameOf(host) == TerminalWindowClass)
        {
            SelectTab(host, pid, title);
            return Activate(host);
        }

        if (host != IntPtr.Zero && host != consoleWindow) return Activate(host);

        // A classic console window, or a terminal that does not own the pseudo console: search by title.
        if (title.Length > 0 && FindTerminalTab(title) is { } window) return Activate(window);

        return consoleWindow != IntPtr.Zero && ClassNameOf(consoleWindow) == "ConsoleWindowClass" &&
               Activate(consoleWindow);
    }

    /// <summary>Restores the window when it is minimized and brings it to the front.</summary>
    public static bool Activate(IntPtr window)
    {
        if (window == IntPtr.Zero || !IsWindow(window)) return false;

        if (IsIconic(window)) ShowWindow(window, SW_RESTORE);

        if (SetForegroundWindow(window)) return true;

        // Windows refuses foreground changes from a process without the last input event; an empty
        // mouse input gives this process that right (the way PowerToys does it), then retry.
        SendEmptyMouseInput();
        return SetForegroundWindow(window);
    }

    private static (IntPtr Window, string Title) ReadConsole(int pid)
    {
        lock (ConsoleGate)
        {
            if (!AttachConsole((uint)pid)) return (IntPtr.Zero, "");

            try
            {
                var title = new StringBuilder(1024);
                GetConsoleTitleW(title, (uint)title.Capacity);
                return (GetConsoleWindow(), title.ToString());
            }
            finally
            {
                FreeConsole();
            }
        }
    }

    /// <summary>Sets the title of the session's console; false when it cannot be reached.</summary>
    private static bool WriteConsoleTitle(int pid, string title)
    {
        lock (ConsoleGate)
        {
            if (!AttachConsole((uint)pid)) return false;

            try
            {
                return SetConsoleTitleW(title);
            }
            finally
            {
                FreeConsole();
            }
        }
    }

    private static bool SelectTab(IntPtr terminalWindow, int pid, string title)
    {
        if (UiAutomation.Create() is not { } automation) return false;

        try
        {
            var window = automation.ElementFromHandle(terminalWindow);
            var titled = title.Length == 0
                ? []
                : UiAutomation.TabsOf(automation, window).Where(tab => Matches(tab, title)).ToList();
            return titled.Count == 1 ? Select(titled[0]) : SelectMarked(automation, window, pid, title);
        }
        catch (COMException)
        {
            // The tab closed meanwhile; activating the window is still useful.
            return false;
        }
    }

    /// <summary>Gives the console a unique title until its tab shows it, selects that tab, and puts the title back.</summary>
    private static bool SelectMarked(IUIAutomation automation, IUIAutomationElement window, int pid, string title)
    {
        var mark = "agents-toolkit " + Guid.NewGuid().ToString("N")[..12];
        if (!WriteConsoleTitle(pid, mark)) return false;

        try
        {
            var deadline = DateTime.UtcNow + MarkWait;
            do
            {
                var marked = UiAutomation.TabsOf(automation, window).FirstOrDefault(tab => tab.CurrentName() == mark);
                if (marked is not null) return Select(marked);

                Thread.Sleep(MarkPoll);
            } while (DateTime.UtcNow < deadline);

            return false;
        }
        finally
        {
            WriteConsoleTitle(pid, title);
        }
    }

    private static bool Select(IUIAutomationElement tab)
    {
        if (UiAutomation.SelectionItemOf(tab) is not { } selection) return false;

        selection.Select();
        return true;
    }

    private static IntPtr? FindTerminalTab(string title)
    {
        if (UiAutomation.Create() is not { } automation) return null;

        var terminals = Process.GetProcessesByName(TerminalProcess).Select(process =>
        {
            using (process)
            {
                return process.Id;
            }
        }).ToHashSet();
        if (terminals.Count == 0) return null;

        try
        {
            var windows = automation.GetRootElement().FindAll(TreeScope.Children, automation.CreateTrueCondition());
            foreach (var window in UiAutomation.Elements(windows))
            {
                if (!terminals.Contains(window.CurrentProcessId())) continue;

                var hwnd = window.CurrentNativeWindowHandle();
                if (hwnd == IntPtr.Zero) continue;

                var tab = UiAutomation.TabsOf(automation, window).FirstOrDefault(t => Matches(t, title));
                if (tab is not null && Select(tab)) return hwnd;
            }
        }
        catch (COMException)
        {
            // A window went away while it was looked at.
        }

        return null;
    }

    private static bool Matches(IUIAutomationElement tab, string title)
    {
        var name = tab.CurrentName() ?? "";
        return name == title || (name.Length > 0 && title.EndsWith(name, StringComparison.Ordinal));
    }
}
