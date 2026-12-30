using AgentsToolkit.Core.Services.ServerSetup.Records;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class InstallIdTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void The_id_is_made_once_and_read_back_by_every_later_backend()
    {
        var file = _dir.Combine("data", "install-id");

        var first = new InstallId(file, NullLogger.Instance).Value;
        var second = new InstallId(file, NullLogger.Instance).Value;

        Assert.Matches("^[0-9a-f]{32}$", first);
        Assert.Equal(first, second);
        Assert.Equal(first + "\n", File.ReadAllText(file));
    }

    [Fact]
    public void A_file_that_holds_no_id_gets_a_new_one()
    {
        var file = _dir.Combine("install-id");
        File.WriteAllText(file, "garbage");

        var id = new InstallId(file, NullLogger.Instance).Value;

        Assert.True(InstallId.IsId(id));
        Assert.Equal(id + "\n", File.ReadAllText(file));
    }

    [Fact]
    public void Two_installs_get_two_ids()
    {
        Assert.NotEqual(new InstallId(_dir.Combine("a", "install-id"), NullLogger.Instance).Value,
            new InstallId(_dir.Combine("b", "install-id"), NullLogger.Instance).Value);
    }
}
