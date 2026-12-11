using System.Windows.Input;
using AgentsTray.Domain.Folders;
using AgentsTray.WinUI.Components.Folders.Helpers;
using AgentsTray.WinUI.Components.Folders.ViewModels;

namespace AgentsTray.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The selected server's folders: a table of its mappings (the folder here, its copy there, the state in a few
///     words), "+" to copy another folder there (a folder picker, then the review), and the selected mapping's details
///     (<see cref="FolderDetailsViewModel" />). A card's conflict mark opens the page on its mapping
///     (<see cref="ShowFolder" />).
/// </summary>
public sealed partial class MachinesViewModel
{
    public IReadOnlyList<FolderRow> FolderRows
    {
        get => _folderRows;
        private set
        {
            if (SetList(ref _folderRows, value)) Raise(nameof(HasNoFolders));
        }
    }

    public bool HasNoFolders => FolderRows.Count == 0;

    public FolderDetailsViewModel FolderDetails { get; }

    public ICommand AddFolderCommand { get; }

    private readonly IFoldersActions _folders;
    private readonly ICommand _selectFolder;
    private IReadOnlyList<FolderRow> _folderRows = [];
    private IReadOnlyList<FolderState> _mappings = [];
    private string? _selectedFolder;

    /// <summary>The mappings as <c>folders.list</c> / <c>folders.changed</c> gave them.</summary>
    public void ShowFolders(IReadOnlyList<FolderState> folders)
    {
        _mappings = folders;
        ShowFolderRows();
    }

    /// <summary>The page shows a server's mapping (a conflict mark on the card was clicked).</summary>
    public void ShowFolder(string machineId, string localFolder)
    {
        Select(machineId);
        _selectedFolder = localFolder;
        ShowFolderRows();
    }

    private void SelectFolder(string localFolder)
    {
        _selectedFolder = localFolder;
        ShowFolderRows();
    }

    private void ShowFolderRows()
    {
        var machine = Selected;
        var mine = _mappings.Where(folder => folder.MachineId == machine.Id).ToList();
        var selected = mine.FirstOrDefault(folder => folder.LocalFolder == _selectedFolder) ?? mine.FirstOrDefault();
        FolderRows = mine.Select(folder =>
            {
                var status = FolderStates.Status(folder, T);
                return new FolderRow(folder.LocalFolder, folder.ServerFolder, status.Text, status.Level,
                    ReferenceEquals(folder, selected), _selectFolder);
            })
            .ToList();
        FolderDetails.Show(selected, T, DateTimeOffset.UtcNow);
    }
}
