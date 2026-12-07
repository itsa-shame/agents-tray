using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AgentsTray.WinUI.Platform.Interop;
using static AgentsTray.WinUI.Platform.Interop.NativeMethods;

namespace AgentsTray.WinUI.Platform.Sessions;

/// <summary>
///     Brings a Claude session's window forward. The session's console tells which window hosts it
///     (Windows Terminal owns the pseudo-console window) and its title, which is also the title of the
///     terminal tab; UI Automation then selects that tab.
/// </summary>
internal static class TerminalFocus
{
    private const string TerminalWindowClass = "CASCADIA_HOSTING_WINDOW_CLASS";
    private const string TerminalProcess = "WindowsTerminal";
    private static readonly Lock ConsoleGate = new();

    /// <summary>Must run off the UI thread (UI Automation calls back into the caller's process).</summary>
    public static bool Focus(int pid)
    {
        var (consoleWindow, title) = ReadConsole(pid);
        var host = consoleWindow == IntPtr.Zero ? IntPtr.Zero : GetAncestor(consoleWindow, GA_ROOTOWNER);
        if (host != IntPtr.Zero && ClassNameOf(host) == TerminalWindowClass)
        {
            SelectTab(host, title);
            return Activate(host);
        }

        if (host != IntPtr.Zero && host != consoleWindow) return Activate(host);

        // A classic console window, or a terminal that does not own the pseudo console: search by title.
        if (title.Length > 0 && FindTerminalTab(title) is { } window) return Activate(window);

        return consoleWindow != IntPtr.Zero && ClassNameOf(consoleWindow) == "ConsoleWindowClass" &&
               Activate(consoleWindow);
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

    private static bool SelectTab(IntPtr terminalWindow, string title)
    {
        if (title.Length == 0 || UiAutomation.Create() is not { } automation) return false;

        try
        {
            var tab = TabsOf(automation, automation.ElementFromHandle(terminalWindow))
                .FirstOrDefault(t => Matches(t, title));
            if (tab is not null && UiAutomation.SelectionItemOf(tab) is { } selection)
            {
                selection.Select();
                return true;
            }
        }
        catch (COMException)
        {
            // The tab closed meanwhile; activating the window is still useful.
        }

        return false;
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
                if (hwnd != IntPtr.Zero && SelectTab(hwnd, title)) return hwnd;
            }
        }
        catch (COMException)
        {
            // A window went away while it was looked at.
        }

        return null;
    }

    /// <summary>The window's tabs: every descendant of the tab item control type.</summary>
    private static IEnumerable<IUIAutomationElement> TabsOf(IUIAutomation automation, IUIAutomationElement window)
    {
        var all = window.FindAll(TreeScope.Descendants, automation.CreateTrueCondition());
        return UiAutomation.Elements(all).Where(element => element.CurrentControlType() == UiAutomation.TabItemControlType);
    }

    private static bool Matches(IUIAutomationElement tab, string title)
    {
        var name = tab.CurrentName() ?? "";
        return name == title || (name.Length > 0 && title.EndsWith(name, StringComparison.Ordinal));
    }

    private static bool Activate(IntPtr window)
    {
        if (IsIconic(window)) ShowWindow(window, SW_RESTORE);

        if (SetForegroundWindow(window)) return true;

        // Windows refuses foreground changes from a process without the last input event; an empty
        // mouse input gives this process that right (the way PowerToys does it), then retry.
        SendEmptyMouseInput();
        return SetForegroundWindow(window);
    }
}