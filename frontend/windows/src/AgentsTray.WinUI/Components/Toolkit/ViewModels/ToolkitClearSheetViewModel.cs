using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Common.Sheets;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     Clear history…: what clearing forgets and what stays, and the action (docs/toolkit-history/PLAN.md, H-U1). The
///     history then starts again from the present set.
/// </summary>
public sealed class ToolkitClearSheetViewModel : SheetViewModel
{
    public override string Id => "toolkit-clear";

    public override string Title => T.ToolkitClearTitle;

    public override string? PrimaryText => T.ToolkitClearButton;

    public override string PrimaryId => "toolkit-clear-history";

    public override bool CanPrimary => !_busy;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    private readonly IToolkitActions _actions;
    private readonly Action<ToolkitInfo> _cleared;
    private bool _busy;
    private string? _error;

    /// <param name="cleared">The toolkit after clearing, for its page.</param>
    public ToolkitClearSheetViewModel(IToolkitActions actions, Texts texts, Action<ToolkitInfo> cleared) : base(texts)
    {
        _actions = actions;
        _cleared = cleared;
    }

    protected override void Primary()
    {
        _ = ClearAsync();
    }

    private async Task ClearAsync()
    {
        _busy = true;
        RaiseFrame();
        try
        {
            _cleared(await _actions.ClearToolkitHistoryAsync());
            Close();
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            _busy = false;
            RaiseFrame();
        }
    }
}
