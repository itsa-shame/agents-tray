using AgentsToolkit.Cli.Runner.Typing;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Tests.Runner.Typing;

/// <summary>One attempt to paste a prompt, on a console that plays the agent.</summary>
public sealed class PromptTypingTests
{
    private const string Prompt = "Fix the login page";
    private const string Folded = "[Pasted text #1 +9 lines]";

    [Fact]
    public void A_ready_input_shows_the_prompt()
    {
        var console = new PlayedConsole { OnPaste = _ => "> " + Prompt };

        Assert.Equal(RunnerTyping.Typed, Type(console));
        Assert.Equal([PromptPaste.Of(Prompt)!], console.Pastes);
    }

    [Fact]
    public void Nothing_is_pasted_before_the_agent_reads_single_keys()
    {
        var console = new PlayedConsole { ReadsKeys = false };

        Assert.Equal(RunnerTyping.NotReady, Type(console));
        Assert.Empty(console.Pastes);
    }

    [Fact]
    public void A_question_that_ignores_the_paste_is_told_apart()
    {
        var console = new PlayedConsole { OnPaste = _ => null };

        Assert.Equal(RunnerTyping.Ignored, Type(console));
        Assert.Single(console.Pastes);
    }

    [Fact]
    public void A_paste_the_agent_has_not_read_yet_is_not_called_ignored()
    {
        var console = new PlayedConsole { OnPaste = _ => null, InputRead = false };

        Assert.Equal(RunnerTyping.Unread, Type(console));
    }

    [Fact]
    public void A_folded_prompt_is_pasted_again_where_that_unfolds_it()
    {
        var console = new PlayedConsole { OnPaste = count => count == 1 ? Folded : "> " + Prompt };

        Assert.Equal(RunnerTyping.Typed, Type(console, true));
        Assert.Equal(2, console.Pastes.Count);
    }

    [Fact]
    public void A_folded_prompt_stays_folded_elsewhere()
    {
        var console = new PlayedConsole { OnPaste = _ => Folded };

        Assert.Equal(RunnerTyping.Folded, Type(console));
        Assert.Single(console.Pastes);
    }

    [Fact]
    public void A_second_paste_that_unfolds_nothing_is_the_last()
    {
        var console = new PlayedConsole { OnPaste = _ => Folded };

        Assert.Equal(RunnerTyping.Folded, Type(console, true));
        Assert.Equal(2, console.Pastes.Count);
    }

    [Fact]
    public void A_prompt_a_question_covers_is_not_typed_and_not_pasted_again_once_it_is_back()
    {
        var console = new PlayedConsole { OnPaste = _ => "> " + Prompt };
        console.CoverAfter = 3;
        var typing = Typing(console);

        Assert.Equal(RunnerTyping.Ignored, typing.Type(Prompt, false, false).Outcome);
        console.Uncover();

        Assert.Equal(RunnerTyping.Typed, typing.Type(Prompt, false, false).Outcome);
        Assert.Single(console.Pastes);
    }

    [Theory]
    [InlineData("> " + Prompt)]
    [InlineData(Folded)]
    public void A_prompt_to_send_gets_one_Enter_once_it_has_stayed(string shown)
    {
        var console = new PlayedConsole { OnPaste = _ => shown };

        Assert.Equal(RunnerTyping.Sent, Typing(console).Type(Prompt, false, true).Outcome);
        Assert.Equal(1, console.Enters);
        Assert.Single(console.Pastes);
    }

    [Fact]
    public void Enter_is_never_pressed_on_a_question()
    {
        var ignoring = new PlayedConsole { OnPaste = _ => null };
        Assert.Equal(RunnerTyping.Ignored, Typing(ignoring).Type(Prompt, false, true).Outcome);

        var covering = new PlayedConsole { OnPaste = _ => "> " + Prompt, CoverAfter = 3 };
        var typing = Typing(covering);
        Assert.Equal(RunnerTyping.Ignored, typing.Type(Prompt, false, true).Outcome);
        Assert.Equal(0, ignoring.Enters + covering.Enters);

        covering.Uncover();
        Assert.Equal(RunnerTyping.Sent, typing.Type(Prompt, false, true).Outcome);
        Assert.Equal((1, 1), (covering.Enters, covering.Pastes.Count));
    }

    [Fact]
    public void A_question_that_comes_late_gets_no_Enter_where_a_prompt_left_to_the_user_counts_as_typed()
    {
        var times = new PromptTypingTimes
        {
            Show = TimeSpan.FromMilliseconds(60), Stay = TimeSpan.FromMilliseconds(20),
            StayToSend = TimeSpan.FromSeconds(1), Poll = TimeSpan.FromMilliseconds(5)
        };
        var left = new PlayedConsole { OnPaste = _ => "> " + Prompt, CoverAfter = 15 };
        var sent = new PlayedConsole { OnPaste = _ => "> " + Prompt, CoverAfter = 15 };

        Assert.Equal(RunnerTyping.Typed, new PromptTyping(left, times).Type(Prompt, false, false).Outcome);
        Assert.Equal(RunnerTyping.Ignored, new PromptTyping(sent, times).Type(Prompt, false, true).Outcome);
        Assert.Equal(0, sent.Enters);
    }

    [Fact]
    public void Without_the_right_to_send_no_Enter_is_pressed()
    {
        var console = new PlayedConsole { OnPaste = _ => "> " + Prompt };

        Type(console);

        Assert.Equal(0, console.Enters);
    }

    [Fact]
    public void A_prompt_a_question_threw_away_is_pasted_again()
    {
        var console = new PlayedConsole { OnPaste = count => count == 1 ? null : "> " + Prompt };
        var typing = Typing(console);

        Assert.Equal(RunnerTyping.Ignored, typing.Type(Prompt, false, false).Outcome);
        Assert.Equal(RunnerTyping.Typed, typing.Type(Prompt, false, false).Outcome);
        Assert.Equal(2, console.Pastes.Count);
    }

    private static PromptTyping Typing(PlayedConsole console)
    {
        return new PromptTyping(console, new PromptTypingTimes
        {
            Show = TimeSpan.FromMilliseconds(60), Stay = TimeSpan.FromMilliseconds(60),
            StayToSend = TimeSpan.FromMilliseconds(60), Poll = TimeSpan.FromMilliseconds(5)
        });
    }

    private static RunnerTyping Type(PlayedConsole console, bool secondUnfolds = false)
    {
        return Typing(console).Type(Prompt, secondUnfolds, false).Outcome;
    }

    private sealed class PlayedConsole : IRunnerConsole
    {
        public bool ReadsKeys { get; init; } = true;

        public bool InputRead { get; init; } = true;

        /// <summary>The input's text after the nth paste; null leaves the screen as it is.</summary>
        public Func<int, string?> OnPaste { get; init; } = _ => null;

        public List<string> Pastes { get; } = [];

        public int Enters { get; private set; }

        /// <summary>A question covers the input after so many looks at the paste; null: never.</summary>
        public int? CoverAfter { get; set; }

        private string _screen = "Welcome";
        private int _looks;

        public string Screen()
        {
            return Pastes.Count > 0 && ++_looks > CoverAfter ? "Update now?" : _screen;
        }

        public void Uncover()
        {
            CoverAfter = null;
        }

        public void Write(string text)
        {
            Pastes.Add(text);
            if (OnPaste(Pastes.Count) is { } shown) _screen = "Welcome\n" + shown;
        }

        public void PressEnter()
        {
            Enters++;
        }
    }
}
