using System.Collections.Immutable;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The app's windows by the names the e2e locators use (<c>card</c>, <c>history</c>, <c>settings</c>): the controller
///     registers each as it opens and the entry goes when the window closes. The test engine walks them; the card stays
///     registered while hidden, as the MAUI client's windows stayed in its application. UI thread only.
/// </summary>
public static class OpenWindows
{
    private static ImmutableList<(string Name, Window Window)> _windows = [];

    public static IReadOnlyList<(string Name, Window Window)> All => _windows;

    /// <summary>A window opened (true) or closed (false), by its name: the test engine journals it.</summary>
    public static event EventHandler<(string Name, bool Opened)>? Changed;

    public static void Register(string name, Window window)
    {
        _windows = _windows.RemoveAll(entry => entry.Name == name).Add((name, window));
        Changed?.Invoke(null, (name, true));
        window.Closed += (_, _) =>
        {
            _windows = _windows.RemoveAll(entry => ReferenceEquals(entry.Window, window));
            Changed?.Invoke(null, (name, false));
        };
    }
}
