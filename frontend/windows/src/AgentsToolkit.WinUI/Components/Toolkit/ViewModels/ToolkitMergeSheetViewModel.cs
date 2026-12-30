using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     The toolkit's sheet (docs/shared-toolkit/PLAN.md, U2, K9): Conflicts (a variant per conflict, the chosen one's text
///     to read), then Changes (what each folder gets), then the action: turn the toolkit on, connect a subscription, or,
///     for the open conflicts alone, apply the choices. The changes are previewed with the choices made. When the
///     folders changed meanwhile, the sheet comes back to Conflicts with what is open now.
/// </summary>
public sealed class ToolkitMergeSheetViewModel : SheetViewModel
{
    public override string Id => "toolkit-merge";

    public override string Title => _mode switch
    {
        ToolkitSheetMode.Enable => T.ToolkitEnableTitle,
        ToolkitSheetMode.Join => Texts.Fill(T.ToolkitJoinTitle, JoiningName),
        _ => T.ToolkitResolveTitle
    };

    public override IReadOnlyList<SheetStep> Steps => _mode == ToolkitSheetMode.Resolve
        ? []
        : Path([("Conflicts", T.ToolkitStepConflicts), ("Changes", T.ToolkitStepChanges)], _onChanges ? 1 : 0);

    public override bool CanGoBack => _onChanges && _busy is null;

    public override string? PrimaryText => !_onChanges && _mode != ToolkitSheetMode.Resolve
        ? T.Next
        : _mode switch
        {
            ToolkitSheetMode.Enable => T.ToolkitEnableButton,
            ToolkitSheetMode.Join => T.ToolkitConnectButton,
            _ => T.ToolkitApplyButton
        };

    public override bool CanPrimary => _busy is null && _loaded && Conflicts.All(conflict => conflict.Chosen is not null);

    public override string? BusyText => _busy;

    /// <summary>For <see cref="ToolkitSheetMode.Join" />: the subscription joining.</summary>
    public string? MachineId { get; init; }

    public string? AccountId { get; init; }

    public string JoiningName { get; init; } = "";

    /// <summary>For <see cref="ToolkitSheetMode.Resolve" />: the conflicts open now.</summary>
    public IReadOnlyList<ToolkitConflictInfo>? Open
    {
        init
        {
            if (value is null) return;

            ShowConflicts(value);
            _loaded = true;
        }
    }

    public bool IsConflictsStep => !_onChanges;

    public bool IsChangesStep => _onChanges;

    public IReadOnlyList<ToolkitConflictRow> Conflicts { get; private set; } = [];

    public bool HasConflicts => Conflicts.Count > 0;

    /// <summary>The preview came and nothing differs.</summary>
    public bool ShowNoConflicts => _loaded && Conflicts.Count == 0 && !_onChanges;

    public string ChangesText { get; private set; } = "";

    public bool ShowNoChanges => _onChanges && ChangesText.Length == 0 && _busy is null;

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
    private readonly Func<string, string> _folderName;
    private readonly ToolkitSheetMode _mode;
    private string? _busy;
    private string? _error;
    private bool _loaded;
    private bool _onChanges;

    public ToolkitMergeSheetViewModel(IToolkitActions actions, Texts texts, ToolkitSheetMode mode,
        Func<string, string> folderName) : base(texts)
    {
        _actions = actions;
        _mode = mode;
        _folderName = folderName;
    }

    /// <summary>The sheet is shown: the merge's conflicts are read (the open ones are given to a resolve).</summary>
    public void Start()
    {
        if (_mode != ToolkitSheetMode.Resolve) _ = PreviewAsync(false);
    }

    protected override void Back()
    {
        _onChanges = false;
        RaiseSteps();
    }

    protected override void Primary()
    {
        if (!_onChanges && _mode != ToolkitSheetMode.Resolve) _ = PreviewAsync(true);
        else _ = ApplyAsync();
    }

    protected override void OnTexts()
    {
        RaiseSteps();
    }

    private Dictionary<string, string> Choices()
    {
        return Conflicts.Where(conflict => conflict.Chosen is not null)
            .ToDictionary(conflict => conflict.Id, conflict => conflict.Chosen!.VariantId, StringComparer.Ordinal);
    }

    /// <summary>The merge previewed: its conflicts first, then (<paramref name="changes" />) with the choices made.</summary>
    private async Task PreviewAsync(bool changes)
    {
        Busy(T.ToolkitReading);
        try
        {
            var preview = await _actions.ToolkitPreviewAsync(MachineId, AccountId, changes ? Choices() : null);
            if (!changes || preview.Conflicts.Count > 0)
            {
                if (changes) Error = T.ToolkitConflictsChanged;
                ShowConflicts(preview.Conflicts);
                _onChanges = false;
            }
            else
            {
                ChangesText = string.Join(Environment.NewLine,
                    preview.Changes.SelectMany(folder => ToolkitWords.Changes(T, folder, _folderName)));
                _onChanges = true;
            }

            _loaded = true;
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            Busy(null);
        }
    }

    private async Task ApplyAsync()
    {
        Busy(T.ToolkitWriting);
        try
        {
            switch (_mode)
            {
                case ToolkitSheetMode.Enable:
                    var merged = await _actions.EnableToolkitAsync(Choices());
                    if (!merged.Done)
                    {
                        Error = T.ToolkitConflictsChanged;
                        ShowConflicts(merged.Conflicts);
                        _onChanges = false;
                        return;
                    }

                    break;
                case ToolkitSheetMode.Join:
                    if (await _actions.SetSharedToolkitAsync(MachineId, AccountId!, true, Choices()) is { } refused)
                    {
                        Error = refused;
                        return;
                    }

                    break;
                default:
                    await _actions.ResolveToolkitAsync(Choices());
                    break;
            }

            Close();
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            Busy(null);
        }
    }

    private void ShowConflicts(IReadOnlyList<ToolkitConflictInfo> conflicts)
    {
        Conflicts = conflicts.Select(conflict =>
        {
            var row = new ToolkitConflictRow(conflict.Id, ToolkitWords.Conflict(T, conflict, _folderName));
            row.Variants = conflict.Variants.Select(variant => new ToolkitVariantRow(conflict.Id, variant.Id,
                ToolkitWords.Variant(T, conflict, variant, _folderName), variant.Text, chosen =>
                {
                    row.Choose(chosen);
                    RaiseFrame();
                })).ToList();
            return row;
        }).ToList();
        RaiseSteps();
    }

    private void Busy(string? text)
    {
        _busy = text;
        RaiseSteps();
    }

    private void RaiseSteps()
    {
        Raise(nameof(IsConflictsStep));
        Raise(nameof(IsChangesStep));
        Raise(nameof(Conflicts));
        Raise(nameof(HasConflicts));
        Raise(nameof(ShowNoConflicts));
        Raise(nameof(ChangesText));
        Raise(nameof(ShowNoChanges));
        RaiseFrame();
    }
}
