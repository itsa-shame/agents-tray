using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.Settings.Keys;

public sealed class DatabaseKeysTests : IDisposable
{
    private readonly TempDir _temp = new();
    private readonly PlayedStore _store = new();

    private AppPaths Paths => new(_temp.Path);

    public void Dispose()
    {
        _temp.Dispose();
    }

    [Theory]
    [InlineData(HostOs.MacOS)]
    [InlineData(HostOs.Linux)]
    public void The_key_is_made_once_kept_in_the_system_s_store_and_never_on_a_command_line(HostOs os)
    {
        var key = DatabaseKeys.For(Paths, os, _store, true);

        Assert.Null(key.Existing());
        var made = key.GetOrCreate();

        Assert.Equal(64, made.Length);
        Assert.Equal(made, DatabaseKeys.For(Paths, os, _store, true).GetOrCreate());
        Assert.False(File.Exists(Paths.DatabaseKeyFile));
        Assert.DoesNotContain(_store.CommandLines, line => line.Contains(made, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(HostOs.MacOS)]
    [InlineData(HostOs.Linux)]
    public void A_store_that_takes_no_key_leaves_it_to_a_file_which_then_goes_first(HostOs os)
    {
        _store.Refuses = true;
        var made = DatabaseKeys.For(Paths, os, _store, true).GetOrCreate();
        _store.Refuses = false;
        _store.Kept = new string('A', 64);

        Assert.True(File.Exists(Paths.DatabaseKeyFile));
        Assert.Equal(made, DatabaseKeys.For(Paths, os, _store, true).Existing());
    }

    [Fact]
    public void Another_folder_than_the_user_s_never_reaches_the_user_s_store()
    {
        DatabaseKeys.For(Paths, HostOs.Linux, _store, false).GetOrCreate();

        Assert.Empty(_store.CommandLines);
    }

    [Fact]
    public void On_windows_the_file_does_not_show_the_key_and_a_foreign_one_gives_none()
    {
        if (!OperatingSystem.IsWindows()) return;

        var key = new DpapiDatabaseKey(Paths.DatabaseKeyFile);
        var made = key.GetOrCreate();

        Assert.Equal(made, new DpapiDatabaseKey(Paths.DatabaseKeyFile).Existing());
        Assert.DoesNotContain(made, File.ReadAllText(Paths.DatabaseKeyFile), StringComparison.Ordinal);
        File.WriteAllText(Paths.DatabaseKeyFile, Convert.ToBase64String(new byte[200]));
        Assert.Null(key.Existing());
    }

    [Fact]
    public void A_key_file_other_users_may_read_gives_none()
    {
        if (OperatingSystem.IsWindows()) return;

        var key = new FileDatabaseKey(Paths.DatabaseKeyFile);
        key.GetOrCreate();
        File.SetUnixFileMode(Paths.DatabaseKeyFile, UnixFileMode.UserRead | UnixFileMode.OtherRead);

        Assert.Null(key.Existing());
    }

    /// <summary>The system's key store behind its tool.</summary>
    private sealed class PlayedStore : ICommandRunner
    {
        public string? Kept { get; set; }

        public bool Refuses { get; set; }

        public List<string> CommandLines { get; } = [];

        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            CommandLines.Add(spec.FileName + " " + string.Join(' ', spec.Arguments));
            if (Refuses) return new CommandResult(1, "", "locked");
            if (input is null) return Kept is null ? new CommandResult(44, "", "") : new CommandResult(0, Kept + "\n", "");

            Kept = input.Trim().Split(' ')[^1];
            return new CommandResult(0, "", "");
        }
    }
}
