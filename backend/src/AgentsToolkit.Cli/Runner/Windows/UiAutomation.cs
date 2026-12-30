using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>
///     The part of UI Automation's COM API (UIAutomationClient.h) that selecting a terminal tab uses, through
///     source-generated COM interop. Slots never called are placeholders that keep the vtable order of the Windows SDK
///     header. The tabs are found with a property condition, so the terminal filters them in its own process.
/// </summary>
[SupportedOSPlatform("windows")]
internal static partial class UiAutomation
{
    public const int ControlTypePropertyId = 30003;
    public const int TabItemControlType = 50019;
    public const int SelectionItemPattern = 10010;

    private const uint ClsctxInprocServer = 1;

    private static readonly Guid AutomationClass = new("ff48dba4-60ef-4201-aa87-54103eef594e");
    private static readonly StrategyBasedComWrappers Wrappers = new();

    /// <summary>A new UI Automation client (CUIAutomation), or null when COM refuses it.</summary>
    public static IUIAutomation? Create()
    {
        var iid = typeof(IUIAutomation).GUID;
        if (CoCreateInstance(AutomationClass, 0, ClsctxInprocServer, iid, out var pointer) < 0 || pointer == 0)
            return null;

        try
        {
            return (IUIAutomation)Wrappers.GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }

    /// <summary>The tab items below an element, found by the terminal itself.</summary>
    public static unsafe IReadOnlyList<IUIAutomationElement> TabsOf(IUIAutomation automation, IUIAutomationElement window)
    {
        // A VARIANT (24 bytes) passed by value travels as a pointer to the caller's copy (x64 and ARM64 conventions).
        var tabItem = ComVariant.Create(TabItemControlType);
        var condition = automation.CreatePropertyCondition(ControlTypePropertyId, (nint)(&tabItem));
        var found = window.FindAll(TreeScope.Descendants, condition);
        var count = found.Length();
        var tabs = new IUIAutomationElement[count];
        for (var i = 0; i < count; i++) tabs[i] = found.GetElement(i);
        return tabs;
    }

    /// <summary>Selects a tab; false when it has no selection-item pattern.</summary>
    public static bool Select(IUIAutomationElement tab)
    {
        var pointer = tab.GetCurrentPattern(SelectionItemPattern);
        if (pointer == 0) return false;

        try
        {
            ((IUIAutomationSelectionItemPattern)Wrappers.GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None))
                .Select();
            return true;
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint pointer);
}

internal enum TreeScope
{
    Descendants = 4
}

[GeneratedComInterface]
[Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee")]
internal partial interface IUIAutomation
{
    void CompareElements();
    void CompareRuntimeIds();
    void GetRootElement();
    IUIAutomationElement ElementFromHandle(nint window);
    void ElementFromPoint();
    void GetFocusedElement();
    void GetRootElementBuildCache();
    void ElementFromHandleBuildCache();
    void ElementFromPointBuildCache();
    void GetFocusedElementBuildCache();
    void CreateTreeWalker();
    void ControlViewWalker();
    void ContentViewWalker();
    void RawViewWalker();
    void RawViewCondition();
    void ControlViewCondition();
    void ContentViewCondition();
    void CreateCacheRequest();
    void CreateTrueCondition();
    void CreateFalseCondition();
    /// <param name="value">The VARIANT's address: the header declares it by value, which the ABI passes as a pointer.</param>
    IUIAutomationCondition CreatePropertyCondition(int propertyId, nint value);
}

[GeneratedComInterface]
[Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e")]
internal partial interface IUIAutomationElement
{
    void SetFocus();
    void GetRuntimeId();
    void FindFirst();
    IUIAutomationElementArray FindAll(TreeScope scope, IUIAutomationCondition condition);
    void FindFirstBuildCache();
    void FindAllBuildCache();
    void BuildUpdatedCache();
    void GetCurrentPropertyValue();
    void GetCurrentPropertyValueEx();
    void GetCachedPropertyValue();
    void GetCachedPropertyValueEx();
    void GetCurrentPatternAs();
    void GetCachedPatternAs();

    /// <summary>The pattern's IUnknown (an AddRef'ed pointer), 0 when the element has none.</summary>
    nint GetCurrentPattern(int pattern);

    void GetCachedPattern();
    void GetCachedParent();
    void GetCachedChildren();
    void CurrentProcessId();
    void CurrentControlType();
    void CurrentLocalizedControlType();

    [return: MarshalAs(UnmanagedType.BStr)]
    string CurrentName();
}

[GeneratedComInterface]
[Guid("14314595-b4bc-4055-95f2-58f2e42c9855")]
internal partial interface IUIAutomationElementArray
{
    int Length();
    IUIAutomationElement GetElement(int index);
}

[GeneratedComInterface]
[Guid("352ffba8-0973-437c-a61f-f64cafd81df9")]
internal partial interface IUIAutomationCondition;

[GeneratedComInterface]
[Guid("a8efa66a-0fda-421a-9194-38021f3578ea")]
internal partial interface IUIAutomationSelectionItemPattern
{
    void Select();
}
