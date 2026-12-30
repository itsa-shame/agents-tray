using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit;

/// <summary>The toolkit's OS check, its entries as JSON, its files and its backups.</summary>
public class ToolkitHelpersTests
{
    [Theory]
    [InlineData(@"C:\Tools\srv.exe", HostOs.Linux, true)]
    [InlineData(@"\\share\tools\srv", HostOs.MacOS, true)]
    [InlineData("run.ps1", HostOs.Linux, true)]
    [InlineData("cmd", HostOs.Linux, true)]
    [InlineData("PowerShell.exe", HostOs.Linux, true)]
    [InlineData("npx", HostOs.Linux, false)]
    [InlineData("pwsh", HostOs.Linux, false)]
    [InlineData("/usr/local/bin/srv", HostOs.Windows, true)]
    [InlineData("~/bin/srv", HostOs.Windows, true)]
    [InlineData("uvx", HostOs.Windows, false)]
    [InlineData(@"C:\Tools\srv.exe", HostOs.Windows, false)]
    public void A_program_named_the_way_of_another_os_does_not_run_there(string command, HostOs os, bool foreign)
    {
        var server = new PortableServer("s", PortableServerKind.Stdio) { Command = command };

        Assert.Equal(foreign ? NotHereReason.OtherOs : null, ToolkitPlacement.Check(server, os));
    }

    [Fact]
    public void An_address_and_a_skill_run_anywhere()
    {
        Assert.Null(ToolkitPlacement.Check(new PortableServer("s", PortableServerKind.Http) { Url = "/x" }, HostOs.Windows));
        Assert.Null(ToolkitPlacement.Check(new PortableSkill("s", []), HostOs.Linux));
    }

    [Fact]
    public void Every_kind_of_entry_reads_back_from_its_json()
    {
        PortableItem[] items =
        [
            new PortableSkill("review", [new PortableFile("SKILL.md", "Проверка"u8.ToArray()), new PortableFile("bin/x", [0, 255])]),
            new PortableRule("api", "Проверяй ввод.\n", ["src/**"]) { OnDemand = true },
            new PortableAgent("reviewer", "Проверяет, потом тестирует", "Пиши кратко.\n")
            {
                Extras = ["model"], Native = new PortableNative("claude-agent", "---\nname: reviewer\n---\n")
            },
            new PortableServer("docs", PortableServerKind.Stdio)
            {
                Command = "npx", Arguments = ["-y", "docs"], Environment = [KeyValuePair.Create("TOKEN", "секрет")],
                Headers = [KeyValuePair.Create("A", "b")], Extras = ["timeout"]
            }
        ];

        foreach (var item in items)
        {
            var back = ItemJson.Read(JsonNode.Parse(ItemJson.Write(item).ToJsonString())!.AsObject());

            Assert.Equal(ToolkitHashes.Native(item), ToolkitHashes.Native(back));
            Assert.Equal(ToolkitHashes.Neutral(item), ToolkitHashes.Neutral(back));
            Assert.Equal(item.Native, back.Native);
        }
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/etc/passwd")]
    [InlineData("scripts/../../outside")]
    [InlineData("C:/Windows/x")]
    [InlineData(@"scripts\run.ps1")]
    [InlineData("scripts//run.sh")]
    [InlineData("")]
    public void A_skill_s_file_that_would_leave_its_folder_is_refused(string path)
    {
        var json = ItemJson.Write(new PortableSkill("s", [new PortableFile("SKILL.md", [1])]));
        json["files"]![0]!["path"] = path;

        Assert.Throws<FormatException>(() => ItemJson.Read(json));
    }

    [Fact]
    public void The_toolkits_files_read_back_the_set_and_the_ledger()
    {
        using var dir = new TempDir();
        var files = new ToolkitFiles(dir.Combine("toolkit"));
        var key = new ToolkitKey(ToolkitKind.Agents, "проверка");
        var agent = new PortableAgent("проверка", "Проверяет", "Пиши.\n");
        var item = new ToolkitItem(key, agent, ToolkitHashes.Neutral(agent))
        {
            Natives = new Dictionary<string, string> { ["claude-agent"] = "---\nname: проверка\n---\n" }, Origin = "local/c1"
        };
        var marks = new Dictionary<ToolkitKey, LedgerMark>
        {
            [key] = new("h1", item.NeutralHash),
            [new ToolkitKey(ToolkitKind.Servers, "my docs")] = new(null, "b2") { NotHere = NotHereReason.OtherOs }
        };
        var state = new ToolkitState(new Dictionary<ToolkitKey, ToolkitItem> { [key] = item },
            new Dictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>> { ["server/x1"] = marks });

        Assert.Same(ToolkitState.Empty, files.Load());
        files.Save(state, new Dictionary<ToolkitKey, ToolkitItem?> { [key] = item });
        var back = files.Load();

        var loaded = Assert.Single(back.Set).Value;
        Assert.True(loaded.Same(item));
        Assert.Equal("local/c1", loaded.Origin);
        Assert.Equal(marks, back.Ledger["server/x1"]);
    }

    [Fact]
    public void Files_that_are_not_understood_are_an_error()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("toolkit", "state.json"), """{ "set": { "skills/x": "" } }""");

        Assert.Throws<IOException>(() => new ToolkitFiles(dir.Combine("toolkit")).Load());
    }

    [Fact]
    public void Backups_older_than_thirty_days_are_removed_and_other_folders_stay()
    {
        using var dir = new TempDir();
        var now = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 17)));
        Directory.CreateDirectory(dir.Combine("toolkit-20261101-000000", "local-c1"));
        Directory.CreateDirectory(dir.Combine("toolkit-20261216-000000"));
        Directory.CreateDirectory(dir.Combine("20261101-000000-claude-c1"));

        var removed = ToolkitBackups.Prune(dir.Path, now);

        Assert.Equal(1, removed);
        Assert.Equal(["20261101-000000-claude-c1", "toolkit-20261216-000000"],
            Directory.GetDirectories(dir.Path).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }
}
