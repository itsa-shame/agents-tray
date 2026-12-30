using System.Windows.Input;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Common.Sheets;

/// <summary>
///     A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1): a title, the path of its steps, the
///     step's page (a view of its own) and the buttons: Back on the left, the step's action and Cancel / Close on the
///     right. Esc and Cancel close it the same way: the sheet takes back what it drafted, then the window drops it.
///     A subclass says what each part shows and calls <see cref="RaiseFrame" /> when its state moves on.
/// </summary>
public abstract class SheetViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>The sheet's name in ids: the card is <c>&lt;Id&gt;-sheet</c> (docs/testing/harness/ui-ids.md).</summary>
    public abstract string Id { get; }

    public string CardId => Id + "-sheet";

    public abstract string Title { get; }

    /// <summary>The path across the top; empty for a sheet of one page.</summary>
    public virtual IReadOnlyList<SheetStep> Steps => [];

    public bool HasSteps => Steps.Count > 0;

    public virtual bool CanGoBack => false;

    /// <summary>Back shows on a sheet with steps.</summary>
    public bool ShowBack => HasSteps;

    /// <summary>The step's action ("Next", "Import", "Sync"); null hides the button.</summary>
    public virtual string? PrimaryText => null;

    public bool ShowPrimary => PrimaryText is not null;

    /// <summary>The action's id: <c>sheet-next</c>, or the id of the page button it replaces (decision 3).</summary>
    public virtual string PrimaryId => "sheet-next";

    public virtual bool CanPrimary => true;

    /// <summary>Cancel before the sheet did anything, Close after.</summary>
    public virtual string CloseText => T.Cancel;

    /// <summary>What is on its way, in words; null at rest.</summary>
    public virtual string? BusyText => null;

    public bool IsBusy => BusyText is not null;

    public ICommand BackCommand { get; }

    public ICommand PrimaryCommand { get; }

    public ICommand CloseCommand { get; }

    /// <summary>The sheet is gone: Cancel, Close, Esc, or the settings closed under it.</summary>
    public event EventHandler? Closed;

    private bool _closed;
    private Texts _texts;

    protected SheetViewModel(Texts texts)
    {
        _texts = texts;
        BackCommand = new RelayCommand(() =>
        {
            if (CanGoBack) Back();
        });
        PrimaryCommand = new RelayCommand(() =>
        {
            if (ShowPrimary && CanPrimary) Primary();
        });
        CloseCommand = new RelayCommand(Close);
    }

    /// <summary>Cancel, Close or Esc: the sheet's own clean-up, then the window drops it. Only the first call counts.</summary>
    public void Close()
    {
        if (_closed) return;

        _closed = true;
        OnClosing();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        OnTexts();
        RaiseFrame();
    }

    /// <summary>The path for steps given in order, the one at <paramref name="at" /> current, those before it done.</summary>
    protected static IReadOnlyList<SheetStep> Path(IReadOnlyList<(string Key, string Name)> steps, int at,
        ICommand? go = null)
    {
        return steps.Select((step, index) => new SheetStep(step.Key, index + 1, step.Name, index == at, index < at, go))
            .ToList();
    }

    protected virtual void Back()
    {
    }

    protected virtual void Primary()
    {
    }

    /// <summary>Before the window drops the sheet: Cancel takes back what it drafted.</summary>
    protected virtual void OnClosing()
    {
    }

    /// <summary>The language changed: what the subclass worded itself.</summary>
    protected virtual void OnTexts()
    {
    }

    /// <summary>Every part of the frame again: the title, the path, the buttons, the busy line.</summary>
    protected void RaiseFrame()
    {
        Raise(nameof(Title));
        Raise(nameof(Steps));
        Raise(nameof(HasSteps));
        Raise(nameof(ShowBack));
        Raise(nameof(CanGoBack));
        Raise(nameof(PrimaryText));
        Raise(nameof(ShowPrimary));
        Raise(nameof(PrimaryId));
        Raise(nameof(CanPrimary));
        Raise(nameof(CloseText));
        Raise(nameof(BusyText));
        Raise(nameof(IsBusy));
    }
}
