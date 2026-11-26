using System.Runtime.InteropServices;
using AgentsTray.Core.Config;
using AgentsTray.Core.Logging;
using Microsoft.UI.Dispatching;
using static AgentsTray.App.WinUI.NativeMethods;

namespace AgentsTray.App.WinUI;

/// <summary>
/// Records a shortcut with a low-level keyboard hook, so it sees every combination wherever the focus is
/// (Win+… included) and keeps the keys from reaching other apps while it records. The first key that is
/// not a modifier ends it; Esc alone cancels. Nothing may stay swallowed for long: after the chord the
/// hook waits only for the modifiers' key-ups (at most <see cref="ReleaseWait"/>), and an unfinished
/// recording ends after <see cref="RecordLimit"/>. Runs on the UI thread, whose message loop serves the hook.
/// </summary>
internal sealed class HotkeyRecorder(FileLog log) : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_ESCAPE = 0x1B;
    private static readonly TimeSpan RecordLimit = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ReleaseWait = TimeSpan.FromSeconds(2);

    private static readonly Dictionary<int, HotkeyModifiers> ModifierKeys = new()
    {
        [0x10] = HotkeyModifiers.Shift, [0xA0] = HotkeyModifiers.Shift, [0xA1] = HotkeyModifiers.Shift,
        [0x11] = HotkeyModifiers.Ctrl, [0xA2] = HotkeyModifiers.Ctrl, [0xA3] = HotkeyModifiers.Ctrl,
        [0x12] = HotkeyModifiers.Alt, [0xA4] = HotkeyModifiers.Alt, [0xA5] = HotkeyModifiers.Alt,
        [0x5B] = HotkeyModifiers.Win, [0x5C] = HotkeyModifiers.Win,
    };

    private HookProc? _proc;
    private IntPtr _hook;
    private TaskCompletionSource<KeyChord?>? _result;
    private HotkeyModifiers _held;
    private DispatcherQueueTimer? _deadline;

    private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);

    public Task<KeyChord?> RecordAsync()
    {
        Stop();
        var result = new TaskCompletionSource<KeyChord?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _result = result;
        _held = HotkeyModifiers.None;
        _proc ??= Callback;
        _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
        if (_hook == IntPtr.Zero)
        {
            log.Error($"hotkeys: keyboard hook failed (error {Marshal.GetLastWin32Error()})");
            Finish(null);
            return result.Task;
        }

        StartDeadline(RecordLimit);
        return result.Task;
    }

    /// <summary>Ends a recording in progress with no shortcut.</summary>
    public void Cancel()
    {
        Finish(null);
        Stop();
    }

    public void Dispose() => Cancel();

    private IntPtr Callback(int code, IntPtr message, IntPtr data)
    {
        if (code < 0 || _hook == IntPtr.Zero)
        {
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        var key = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(data);
        var down = (int)message is WM_KEYDOWN or WM_SYSKEYDOWN;
        var vk = (int)key.vkCode;
        if (ModifierKeys.TryGetValue(vk, out var modifier))
        {
            _held = down ? _held | modifier : _held & ~modifier;
            if (_result is null && _held == HotkeyModifiers.None)
            {
                // The chord is done and every modifier is up again: nothing more to keep back.
                Stop();
            }
        }
        else if (down && _result is not null)
        {
            Finish(vk == VK_ESCAPE && _held == HotkeyModifiers.None ? null : new KeyChord(_held, HotkeyKeys.FromWindowsCode(vk)));
            if (_held == HotkeyModifiers.None)
            {
                Stop();
            }
            else
            {
                StartDeadline(ReleaseWait);
            }
        }

        // Every key is kept back while recording, and the modifiers' key-ups after it: they would
        // otherwise open the Start menu or a menu bar.
        return 1;
    }

    private void Finish(KeyChord? chord)
    {
        var result = _result;
        _result = null;
        result?.TrySetResult(chord);
    }

    private void Stop()
    {
        _deadline?.Stop();
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private void StartDeadline(TimeSpan after)
    {
        if (_deadline is null)
        {
            _deadline = DispatcherQueue.GetForCurrentThread()?.CreateTimer();
            if (_deadline is null)
            {
                return;
            }

            _deadline.IsRepeating = false;
            _deadline.Tick += (_, _) => Cancel();
        }

        _deadline.Stop();
        _deadline.Interval = after;
        _deadline.Start();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookExW(int hookId, HookProc proc, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
}
