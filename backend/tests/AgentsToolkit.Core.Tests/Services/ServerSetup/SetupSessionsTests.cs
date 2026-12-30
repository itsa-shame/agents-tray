using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class SetupSessionsTests
{
    private const string Password = "s3cret";

    [Fact]
    public void A_session_is_found_until_it_ends_and_its_password_goes_with_it()
    {
        var vault = new AskpassVault();
        var sessions = new SetupSessions(TimeProvider.System);
        var session = Session(sessions, vault.Issue(Password));
        sessions.Open(session);

        Assert.Same(session, sessions.Find(session.Id));
        Assert.True(sessions.End(session.Id));
        Assert.Null(sessions.Find(session.Id));
        Assert.Null(vault.Answer(session.Ticket!.Reference));
        Assert.False(sessions.End(session.Id));
    }

    [Fact]
    public void A_session_expires_after_thirty_minutes_and_forgets_its_password()
    {
        var clock = new StepClock();
        var vault = new AskpassVault(clock);
        var sessions = new SetupSessions(clock);
        var session = Session(sessions, vault.Issue(Password, SetupSessions.Lifetime));
        sessions.Open(session);

        clock.Now += TimeSpan.FromMinutes(29);
        Assert.NotNull(sessions.Find(session.Id));
        clock.Now += TimeSpan.FromMinutes(2);
        Assert.Null(sessions.Find(session.Id));
        Assert.Null(vault.Answer(session.Ticket!.Reference));
    }

    [Fact]
    public void A_session_changed_keeps_its_password_and_an_ended_one_is_not_changed()
    {
        var vault = new AskpassVault();
        var sessions = new SetupSessions(TimeProvider.System);
        var session = Session(sessions, vault.Issue(Password));
        sessions.Open(session);

        Assert.True(sessions.Update(session.Id, opened => opened with { Probe = opened.Probe with { MissingPackages = [] } }));
        Assert.Empty(sessions.Find(session.Id)!.Probe.MissingPackages);
        Assert.Equal(Password, vault.Answer(session.Ticket!.Reference));
        sessions.End(session.Id);
        Assert.False(sessions.Update(session.Id, opened => opened));
    }

    [Fact]
    public void A_session_id_is_128_random_bits()
    {
        Assert.Matches("^[0-9a-f]{32}$", SetupSessions.NewId());
        Assert.NotEqual(SetupSessions.NewId(), SetupSessions.NewId());
    }

    [Fact]
    public void The_scrubber_takes_the_password_out_of_any_text()
    {
        var scrub = SecretScrubber.For("pa$$ word");

        Assert.Equal("sh: 1: ********: not found", scrub("sh: 1: pa$$ word: not found"));
        Assert.Equal("nothing to hide", scrub("nothing to hide"));
        Assert.Equal("text", SecretScrubber.For(null)("text"));
    }

    private static SetupSession Session(SetupSessions sessions, AskpassTicket ticket)
    {
        return new SetupSession(SetupSessions.NewId(), new SshLogin("203.0.113.10", 22, "admin"), SetupAuth.Password,
            null, ticket, new MachineProbe(), sessions.Deadline());
    }

    private sealed class StepClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
