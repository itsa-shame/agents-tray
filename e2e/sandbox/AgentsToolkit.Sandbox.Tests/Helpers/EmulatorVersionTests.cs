using System.Text;
using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Tests.Helpers;

public sealed class EmulatorVersionTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-emu-version-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void A_build_tells_its_version_from_the_last_bytes_after_any_padding()
    {
        var file = Path.Combine(_folder.FullName, "claude.exe");
        File.WriteAllBytes(file, [.. new byte[4096], .. new byte[300], .. Encoding.ASCII.GetBytes("#sandbox-emulator version=2.0.8\n")]);

        Assert.Equal("2.0.8", EmulatorVersion.Read(file));
    }

    [Theory]
    [InlineData("no marker at all\n")]
    [InlineData("#sandbox-emulator version=2.0.8\ntrailing")]
    [InlineData("#sandbox-emulator version=bad version\n")]
    public void Without_a_marker_at_the_very_end_there_is_no_version(string tail)
    {
        Assert.Null(EmulatorVersion.Parse(Encoding.ASCII.GetBytes(tail)));
    }

    [Fact]
    public void A_missing_file_has_no_version()
    {
        Assert.Null(EmulatorVersion.Read(Path.Combine(_folder.FullName, "gone.exe")));
        Assert.Null(EmulatorVersion.Read(null));
    }
}
