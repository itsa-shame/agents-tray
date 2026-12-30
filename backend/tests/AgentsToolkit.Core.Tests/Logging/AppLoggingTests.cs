using AgentsToolkit.Core.Logging;
using AgentsToolkit.Core.Platform;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

namespace AgentsToolkit.Core.Tests.Logging;

public class AppLoggingTests
{
    [Fact]
    public void Writes_a_daily_file_named_after_the_process()
    {
        using var dir = new TempDir();
        using (var loggers = new SerilogLoggerFactory(AppLogging.Create(dir.Path, "app"), true))
        {
            var logger = loggers.CreateLogger("AgentsToolkit.Test");
            logger.LogInformation("started in {Folder}", @"C:\Users\user\{site}");
            logger.LogError(new InvalidOperationException("boom"), "failed {Count} times", 3);
        }

        var file = Assert.Single(Directory.GetFiles(dir.Path, "app-*.log"));
        Assert.Matches(@"app-\d{8}\.log$", file);
        var text = File.ReadAllText(file);
        Assert.Contains(@"INF AgentsToolkit.Test: started in C:\Users\user\{site}", text);
        Assert.Contains("ERR AgentsToolkit.Test: failed 3 times", text);
        Assert.Contains("System.InvalidOperationException: boom", text);
    }

    [Fact]
    public void Writes_enum_and_bool_values_as_plain_text()
    {
        using var dir = new TempDir();
        using (var loggers = new SerilogLoggerFactory(AppLogging.Create(dir.Path, "app"), true))
        {
            var logger = loggers.CreateLogger("AgentsToolkit.Test");
            logger.LogInformation("started on {Os}, visible {Visible}", HostOs.Windows, true);
        }

        var text = File.ReadAllText(Assert.Single(Directory.GetFiles(dir.Path, "app-*.log")));
        Assert.Contains("INF AgentsToolkit.Test: started on Windows, visible True", text);
    }

    [Fact]
    public void Rolls_to_a_new_file_past_the_size_limit_and_keeps_the_last_seven()
    {
        using var dir = new TempDir();
        using (var loggers = new SerilogLoggerFactory(AppLogging.Create(dir.Path, "cli", 200), true))
        {
            var logger = loggers.CreateLogger("AgentsToolkit.Test");
            for (var i = 0; i < 40; i++) logger.LogInformation("line {Number} {Padding}", i, new string('x', 60));
        }

        var files = Directory.GetFiles(dir.Path, "cli-*.log").Select(Path.GetFileName).ToList();
        Assert.Equal(AppLogging.RetainedFiles, files.Count);
        Assert.All(files, name => Assert.Matches(@"^cli-\d{8}(_\d{3})?\.log$", name));
        Assert.Contains(files, name => name!.Contains('_', StringComparison.Ordinal));
    }

    [Fact]
    public void Framework_chatter_below_warning_stays_out()
    {
        using var dir = new TempDir();
        using (var loggers = new SerilogLoggerFactory(AppLogging.Create(dir.Path, "app"), true))
        {
            loggers.CreateLogger("Microsoft.Maui.Controls.Binding").LogInformation("binding noise");
            loggers.CreateLogger("Microsoft.Maui.Controls.Binding").LogWarning("binding problem");
        }

        var text = File.ReadAllText(Assert.Single(Directory.GetFiles(dir.Path, "app-*.log")));
        Assert.DoesNotContain("binding noise", text);
        Assert.Contains("binding problem", text);
    }
}