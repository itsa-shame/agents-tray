using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     An Installations sheet (docs/settings-sheets/PLAN.md): its first step picks what runs (the install method, the
///     version, or only what removing the install does) with the command it runs; its action opens a terminal doing it,
///     and the second step waits for the page's scan to show the result. Close is offered all the time: the terminal
///     goes on without the sheet. The picks and the plans are the settings' own, as on the page.
/// </summary>
public sealed class VersionsSheetViewModel : SheetViewModel
{
    public VersionsSheetKind Kind { get; }

    public bool IsInstall => Kind == VersionsSheetKind.Install;

    public bool IsSwitch => Kind == VersionsSheetKind.Switch;

    public bool IsUninstall => Kind == VersionsSheetKind.Uninstall;

    /// <summary>The first step: what runs.</summary>
    public bool IsChoiceStep => _waiting is null;

    /// <summary>The terminal was opened: the wait and its result.</summary>
    public bool IsRunStep => _waiting is not null;

    /// <summary>What the first step is about: the install switched, or what removing it does; empty for an install.</summary>
    public string Subject { get; }

    public bool HasSubject => Subject.Length > 0;

    /// <summary>The result once the scan shows it; null while waiting.</summary>
    public string? DoneText
    {
        get => _doneText;
        private set
        {
            if (Set(ref _doneText, value)) Raise(nameof(HasDone));
        }
    }

    public bool HasDone => DoneText is not null;

    public override string Id => Kind switch
    {
        VersionsSheetKind.Install => "install",
        VersionsSheetKind.Switch => "switch",
        _ => "uninstall"
    };

    public override string Title => _title(T);

    public override IReadOnlyList<SheetStep> Steps => Path(StepNames(), IsChoiceStep ? 0 : 1);

    public override string? PrimaryText => !IsChoiceStep ? null : Kind switch
    {
        VersionsSheetKind.Install => T.VersionsInstallRun,
        VersionsSheetKind.Switch => T.VersionsSwitchRun,
        _ => T.UninstallConfirm
    };

    public override string PrimaryId => $"versions-{Id}-run";

    public override bool CanPrimary => _canRun();

    public override string CloseText => IsRunStep ? T.Close : T.Cancel;

    public override string? BusyText => IsRunStep && !HasDone ? _waitText : null;

    private readonly Func<bool> _canRun;
    private readonly Func<Func<string?>> _run;
    private readonly Func<Texts, string> _title;
    private string? _doneText;
    private Func<string?>? _waiting;
    private string _waitText = "";

    /// <param name="title">The sheet's title in the language given.</param>
    /// <param name="canRun">The picks can run now (a method's tool is there, a plan says the switch can run).</param>
    /// <param name="run">Opens the terminal; returns what tells the result once the scan shows it (null until then).</param>
    /// <param name="subject">The install switched, or what removing it does; empty for an install.</param>
    public VersionsSheetViewModel(VersionsSheetKind kind, Texts texts, Func<Texts, string> title, Func<bool> canRun,
        Func<Func<string?>> run, string subject = "") : base(texts)
    {
        Kind = kind;
        _title = title;
        _canRun = canRun;
        _run = run;
        Subject = subject;
    }

    /// <summary>The page was built again (a scan, a feed, a plan): the action follows, a wait may end.</summary>
    public void Refresh()
    {
        if (_waiting is { } waiting && DoneText is null) DoneText = waiting();
        RaiseFrame();
    }

    private IReadOnlyList<(string Key, string Name)> StepNames()
    {
        return Kind switch
        {
            VersionsSheetKind.Install => [("Method", T.VersionsStepMethod), ("Install", T.VersionsStepInstall)],
            VersionsSheetKind.Switch => [("Version", T.VersionsStepVersion), ("Switch", T.VersionsStepSwitch)],
            _ => [("Check", T.VersionsStepCheck), ("Uninstall", T.VersionsStepUninstall)]
        };
    }

    protected override void Primary()
    {
        _waitText = Kind switch
        {
            VersionsSheetKind.Install => T.VersionsWaitInstall,
            VersionsSheetKind.Switch => T.VersionsWaitSwitch,
            _ => T.VersionsWaitUninstall
        };
        _waiting = _run();
        Raise(nameof(IsChoiceStep));
        Raise(nameof(IsRunStep));
        Refresh();
    }
}
