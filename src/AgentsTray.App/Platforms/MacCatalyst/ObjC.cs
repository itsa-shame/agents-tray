using System.Runtime.InteropServices;
using CoreGraphics;

namespace AgentsTray.App.Mac;

/// <summary>
/// AppKit from a Mac Catalyst app: the classes (NSStatusBar, NSMenu, NSApplication, NSColor) are
/// loaded in every Catalyst process but have no .NET bindings, so they are messaged directly.
/// Every entry point has its exact prototype, as arm64 requires.
/// </summary>
internal static class ObjC
{
    private const string Lib = "/usr/lib/libobjc.dylib";

    public static IntPtr Class(string name) => ObjCRuntime.Class.GetHandle(name);

    public static IntPtr Sel(string name) => ObjCRuntime.Selector.GetHandle(name);

    public static IntPtr SharedApp => Send(Class("NSApplication"), Sel("sharedApplication"));

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr first, IntPtr second, IntPtr third);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendDouble(IntPtr receiver, IntPtr selector, double argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendNInt(IntPtr receiver, IntPtr selector, nint argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendBool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendSize(IntPtr receiver, IntPtr selector, CGSize argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern nint SendReturnNInt(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern double SendReturnDouble(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool SendReturnBool(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    private static extern CGRect SendReturnRect(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend_stret")]
    private static extern void SendReturnRectStret(out CGRect result, IntPtr receiver, IntPtr selector);

    /// <summary>An NSRect-returning message: x64 returns large structs through objc_msgSend_stret.</summary>
    public static CGRect Rect(IntPtr receiver, string selector)
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            SendReturnRectStret(out var rect, receiver, Sel(selector));
            return rect;
        }

        return SendReturnRect(receiver, Sel(selector));
    }

    public static bool RespondsTo(IntPtr receiver, string selector) =>
        receiver != IntPtr.Zero && SendReturnBool(receiver, Sel("respondsToSelector:"), Sel(selector));

    public static string ClassName(IntPtr instance)
    {
        var name = Send(instance, Sel("className"));
        return name == IntPtr.Zero ? "" : Foundation.NSString.FromHandle(name) ?? "";
    }
}
