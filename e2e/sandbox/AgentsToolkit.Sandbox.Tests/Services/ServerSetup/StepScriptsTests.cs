using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Sandbox.Services.ServerSetup.Models;
using TrayScripts = AgentsToolkit.Core.Services.ServerSetup.Steps.StepScripts;
using Played = AgentsToolkit.Sandbox.Services.ServerSetup.StepScripts;

namespace AgentsToolkit.Sandbox.Tests.Services.ServerSetup;

/// <summary>Every script the tray sends through the setup wrapper is told apart by the fake server, with its parameters.</summary>
public class StepScriptsTests
{
    private const string Owner = "0123456789abcdef0123456789abcdef";
    private const string Token = "00112233445566778899aabbccddeeff";

    public static TheoryData<string, StepKind> Scripts => new()
    {
        { TrayScripts.Step(TrayScripts.Probe), StepKind.Probe },
        { TrayScripts.Step(TrayScripts.RootCheck), StepKind.RootCheck },
        { TrayScripts.Step(TrayScripts.Prepare, StepParameter.Owner(Owner)), StepKind.Prepare },
        { TrayScripts.Step(TrayScripts.Packages, StepParameter.JobToken(Token)), StepKind.Packages },
        { TrayScripts.Step(TrayScripts.ServiceUser, StepParameter.Owner(Owner), StepParameter.Key("ssh-ed25519 AAAA user@host")), StepKind.ServiceUser },
        { TrayScripts.Step(TrayScripts.Linger, StepParameter.Owner(Owner)), StepKind.Linger },
        { TrayScripts.InstallHelperStep(Owner), StepKind.InstallHelper },
        {
            TrayScripts.Step(TrayScripts.Agent, StepParameter.JobToken(Token), new StepParameter("command", "claude"),
                new StepParameter("url", "https://claude.ai/install.sh"), new StepParameter("runner", "bash")),
            StepKind.Agent
        },
        { TrayScripts.HelperRun("update", Token), StepKind.Helper },
        { TrayScripts.HelperRun("clean", Token, "sign-ins", "projects"), StepKind.Helper }
    };

    [Theory]
    [MemberData(nameof(Scripts))]
    public void Each_step_is_told_apart(string script, StepKind kind)
    {
        Assert.Equal(kind, Played.Read(script).Kind);
    }

    [Fact]
    public void The_preamble_and_the_helpers_words_are_read()
    {
        var agent = Played.Read(TrayScripts.Step(TrayScripts.Agent, StepParameter.JobToken(Token), new StepParameter("command", "codex"),
            new StepParameter("url", "https://chatgpt.com/codex/install.sh"), new StepParameter("runner", "sh")));
        var clean = Played.Read(TrayScripts.HelperRun("clean", Token, "sign-ins", "transcripts", "projects"));
        var user = Played.Read(TrayScripts.Step(TrayScripts.ServiceUser, StepParameter.Owner(Owner), StepParameter.Key("ssh-ed25519 AAAA it's me")));

        Assert.Equal("codex", agent.Parameter("command"));
        Assert.Equal(Token, agent.Parameter("job_token"));
        Assert.Equal(["clean", Token, "sign-ins", "transcripts", "projects"], clean.HelperWords);
        Assert.Equal("ssh-ed25519 AAAA it's me", user.Parameter("key"));
    }

    [Fact]
    public void A_script_the_tray_never_sends_is_unknown()
    {
        Assert.Equal(StepKind.Unknown, Played.Read("#!/bin/sh\necho hello\n").Kind);
    }
}
