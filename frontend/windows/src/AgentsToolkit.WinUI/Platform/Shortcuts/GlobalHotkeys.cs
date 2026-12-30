using System.Runtime.InteropServices;
using AgentsToolkit.Domain.Config;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Platform.Shortcuts;

/// <summary>
///     The global shortcuts, registered with RegisterHotKey on the tray icon's hidden window: Windows posts
///     WM_HOTKEY there with the action as the id. A shortcut another app holds fails to register.
/// </summary>
internal sealed class GlobalHotkeys(IntPtr window, ILogger<GlobalHotkeys> logger) : IDisposable
{
    public const uint WM_HOTKEY = 0x0312;

    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;

    // Ids start above zero; the action's value is added.
    private const int IdBase = 0x4154;

    private readonly List<int> _registered = [];

    public void Dispose()
    {
        Unregister();
    }

    /// <summary>The action of a WM_HOTKEY id, or null for an id this class did not register.</summary>
    public static HotkeyAction? ActionOf(IntPtr id)
    {
        var action = (int)id - IdBase;
        return Enum.IsDefined(typeof(HotkeyAction), action) ? (HotkeyAction)action : null;
    }

    /// <summary>Replaces the registered shortcuts; returns the actions whose shortcut another app holds.</summary>
    public IReadOnlyList<HotkeyAction> Register(Hotkeys hotkeys)
    {
        Unregister();
        var failed = new List<HotkeyAction>();
        foreach (var (action, hotkey) in hotkeys.Assigned())
        {
            var id = IdBase + (int)action;
            if (HotkeyKeys.WindowsCode(hotkey.Key) is { } key &&
                RegisterHotKey(window, id, Modifiers(hotkey.Modifiers) | MOD_NOREPEAT, (uint)key))
            {
                _registered.Add(id);
            }
            else
            {
                logger.LogError("hotkeys: could not register {Hotkey} (error {Win32Error})", hotkey.Text,
                    Marshal.GetLastWin32Error());
                failed.Add(action);
            }
        }

        return failed;
    }

    private void Unregister()
    {
        foreach (var id in _registered) UnregisterHotKey(window, id);

        _registered.Clear();
    }

    private static uint Modifiers(HotkeyModifiers modifiers)
    {
        return (modifiers.HasFlag(HotkeyModifiers.Alt) ? MOD_ALT : 0)
               | (modifiers.HasFlag(HotkeyModifiers.Ctrl) ? MOD_CONTROL : 0)
               | (modifiers.HasFlag(HotkeyModifiers.Shift) ? MOD_SHIFT : 0)
               | (modifiers.HasFlag(HotkeyModifiers.Win) ? MOD_WIN : 0);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}