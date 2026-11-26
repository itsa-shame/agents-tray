using AgentsTray.Core.Logging;

namespace AgentsTray.App.Linux;

/// <summary>GTK's folder chooser (Gtk.FileDialog, GTK 4.10+; it goes through the desktop portal where there is one).</summary>
internal static class LinuxFolderPicker
{
    public static async Task<string?> PickAsync(Gtk.Window? parent, string initialFolder, FileLog log)
    {
        try
        {
            var dialog = Gtk.FileDialog.New();
            dialog.SetModal(true);
            if (Directory.Exists(initialFolder))
            {
                dialog.SetInitialFolder(Gio.FileHelper.NewForPath(initialFolder));
            }

            var folder = await dialog.SelectFolderAsync(parent);
            return folder?.GetPath();
        }
        catch (GLib.GException error)
        {
            // Dismissed by the user, or no chooser available.
            log.Info("folder picker: " + error.Message);
            return null;
        }
    }
}
