using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.ServerSetup.Keys;
using AgentsToolkit.Core.Tests.Services.Remote;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class PublicKeysTests : IDisposable
{
    private static readonly string Line = $"ssh-ed25519 {HostKeyLinesTests.Ed25519} user@workstation";

    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void Each_pub_file_with_a_key_is_listed_with_its_private_key_when_one_is_beside_it()
    {
        Directory.CreateDirectory(_dir.Combine("ssh"));
        File.WriteAllText(_dir.Combine("ssh", "id_ed25519.pub"), Line + "\n");
        File.WriteAllText(_dir.Combine("ssh", "id_ed25519"), "private");
        File.WriteAllText(_dir.Combine("ssh", "agent.pub"), $"ssh-ed25519 {HostKeyLinesTests.Ed25519}\n");
        File.WriteAllText(_dir.Combine("ssh", "notes.pub"), "not a key\n");
        File.WriteAllText(_dir.Combine("ssh", "known_hosts"), Line + "\n");

        var keys = new PublicKeys(_dir.Combine("ssh")).List();

        Assert.Equal(2, keys.Count);
        Assert.Equal("agent.pub", Path.GetFileName(keys[0].Path));
        Assert.Null(keys[0].IdentityFile);
        Assert.Null(keys[0].Comment);
        Assert.Equal(_dir.Combine("ssh", "id_ed25519"), keys[1].IdentityFile);
        Assert.Equal("user@workstation", keys[1].Comment);
        Assert.Equal(HostKeyLinesTests.Ed25519Fingerprint, keys[1].Fingerprint);
        Assert.Equal("ssh-ed25519", keys[1].Type);
    }

    [Fact]
    public void A_missing_folder_lists_nothing()
    {
        Assert.Empty(new PublicKeys(_dir.Combine("none")).List());
    }

    [Fact]
    public void The_line_for_authorized_keys_is_the_key_and_its_comment()
    {
        var file = _dir.Combine("id.pub");
        File.WriteAllText(file, "# a note\n" + Line + "  \n");

        Assert.Equal(Line, PublicKeys.LineOf(file));
        File.WriteAllText(file, "nothing");
        Assert.Throws<ArgumentException>(() => PublicKeys.LineOf(file));
    }

    [Fact]
    public void A_new_pair_takes_the_first_free_name_and_never_overwrites_a_file()
    {
        var folder = _dir.Combine("ssh");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "id_ed25519_agents_toolkit"), "someone's key");
        File.WriteAllText(Path.Combine(folder, "id_ed25519_agents_toolkit_2.pub"), "a stray public key");
        var runner = new FakeRunner((spec, _) => MakePair(spec));

        var made = new KeyMaker(new PublicKeys(folder), runner, () => "/usr/bin/ssh-keygen").Create();

        var file = Path.Combine(folder, "id_ed25519_agents_toolkit_3");
        Assert.Equal(file, made.IdentityFile);
        Assert.Equal(["-q", "-t", "ed25519", "-N", "", "-C", "agents-toolkit", "-f", file], runner.Calls.Single().Spec.Arguments);
        Assert.Equal("someone's key", File.ReadAllText(Path.Combine(folder, "id_ed25519_agents_toolkit")));
        Assert.Equal("a stray public key", File.ReadAllText(Path.Combine(folder, "id_ed25519_agents_toolkit_2.pub")));
    }

    [Fact]
    public void A_missing_key_folder_is_made_and_no_ssh_keygen_is_a_failure()
    {
        var folder = _dir.Combine("new", ".ssh");
        var keys = new PublicKeys(folder);

        Assert.Throws<IOException>(() => new KeyMaker(keys, new FakeRunner((_, _) => FakeRunner.Ok()), () => null).Create());
        new KeyMaker(keys, new FakeRunner((spec, _) => MakePair(spec)), () => "ssh-keygen").Create();

        Assert.True(File.Exists(Path.Combine(folder, "id_ed25519_agents_toolkit.pub")));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));
    }

    [Fact]
    public void A_pair_ssh_keygen_did_not_make_is_a_failure()
    {
        var runner = new FakeRunner((_, _) => FakeRunner.Fail(1, "Saving key failed"));

        var error = Assert.Throws<IOException>(() =>
            new KeyMaker(new PublicKeys(_dir.Combine("ssh")), runner, () => "ssh-keygen").Create());

        Assert.Contains("Saving key failed", error.Message);
    }

    /// <summary>What ssh-keygen leaves: the private key and its .pub.</summary>
    private static CommandResult MakePair(ProcessStartSpec spec)
    {
        var file = spec.Arguments[^1];
        File.WriteAllText(file, "private");
        File.WriteAllText(file + ".pub", Line.Replace("user@workstation", "agents-toolkit") + "\n");
        return FakeRunner.Ok();
    }
}
