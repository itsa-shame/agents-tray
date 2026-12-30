using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Flows;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class UpdateAndCleanTests : IDisposable
{
    private static readonly Machine Build = Machine.Server("build-server", "Build server",
        new SshEndpoint(SetupFixture.Address, 22, "agents-toolkit", null), "0.9.0+2222222");

    private readonly SetupFixture _setup = new();

    public UpdateAndCleanTests()
    {
        _setup.Store.Save(Build);
    }

    public void Dispose()
    {
        _setup.Dispose();
    }

    [Fact]
    public async Task An_update_sends_the_archive_has_the_helper_record_it_and_stores_the_build()
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.Probe)
            ? FakeSsh.Ok(SetupFixture.Facts("yes", ProbeFactsTests.Record(_setup.Owner, "0.9.0+2222222", "installed")))
            : _setup.Healthy(call);

        var outcome = await _setup.Service.UpdateAsync("run-1", Build.Id);

        Assert.Null(outcome.Failure);
        Assert.Equal(SetupFixture.Build, Assert.Single(_setup.Store.Servers.Items).KnownBuild);
        var calls = _setup.Ssh.Calls;
        Assert.All(calls, call => Assert.Contains("server", call.Spec.Arguments));
        Assert.Contains(calls, call => call.Command.Contains("agents-toolkit-upload", StringComparison.Ordinal));
        Assert.Contains(calls, call => Words(call.Command) == $"sudo -n {ServerNames.Current.HelperPath} update");
        Assert.All(calls, call => Assert.True(string.IsNullOrEmpty(call.Password)));
    }

    [Theory]
    [InlineData("fedcba9876543210fedcba9876543210", SetupFailureReason.ForeignInstall)]
    [InlineData(null, SetupFailureReason.NotInstalled)]
    public async Task An_update_of_a_server_part_that_is_not_this_install_s_is_refused(string? owner,
        SetupFailureReason reason)
    {
        _setup.Ssh.Answer = call => call.Is(StepScripts.Probe)
            ? FakeSsh.Ok(owner is null
                ? SetupFixture.Facts()
                : SetupFixture.Facts("yes", ProbeFactsTests.Record(owner, "0.9.0+2222222", "installed")))
            : _setup.Healthy(call);

        var outcome = await _setup.Service.UpdateAsync("run-1", Build.Id);

        Assert.Equal(reason, outcome.Failure?.Reason);
        Assert.Single(_setup.Ssh.Calls);
    }

    [Fact]
    public async Task A_clean_through_the_helper_names_the_data_ticked_and_forgets_the_machine()
    {
        _setup.Ssh.Answer = call => call.Command.Contains("'clean'", StringComparison.Ordinal)
            ? FakeSsh.Ok("removed the helper and its sudoers rule", "agents-toolkit-kept: libssl3")
            : FakeSsh.Exit(0, "");

        var outcome = await _setup.Service.CleanAsync("run-1", Build.Id, null, new CleanData(false, true, true));

        Assert.Null(outcome.Failure);
        Assert.Equal(["libssl3"], outcome.KeptPackages);
        Assert.Empty(_setup.Store.Servers.Items);
        Assert.Equal($"sudo -n {ServerNames.Current.HelperPath} clean transcripts projects", Words(_setup.Ssh.Calls[0].Command));
        Assert.Equal($"test ! -e {ServerNames.Current.HelperPath}", Words(_setup.Ssh.Calls[1].Command));
    }

    [Fact]
    public async Task A_full_clean_through_the_helper_waits_until_the_account_refuses_the_key()
    {
        var logins = 0;
        _setup.Ssh.Answer = call => call.Command.Contains("'clean'", StringComparison.Ordinal)
            ? FakeSsh.Ok("agents-toolkit-result: user-removal-pending")
            : logins++ == 0
                ? FakeSsh.Exit(0, "")
                : FakeSsh.Lost(255, "agents-toolkit@203.0.113.10: Permission denied (publickey).");

        var outcome = await _setup.Service.CleanAsync("run-1", Build.Id, null, CleanData.Everything);

        Assert.Null(outcome.Failure);
        Assert.Equal(3, _setup.Ssh.Calls.Count);
    }

    [Fact]
    public async Task A_confirming_login_that_meets_the_removal_half_way_is_not_taken_for_a_failure()
    {
        var logins = 0;
        _setup.Ssh.Answer = call => call.Command.Contains("'clean'", StringComparison.Ordinal)
            ? FakeSsh.Ok("agents-toolkit-result: user-removal-pending")
            : logins++ == 0
                ? FakeSsh.Lost(-1, "close - IO is still pending on closed socket. read:1, write:1, io:0x1")
                : FakeSsh.Lost(255, "agents-toolkit@203.0.113.10: Permission denied (publickey).");

        var outcome = await _setup.Service.CleanAsync("run-1", Build.Id, null, CleanData.Everything);

        Assert.Null(outcome.Failure);
        Assert.Equal(3, _setup.Ssh.Calls.Count);
    }

    [Fact]
    public async Task A_helper_sudo_refuses_is_reported_so_that_a_setup_login_cleans()
    {
        _setup.Ssh.Answer = _ => FakeSsh.Exit(1, "sudo: a password is required");

        var outcome = await _setup.Service.CleanAsync("run-1", Build.Id, null, CleanData.Everything);

        Assert.Equal(SetupFailureReason.HelperRefused, outcome.Failure?.Reason);
        Assert.Single(_setup.Store.Servers.Items);
    }

    [Fact]
    public async Task A_clean_through_a_session_runs_the_helper_s_text_as_root_and_keeps_the_session_when_it_succeeded()
    {
        var session = await _setup.OpenSessionAsync();
        _setup.Ssh.Answer = call => call.IsHelperRun("clean") ? FakeSsh.Ok() : _setup.Healthy(call);

        var outcome = await _setup.Service.CleanAsync("run-1", null, session, CleanData.Everything);

        Assert.Null(outcome.Failure);
        var clean = Assert.Single(_setup.Ssh.Calls, call => call.IsHelperRun("clean"));
        Assert.True(clean.AsRoot);
        Assert.Equal(SetupFixture.Password, clean.Password);
        Assert.Contains("'sign-ins' 'transcripts' 'projects'", clean.Script);
        Assert.Empty(_setup.Store.Servers.Items); // the stored server of that address and port is forgotten
        Assert.NotNull(_setup.Remote.Askpass.Answer(_setup.Remote.Tickets.Last().Reference));
    }

    [Fact]
    public async Task After_a_clean_through_a_session_its_setup_goes_on_where_the_probe_found_another_install()
    {
        const string other = "0123456789abcdef0123456789abcdef";
        var cleaned = false;
        _setup.Ssh.Answer = call =>
        {
            if (call.IsHelperRun("clean"))
            {
                cleaned = true;
                return FakeSsh.Ok();
            }

            return call.Is(StepScripts.Probe)
                ? FakeSsh.Ok(cleaned
                    ? SetupFixture.Facts()
                    : SetupFixture.Facts("yes", ProbeFactsTests.Record(other, "0.9.0+2222222", "installed")))
                : _setup.Healthy(call);
        };
        var probe = await _setup.Service.ProbeAsync(SetupFixture.Login());
        Assert.Equal(SetupFailureReason.ForeignInstall, probe.Failure?.Reason);

        var clean = await _setup.Service.CleanAsync("run-1", null, probe.Session, CleanData.Everything);
        var setUp = await _setup.Service.SetUpAsync("run-2", probe.Session!, _setup.Request());

        Assert.Null(clean.Failure);
        Assert.Null(setUp.Failure);
        Assert.NotNull(setUp.Machine);
    }

    [Fact]
    public void A_session_s_probe_after_a_clean_reads_the_clean_s_look_and_keeps_the_way_to_root()
    {
        var before = new MachineProbe
        {
            Session = "session-1", RootAccess = RootAccess.SudoPassword,
            Failure = new SetupFailure(SetupFailureReason.ForeignInstall, "0.9.0+2222222"),
            Existing = new ExistingInstall(ExistingInstallKind.Foreign)
        };

        var after = CleanFlow.ProbeAfter(before, StepOutput.Of(SetupFixture.Facts()), _setup.Owner, SetupFixture.Build);

        Assert.Null(after.Failure);
        Assert.Null(after.Existing);
        Assert.Equal(RootAccess.SudoPassword, after.RootAccess);
        Assert.Equal("session-1", after.Session);
        Assert.Equal(["tmux", "git"], after.MissingPackages);
    }

    [Fact]
    public async Task A_clean_through_a_session_that_fails_ends_the_session()
    {
        var session = await _setup.OpenSessionAsync();
        _setup.Ssh.Answer = call => call.IsHelperRun("clean") ? FakeSsh.Exit(1, "", "agents-toolkit-step: start") : _setup.Healthy(call);

        var outcome = await _setup.Service.CleanAsync("run-1", null, session, CleanData.Everything);

        Assert.Equal(SetupFailureReason.StepFailed, outcome.Failure?.Reason);
        Assert.Null(_setup.Remote.Askpass.Answer(_setup.Remote.Tickets.Last().Reference));
    }

    [Fact]
    public async Task A_clean_names_a_server_or_a_session()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _setup.Service.CleanAsync("run-1", null, null, CleanData.Everything));
        await Assert.ThrowsAsync<ArgumentException>(() => _setup.Service.CleanAsync("run 1", Build.Id, null, CleanData.Everything));
        await Assert.ThrowsAsync<ArgumentException>(() => _setup.Service.UpdateAsync("run-1", "unknown"));
    }

    [Fact]
    public void A_removed_server_is_forgotten_with_its_host_key_unless_another_server_shares_its_address()
    {
        _setup.Store.Save(Build with { Id = "twin", Name = "Twin" });

        _setup.Service.Remove(Build.Id);
        Assert.Empty(_setup.Remote.Forgotten);
        _setup.Service.Remove("twin");

        Assert.Empty(_setup.Store.Servers.Items);
        Assert.Equal([(SetupFixture.Address, 22)], _setup.Remote.Forgotten);
        Assert.Throws<ArgumentException>(() => _setup.Service.Remove("twin"));
    }

    [Fact]
    public void A_renamed_server_keeps_its_id_and_endpoint_and_takes_a_checked_name_only()
    {
        var renamed = _setup.Service.Rename(Build.Id, "  build box  ");

        Assert.Equal("build box", renamed.Name);
        Assert.Equal(Build with { Name = "build box" }, _setup.Store.Servers.Find(Build.Id));
        Assert.Throws<ArgumentException>(() => _setup.Service.Rename(Build.Id, " "));
        Assert.Throws<ArgumentException>(() => _setup.Service.Rename(Build.Id, "two\nlines"));
        Assert.Throws<ArgumentException>(() => _setup.Service.Rename(Build.Id, new string('x', 41)));
        Assert.Throws<ArgumentException>(() => _setup.Service.Rename("unknown", "lab"));
        Assert.Equal("build box", _setup.Store.Servers.Find(Build.Id)?.Name);
    }

    /// <summary>A reporting command's words, its job token left out: <c>exec sh -c '…; echo agents-toolkit-exit:$?'</c>.</summary>
    private static string Words(string command)
    {
        var end = command.IndexOf("; echo agents-toolkit-exit", StringComparison.Ordinal);
        if (!command.StartsWith("exec sh -c '", StringComparison.Ordinal) || end < 0) return "";

        var inner = command["exec sh -c '".Length..end];
        var words = inner.Replace("'\\''", "", StringComparison.Ordinal).Split(' ');
        return string.Join(' ', words.Where(word => !System.Text.RegularExpressions.Regex.IsMatch(word, "^[0-9a-f]{32}$")));
    }

    [Theory]
    [InlineData("no", null, false, true)]
    [InlineData("yes", "cleaned", false, true)]
    [InlineData("yes", "installed", false, false)]
    [InlineData("no", null, true, true)]
    [InlineData("yes", "cleaned", true, false)]
    public void A_look_after_a_clean_shows_it_went_as_asked(string record, string? state, bool everything, bool cleaned)
    {
        var lines = state is null
            ? SetupFixture.Facts(record)
            : SetupFixture.Facts(record, ProbeFactsTests.Record(_setup.Owner, "", state));

        var look = StepOutput.Of(lines);

        Assert.Equal(cleaned, CleanFlow.IsCleaned(look, everything ? CleanData.Everything : new CleanData(true, false, false),
            new ExistingInstall(ExistingInstallKind.Current) { UserCreated = true }));
    }
}
