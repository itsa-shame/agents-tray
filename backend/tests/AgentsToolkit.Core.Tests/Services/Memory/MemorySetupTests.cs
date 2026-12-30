using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Tests.Services.Memory;

/// <summary>The store's data folder made by its own <c>init</c> once, then its configuration kept as the tray needs it.</summary>
public sealed class MemorySetupTests
{
    [Fact]
    public void Cleaning_takes_the_index_the_pages_and_the_raw_data_and_leaves_the_rest()
    {
        using var temp = new TempDir();
        var files = new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
        string Data(params string[] parts) => Path.Combine([files.DataDir, .. parts]);
        foreach (var file in (string[])
                 [
                     Data("db", "index.sqlite"), Data("wiki", "default", "site", "facts", "ports.md"),
                     Data("wiki", ".git", "objects", "aa", "bb"), Data("raw", "a.json"), Data("auth-tokens", "default"),
                     files.ConfigFile
                 ])
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "x");
        }

        File.SetAttributes(Data("wiki", ".git", "objects", "aa", "bb"), FileAttributes.ReadOnly);

        MemoryDataWipe.Run(files);
        // Emptied already: nothing to do.
        MemoryDataWipe.Run(files);

        foreach (var folder in (string[])["db", "wiki", "raw"]) Assert.Empty(Directory.GetFileSystemEntries(Data(folder)));
        Assert.True(File.Exists(files.ConfigFile));
        Assert.True(File.Exists(Data("auth-tokens", "default")));
    }

    [Fact]
    public void The_server_gets_a_recovery_secret_of_its_own_at_every_start_and_the_store_s_other_commands_none()
    {
        using var temp = new TempDir();
        var files = new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);

        var first = MemoryVariables.ForServer(files);
        var second = MemoryVariables.ForServer(files);

        Assert.Equal(64, first[MemoryVariables.RecoveryToken]!.Length);
        Assert.NotEqual(first[MemoryVariables.RecoveryToken], second[MemoryVariables.RecoveryToken]);
        Assert.Equal(files.DataDir, first[MemoryVariables.DataDir]);
        Assert.DoesNotContain(MemoryVariables.RecoveryToken, MemoryVariables.For(files).Keys);
    }

    private const string InitConfig = "language = \"en\"\nbind = \"127.0.0.1:49374\"\n\n[auth]\ntoken_pepper = \"00ff\"\n";

    private static MemoryFiles Files(TempDir temp)
    {
        return new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
    }

    /// <summary>A runner whose <c>init</c> writes the configuration the real one would.</summary>
    private static FakeRunner Init(MemoryFiles files)
    {
        return new FakeRunner((spec, _) =>
        {
            Directory.CreateDirectory(files.DataDir);
            File.WriteAllText(files.ConfigFile, InitConfig);
            return FakeRunner.Ok();
        });
    }

    [Fact]
    public void A_new_data_folder_is_initialised_inside_the_trays_folders_and_gets_the_configured_port()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var runner = Init(files);

        var port = new MemorySetup(files, runner).Prepare(_ => true, () => 50123);

        Assert.Equal(49374, port);
        var (spec, _) = Assert.Single(runner.Calls);
        Assert.Equal(files.Executable, spec.FileName);
        Assert.Equal(["--data-dir", files.DataDir, "init"], spec.Arguments);
        Assert.Equal(files.HomeDir, spec.Environment[MemoryVariables.Home]);
        Assert.Equal(files.DataDir, spec.Environment[MemoryVariables.DataDir]);
        Assert.True(Directory.Exists(files.HomeDir));
        var text = File.ReadAllText(files.ConfigFile);
        Assert.Contains("embedding_provider = \"none\"", text);
        Assert.Contains("backfill_on_start = false", text);
    }

    [Fact]
    public void A_port_that_cannot_be_used_is_replaced_and_written()
    {
        using var temp = new TempDir();
        var files = Files(temp);

        var port = new MemorySetup(files, Init(files)).Prepare(candidate => candidate != 49374, () => 50123);

        Assert.Equal(50123, port);
        Assert.Equal(50123, MemoryConfigFile.Port(File.ReadAllText(files.ConfigFile)));
    }

    [Fact]
    public void An_initialised_folder_is_not_initialised_again()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        new MemorySetup(files, Init(files)).Prepare(_ => true, () => 50123);
        var runner = new FakeRunner((_, _) => FakeRunner.Fail());

        var port = new MemorySetup(files, runner).Prepare(_ => true, () => 50999);

        Assert.Equal(49374, port);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public void A_failed_init_is_a_setup_problem_with_the_programs_words()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var runner = new FakeRunner((_, _) => FakeRunner.Fail(2, "no space left"));

        var error = Assert.Throws<MemoryException>(() => new MemorySetup(files, runner).Prepare(_ => true, () => 1));

        Assert.Equal(MemoryProblem.Setup, error.Problem);
        Assert.Contains("no space left", error.Message);
    }

    [Fact]
    public void An_init_that_leaves_no_configuration_is_a_setup_problem()
    {
        using var temp = new TempDir();
        var files = Files(temp);

        var error = Assert.Throws<MemoryException>(() =>
            new MemorySetup(files, new FakeRunner((_, _) => FakeRunner.Ok())).Prepare(_ => true, () => 1));

        Assert.Equal(MemoryProblem.Setup, error.Problem);
    }
}
