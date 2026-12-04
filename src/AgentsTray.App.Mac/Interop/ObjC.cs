using System.Runtime.InteropServices;
using AgentsTray.UI.Common.Platform;
using CoreGraphics;
using Foundation;
using ObjCRuntime;

namespace AgentsTray.App.Mac.Interop;

/// <summary>
///     AppKit from a Mac Catalyst app: the classes (NSStatusBar, NSMenu, NSApplication, NSColor) are
///     loaded in every Catalyst process but have no .NET bindings, so they are messaged directly.
///     Every entry point has its exact prototype, as arm64 requires.
/// </summary>
internal static class ObjC
{
    private const string Lib = "/usr/lib/libobjc.dylib";

    public static IntPtr SharedApp => Send(Class("NSApplication"), Sel("sharedApplication"));

    public static IntPtr Class(string name)
    {
        return ObjCRuntime.Class.GetHandle(name);
    }

    public static IntPtr Sel(string name)
    {
        return Selector.GetHandle(name);
    }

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
    public static extern IntPtr SendPoint(IntPtr receiver, IntPtr selector, CGPoint argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr SendNUInt(IntPtr receiver, IntPtr selector, nuint argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern nint SendReturnNInt(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern nuint SendReturnNUInt(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool SendReturnBoolNoArgument(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern double SendReturnDouble(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool SendReturnBool(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    private static extern CGRect SendReturnRect(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend_stret")]
    private static extern void SendReturnRectStret(out CGRect result, IntPtr receiver, IntPtr selector);

    /// <summary>An NSRect getter (frame, visibleFrame) as a Core rectangle in AppKit screen coordinates.</summary>
    public static ScreenRect ScreenRectOf(IntPtr receiver, string selector)
    {
        var rect = Rect(receiver, selector);
        return new ScreenRect(rect.X, rect.Y, rect.Width, rect.Height);
    }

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

    public static bool RespondsTo(IntPtr receiver, string selector)
    {
        return receiver != IntPtr.Zero && SendReturnBool(receiver, Sel("respondsToSelector:"), Sel(selector));
    }

    /// <summary>The menu-bar app may activate itself on a click on its icon; the deprecated call still forces it on macOS 14+.</summary>
    public static void ActivateApp()
    {
        if (RespondsTo(SharedApp, "activateIgnoringOtherApps:"))
            SendBool(SharedApp, Sel("activateIgnoringOtherApps:"), true);
        else if (RespondsTo(SharedApp, "activate")) Send(SharedApp, Sel("activate"));
    }

    /// <summary>A BOOL getter (isActive, isHidden, isVisible); false when the receiver does not answer it.</summary>
    public static bool IsTrue(IntPtr receiver, string selector)
    {
        return RespondsTo(receiver, selector) && SendReturnBoolNoArgument(receiver, Sel(selector));
    }

    /// <summary>The objects of an NSArray, in order.</summary>
    public static IEnumerable<IntPtr> Items(IntPtr array)
    {
        var count = array == IntPtr.Zero ? 0 : SendReturnNInt(array, Sel("count"));
        for (nint i = 0; i < count; i++) yield return SendNInt(array, Sel("objectAtIndex:"), i);
    }

    public static string ClassName(IntPtr instance)
    {
        var name = Send(instance, Sel("className"));
        return name == IntPtr.Zero ? "" : NSString.FromHandle(name) ?? "";
    }
}