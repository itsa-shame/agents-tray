using System.Runtime.CompilerServices;
using System.Windows.Input;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     Cleaning a server (decision 21): what goes, the three kinds of data with check boxes ticked by default and what
///     unticking keeps, the button that names the server, then the run's steps and how it ended (the packages kept
///     because something else needs them). A stored server is cleaned through its helper with the key; Add machine
///     cleans a server part that is there already through its setup session, then goes on with the setup.
/// </summary>
public sealed class CleanMachineViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public string Title => Texts.Fill(_texts.CleanTitle, _name);

    public string Intro => Texts.Fill(_texts.CleanIntro, _name);

    public string ButtonText => Texts.Fill(_texts.CleanButton, _name);

    public bool SignIns
    {
        get => _signIns;
        private set => SetChoice(ref _signIns, value);
    }

    public bool Transcripts
    {
        get => _transcripts;
        private set => SetChoice(ref _transcripts, value);
    }

    public bool Projects
    {
        get => _projects;
        private set => SetChoice(ref _projects, value);
    }

    /// <summary>All three ticked: the agents' account goes too.</summary>
    public bool RemovesAccount => SignIns && Transcripts && Projects;

    public bool KeepsSome => !RemovesAccount;

    /// <summary>The choices show until the clean starts.</summary>
    public bool IsChoosing => !Run.HasStarted;

    public RunViewModel Run { get; }

    /// <summary>"build box is clean…" and the kept packages; empty until it ended well.</summary>
    public string ResultText
    {
        get => _resultText;
        private set
        {
            if (Set(ref _resultText, value)) Raise(nameof(HasResult));
        }
    }

    public string KeptText
    {
        get => _keptText;
        private set
        {
            if (Set(ref _keptText, value)) Raise(nameof(HasKept));
        }
    }

    public bool HasResult => ResultText.Length > 0;

    public bool HasKept => KeptText.Length > 0;

    public bool Succeeded { get; private set; }

    public ICommand ToggleSignInsCommand { get; }
    public ICommand ToggleTranscriptsCommand { get; }
    public ICommand ToggleProjectsCommand { get; }
    public ICommand CleanCommand { get; }
    public ICommand CancelRunCommand { get; }

    /// <summary>The clean ended well (the shell closes the window, Add machine goes on).</summary>
    public event EventHandler? Cleaned;

    private readonly IMachinesActions _actions;
    private readonly string? _machineId;
    private readonly string _name;
    private readonly string? _session;
    private string _keptText = "";
    private bool _projects = true;
    private string _resultText = "";
    private bool _signIns = true;
    private Texts _texts;
    private bool _transcripts = true;

    /// <param name="machineId">A stored server, cleaned through its helper with the key.</param>
    /// <param name="session">A setup session (Add machine), cleaned through its login.</param>
    public CleanMachineViewModel(IMachinesActions actions, Texts texts, string name, string? machineId,
        string? session)
    {
        _actions = actions;
        _texts = texts;
        _name = name;
        _machineId = machineId;
        _session = session;
        Run = new RunViewModel(texts);
        ToggleSignInsCommand = new RelayCommand(() => SignIns = !SignIns);
        ToggleTranscriptsCommand = new RelayCommand(() => Transcripts = !Transcripts);
        ToggleProjectsCommand = new RelayCommand(() => Projects = !Projects);
        CleanCommand = new RelayCommand(() => _ = CleanAsync());
        CancelRunCommand = new RelayCommand(() => _ = CancelAsync());
        actions.Progress += Run.Apply;
    }

    /// <summary>The screen closed: its run's reports are not followed any more (the run itself goes on).</summary>
    public void Detach()
    {
        _actions.Progress -= Run.Apply;
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        Run.ShowTexts(texts);
        Raise(nameof(Title));
        Raise(nameof(Intro));
        Raise(nameof(ButtonText));
    }

    private async Task CleanAsync()
    {
        if (Run.IsRunning) return;

        var run = "clean-" + Guid.NewGuid().ToString("N");
        Run.Start(run, RunSteps.Clean());
        Raise(nameof(IsChoosing));
        ResultText = "";
        KeptText = "";
        MachineRunOutcome outcome;
        try
        {
            outcome = await _actions.CleanAsync(run, _machineId, _session,
                new CleanData(SignIns, Transcripts, Projects));
        }
        catch (BackendException error)
        {
            outcome = MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Failed, error.Message));
        }

        Run.End(outcome.Failure);
        Succeeded = outcome.Succeeded;
        if (!outcome.Succeeded) return;

        ResultText = _session is null ? Texts.Fill(_texts.CleanDone, _name) : _texts.CleanDoneContinue;
        KeptText = outcome.KeptPackages.Count > 0
            ? Texts.Fill(_texts.CleanKeptPackages, string.Join(", ", outcome.KeptPackages))
            : "";
        Cleaned?.Invoke(this, EventArgs.Empty);
    }

    private async Task CancelAsync()
    {
        if (!Run.CanCancel || Run.Id is not { } run) return;

        Run.Cancelling();
        if (!await _actions.CancelAsync(run)) Run.CancelRefused();
    }

    private void SetChoice(ref bool field, bool value, [CallerMemberName] string? name = null)
    {
        if (!Set(ref field, value, name)) return;

        Raise(nameof(RemovesAccount));
        Raise(nameof(KeepsSome));
    }
}
