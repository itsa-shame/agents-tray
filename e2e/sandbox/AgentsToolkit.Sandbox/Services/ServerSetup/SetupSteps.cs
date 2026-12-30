using AgentsToolkit.Sandbox.Services.ServerSetup.Models;
using AgentsToolkit.Sandbox.Services.ServerSide;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     What each setup script does on a fake server, in the lines the tray reads (lib.sh's <c>agents-toolkit-&lt;kind&gt;:</c>
///     marks) and in the server's state: the probe's facts and record, the root check, the record written, packages
///     added, the service user and its key, linger (unavailable without systemd), the helper and its rule, an agent
///     installed (<see cref="AgentInstall" />), the helper's update and clean (<see cref="HelperSteps" />).
/// </summary>
public sealed class SetupSteps(ServerSession session)
{
    private const int Foreign = 70;
    private const int UserTaken = 71;
    private const int Broken = 72;

    /// <summary>A job's mark while it runs (a cut session started it; a retry with its token follows it).</summary>
    private const int Running = -1;

    /// <summary>The step's exit code once its lines are printed.</summary>
    public int Play(StepScript script)
    {
        return script.Kind switch
        {
            StepKind.Probe => Probe(),
            StepKind.RootCheck => Marked("agents-toolkit-fact: uid=0"),
            StepKind.Prepare => Prepare(script.Parameter("owner") ?? ""),
            StepKind.Packages => Job(script, Packages),
            StepKind.ServiceUser => ServiceUser(script.Parameter("owner") ?? "", script.Parameter("key") ?? ""),
            StepKind.Linger => Linger(),
            StepKind.InstallHelper => InstallHelper(script.Parameter("owner") ?? ""),
            StepKind.Agent => Job(script, () => new AgentInstall(session).Install(script.Parameter("command") ?? "")),
            StepKind.Helper => Job(script, () => new HelperSteps(session).Run(script.HelperWords)),
            _ => Unknown()
        };
    }

    /// <summary>A step whose session the scenario cuts: it starts (a job is left running and finishes), then ssh loses it.</summary>
    public void StartCut(StepScript script)
    {
        session.Print("agents-toolkit-step: start");
        if (TokenOf(script) is not { } token) return;

        session.Print("agents-toolkit-job: started");
        session.Update(state => state with { Jobs = new Dictionary<string, int>(state.Jobs) { [token] = Running } });
    }

    private int Probe()
    {
        var state = session.State();
        var scenario = session.Scenario;
        var login = scenario.LoginOf(session.User);
        var sudo = login?.Access != RootAccessKind.NoSudo || state.Packages.Contains("sudo");
        var missing = scenario.MissingPackages.Except(state.Packages).ToList();
        if (!sudo) missing.Add("sudo");
        session.Print("agents-toolkit-step: start");
        Fact("os-id", scenario.Os.Id);
        Fact("os-version", scenario.Os.Version);
        Fact("os-name", scenario.Os.Name);
        Fact("machine", scenario.Os.Machine);
        Fact("glibc", scenario.Os.Glibc);
        Fact("free-kb", scenario.Os.FreeKb.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Fact("systemd", scenario.Os.Systemd ? "yes" : "no");
        Fact("sudo", sudo ? "yes" : "no");
        Fact("service-user", state.ServiceUser ? "yes" : "no");
        Fact("missing", string.Join(',', missing));
        Fact("record", state.Record is null ? "no" : "yes");
        if (state.Record is { } record)
            foreach (var line in InstallRecordText.Lines(record))
                session.Print("agents-toolkit-record: " + line);
        return 0;
    }

    private int Prepare(string owner)
    {
        session.Print("agents-toolkit-step: start");
        var state = session.State();
        if (state.Record is { } record)
        {
            if (record.Owner != owner) return Refuse("foreign", "the server part belongs to another tray install", Foreign);

            session.Print($"the install record is this tray's (build {(record.Build.Length > 0 ? record.Build : "none")}, {record.State})");
            return 0;
        }

        if (state.ServiceUser)
            return Refuse("user-taken", $"an account named {ServerScenario.ServiceUser} exists and the tray did not create it", UserTaken);

        session.Update(now => now with { Record = new InstallRecordState(owner) { UpdatedAt = InstallRecordText.Now() } });
        session.Print("wrote the install record");
        return 0;
    }

    private int Packages()
    {
        var missing = session.Scenario.MissingPackages.ToList();
        var state = session.State();
        if (session.Scenario.LoginOf(session.User)?.Access == RootAccessKind.NoSudo) missing.Add("sudo");
        var added = missing.Except(state.Packages).ToList();
        foreach (var name in added) session.Print($"Setting up {name} ...");
        session.Update(now => now with
        {
            Packages = [.. now.Packages, .. added],
            Record = now.Record is { } record ? record with { PackagesAdded = [.. record.PackagesAdded, .. added] } : null
        });
        return 0;
    }

    private int ServiceUser(string owner, string key)
    {
        session.Print("agents-toolkit-step: start");
        var state = session.State();
        if (state.Record is not { } record) return Refuse("broken", "the install record does not read", Broken);
        if (record.Owner != owner) return Refuse("foreign", "the server part belongs to another tray install", Foreign);
        if (state.ServiceUser && !record.UserCreated)
            return Refuse("user-taken", $"an account named {ServerScenario.ServiceUser} exists and the tray did not create it", UserTaken);

        session.Print(state.ServiceUser ? $"the account {ServerScenario.ServiceUser} is there" : $"created the account {ServerScenario.ServiceUser}");
        session.Update(now => now with { ServiceUser = true, Record = now.Record! with { UserCreated = true } });
        var keys = Path.Combine(session.Server.Home, ".ssh", "authorized_keys");
        Directory.CreateDirectory(Path.GetDirectoryName(keys)!);
        if (!File.Exists(keys) || !File.ReadAllLines(keys).Contains(key)) File.AppendAllText(keys, key + "\n");
        session.Print("the key is authorized");
        return 0;
    }

    private int Linger()
    {
        session.Print("agents-toolkit-step: start");
        if (!session.Scenario.Os.Systemd)
        {
            session.Print("agents-toolkit-result: unavailable");
            session.Print("systemd does not run here: no linger");
            return 0;
        }

        session.Update(now => now with { Linger = true, Record = now.Record is { } record ? record with { LingerSet = true } : null });
        session.Print($"linger is on for {ServerScenario.ServiceUser}");
        return 0;
    }

    private int InstallHelper(string owner)
    {
        session.Print("agents-toolkit-step: start");
        var state = session.State();
        if (state.Record is not { } record) return Refuse("broken", "the install record does not read", Broken);
        if (record.Owner != owner) return Refuse("foreign", "the server part belongs to another tray install", Foreign);

        session.Update(now => now with { Helper = true });
        session.Print("installed /usr/local/lib/agents-toolkit-remote/agents-toolkit-remote and /etc/sudoers.d/agents-toolkit-remote");
        return 0;
    }

    /// <summary>A job step: started, or followed when its token ran before (a session cut while it ran), then its end.</summary>
    private int Job(StepScript script, Func<int> body)
    {
        session.Print("agents-toolkit-step: start");
        var token = TokenOf(script);
        if (token is not null && session.State().Jobs.TryGetValue(token, out var done) && done != Running)
        {
            session.Print("agents-toolkit-job: following");
            session.Print("agents-toolkit-job: finished");
            return done;
        }

        // A job a cut session left running is followed to its end: its work happens now.
        session.Print(token is not null && session.State().Jobs.ContainsKey(token) ? "agents-toolkit-job: following" : "agents-toolkit-job: started");
        var code = body();
        if (token is not null)
            session.Update(state => state with { Jobs = new Dictionary<string, int>(state.Jobs) { [token] = code } });
        session.Print("agents-toolkit-job: finished");
        return code;
    }

    private static string? TokenOf(StepScript script)
    {
        return script.Kind == StepKind.Helper && script.HelperWords.Count > 1
            ? script.HelperWords[1]
            : script.Parameter("job_token");
    }

    private int Unknown()
    {
        session.Error("agents-toolkit: the fake server does not know this script");
        return 1;
    }

    private int Marked(string line)
    {
        session.Print("agents-toolkit-step: start");
        session.Print(line);
        return 0;
    }

    private void Fact(string name, string value)
    {
        session.Print($"agents-toolkit-fact: {name}={value}");
    }

    private int Refuse(string reason, string sentence, int code)
    {
        session.Print("agents-toolkit-refused: " + reason);
        session.Error("agents-toolkit: " + sentence);
        return code;
    }
}
