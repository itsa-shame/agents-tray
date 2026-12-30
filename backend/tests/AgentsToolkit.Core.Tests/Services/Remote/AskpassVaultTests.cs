using AgentsToolkit.Core.Services.Remote.Askpass;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class AskpassVaultTests
{
    private const string Password = "correct horse battery staple";

    [Fact]
    public void A_ticket_s_reference_answers_its_password_until_the_ticket_is_disposed()
    {
        var vault = new AskpassVault();
        var ticket = vault.Issue(Password);

        Assert.Equal(Password, vault.Answer(ticket.Reference));
        Assert.Equal(Password, vault.Answer(ticket.Reference)); // every ssh of the setup run asks once
        ticket.Dispose();
        Assert.Null(vault.Answer(ticket.Reference));
    }

    [Fact]
    public void A_reference_is_256_random_bits_and_a_made_up_one_answers_nothing()
    {
        var vault = new AskpassVault();
        using var first = vault.Issue(Password);
        using var second = vault.Issue(Password);

        Assert.Matches("^[0-9a-f]{64}$", first.Reference);
        Assert.NotEqual(first.Reference, second.Reference);
        Assert.Null(vault.Answer(new string('0', 64)));
    }

    [Fact]
    public void A_password_is_forgotten_when_its_lifetime_ran_out()
    {
        var clock = new ManualClock();
        var vault = new AskpassVault(clock);
        using var ticket = vault.Issue(Password, TimeSpan.FromMinutes(5));

        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(Password, vault.Answer(ticket.Reference));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Null(vault.Answer(ticket.Reference));
    }

    [Fact]
    public void An_empty_password_is_not_kept()
    {
        Assert.Throws<ArgumentException>(() => new AskpassVault().Issue(""));
    }

    [Theory]
    [InlineData("root@203.0.113.10's password: ", true)]
    [InlineData("(root@203.0.113.10) Password: ", true)]
    [InlineData("Enter passphrase for key '/home/user/.ssh/id_ed25519': ", false)]
    [InlineData("Are you sure you want to continue connecting (yes/no/[fingerprint])? ", false)]
    [InlineData("New password: ", false)]
    public void Only_a_login_s_password_prompt_is_answered(string prompt, bool answered)
    {
        Assert.Equal(answered, AskpassPrompts.IsPassword(prompt));
    }

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }

        public void Advance(TimeSpan by)
        {
            _now += by;
        }
    }
}
