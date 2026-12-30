using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace AgentsToolkit.Cli.IntegrationTests;

/// <summary>
///     An nginx container serving an Antigravity CLI "build" the way its download site does: the binary itself
///     (<c>/agy</c>) and a <c>.tar.gz</c> holding it as <c>antigravity</c> (<c>/agy.tar.gz</c>), with their sizes.
/// </summary>
public sealed class BuildServer : IAsyncLifetime
{
    /// <summary>Random bytes, a little over 3 MB, so the download reports several steps.</summary>
    public byte[] Binary { get; } = RandomNumberGenerator.GetBytes(3 * 1024 * 1024 + 4321);

    public byte[] Archive { get; }

    public Uri BaseUri { get; private set; } = new("http://localhost/");

    private const string Root = "/usr/share/nginx/html";
    private const int HttpPort = 80;

    private readonly IContainer _container;

    public BuildServer()
    {
        Archive = TarGz("antigravity", Binary);
        _container = new ContainerBuilder("nginx:1.27-alpine")
            .WithResourceMapping(Binary, FilePath.Of($"{Root}/agy"))
            .WithResourceMapping(Archive, FilePath.Of($"{Root}/agy.tar.gz"))
            .WithPortBinding(HttpPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(HttpPort).ForPath("/agy")))
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        BaseUri = new UriBuilder(Uri.UriSchemeHttp, _container.Hostname, _container.GetMappedPublicPort(HttpPort)).Uri;
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public string Url(string name)
    {
        return new Uri(BaseUri, name).ToString();
    }

    private static byte[] TarGz(string name, byte[] content)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, true))
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(content) });
        }

        return buffer.ToArray();
    }
}
