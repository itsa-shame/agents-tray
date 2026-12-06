using AgentsTray.Sandbox.Emulators;
using AgentsTray.Sandbox.Emulators.Tools;
using AgentsTray.Sandbox.Storage.Keys;

namespace AgentsTray.Sandbox.Tests.Emulators.Tools;

/// <summary>The Keychain and Secret Service stand-ins, driven as KeychainKeySource and SecretServiceKeySource drive them.</summary>
public sealed class KeyToolsTests : IDisposable
{
    private KeyRing Ring => new(Path.Combine(_folder, KeyRing.FileName));

    private const string Key = "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff";
    private readonly string _folder = Directory.CreateTempSubdirectory("key-tools-").FullName;
    private readonly TerminalCapture _terminal = new();

    public void Dispose()
    {
        _terminal.Dispose();
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void Security_stores_through_its_interactive_input_and_finds_the_secret()
    {
        string[] find = ["find-generic-password", "-s", "AgentsTray", "-a", "token-key", "-w"];
        Assert.Equal(SecurityTool.NotFound, Security(find, TextReader.Null).Run());
        Assert.Equal("security: SecKeychainSearchCopyNext: The specified item could not be found in the keychain.\n",
            _terminal.Errors);

        var line = $"add-generic-password -U -s AgentsTray -a token-key -l \"Agents tray\" -w {Key}\n";
        Assert.Equal(0, Security(["-i"], new StringReader(line)).Run());
        Assert.Equal(0, Security(find, TextReader.Null).Run());

        Assert.Equal(Key + "\n", _terminal.Output);
        Assert.Equal(Key, Ring.Find(KeyRing.KeyOf(new Dictionary<string, string>
            { ["service"] = "AgentsTray", ["account"] = "token-key" })));
    }

    [Fact]
    public void Secret_tool_stores_from_its_input_and_looks_up_without_a_newline()
    {
        string[] lookup = ["lookup", "service", "AgentsTray", "account", "token-key"];
        Assert.Equal(SecretTool.Missing, Secrets(lookup, TextReader.Null).Run());

        string[] store = ["store", "--label=Agents tray", "service", "AgentsTray", "account", "token-key"];
        Assert.Equal(0, Secrets(store, new StringReader(Key)).Run());
        Assert.Equal(0, Secrets(lookup, TextReader.Null).Run());

        Assert.Equal(Key, _terminal.Output);
        Assert.Empty(_terminal.Errors);
    }

    [Fact]
    public void Both_tools_share_one_ring_keyed_by_sorted_attributes()
    {
        Secrets(["store", "account", "token-key", "service", "AgentsTray"], new StringReader(Key)).Run();

        Assert.Equal(0, Security(["find-generic-password", "-s", "AgentsTray", "-a", "token-key", "-w"], TextReader.Null)
            .Run());
        Assert.Equal(Key + "\n", _terminal.Output);
    }

    [Fact]
    public void Outside_a_sandbox_both_refuse_and_touch_nothing()
    {
        Assert.Equal(ExitCodes.OutsideSandbox,
            new SecurityTool(["find-generic-password", "-s", "AgentsTray", "-w"], null, TextReader.Null,
                _terminal.Logger<SecurityTool>()).Run());
        Assert.Equal(ExitCodes.OutsideSandbox,
            new SecretTool(["lookup", "service", "AgentsTray"], null, TextReader.Null, _terminal.Logger<SecretTool>()).Run());
        Assert.Empty(_terminal.Output);
    }

    private SecurityTool Security(IReadOnlyList<string> args, TextReader input)
    {
        return new SecurityTool(args, Ring, input, _terminal.Logger<SecurityTool>());
    }

    private SecretTool Secrets(IReadOnlyList<string> args, TextReader input)
    {
        return new SecretTool(args, Ring, input, _terminal.Logger<SecretTool>());
    }
}
