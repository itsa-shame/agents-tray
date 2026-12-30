using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     A folder's own patterns in a sheet (docs/settings-sheets/PLAN.md): the patterns one a line with how they read,
///     git's rules beside them for a repository, Save patterns and its refusal. The patterns are the folder details'
///     own; Cancel drops what was typed, and a saved change closes the sheet.
/// </summary>
public sealed class PatternsSheetViewModel : SheetViewModel
{
    public FolderDetailsViewModel Details { get; }

    public override string Id => "patterns";

    public override string Title => Texts.Fill(T.PatternsSheetTitle, _folder);

    public override string? PrimaryText => T.SaveIgnores;

    public override string PrimaryId => "folder-save-patterns";

    public override bool CanPrimary => !_saving && Details.IgnoresChanged;

    private readonly string _folder;
    private bool _saved;
    private bool _saving;

    /// <param name="folder">The folder on this computer whose copy the patterns shape.</param>
    public PatternsSheetViewModel(FolderDetailsViewModel details, Texts texts, string folder) : base(texts)
    {
        Details = details;
        _folder = folder;
        details.PropertyChanged += OnDetailsChanged;
    }

    protected override void Primary()
    {
        _ = SaveAsync();
    }

    protected override void OnClosing()
    {
        Details.PropertyChanged -= OnDetailsChanged;
        if (!_saved) Details.ResetIgnores();
    }

    private async Task SaveAsync()
    {
        _saving = true;
        RaiseFrame();
        try
        {
            _saved = await Details.SaveIgnoresAsync();
        }
        finally
        {
            _saving = false;
            RaiseFrame();
        }

        if (_saved) Close();
    }

    private void OnDetailsChanged(object? sender, PropertyChangedEventArgs e)
    {
        RaiseFrame();
    }
}
