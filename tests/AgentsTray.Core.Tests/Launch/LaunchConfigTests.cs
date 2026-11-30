using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Launch;

public class LaunchConfigTests
{
    private static readonly LaunchConfig Plan = new("plan", "Plan",
        [new LaunchArgument("--permission-mode", "plan"), new LaunchArgument("--verbose", null)],
        [new EnvVariable("MAX_THINKING_TOKENS", "8000")]);

    [Fact]
    public void Ids_come_from_the_name_and_stay_unique()
    {
        Assert.Equal("plan-mode", LaunchConfigs.NewId("Plan mode!", []));
        Assert.Equal("plan-mode-2", LaunchConfigs.NewId("plan  MODE", ["plan-mode"]));
        Assert.Equal("config", LaunchConfigs.NewId("Режим", []));
        Assert.True(LaunchConfigs.IsId("plan-mode-2"));
        Assert.False(LaunchConfigs.IsId("Plan"));
        Assert.False(LaunchConfigs.IsId("a;b"));
    }

    [Fact]
    public void Removing_the_default_leaves_none_and_an_unknown_default_is_ignored()
    {
        var configs = AgentLaunchConfigs.None.Add(Plan).Add(Plan with { Id = "yolo", Name = "Yolo" })
            .WithDefault("plan");

        Assert.Equal(Plan, configs.Default);
        Assert.Null(configs.Remove("plan").DefaultId);
        Assert.Null(configs.WithDefault("missing").DefaultId);
        Assert.Equal(configs,
            AgentLaunchConfigs.None.Add(Plan).Add(Plan with { Id = "yolo", Name = "Yolo" }).WithDefault("plan"));
    }

    [Fact]
    public void A_good_configuration_has_no_problems_and_becomes_arguments_and_variables()
    {
        Assert.Empty(LaunchConfigRules.Check(AgentKind.Claude, Plan, [Plan]));
        Assert.Equal(["--permission-mode", "plan", "--verbose"], LaunchConfigRules.Arguments(AgentKind.Claude, Plan));
        Assert.Equal("8000", LaunchConfigRules.Environment(Plan)["MAX_THINKING_TOKENS"]);
        Assert.Equal("claude --permission-mode plan --verbose", LaunchConfigRules.Preview(AgentKind.Claude, Plan));
    }

    [Fact]
    public void A_flag_with_an_optional_value_goes_alone_or_joined_with_equals()
    {
        var config = Plan with
        {
            Arguments =
            [
                new LaunchArgument("--remote-control", null), new LaunchArgument("--worktree", "fix-login"),
                new LaunchArgument("--debug", "hooks,mcp")
            ]
        };

        Assert.Empty(LaunchConfigRules.Check(AgentKind.Claude, config, []));
        Assert.Equal(["--remote-control", "--worktree=fix-login", "--debug=hooks,mcp"],
            LaunchConfigRules.Arguments(AgentKind.Claude, config));
    }

    [Theory]
    [InlineData("--permission-mode", "yolo", LaunchProblemKind.ValueNotAChoice)]
    [InlineData("--permission-mode", "", LaunchProblemKind.ValueMissing)]
    [InlineData("--verbose", "1", LaunchProblemKind.ValueNotTaken)]
    [InlineData("--resume", "x", LaunchProblemKind.FlagReserved)]
    [InlineData("--print", null, LaunchProblemKind.FlagReserved)]
    [InlineData("model", "opus", LaunchProblemKind.FlagInvalid)]
    [InlineData("--append-system-prompt", "say \"hi\"", LaunchProblemKind.ValueUnsafe)]
    [InlineData("--add-dir", "a & calc", LaunchProblemKind.ValueUnsafe)]
    [InlineData("--add-dir", "line\nbreak", LaunchProblemKind.ValueUnsafe)]
    public void Bad_flags_are_named(string flag, string? value, LaunchProblemKind kind)
    {
        var config = Plan with { Arguments = [new LaunchArgument(flag, value)], Environment = [] };

        Assert.Equal([new LaunchProblem(kind, 0, flag)], LaunchConfigRules.Check(AgentKind.Claude, config, []));
    }

    [Fact]
    public void Unknown_flags_pass_with_or_without_a_value_when_well_formed()
    {
        var config = Plan with
        {
            Arguments = [new LaunchArgument("--brief", null), new LaunchArgument("--name", "work")],
            Environment = []
        };

        Assert.Empty(LaunchConfigRules.Check(AgentKind.Claude, config, []));
    }

    [Theory]
    [InlineData("CODEX_HOME", LaunchProblemKind.VariableReserved)]
    [InlineData("claude_code_oauth_token", LaunchProblemKind.VariableReserved)]
    [InlineData("1BAD", LaunchProblemKind.VariableInvalid)]
    public void Bad_variables_are_named(string name, LaunchProblemKind kind)
    {
        var config = Plan with { Arguments = [], Environment = [new EnvVariable(name, "x")] };

        Assert.Equal([new LaunchProblem(kind, 0, name)], LaunchConfigRules.Check(AgentKind.Codex, config, []));
    }

    [Fact]
    public void Names_must_be_there_and_unique_per_agent()
    {
        var other = Plan with { Id = "other", Name = " plan " };

        Assert.Equal(LaunchProblemKind.NameTaken,
            Assert.Single(LaunchConfigRules.Check(AgentKind.Claude, Plan, [Plan, other])).Kind);
        Assert.Equal(LaunchProblemKind.NameEmpty,
            Assert.Single(LaunchConfigRules.Check(AgentKind.Claude, Plan with { Name = " " }, [])).Kind);
    }

