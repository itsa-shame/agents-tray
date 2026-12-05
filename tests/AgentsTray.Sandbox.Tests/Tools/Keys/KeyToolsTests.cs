using AgentsTray.Sandbox.Tools.Keys;

namespace AgentsTray.Sandbox.Tests.Tools.Keys;

/// <summary>The Keychain and Secret Service stand-ins, driven as KeychainKeySource and SecretServiceKeySource drive them.</summary>
[Collection(ConsoleCollection.Name)]
public sealed class KeyToolsTests : IDisposable
{
    private const string Key = "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff";
    private readonly string _folder = Directory.CreateTempSubdirectory("key-tools-").FullName;
    private readonly TextWriter _output = Console.Out;
    private readonly StringWriter _printed = new();

    public KeyToolsTests()
    {
        Console.SetOut(_printed);
    }

    private KeyRing Ring => new(Path.Combine(_folder, KeyRing.FileName));

    public void Dispose()
    {
        Console.SetOut(_output);
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void Security_stores_through_its_interactive_input_and_finds_the_secret()
    {
        string[] find = ["find-generic-password", "-s", "AgentsTray", "-a", "token-key", "-w"];
        Assert.Equal(SecurityTool.NotFound, new SecurityTool(find, Ring, TextReader.Null).Run());

        var line = $"add-generic-password -U -s AgentsTray -a token-key -l \"Agents tray\" -w {Key}\n";
        Assert.Equal(0, new SecurityTool(["-i"], Ring, new StringReader(line)).Run());
        Assert.Equal(0, new SecurityTool(find, Ring, TextReader.Null).Run());

        Assert.Equal(Key, _printed.ToString().Trim());
        Assert.Equal(Key, Ring.Find(KeyRing.KeyOf(new Dictionary<string, string>
            { ["service"] = "AgentsTray", ["account"] = "token-key" })));
    }

    [Fact]
    public void Secret_tool_stores_from_its_input_and_looks_up_without_a_newline()
    {
        string[] lookup = ["lookup", "service", "AgentsTray", "account", "token-key"];
        Assert.Equal(SecretTool.Missing, new SecretTool(lookup, Ring, TextReader.Null).Run());

        string[] store = ["store", "--label=Agents tray", "service", "AgentsTray", "account", "token-key"];
        Assert.Equal(0, new SecretTool(store, Ring, new StringReader(Key)).Run());
        Assert.Equal(0, new SecretTool(lookup, Ring, TextReader.Null).Run());

        Assert.Equal(Key, _printed.ToString());
    }

    [Fact]
    public void Both_tools_share_one_ring_keyed_by_sorted_attributes()
    {
        new SecretTool(["store", "account", "token-key", "service", "AgentsTray"], Ring, new StringReader(Key)).Run();

        Assert.Equal(0, new SecurityTool(["find-generic-password", "-s", "AgentsTray", "-a", "token-key", "-w"],
            Ring, TextReader.Null).Run());
        Assert.Equal(Key, _printed.ToString().Trim());
    }
}
