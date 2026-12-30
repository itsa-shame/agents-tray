using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

/// <summary>The question before an agent starts on a server (docs/server-access/PLAN.md): what is offered, ticked, answered.</summary>
public class ServerAccessViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly ServerAccessOffer Offer = new("build-box",
        [new OfferedServer("docs", false), new OfferedServer("tracker", true)], 4, true, true, ServerAccessAnswer.Nothing);

    [Fact]
    public void Nothing_is_ticked_at_first_and_a_server_with_a_key_says_so()
    {
        var question = new ServerAccessViewModel(Offer, "build box", En);

        Assert.Equal("What build box may have", question.Title);
        Assert.Equal([("docs", ""), ("tracker", En.AccessSecret)],
            question.Servers.Select(choice => (choice.Text, choice.Detail)));
        Assert.Equal(["access-guides", "access-memory", "access-sessions"], question.Others.Select(choice => choice.Id));
        Assert.Equal("Skills, rules and subagents: 4", question.Others[0].Text);
        Assert.Equal(ServerAccessAnswer.Nothing, question.Answer());
    }

    [Fact]
    public void The_last_answer_is_ticked_and_a_change_goes_into_the_new_one()
    {
        var question = new ServerAccessViewModel(
            Offer with { Last = new ServerAccessAnswer(["docs"], true, false, false) }, "build box", En);
        ServerAccessAnswer? given = null;
        question.Confirmed += (_, answer) => given = answer;

        question.Servers[1].ToggleCommand.Execute(null);
        question.Others[0].ToggleCommand.Execute(null);
        question.Others[1].ToggleCommand.Execute(null);
        question.ConfirmCommand.Execute(null);

        Assert.Equal(new ServerAccessAnswer(["docs", "tracker"], false, true, false), given);
    }

    [Fact]
    public void What_this_computer_has_not_on_is_not_offered()
    {
        var question = new ServerAccessViewModel(Offer with { Servers = [], Guides = 0, Memory = false }, "build box", En);

        Assert.False(question.HasServers);
        Assert.Equal(["access-sessions"], question.Others.Select(choice => choice.Id));
    }
}
