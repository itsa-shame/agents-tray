using AgentsToolkit.Sandbox.Services.Ssh;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays OpenSSH's <c>ssh</c> (copied into the sandbox's <c>bin</c> and mapped from the system's path, which the tray
///     prefers: <c>System32\OpenSSH\ssh.exe</c>, <c>/usr/bin/ssh</c>): instead of connecting, it reaches a fake server of
///     the sandbox (<see cref="SshClient" />) and runs the command there. Its stdin and stdout are the session's, byte for
///     byte; only errors go to stderr. docs/testing/harness/remote.md lists what is real and what is played.
/// </summary>
public sealed class SshEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "ssh";

    public async Task<int> RunAsync()
    {
        await using var input = Console.OpenStandardInput();
        await using var output = Console.OpenStandardOutput();
        await using var errors = Console.OpenStandardError();
        var logger = context.Logs.CreateLogger<SshClient>();
        if (SshContext.FromProcess(logger) is not { } ssh) return SshMessages.Failure;

        return await new SshClient(input, output, errors, ssh, logger).RunAsync(context.Args);
    }
}
