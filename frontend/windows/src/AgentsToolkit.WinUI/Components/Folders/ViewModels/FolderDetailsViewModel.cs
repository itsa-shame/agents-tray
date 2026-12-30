using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Components.Folders.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     The selected mapping on Settings › Machines › Folder sync: its state and progress; its facts (the copy's path,
///     when the files were last synchronized and from which side, when the git history last moved and from which side,
///     the line endings); its conflicts and diverged branches with "keep this computer's" / "keep the server's"; its
///     problems worded with their raw detail; its own patterns, editable and saved with <c>folders.setIgnores</c>, and
///     git's rules shown; Sync now. Rebuilt from each <c>folders.changed</c>; what is being typed is kept until it is
///     saved.
/// </summary>
public sealed class FolderDetailsViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public FolderState? Folder
    {
        get => _folder;
        private set
        {
            if (!Set(ref _folder, value)) return;

            Raise(nameof(HasFolder));
            Raise(nameof(GitRulesText));
            Raise(nameof(HasGitRules));
        }
    }

    public bool HasFolder => Folder is not null;

    public FolderStatus Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>A pass's or a download's progress as a bar, 0 to 100; null without a known total.</summary>
    public double? Percent
    {
        get => _percent;
        private set
        {
            if (Set(ref _percent, value)) Raise(nameof(HasPercent));
        }
    }

    public bool HasPercent => Percent is not null;

    /// <summary>The copy's folder on the server.</summary>
    public string ServerFolder
    {
        get => _serverFolder;
        private set => Set(ref _serverFolder, value);
    }

    /// <summary>When the files were last synchronized, and from which side the changes came.</summary>
    public string FilesText
    {
        get => _filesText;
        private set => Set(ref _filesText, value);
    }

    /// <summary>When branches and tags last moved and from which side, and when the history was last checked.</summary>
    public string HistoryText
    {
        get => _historyText;
        private set => Set(ref _historyText, value);
    }

    /// <summary>What the review did about the line endings; empty when it did nothing.</summary>
    public string LineEndingsText
    {
        get => _lineEndingsText;
        private set
        {
            if (Set(ref _lineEndingsText, value)) Raise(nameof(HasLineEndings));
        }
    }

    public bool HasLineEndings => LineEndingsText.Length > 0;

    public IReadOnlyList<ConflictRow> Conflicts
    {
        get => _conflicts;
        private set
        {
            if (SetList(ref _conflicts, value)) Raise(nameof(HasConflicts));
        }
    }

    public bool HasConflicts => Conflicts.Count > 0;

    public IReadOnlyList<ProblemRow> Problems
    {
        get => _problems;
        private set
        {
            if (SetList(ref _problems, value)) Raise(nameof(HasProblems));
        }
    }

    public bool HasProblems => Problems.Count > 0;

    /// <summary>The own patterns as typed, one a line.</summary>
    public string Ignores
    {
        get => _ignores;
        set
        {
            if (!Set(ref _ignores, value ?? "")) return;

            IgnoresError = null;
            Raise(nameof(IgnoresChanged));
        }
    }

    /// <summary>What is typed differs from the saved patterns: Save is enabled.</summary>
    public bool IgnoresChanged => Folder is { } folder &&
                                  !IgnoreLines.Patterns(Ignores).SequenceEqual(folder.Ignores);

    public string? IgnoresError
    {
        get => _ignoresError;
        private set
        {
            if (Set(ref _ignoresError, value)) Raise(nameof(HasIgnoresError));
        }
    }

    public bool HasIgnoresError => IgnoresError is not null;

    public string GitRulesText => Folder is { GitIgnores.Count: > 0 } folder
        ? string.Join("\n", folder.GitIgnores)
        : _texts.GitRulesNone;

    public bool HasGitRules => Folder?.Repository == true;

    /// <summary>"Own patterns: 3" on the page; the patterns themselves are in their sheet.</summary>
    public string IgnoresSummary => Texts.Fill(_texts.IgnoresCount, Folder?.Ignores.Count ?? 0);

    /// <summary>"Own patterns…": the patterns' sheet.</summary>
    public ICommand OpenPatternsCommand { get; }
    public ICommand ExchangeCommand { get; }
    public ICommand UnmapCommand { get; }
    public ICommand OpenLocalCommand { get; }

    private readonly IFoldersActions _actions;
    private readonly Action<SheetViewModel> _openSheet;
    private readonly ICommand _keepLocal;
    private readonly ICommand _keepServer;
    private IReadOnlyList<ConflictRow> _conflicts = [];
    private string _filesText = "";
    private FolderState? _folder;
    private string _historyText = "";
    private string _ignores = "";
    private string? _ignoresError;
    private string _lineEndingsText = "";
    private double? _percent;
    private IReadOnlyList<ProblemRow> _problems = [];
    private string _serverFolder = "";
    private FolderStatus _status = new("", StateLevel.Normal);
    private Texts _texts;

    /// <param name="openSheet">Opens a sheet over the settings window.</param>
    public FolderDetailsViewModel(IFoldersActions actions, Texts texts, Action<SheetViewModel> openSheet)
    {
        _actions = actions;
        _openSheet = openSheet;
        _texts = texts;
        _keepLocal = new RelayCommand<string>(key => _ = ResolveAsync(key, FolderKeep.Local));
        _keepServer = new RelayCommand<string>(key => _ = ResolveAsync(key, FolderKeep.Server));
        OpenPatternsCommand = new RelayCommand(() =>
        {
            if (Folder is { } shown) _openSheet(new PatternsSheetViewModel(this, _texts, shown.LocalFolder));
        });
        ExchangeCommand = new RelayCommand(() =>
        {
            if (Folder is { } folder) _ = _actions.ExchangeAsync(folder);
        });
        UnmapCommand = new RelayCommand(() =>
        {
            if (Folder is { } folder) _ = _actions.UnmapAsync(folder);
        });
        OpenLocalCommand = new RelayCommand(() =>
        {
            if (Folder is { } folder) _actions.OpenFolder(folder.LocalFolder);
        });
    }

    /// <summary>The mapping as last told (null: none selected); typed patterns stay while they differ from the saved ones.</summary>
    public void Show(FolderState? folder, Texts texts, DateTimeOffset now, TimeZoneInfo zone)
    {
        var typed = Folder is { } shown && folder is not null && shown.IsOf(folder.MachineId, folder.LocalFolder) &&
                    IgnoresChanged;
        T = texts;
        Folder = folder;
        if (folder is null)
        {
            Conflicts = [];
            Problems = [];
            ServerFolder = "";
            FilesText = "";
            HistoryText = "";
            LineEndingsText = "";
            Percent = null;
            return;
        }

        Status = FolderStates.Status(folder, texts);
        Percent = FolderStates.IsBeforeFirstPassEnd(folder) ? FolderStates.Percent(folder.Progress) : null;
        ServerFolder = folder.ServerFolder;
        FilesText = FolderTimes.Files(folder, texts, now, zone);
        HistoryText = FolderTimes.History(folder, texts, now, zone);
        LineEndingsText = folder.LineEndings switch
        {
            LineEndingChoice.Lf => texts.LineEndingsLf,
            LineEndingChoice.Crlf => texts.LineEndingsCrlf,
            _ => ""
        };
        Conflicts = [.. folder.Conflicts.Select(ConflictOf), .. folder.Problems.Where(IsDiverged).Select(DivergedOf)];
        Problems = folder.Problems.Where(problem => !IsDiverged(problem))
            .Select(problem => new ProblemRow(problem.Kind.ToString(), texts.FolderProblemText(problem),
                problem.Detail.Trim()))
            .ToList();
        if (!typed) _ignores = IgnoreLines.Text(folder.Ignores);
        Raise(nameof(Ignores));
        Raise(nameof(IgnoresChanged));
        Raise(nameof(IgnoresSummary));
        Raise(nameof(GitRulesText));
    }

    /// <summary>Cancel in the patterns' sheet: what was typed goes, the saved patterns show again.</summary>
    public void ResetIgnores()
    {
        Ignores = Folder is { } folder ? IgnoreLines.Text(folder.Ignores) : "";
        IgnoresError = null;
    }

    /// <summary>The sheet's Save: the typed patterns checked, then saved; false with the reason in <see cref="IgnoresError" />.</summary>
    public async Task<bool> SaveIgnoresAsync()
    {
        if (Folder is not { } folder) return false;

        var patterns = IgnoreLines.Patterns(Ignores);
        if (IgnoreLines.FirstInvalid(patterns) is { } invalid)
        {
            IgnoresError = Texts.Fill(_texts.IgnoreInvalid, invalid);
            return false;
        }

        IgnoresError = await _actions.SetIgnoresAsync(folder, patterns);
        return IgnoresError is null;
    }

    private static bool IsDiverged(FolderProblem problem)
    {
        return problem.Kind == FolderProblemKind.Diverged && problem.Ref is not null;
    }

    private ConflictRow ConflictOf(FolderConflict conflict)
    {
        return new ConflictRow(conflict.Path, conflict.Path, _texts.ConflictText(conflict.Kind), _texts.KeepLocal,
            _texts.KeepServer, _keepLocal, _keepServer);
    }

    private ConflictRow DivergedOf(FolderProblem problem)
    {
        var name = Texts.RefName(problem.Ref);
        var serverCopy = $"refs/agents-tray/{Folder?.MachineId}/heads/{name}";
        return new ConflictRow(ConflictRow.RefPrefix + problem.Ref, name,
            Texts.Fill(_texts.DivergedText, name, serverCopy), _texts.KeepLocal, _texts.KeepServer, _keepLocal,
            _keepServer);
    }

    private async Task ResolveAsync(string key, FolderKeep keep)
    {
        if (Folder is not { } folder) return;

        var resolution = key.StartsWith(ConflictRow.RefPrefix, StringComparison.Ordinal)
            ? new FolderResolution(keep) { Ref = key[ConflictRow.RefPrefix.Length..] }
            : new FolderResolution(keep) { Path = key };
        await _actions.ResolveAsync(folder, resolution);
    }

}
