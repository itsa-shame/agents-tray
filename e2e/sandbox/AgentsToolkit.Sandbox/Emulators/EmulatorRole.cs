namespace AgentsToolkit.Sandbox.Emulators;

/// <summary>A program the emulator plays: its name (its log's too), the file names that play it, and how a run starts.</summary>
public sealed record EmulatorRole(string Name, Func<string, bool> PlaysFile, Func<EmulatorContext, IEmulator> Create);
