using System.Windows.Input;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Mvvm;
using AgentsTray.WinUI.Components.Folders.Helpers;
using AgentsTray.WinUI.Components.Folders.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Folders.ViewModels;

/// <summary>
///     The selected mapping under Settings › Machines' folders: its state and progress, the line endings and the last
///     history sync; its conflicts and diverged branches with "keep this computer's" / "keep the server's"; its problems
///     worded with their raw detail; its own patterns, editable and saved with <c>folders.setIgnores</c>, and git's rules
///     shown; Sync now. Rebuilt from each <c>folders.changed</c>; what is being typed is kept until it is saved.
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

    public string Facts
    {
        get => _facts;
        private set => Set(ref _facts, value);
    }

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

    public ICommand SaveIgnoresCommand { get; }
    public ICommand ExchangeCommand { get; }
    public ICommand UnmapCommand { get; }
    public ICommand OpenLocalCommand { get; }

    private readonly IFoldersActions _actions;
    private readonly ICommand _keepLocal;
    private readonly ICommand _keepServer;
    private IReadOnlyList<ConflictRow> _conflicts = [];
    private string _facts = "";
    private FolderState? _folder;
    private string _ignores = "";
    private string? _ignoresError;
    private double? _percent;
    private IReadOnlyList<ProblemRow> _problems = [];
    private FolderStatus _status = new("", StateLevel.Normal);
    private Texts _texts;

    public FolderDetailsViewModel(IFoldersActions actions, Texts texts)
    {
        _actions = actions;
        _texts = texts;
        _keepLocal = new RelayCommand<string>(key => _ = ResolveAsync(key, FolderKeep.Local));
        _keepServer = new RelayCommand<string>(key => _ = ResolveAsync(key, FolderKeep.Server));
        SaveIgnoresCommand = new RelayCommand(() => _ = SaveIgnoresAsync());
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
    public void Show(FolderState? folder, Texts texts, DateTimeOffset now)
    {
        var typed = Folder is { } shown && folder is not null && shown.IsOf(folder.MachineId, folder.LocalFolder) &&
                    IgnoresChanged;
        T = texts;
        Folder = folder;
        if (folder is null)
        {
            Conflicts = [];
            Problems = [];
            Facts = "";
            Percent = null;
            return;
        }

        Status = FolderStates.Status(folder, texts);
        Percent = FolderStates.IsBeforeFirstPassEnd(folder) ? FolderStates.Percent(folder.Progress) : null;
        Facts = FactsOf(folder, texts, now);
        Conflicts = [.. folder.Conflicts.Select(ConflictOf), .. folder.Problems.Where(IsDiverged).Select(DivergedOf)];
        Problems = folder.Problems.Where(problem => !IsDiverged(problem))
            .Select(problem => new ProblemRow(problem.Kind.ToString(), texts.FolderProblemText(problem),
                problem.Detail.Trim()))
            .ToList();
        if (!typed) _ignores = IgnoreLines.Text(folder.Ignores);
        Raise(nameof(Ignores));
        Raise(nameof(IgnoresChanged));
        Raise(nameof(GitRulesText));
    }

    private static bool IsDiverged(FolderProblem problem)
    {
        return problem.Kind == FolderProblemKind.Diverged && problem.Ref is not null;
    }

    /// <summary>"Line endings: …" and "history synced 2m ago", one a line.</summary>
    private static string FactsOf(FolderState folder, Texts texts, DateTimeOffset now)
    {
        var facts = new List<string> { folder.ServerFolder };
        if (folder.LineEndings == LineEndingChoice.Lf) facts.Add(texts.LineEndingsLf);
        if (folder.LineEndings == LineEndingChoice.Crlf) facts.Add(texts.LineEndingsCrlf);
        if (FolderStates.ExchangedText(folder, texts, now) is { } exchanged) facts.Add(exchanged);
        return string.Join("\n", facts);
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

    private async Task SaveIgnoresAsync()
    {
        if (Folder is not { } folder) return;

        var patterns = IgnoreLines.Patterns(Ignores);
        if (IgnoreLines.FirstInvalid(patterns) is { } invalid)
        {
            IgnoresError = Texts.Fill(_texts.IgnoreInvalid, invalid);
            return;
        }

        IgnoresError = await _actions.SetIgnoresAsync(folder, patterns);
    }
}
