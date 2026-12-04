using GLib;
using Gio;
using Gtk;
using Microsoft.Extensions.Logging;

using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Shell;

/// <summary>GTK's folder chooser (Gtk.FileDialog, GTK 4.10+; it goes through the desktop portal where there is one).</summary>
internal static class LinuxFolderPicker
{
    public static async Task<string?> PickAsync(Window? parent, string initialFolder, ILogger logger)
    {
        try
        {
            var dialog = FileDialog.New();
            dialog.SetModal(true);
            if (Directory.Exists(initialFolder)) dialog.SetInitialFolder(FileHelper.NewForPath(initialFolder));

            var folder = await dialog.SelectFolderAsync(parent);
            return folder?.GetPath();
        }
        catch (GException error)
        {
            // Dismissed by the user, or no chooser available.
            logger.LogInformation("folder picker: {Error}", error.Message);
            return null;
        }
    }
}