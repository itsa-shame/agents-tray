using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.ServerSetup.Models;
using AgentsToolkit.Sandbox.Services.ServerSide;
using AgentsToolkit.Sandbox.Storage.Servers.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     The setup wrapper (Core's wrapper.sh) on a fake server: stdin is the password line, then exactly N bytes of the
///     step's script, checked by SHA-256; root mode elevates as the setup login allows (root, sudo without or with the
///     password, no sudo, not in sudoers), with sudo's measured texts for a refusal; then the step is played
///     (<see cref="SetupSteps" />) unless the scenario makes it slow, cut or fail. Every exit prints
///     <c>agents-toolkit-exit:N</c> as the wrapper's trap does; a cut session prints none and ssh ends as a lost connection.
/// </summary>
public sealed class WrapperPlayer(ServerSession session)
{
    public const int Damaged = 92;
    public const int NoPasswordLine = 91;
    public const int NoSudo = 93;
    public const int SudoNeedsPassword = 94;

    /// <summary>What the session's ssh exits with when the step's session was cut (no exit line).</summary>
    public const int Lost = -1;

    public async Task<int> RunAsync(int size, string sha256, bool asRoot)
    {
        var read = await ReadAsync(size);
        if (read is null)
        {
            session.Error("agents-toolkit: no password line");
            return Exit(NoPasswordLine);
        }

        var (password, bytes) = read.Value;
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != sha256)
        {
            session.Error("agents-toolkit: script damaged in transit");
            return Exit(Damaged);
        }

        var script = StepScripts.Read(Encoding.UTF8.GetString(bytes));
        var name = ScenarioName(script);
        var call = new JsonObject { ["step"] = name, ["root"] = asRoot };
        if (script.Kind == StepKind.Helper && HelperSteps.Call(script.HelperWords)["kinds"] is { } kinds)
            call["kinds"] = kinds.DeepClone();
        session.Record("step", call);
        if (asRoot && Elevate(password) is { } refused) return Exit(refused);

        return await PlayAsync(script, name);
    }

    /// <summary>The scenario's name of a step: the product's step names where a script is one step.</summary>
    public static string ScenarioName(StepScript script)
    {
        return script.Kind switch
        {
            StepKind.Probe => "probe",
            StepKind.RootCheck => "rootCheck",
            StepKind.Prepare => "prepare",
            StepKind.Packages => "packages",
            StepKind.ServiceUser => "serviceUser",
            StepKind.Linger => "linger",
            StepKind.InstallHelper => "helper",
            StepKind.Agent => "agent",
            StepKind.Helper when script.HelperWords is ["update", ..] => "record",
            StepKind.Helper => "clean",
            _ => "unknown"
        };
    }

    private async Task<int> PlayAsync(StepScript script, string name)
    {
        var behaviour = session.Scenario.StepOf(name);
        if (behaviour.DelayMs > 0) await Task.Delay(behaviour.DelayMs, session.Cut).ConfigureAwait(false);

        var steps = new SetupSteps(session);
        if (CutsNow(name, behaviour))
        {
            steps.StartCut(script);
            return Lost;
        }

        if (behaviour.FailExit is { } code)
        {
            session.Print("agents-toolkit-step: start");
            if (behaviour.FailRefused is { } reason) session.Print("agents-toolkit-refused: " + reason);
            session.Error(behaviour.FailError ?? "agents-toolkit: the step failed");
            return Exit(code);
        }

        return Exit(steps.Play(script));
    }

    /// <summary>Whether this run of the step is one the scenario cuts (counted in the state, so a retry gets through).</summary>
    private bool CutsNow(string name, ScenarioStep behaviour)
    {
        if (behaviour.CutTimes <= 0) return false;

        var cut = false;
        session.Update(state =>
        {
            var done = state.Cuts.GetValueOrDefault(name);
            cut = done < behaviour.CutTimes;
            return cut ? state with { Cuts = new Dictionary<string, int>(state.Cuts) { [name] = done + 1 } } : state;
        });
        return cut;
    }

    /// <summary>Why the login cannot run the script as root (the wrapper's code, after sudo's words); null: it can.</summary>
    private int? Elevate(string password)
    {
        var login = session.Scenario.LoginOf(session.User);
        var access = session.User == "root" ? RootAccessKind.Root : login?.Access ?? RootAccessKind.NotAllowed;
        switch (access)
        {
            case RootAccessKind.Root:
                session.Print("agents-toolkit-elevation: root");
                return null;
            case RootAccessKind.NoSudo:
                session.Error("agents-toolkit: no sudo");
                return NoSudo;
            case RootAccessKind.SudoNoPassword:
                session.Print("agents-toolkit-elevation: sudo-nopasswd");
                return null;
        }

        if (password.Length == 0)
        {
            session.Error("agents-toolkit: sudo needs a password");
            return SudoNeedsPassword;
        }

        session.Print("agents-toolkit-elevation: sudo-password");
        if (access == RootAccessKind.NotAllowed)
        {
            session.Error(login is { SudoRs: true }
                ? $"sudo-rs: I'm sorry {session.User}. I'm afraid I can't do that"
                : $"{session.User} is not in the sudoers file.");
            return 1;
        }

        if (password == login?.Password) return null;

        foreach (var line in login is { SudoRs: true }
                     ? new[] { "sudo-rs: Authentication failed, try again.", "sudo-rs: Maximum 3 incorrect authentication attempts" }
                     : ["Sorry, try again.", "sudo: no password was provided", "sudo: 1 incorrect password attempt"])
            session.Error(line);
        return 1;
    }

    /// <summary>The password line and the script's bytes; null when stdin ended before them.</summary>
    private async Task<(string Password, byte[] Script)?> ReadAsync(int size)
    {
        var line = new List<byte>();
        var one = new byte[1];
        while (true)
        {
            if (await session.Input.ReadAsync(one) == 0) return null;
            if (one[0] == '\n') break;
            line.Add(one[0]);
        }

        var script = new byte[size];
        var read = 0;
        while (read < size)
        {
            var count = await session.Input.ReadAsync(script.AsMemory(read));
            if (count == 0) return null;
            read += count;
        }

        session.Logger.LogDebug("wrapper: {Bytes} bytes of script, a password line of {Length}", size, line.Count);
        return (Encoding.UTF8.GetString(line.ToArray()), script);
    }

    private int Exit(int code)
    {
        session.Print("agents-toolkit-exit:" + code.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return code;
    }
}
