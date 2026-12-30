using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     The review before a folder's first copy to a server (decisions 18 and 19; <c>folders.map</c> without answers): what
///     the folder is (a repository: history by git; else plain files), git's rules and the paths git ignores now (not
///     copied, shown), the own patterns (editable; the default list for a folder without git), and for a CRLF tree the
///     line-ending question with LF recommended (refused while there are uncommitted changes). Confirm gives the answers;
///     the shell maps the folder with them and, for a launch, launches again.
/// </summary>
public sealed class FolderReviewViewModel : ObservableObject
{
    public string Title => Texts.Fill(_texts.ReviewTitle, _machineName);

    public string Intro => Texts.Fill(_texts.ReviewIntro, Review.LocalFolder, _machineName);

    public string KindText => Review.Repository ? _texts.ReviewRepository : _texts.ReviewPlainFolder;

    public FolderReview Review { get; }

    /// <summary>Git's rules as the synchronization's patterns, one a line; "none" without them.</summary>
    public string GitRulesText => Review.GitIgnores.Count > 0 ? string.Join("\n", Review.GitIgnores) : _texts.GitRulesNone;

    public bool HasGitRules => Review.Repository;

    public string IgnoredNowText => string.Join("\n", Review.IgnoredNow) +
                                    (Review.IgnoredNow.Count >= FolderReview.MaxIgnoredNow
                                        ? "\n" + Texts.Fill(_texts.ReviewIgnoredMore, FolderReview.MaxIgnoredNow)
                                        : "");

    public bool HasIgnoredNow => Review.IgnoredNow.Count > 0;

    /// <summary>The own patterns as typed, one a line.</summary>
    public string OwnPatterns
    {
        get => _ownPatterns;
        set
        {
            if (Set(ref _ownPatterns, value ?? "")) Error = null;
        }
    }

    public bool HasCrlf => Review.Crlf is not null;

    public string CrlfText => Review.Crlf is { } crlf ? Texts.Fill(_texts.ReviewCrlfText, crlf.Files) : "";

    /// <summary>LF, the recommendation, unless uncommitted changes refuse it; then CRLF.</summary>
    public LineEndingChoice LineEndings
    {
        get => _lineEndings;
        private set
        {
            if (!Set(ref _lineEndings, value)) return;

            Raise(nameof(SwitchToLf));
            Raise(nameof(KeepCrlf));
        }
    }

    public bool SwitchToLf => LineEndings == LineEndingChoice.Lf;

    public bool KeepCrlf => LineEndings == LineEndingChoice.Crlf;

    /// <summary>The tree has uncommitted changes: LF cannot be chosen until they are committed.</summary>
    public bool LfBlocked => Review.Crlf is { Uncommitted: true };

    public bool LfAllowed => !LfBlocked;

    /// <summary>"Copy and start" for a launch, "Copy" from the settings.</summary>
    public string ConfirmText => _forLaunch ? _texts.ReviewConfirmLaunch : _texts.ReviewConfirmMap;

    public bool ForLaunch => _forLaunch;

    public string? Error
    {
        get => _error;
        set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public bool IsBusy
    {
        get => _isBusy;
        set => Set(ref _isBusy, value);
    }

    public Texts T => _texts;

    public ICommand ChooseLfCommand { get; }
    public ICommand ChooseCrlfCommand { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }

    /// <summary>The answers were confirmed (checked here first); the shell maps the folder with them.</summary>
    public event EventHandler<FolderAnswers>? Confirmed;

    /// <summary>Cancel or the window's close: nothing is mapped.</summary>
    public event EventHandler? Cancelled;

    private readonly bool _forLaunch;
    private readonly string _machineName;
    private string? _error;
    private bool _isBusy;
    private LineEndingChoice _lineEndings;
    private string _ownPatterns;
    private readonly Texts _texts;

    public FolderReviewViewModel(FolderReview review, string machineName, bool forLaunch, Texts texts)
    {
        Review = review;
        _machineName = machineName;
        _forLaunch = forLaunch;
        _texts = texts;
        _ownPatterns = IgnoreLines.Text(review.Ignores);
        _lineEndings = review.Crlf is null ? LineEndingChoice.None
            : review.Crlf.Uncommitted ? LineEndingChoice.Crlf
            : LineEndingChoice.Lf;
        ChooseLfCommand = new RelayCommand(() =>
        {
            if (LfAllowed) LineEndings = LineEndingChoice.Lf;
        });
        ChooseCrlfCommand = new RelayCommand(() => LineEndings = LineEndingChoice.Crlf);
        ConfirmCommand = new RelayCommand(Confirm);
        CancelCommand = new RelayCommand(() => Cancelled?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>The answers as the review shows them now; null (and the error shown) when a pattern does not read.</summary>
    public FolderAnswers? Answers()
    {
        var patterns = IgnoreLines.Patterns(OwnPatterns);
        if (IgnoreLines.FirstInvalid(patterns) is { } invalid)
        {
            Error = Texts.Fill(_texts.IgnoreInvalid, invalid);
            return null;
        }

        return new FolderAnswers(patterns, HasCrlf ? LineEndings : LineEndingChoice.None);
    }

    private void Confirm()
    {
        if (IsBusy || Answers() is not { } answers) return;

        Confirmed?.Invoke(this, answers);
    }
}
