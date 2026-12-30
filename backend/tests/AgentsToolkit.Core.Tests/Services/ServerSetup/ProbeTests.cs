using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Tests.Services.Remote;
using AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class ProbeTests : IDisposable
{
    private readonly SetupFixture _setup = new();

    public void Dispose()
    {
        _setup.Dispose();
    }

    [Fact]
    public async Task A_login_that_reaches_root_opens_a_session_and_the_facts_come_back()
    {
        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());

        Assert.Null(probe.Failure);
        Assert.Matches("^[0-9a-f]{32}$", probe.Session);
        Assert.Equal(RootAccess.SudoPassword, probe.RootAccess);
        Assert.Equal("debian", probe.OsId);
        var calls = _setup.Ssh.Calls;
        Assert.True(calls[0].Is(StepScripts.Probe) && !calls[0].AsRoot && calls[0].Password == "");
        Assert.True(calls[1].Is(StepScripts.RootCheck) && calls[1].AsRoot && calls[1].Password == SetupFixture.Password);
        Assert.All(calls, call => Assert.DoesNotContain(SetupFixture.Password, string.Join(" ", call.Spec.Arguments)));
    }

    [Fact]
    public async Task A_login_the_server_refuses_leaves_no_session_and_forgets_the_password()
    {
        _setup.Ssh.Answer = _ => FakeSsh.Lost(255, "admin@203.0.113.10: Permission denied (publickey,password).");

        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());

        Assert.Equal(SetupFailureReason.AuthenticationFailed, probe.Failure?.Reason);
        Assert.Null(probe.Session);
        Assert.Single(_setup.Ssh.Calls); // a wrong password is never tried twice
        Assert.Null(_setup.Remote.Askpass.Answer(_setup.Remote.Tickets.Single().Reference));
    }

    [Fact]
    public async Task A_login_sudo_refuses_keeps_the_facts_and_says_why()
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.RootCheck)
            ? FakeSsh.Exit(1, "admin is not in the sudoers file.", "agents-toolkit-elevation: sudo-password")
            : _setup.Healthy(call);

        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());

        Assert.Equal(SetupFailureReason.NotAllowed, probe.Failure?.Reason);
        Assert.Null(probe.Session);
        Assert.Equal("debian", probe.OsId);
    }

    [Fact]
    public async Task A_key_login_without_the_sudo_password_sends_an_empty_line_and_hears_that_one_is_needed()
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.RootCheck)
            ? FakeSsh.Exit(RootWrapper.SudoNeedsPassword, "agents-toolkit: sudo needs a password")
            : _setup.Healthy(call);
        var key = Path.Combine(Path.GetDirectoryName(_setup.KeyFile)!, "id_ed25519");

        var probe = await _setup.Service.ProbeAsync(
            new SetupLogin(SetupFixture.Address, 22, "admin", SetupAuth.KeyFile) { IdentityFile = key });

        Assert.Equal(SetupFailureReason.SudoPasswordNeeded, probe.Failure?.Reason);
        Assert.Equal("", _setup.Ssh.Calls[1].Password);
        Assert.Contains("key", _setup.Ssh.Calls[1].Spec.Arguments);
    }

    [Fact]
    public async Task A_server_the_tray_cannot_set_up_still_opens_a_session_for_a_clean()
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.Probe)
            ? FakeSsh.Ok([.. SetupFixture.Facts().Select(line => line.Replace("os-version=12", "os-version=11"))])
            : _setup.Healthy(call);

        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());
        var setUp = await _setup.Service.SetUpAsync("run-1", probe.Session!, _setup.Request());

        Assert.Equal(SetupFailureReason.UnsupportedOs, probe.Failure?.Reason);
        Assert.Equal(SetupFailureReason.UnsupportedOs, setUp.Failure?.Reason);
        Assert.Equal(2, _setup.Ssh.Calls.Count); // nothing was changed on the server
    }

    [Fact]
    public async Task An_account_named_like_the_service_user_without_a_record_is_refused()
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.Probe)
            ? FakeSsh.Ok([.. SetupFixture.Facts().Select(line => line.Replace("service-user=no", "service-user=yes"))])
            : _setup.Healthy(call);

        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());

        Assert.Equal(SetupFailureReason.ServiceUserTaken, probe.Failure?.Reason);
    }

    [Theory]
    [InlineData("-oProxyCommand=x", "admin", SetupAuth.Password, "pw")]
    [InlineData("203.0.113.10", "-l", SetupAuth.Password, "pw")]
    [InlineData("203.0.113.10", "admin", SetupAuth.Password, null)]
    [InlineData("203.0.113.10", "admin", SetupAuth.Password, "two\nlines")]
    [InlineData("203.0.113.10", "admin", SetupAuth.KeyFile, null)]
    public async Task A_login_ssh_would_misread_or_that_lacks_what_its_kind_needs_is_refused(string address, string user,
        SetupAuth auth, string? password)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _setup.Service.ProbeAsync(new SetupLogin(address, 22, user, auth) { Password = password }));
        Assert.Empty(_setup.Ssh.Calls);
    }

    [Fact]
    public async Task A_session_ended_by_the_client_forgets_its_password()
    {
        var session = await _setup.OpenSessionAsync();
        var ticket = _setup.Remote.Tickets.Last();

        _setup.Service.EndSession(session);

        Assert.Null(_setup.Remote.Askpass.Answer(ticket.Reference));
        Assert.Equal(SetupFailureReason.SessionExpired,
            (await _setup.Service.SetUpAsync("run-1", session, _setup.Request())).Failure?.Reason);
    }

    [Fact]
    public void A_host_key_is_offered_then_trusted_only_while_the_server_still_presents_it()
    {
        var key = new HostKey("ssh-ed25519", HostKeyLinesTests.Ed25519, HostKeyLinesTests.Ed25519Fingerprint);
        _setup.Remote.Scan = new HostKeyScan([key], null);

        var offer = _setup.Service.HostKey(SetupFixture.Address, 22);
        var wrong = _setup.Service.TrustHostKey(SetupFixture.Address, 22, "SHA256:another");
        var trusted = _setup.Service.TrustHostKey(SetupFixture.Address, 22, offer.Fingerprint!);

        Assert.Equal(new HostKeyOffer(SetupFixture.Address, 22, false)
            { KeyType = "ssh-ed25519", Fingerprint = HostKeyLinesTests.Ed25519Fingerprint }, offer);
        Assert.False(wrong.Trusted);
        Assert.True(trusted.Trusted);
        Assert.Equal([key], _setup.Remote.Trusted);
    }

    [Fact]
    public void A_server_that_presents_no_key_says_why_by_kind()
    {
        _setup.Remote.Scan = new HostKeyScan([], "ssh: connect to host 203.0.113.10 port 22: Connection refused")
            { ProblemKind = SshFailureKind.Unreachable };

        var offer = _setup.Service.HostKey(SetupFixture.Address, 22);

        Assert.Equal(SetupFailureReason.Unreachable, offer.Failure?.Reason);
        Assert.Null(offer.Fingerprint);
    }
}
