using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Resources;

/// <summary>Remote agents' kinds each have their own words in both languages: the backend sends kinds, never prose.</summary>
public class RemoteTextsTests
{
    public static TheoryData<Language> Languages => new(LanguageCodes.All);

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_setup_failure_has_its_own_text_with_what_to_do(Language language)
    {
        var texts = Texts.For(language);
        var words = Enum.GetValues<SetupFailureReason>().Select(texts.FailureText).ToList();

        Assert.All(words, text => Assert.False(string.IsNullOrWhiteSpace(text)));
        Assert.Equal(words.Count, words.Distinct().Count());
        Assert.Equal(30, words.Count);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_connection_problem_and_state_is_worded(Language language)
    {
        var texts = Texts.For(language);
        var problems = Enum.GetValues<ServerProblem>()
            .Where(problem => problem != ServerProblem.OtherProtocol)
            .Select(problem => texts.ProblemText(problem, "0.9.0+old")).ToList();

        Assert.Equal(problems.Count, problems.Distinct().Count());
        Assert.Equal(texts.ProblemText(ServerProblem.OtherBuild, "x"), texts.ProblemText(ServerProblem.OtherProtocol, "x"));
        Assert.Equal(5, Enum.GetValues<MachineConnectionState>().Select(state => texts.ConnectionState(state))
            .Append(texts.ConnectionState(null)).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_folder_problem_conflict_and_refusal_is_worded(Language language)
    {
        var texts = Texts.For(language);
        var problems = Enum.GetValues<FolderProblemKind>()
            .Select(kind => texts.FolderProblemText(new FolderProblem(kind, "") { Path = "a.txt", Ref = "refs/heads/main" }))
            .ToList();
        var conflicts = Enum.GetValues<FolderConflictKind>().Select(texts.ConflictText).ToList();
        var refusals = Enum.GetValues<FolderRefusal>().Select(reason => texts.RefusalText(reason, "detail")).ToList();

        Assert.Equal(problems.Count, problems.Distinct().Count());
        Assert.Equal(conflicts.Count, conflicts.Distinct().Count());
        Assert.Equal(refusals.Count, refusals.Distinct().Count());
        Assert.Contains(problems, text => text.Contains("a.txt", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_step_and_existing_install_kind_is_named(Language language)
    {
        var texts = Texts.For(language);
        var steps = Enum.GetValues<SetupStep>().Select(step => texts.StepName(step, AgentKind.Codex)).ToList();
        var kinds = Enum.GetValues<ExistingInstallKind>()
            .Select(kind => texts.ExistingText(new ExistingInstall(kind) { Build = "0.9.0" }, "0.10.0")).ToList();

        Assert.Equal(steps.Count, steps.Distinct().Count());
        Assert.Equal(kinds.Count, kinds.Distinct().Count());
        Assert.Contains(steps, step => step.Contains("Codex", StringComparison.Ordinal));
    }

    [Fact]
    public void The_conflict_count_follows_each_language_s_plurals()
    {
        Assert.Equal("1 conflict", Texts.For(Language.En).ConflictCount(1));
        Assert.Equal("2 conflicts", Texts.For(Language.En).ConflictCount(2));
        Assert.Equal("1 конфликт", Texts.For(Language.Ru).ConflictCount(1));
        Assert.Equal("3 конфликта", Texts.For(Language.Ru).ConflictCount(3));
        Assert.Equal("5 конфликтов", Texts.For(Language.Ru).ConflictCount(5));
    }

    [Theory]
    [InlineData(950, Language.En, "950 B")]
    [InlineData(1_500, Language.En, "1.5 KB")]
    [InlineData(12_400_000, Language.En, "12.4 MB")]
    [InlineData(250_000_000, Language.En, "250 MB")]
    [InlineData(1_230_000_000, Language.Ru, "1,2 ГБ")]
    public void A_size_reads_in_decimal_units(long bytes, Language language, string text)
    {
        Assert.Equal(text, Formatting.Size(bytes, language));
    }

    [Fact]
    public void A_ref_reads_as_people_name_it()
    {
        Assert.Equal("main", Texts.RefName("refs/heads/main"));
        Assert.Equal("v1.0", Texts.RefName("refs/tags/v1.0"));
        Assert.Equal("HEAD", Texts.RefName("HEAD"));
    }
}
