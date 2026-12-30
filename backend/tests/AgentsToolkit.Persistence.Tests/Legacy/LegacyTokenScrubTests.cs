using System.Text.Json.Nodes;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Domain.Config;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Persistence.Tests.Legacy;

/// <summary>
///     The encrypted setup tokens an earlier version kept in accounts.json: gone from the file the import leaves
///     (<c>accounts.json.imported</c>), the rest of it kept for a way back.
/// </summary>
public class LegacyTokenScrubTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private const string Cipher = "v1:cipher-of-a-setup-token";

    private const string AccountsJson = $$"""
                                          {"defaultAccountId":"work","accounts":[
                                            {"id":"main","name":"Main","isMain":true,"createdAt":"2026-11-17T10:00:00+00:00"},
                                            {"id":"work","name":"Work","isMain":false,"protectedToken":"{{Cipher}}","createdAt":"2026-11-17T10:00:00+00:00"}
                                          ]}
                                          """;

    [Fact]
    public void An_imported_accounts_file_loses_its_setup_tokens_and_keeps_the_rest()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var imported = paths.AccountsFile + ".imported";
        File.WriteAllText(imported, AccountsJson);

        Open(paths, NullLogger.Instance);

        var text = File.ReadAllText(imported);
        Assert.DoesNotContain(Cipher, text);
        Assert.DoesNotContain("protectedToken", text);
        var file = JsonNode.Parse(text)!;
        Assert.Equal("work", (string?)file["defaultAccountId"]);
        Assert.Equal(["main", "work"], file["accounts"]!.AsArray().Select(account => (string?)account!["id"]));
        Assert.Equal("Work", (string?)file["accounts"]![1]!["name"]);
    }

    [Fact]
    public void An_accounts_file_imported_now_leaves_no_setup_token_behind()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.AccountsFile, AccountsJson);

        Open(paths, NullLogger.Instance);

        Assert.False(File.Exists(paths.AccountsFile));
        Assert.DoesNotContain(Cipher, File.ReadAllText(paths.AccountsFile + ".imported"));
    }

    [Fact]
    public void A_file_without_tokens_is_left_as_it_is()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var imported = paths.AccountsFile + ".imported";
        const string plain = """
                             {"accounts": [ {"id":"main","name":"Main","isMain":true} ]}
                             """;
        File.WriteAllText(imported, plain);
        var written = new DateTime(2026, 11, 17, 10, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(imported, written);

        Open(paths, NullLogger.Instance);

        Assert.Equal(plain, File.ReadAllText(imported));
        Assert.Equal(written, File.GetLastWriteTimeUtc(imported));
    }

    [Fact]
    public void A_broken_file_is_left_and_the_start_goes_on()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var imported = paths.AccountsFile + ".imported";
        var broken = $$"""{"accounts":[{"id":"work","protectedToken":"{{Cipher}}" """;
        File.WriteAllText(imported, broken);
        var logger = new ListLogger<LegacyTokenScrubTests>();

        Open(paths, logger);

        Assert.Equal(broken, File.ReadAllText(imported));
        Assert.Contains(logger.Lines, line => line.Level == LogLevel.Warning && line.Text.Contains("accounts.json.imported"));
    }

    private static void Open(AppPaths paths, ILogger logger)
    {
        AppStorage.Open(paths, AppConfig.Defaults(paths.DataDir), Now, logger, new FileDatabaseKey(paths.DatabaseKeyFile));
    }
}
