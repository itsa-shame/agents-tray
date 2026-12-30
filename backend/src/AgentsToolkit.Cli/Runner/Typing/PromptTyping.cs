using System.Diagnostics;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>
///     The attempts to paste a prompt into the agent's input, followed by Enter only when the caller may send. The
///     console's screen says whether it arrived: before its input an agent may ask something (trust the folder, sign in, update), and such a question
///     swallows a paste. Codex shows its input for a moment and then puts a question over it, so a prompt counts only
///     once it has stayed on the screen, and an attempt after one that did not stay first looks whether the prompt is
///     back. Enter is pressed only on a prompt that has stayed: on a question it would be an answer. Whether to try
///     again is the backend's to decide.
/// </summary>
/// <param name="times">The waits; null = <see cref="PromptTypingTimes" />'s own.</param>
/// <remarks>One attempt at a time.</remarks>
internal sealed class PromptTyping(IRunnerConsole console, PromptTypingTimes? times = null)
{
    private readonly Lock _gate = new();
    private readonly PromptTypingTimes _times = times ?? new PromptTypingTimes();
    private (string Text, PromptOnScreen OnScreen)? _pasted;

    /// <param name="secondUnfolds">The agent shows a folded paste in full when it is pasted once more (Claude Code).</param>
    /// <param name="send">Press Enter once the prompt has stayed on the screen.</param>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: an empty prompt.</exception>
    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        lock (_gate)
        {
            var typed = Attempt(text, secondUnfolds, send ? _times.StayToSend : _times.Stay);
            if (!send || typed is not (RunnerTyping.Typed or RunnerTyping.Folded)) return new RunnerTypeResult(typed);

            console.PressEnter();
            _pasted = null;
            return new RunnerTypeResult(RunnerTyping.Sent);
        }
    }

    private RunnerTyping Attempt(string text, bool secondUnfolds, TimeSpan stay)
    {
        if (PromptPaste.Of(text) is not { } paste)
            throw new BackendException(BackendErrorCode.InvalidArgument, "The prompt is empty.");

        if (!console.ReadsKeys) return RunnerTyping.NotReady;

        var earlier = _pasted is { } pasted && pasted.Text == text ? pasted.OnScreen : null;
        var prompt = earlier ?? new PromptOnScreen(text, console.Screen());
        if (earlier is null || Look(earlier) == PromptSight.None) console.Write(paste);
        _pasted = (text, prompt);
        var sight = WaitFor(prompt, sight => sight != PromptSight.None, _times.Show);
        if (sight == PromptSight.Folded && secondUnfolds)
        {
            console.Write(paste);
            sight = WaitFor(prompt, now => now == PromptSight.Shown, _times.Show);
        }

        if (sight != PromptSight.None) sight = Stays(prompt, sight, stay);
        return sight switch
        {
            PromptSight.Shown => RunnerTyping.Typed,
            PromptSight.Folded => RunnerTyping.Folded,
            _ => console.InputRead ? RunnerTyping.Ignored : RunnerTyping.Unread
        };
    }

    /// <summary>What is still there after a while; nothing when something was drawn over it.</summary>
    private PromptSight Stays(PromptOnScreen prompt, PromptSight sight, TimeSpan stay)
    {
        return WaitFor(prompt, now => now == PromptSight.None, stay) == PromptSight.None ? PromptSight.None : sight;
    }

    private PromptSight Look(PromptOnScreen prompt)
    {
        return prompt.Look(console.Screen());
    }

    /// <summary>What the screen shows once <paramref name="done" /> says so, or when the time is up.</summary>
    private PromptSight WaitFor(PromptOnScreen prompt, Func<PromptSight, bool> done, TimeSpan time)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var sight = Look(prompt);
            if (done(sight) || watch.Elapsed >= time) return sight;

            Thread.Sleep(_times.Poll);
        }
    }
}