    [Fact]
    public void Each_agent_takes_the_flags_where_it_reads_them()
    {
        using var dir = new TempDir();
        var agyFolder = dir.Combine("agy", "work");
        var model = new LaunchConfig("m", "M", [new LaunchArgument("--model", "x")], [new EnvVariable("FOO", "1")]);

        var claude = AgentCommand.For(AgentKind.Claude, "claude", "/p", "main", null,
            "11111111-2222-4333-8444-555555555555", config: model);
        var codexNew = AgentCommand.For(AgentKind.Codex, "codex", "/p", "codex", null, null, config: model);
        var codexResume = AgentCommand.For(AgentKind.Codex, "codex", "/p", "codex", null,
            "11111111-2222-4333-8444-555555555555", config: model);
        var codexLogin = AgentCommand.For(AgentKind.Codex, "codex", "/p", "codex", null, null, true, config: model);
        var agy = AgentCommand.For(AgentKind.Antigravity, "agy", "/p", "work", null, null, accountFolder: agyFolder,
            config: model);

        Assert.Equal(["--resume", "11111111-2222-4333-8444-555555555555", "--model", "x"], claude.Arguments);
        Assert.Equal("1", claude.Environment["FOO"]);
        Assert.Equal("main", claude.Environment[ClaudeCommand.AccountVariable]);
        Assert.Equal(["--model", "x"], codexNew.Arguments);
        Assert.Equal(["resume", "--model", "x", "11111111-2222-4333-8444-555555555555"], codexResume.Arguments);
        Assert.Equal(["login"], codexLogin.Arguments);
        Assert.False(codexLogin.Environment.ContainsKey("FOO"));
        Assert.Equal([$"--gemini_dir={agyFolder}", "--model", "x"], agy.Arguments);
        Assert.Equal(AgentCommand.SshValue, agy.Environment[AgentCommand.SshVariable]);
    }

    [Fact]
    public void The_cli_gets_the_configuration_id_unless_signing_in()
    {
        var run = TerminalCommands.RunArguments(HostOs.Linux,
            new LaunchRequest("/p", "codex", null, AgentKind.Codex, ConfigId: "plan"));

        Assert.Equal(["run", "--agent", "codex", "--config", "plan"], run);
        Assert.Throws<ArgumentException>(() =>
            TerminalCommands.RunArguments(HostOs.Linux,
                new LaunchRequest("/p", "codex", null, AgentKind.Codex, ConfigId: "bad id")));
    }

    [Fact]
    public void Configurations_are_saved_and_loaded_and_bad_entries_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        var store = new AppConfigStore(path);
        var defaults = AppConfig.Defaults(dir.Path);
        var configs = LaunchConfigs.None.With(AgentKind.Claude, AgentLaunchConfigs.None.Add(Plan).WithDefault("plan"));

        store.Save(defaults with { LaunchConfigs = configs });
        var loadedBack = store.Load(defaults).LaunchConfigs;
        Assert.Equal(configs.For(AgentKind.Claude), loadedBack.For(AgentKind.Claude));
        Assert.Equal(LaunchPresets.For(AgentKind.Codex), loadedBack.For(AgentKind.Codex).Items);

        File.WriteAllText(path, """
                                {"launchConfigs": {
                                  "claude": {"default": "gone", "items": [{"id": "Bad Id", "name": "x"}, {"id": "a", "name": "A", "args": [{"flag": "--verbose"}, {"value": "x"}, 3]},
                                                                         {"id": "a", "name": "Again"}]},
                                  "gemini": {"items": [{"id": "g", "name": "G"}]}
                                }}
                                """);
        var loaded = store.Load(defaults).LaunchConfigs.For(AgentKind.Claude);
        Assert.Equal([new LaunchConfig("a", "A", [new LaunchArgument("--verbose", null)], [])], loaded.Items);
        Assert.Null(loaded.DefaultId);
    }

    [Fact]
    public void Known_flags_have_unique_names_and_reserved_flags_are_not_offered()
    {
        foreach (var agent in AgentKinds.All)
        {
            var flags = KnownFlags.For(agent);
            Assert.Equal(flags.Count, flags.Select(flag => flag.Flag).Distinct().Count());
            Assert.DoesNotContain(flags, flag => KnownFlags.IsReservedFlag(agent, flag.Flag));
            Assert.All(flags.Where(flag => flag.Kind == FlagKind.Choice), flag => Assert.NotEmpty(flag.Choices));
        }

        Assert.Equal("PermissionMode", KnownFlags.Pascal("--permission-mode"));
        Assert.Equal("MaxThinkingTokens", KnownFlags.Pascal("MAX_THINKING_TOKENS"));
    }

    [Fact]
    public void Every_known_flag_and_variable_has_its_help_in_both_languages()
    {
        foreach (var language in LanguageCodes.All)
        {
            var texts = Texts.For(language);
            foreach (var agent in AgentKinds.All)
            {
                Assert.All(KnownFlags.For(agent),
                    flag => Assert.False(string.IsNullOrWhiteSpace(texts.FlagHelp(agent, flag))));
                Assert.All(KnownFlags.EnvironmentFor(agent),
                    variable => Assert.False(string.IsNullOrWhiteSpace(texts.EnvHelp(variable))));
            }
        }
    }
}