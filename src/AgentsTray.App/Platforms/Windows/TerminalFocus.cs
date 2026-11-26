using System.Diagnostics;
using System.Text;
using System.Windows.Automation;
using static AgentsTray.App.WinUI.NativeMethods;
using PropertyCondition = System.Windows.Automation.PropertyCondition;

namespace AgentsTray.App.WinUI;

/// <summary>
/// Brings a Claude session's window forward. The session's console tells which window hosts it
/// (Windows Terminal owns the pseudo-console window) and its title, which is also the title of the
/// terminal tab; UI Automation then selects that tab.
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

        if (host != IntPtr.Zero && host != consoleWindow)
        {
            return Activate(host);
        }

        // A classic console window, or a terminal that does not own the pseudo console: search by title.
        if (title.Length > 0 && FindTerminalTab(title) is { } window)
        {
            return Activate(window);
        }

        return consoleWindow != IntPtr.Zero && ClassNameOf(consoleWindow) == "ConsoleWindowClass" && Activate(consoleWindow);
    }

    private static (IntPtr Window, string Title) ReadConsole(int pid)
    {
        lock (ConsoleGate)
        {
            if (!AttachConsole((uint)pid))
            {
                return (IntPtr.Zero, "");
            }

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
        if (title.Length == 0)
        {
            return false;
        }

        try
        {
            var tab = TabsOf(AutomationElement.FromHandle(terminalWindow)).FirstOrDefault(t => Matches(t, title));
            if (tab?.GetCurrentPattern(SelectionItemPattern.Pattern) is SelectionItemPattern selection)
            {
                selection.Select();
                return true;
            }
        }
        catch (Exception error) when (error is ElementNotAvailableException or InvalidOperationException)
        {
            // The tab closed meanwhile; activating the window is still useful.
        }

        return false;
    }

    private static IntPtr? FindTerminalTab(string title)
    {
        foreach (var process in Process.GetProcessesByName(TerminalProcess))
        {
            using (process)
            {
                var condition = new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id);
                foreach (AutomationElement window in AutomationElement.RootElement.FindAll(TreeScope.Children, condition))
                {
                    var hwnd = new IntPtr(window.Current.NativeWindowHandle);
                    if (hwnd != IntPtr.Zero && SelectTab(hwnd, title))
                    {
                        return hwnd;
                    }
                }
            }
        }

        return null;
    }

    private static IEnumerable<AutomationElement> TabsOf(AutomationElement window)
    {
        var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem);
        return window.FindAll(TreeScope.Descendants, condition).Cast<AutomationElement>();
    }

    private static bool Matches(AutomationElement tab, string title)
    {
        var name = tab.Current.Name ?? "";
        return name == title || (name.Length > 0 && title.EndsWith(name, StringComparison.Ordinal));
    }

    private static bool Activate(IntPtr window)
    {
        if (IsIconic(window))
        {
            ShowWindow(window, SW_RESTORE);
        }

        if (SetForegroundWindow(window))
        {
            return true;
        }

        // Windows refuses foreground changes from a process without the last input event; an empty
        // mouse input gives this process that right (the way PowerToys does it), then retry.
        SendEmptyMouseInput();
        return SetForegroundWindow(window);
    }
}
