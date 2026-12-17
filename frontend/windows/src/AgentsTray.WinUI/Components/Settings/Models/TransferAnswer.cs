using AgentsTray.Domain.Transfer;

namespace AgentsTray.WinUI.Components.Settings.Models;

/// <summary>What a copy between agents answered: the report, or the error text.</summary>
public sealed record TransferAnswer(TransferReport? Report, string? Error);
