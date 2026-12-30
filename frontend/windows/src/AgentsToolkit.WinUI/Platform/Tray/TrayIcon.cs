using System.Runtime.InteropServices;
using AgentsToolkit.WinUI.Platform.Shortcuts;
using AgentsToolkit.WinUI.Design;
using Microsoft.Extensions.Logging;

using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Tray;

/// <summary>
///     The notification-area icon (Shell_NotifyIcon, version 4) on a hidden top-level window, which also
///     receives the broadcasts the app cares about (Explorer restarts and theme changes) and the global
///     shortcuts' WM_HOTKEY. A message-only window would miss the broadcasts. Lives on the UI thread,
///     whose message loop serves it.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const string WindowClass = "AgentsToolkitHost";
    private const int CallbackMessage = WM_APP + 1;
    private const uint IconId = 1;
    private const int MaxTooltipLength = 127;
    private const int ErrorClassAlreadyExists = 1410;
    private const uint EveryPart = NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP;
    private readonly ILogger<TrayIcon> _logger;

    private readonly WndProc _proc;
    private readonly uint _taskbarCreated;
    private bool _added;
    private IntPtr _icon;
    private string _tooltip = "";

    public TrayIcon(ILogger<TrayIcon> logger)
    {
        _logger = logger;
        _proc = WindowProc;
        var instance = GetModuleHandleW(null);
        var windowClass = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = instance,
            lpszClassName = WindowClass
        };
        if (RegisterClassExW(ref windowClass) == 0 && Marshal.GetLastWin32Error() != ErrorClassAlreadyExists)
            throw new InvalidOperationException($"RegisterClassEx failed ({Marshal.GetLastWin32Error()}).");

        Handle = CreateWindowExW(WS_EX_TOOLWINDOW, WindowClass, "", WS_POPUP, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero,
            instance, IntPtr.Zero);
        if (Handle == IntPtr.Zero)
            throw new InvalidOperationException($"CreateWindowEx failed ({Marshal.GetLastWin32Error()}).");

        _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    }

    public IntPtr Handle { get; }

    public void Dispose()
    {
        if (_added)
        {
            var data = NewData();
            Shell_NotifyIconW(NIM_DELETE, ref data);
            _added = false;
        }

        DestroyWindow(Handle);
        if (_icon != IntPtr.Zero)
        {
            DestroyIcon(_icon);
            _icon = IntPtr.Zero;
        }
    }

    /// <summary>Left click or Enter/Space on the icon.</summary>
    public event EventHandler? Activated;

    /// <summary>Right click or the menu key on the icon.</summary>
    public event EventHandler? ContextMenuRequested;

    /// <summary>Light/dark mode, transparency or accent colour changed.</summary>
    public event EventHandler? SystemThemeChanged;

    /// <summary>WM_HOTKEY: a shortcut registered on <see cref="Handle" /> was pressed; the argument is its id.</summary>
    public event EventHandler<IntPtr>? HotkeyMessage;

    public void Update(IconBitmap bitmap, string tooltip)
    {
        var icon = CreateIcon(bitmap);
        var previous = _icon;
        _icon = icon;
        var text = tooltip.Length > MaxTooltipLength ? tooltip[..MaxTooltipLength] : tooltip;
        // A frame of the icon's motion leaves the tooltip alone: sent again, it would blink under the pointer.
        var parts = _added && text == _tooltip ? NIF_ICON : EveryPart;
        _tooltip = text;
        Apply(_added ? NIM_MODIFY : NIM_ADD, parts);
        if (previous != IntPtr.Zero) DestroyIcon(previous);
    }

    /// <summary>Where the icon is on screen, in physical pixels (null when hidden in the overflow).</summary>
    public RECT? IconRect()
    {
        var identifier = new NOTIFYICONIDENTIFIER
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONIDENTIFIER>(),
            hWnd = Handle,
            uID = IconId
        };
        return Shell_NotifyIconGetRect(ref identifier, out var rect) == 0 ? rect : null;
    }

    /// <summary>An HICON with per-pixel alpha from straight BGRA pixels; the caller destroys it.</summary>
    internal static IntPtr CreateIcon(IconBitmap bitmap)
    {
        var pixels = bitmap.ToBgra();
        // A 1-bpp mask with word-aligned rows, all zero: the alpha channel decides transparency.
        var mask = new byte[(bitmap.Width + 15) / 16 * 2 * bitmap.Height];
        var pixelHandle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        var maskHandle = GCHandle.Alloc(mask, GCHandleType.Pinned);
        var colorBitmap = IntPtr.Zero;
        var maskBitmap = IntPtr.Zero;
        try
        {
            colorBitmap = CreateBitmap(bitmap.Width, bitmap.Height, 1, 32, pixelHandle.AddrOfPinnedObject());
            maskBitmap = CreateBitmap(bitmap.Width, bitmap.Height, 1, 1, maskHandle.AddrOfPinnedObject());
            var info = new ICONINFO { fIcon = true, hbmColor = colorBitmap, hbmMask = maskBitmap };
            var icon = CreateIconIndirect(ref info);
            return icon != IntPtr.Zero ? icon : throw new InvalidOperationException("CreateIconIndirect failed.");
        }
        finally
        {
            if (colorBitmap != IntPtr.Zero) DeleteObject(colorBitmap);

            if (maskBitmap != IntPtr.Zero) DeleteObject(maskBitmap);

            pixelHandle.Free();
            maskHandle.Free();
        }
    }

    private void Apply(uint message, uint parts = EveryPart)
    {
        var data = NewData();
        data.uFlags = parts;
        data.uCallbackMessage = CallbackMessage;
        data.hIcon = _icon;
        data.szTip = _tooltip;
        if (!Shell_NotifyIconW(message, ref data))
        {
            if (message == NIM_MODIFY)
            {
                // Explorer lost the icon (e.g. restarted before TaskbarCreated arrived): add it again.
                _added = false;
                Apply(NIM_ADD);
                return;
            }

            _logger.LogError("tray: Shell_NotifyIcon(NIM_ADD) failed");
            return;
        }

        if (message == NIM_ADD)
        {
            data.uVersion = NOTIFYICON_VERSION_4;
            Shell_NotifyIconW(NIM_SETVERSION, ref data);
            _added = true;
        }
    }

    private NOTIFYICONDATAW NewData()
    {
        return new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = Handle,
            uID = IconId,
            szTip = "",
            szInfo = "",
            szInfoTitle = ""
        };
    }

    private IntPtr WindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == CallbackMessage)
        {
            switch ((int)(lParam.ToInt64() & 0xFFFF))
            {
                case NIN_SELECT:
                case NIN_KEYSELECT:
                    Activated?.Invoke(this, EventArgs.Empty);
                    break;
                case WM_CONTEXTMENU:
                    ContextMenuRequested?.Invoke(this, EventArgs.Empty);
                    break;
            }

            return IntPtr.Zero;
        }

        if (message == GlobalHotkeys.WM_HOTKEY)
        {
            HotkeyMessage?.Invoke(this, wParam);
            return IntPtr.Zero;
        }

        if (message == _taskbarCreated)
        {
            _added = false;
            Apply(NIM_ADD);
        }
        else if (message is WM_SETTINGCHANGE or WM_DWMCOLORIZATIONCOLORCHANGED)
        {
            SystemThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        return DefWindowProcW(hwnd, message, wParam, lParam);
    }
}