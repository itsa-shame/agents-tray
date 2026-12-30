using System.Collections.Immutable;
using System.Windows.Input;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     A setup's, an update's or a clean's run as a list of steps (RunStepsView): planned when it starts, each step's
///     state and output from <c>machines.progress</c> reports of its run id, its output under the list (collapsible;
///     the running step's, else the failed one's), and the way it ended: the failure worded with what to do and its raw
///     detail. The screen that owns it starts the call and gives it the outcome.
/// </summary>
public sealed class RunViewModel : ObservableObject
{
    public IReadOnlyList<RunStepRow> Rows
    {
        get => _rows;
        private set => SetList(ref _rows, value);
    }

    /// <summary>The run's call has not answered yet.</summary>
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (Set(ref _isRunning, value)) Raise(nameof(CanCancel));
        }
    }

    /// <summary>The run's id while it runs or after it ended; null before it started.</summary>
    public string? Id => _id;

    public bool HasStarted => _id is not null;

    /// <summary>Cancel was asked and the run has not ended yet.</summary>
    public bool IsCancelling
    {
        get => _isCancelling;
        private set
        {
            if (Set(ref _isCancelling, value)) Raise(nameof(CanCancel));
        }
    }

    public bool CanCancel => IsRunning && !IsCancelling;

    /// <summary>The lines of the step the output follows: the running one, else the failed one, else the last.</summary>
    public string Output
    {
        get => _output;
        private set
        {
            if (Set(ref _output, value)) Raise(nameof(HasOutput));
        }
    }

    public bool HasOutput => Output.Length > 0;

    public bool OutputShown
    {
        get => _outputShown;
        private set
        {
            if (Set(ref _outputShown, value)) Raise(nameof(OutputToggleText));
        }
    }

    public string OutputToggleText => OutputShown ? _texts.HideOutput : _texts.ShowOutput;

    /// <summary>The tooltips of the copy buttons on the output and on the failure's detail.</summary>
    public string CopyOutputTip => _texts.CopyOutput;

    public string CopyErrorTip => _texts.CopyError;

    public ICommand ToggleOutputCommand { get; }

    /// <summary>"Stopped at “Packages”:" and the reason worded; null while nothing failed.</summary>
    public string? FailureTitle
    {
        get => _failureTitle;
        private set
        {
            if (Set(ref _failureTitle, value)) Raise(nameof(HasFailure));
        }
    }

    public string FailureText
    {
        get => _failureText;
        private set => Set(ref _failureText, value);
    }

    /// <summary>The raw text behind the failure (ssh's or the step's last lines); never prose.</summary>
    public string FailureDetail
    {
        get => _failureDetail;
        private set
        {
            if (Set(ref _failureDetail, value)) Raise(nameof(HasFailureDetail));
        }
    }

    public bool HasFailure => FailureTitle is not null;

    public bool HasFailureDetail => FailureDetail.Length > 0;

    /// <summary>The reason of the failure the run ended with; null when it did not fail.</summary>
    public SetupFailureReason? FailureReason { get; private set; }

    private string? _id;
    private bool _isCancelling;
    private bool _isRunning;
    private string _failureDetail = "";
    private string _failureText = "";
    private string? _failureTitle;
    private string _output = "";
    private bool _outputShown;
    private IReadOnlyList<RunStepRow> _rows = [];
    private ImmutableList<RunStep> _steps = [];
    private Texts _texts;

    public RunViewModel(Texts texts)
    {
        _texts = texts;
        ToggleOutputCommand = new RelayCommand(() => OutputShown = !OutputShown);
    }

    /// <summary>A new run starts: its id (its reports carry it) and the steps it will report.</summary>
    public void Start(string id, ImmutableList<RunStep> planned)
    {
        _id = id;
        _steps = planned;
        IsRunning = true;
        IsCancelling = false;
        FailureReason = null;
        ShowFailure(null);
        Show();
        Raise(nameof(HasStarted));
    }

    /// <summary>A report of some run: this run's are applied, others' ignored.</summary>
    public void Apply(MachineProgress progress)
    {
        if (progress.Run != _id) return;

        _steps = RunSteps.Apply(_steps, progress);
        Show();
    }

    public void Cancelling()
    {
        if (IsRunning) IsCancelling = true;
    }

    /// <summary>The cancel did not reach the run (it ended meanwhile, or the backend could not be asked).</summary>
    public void CancelRefused()
    {
        IsCancelling = false;
    }

    /// <summary>The run's call answered: it ended well, or why it failed (also a failure the backend threw).</summary>
    public void End(SetupFailure? failure)
    {
        IsRunning = false;
        IsCancelling = false;
        FailureReason = failure?.Reason;
        ShowFailure(failure);
        Show();
    }

    /// <summary>Forgets the run (a new one is about to start, or the screen goes back).</summary>
    public void Reset()
    {
        _id = null;
        _steps = [];
        IsRunning = false;
        IsCancelling = false;
        FailureReason = null;
        ShowFailure(null);
        Show();
        Raise(nameof(HasStarted));
    }

    public void ShowTexts(Texts texts)
    {
        _texts = texts;
        Raise(nameof(OutputToggleText));
        Raise(nameof(CopyOutputTip));
        Raise(nameof(CopyErrorTip));
        Show();
    }

    private void ShowFailure(SetupFailure? failure)
    {
        if (failure is null)
        {
            FailureTitle = null;
            FailureText = "";
            FailureDetail = "";
            return;
        }

        var step = failure.Step is { } failed
            ? _steps.FirstOrDefault(s => s.Step == failed && s.State == StepState.Failed) ?? new RunStep(failed, null)
            : RunSteps.Failed(_steps);
        FailureTitle = step is null
            ? _texts.FailureText(failure.Reason)
            : Texts.Fill(_texts.RunStopped, _texts.StepName(step.Step, step.Agent));
        FailureText = step is null ? "" : _texts.FailureText(failure.Reason);
        FailureDetail = failure.Detail.Trim();
    }

    private void Show()
    {
        var current = IsRunning ? RunSteps.Current(_steps) : null;
        Rows = _steps.Select(step => new RunStepRow(RunStepRow.KeyOf(step), _texts.StepName(step.Step, step.Agent),
                step.State, Note(step.State), ReferenceEquals(step, current)))
            .ToList();
        var shown = RunSteps.Failed(_steps) ?? current ?? _steps.LastOrDefault(step => step.Output.Count > 0);
        Output = shown is null ? "" : string.Join("\n", shown.Output);
    }

    private string Note(StepState? state)
    {
        return state switch
        {
            StepState.Skipped => _texts.StepSkipped,
            StepState.Unavailable => _texts.StepUnavailable,
            _ => ""
        };
    }
}
