using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class TrayAnimationTests
{
    private static readonly Rgba Accent = new(0x00, 0x5F, 0xB8);

    private static TrayIconState Facts(int sessions = 3, int working = 0, int waiting = 0, int finished = 0)
    {
        return new TrayIconState(32, sessions, working, false, Accent) { Waiting = waiting, Finished = finished };
    }

    private static IReadOnlyList<TrayIconState> Frames(TrayIconState facts, int count = 40)
    {
        return Enumerable.Range(0, count).Select(tick => TrayAnimation.At(facts, tick)).ToList();
    }

    [Fact]
    public void Without_sessions_the_icon_is_the_mark_and_idle_ones_make_a_neutral_face()
    {
        Assert.Equal(RobotFace.Mark, TrayAnimation.Still(Facts(0)).Face);
        Assert.Equal(RobotFace.Neutral, TrayAnimation.Still(Facts()).Face);
        Assert.Equal(0, TrayAnimation.Still(Facts()).Lamp);
        Assert.False(TrayAnimation.Moves(Facts(0)));
        Assert.False(TrayAnimation.Moves(Facts()));
        Assert.Single(Frames(Facts()).Distinct());
    }

    [Fact]
    public void A_working_agent_rolls_its_eyes_and_rests_between_the_rolls()
    {
        var faces = Frames(Facts(working: 1)).Select(frame => frame.Face).ToList();

        Assert.True(TrayAnimation.Moves(Facts(working: 1)));
        Assert.Equal(RobotFace.EyesDown, faces[0]);
        Assert.Equal(
            [
                RobotFace.EyesDown, RobotFace.EyesLeft, RobotFace.EyesUpLeft, RobotFace.EyesUp, RobotFace.EyesUpRight,
                RobotFace.EyesRight
            ],
            faces.Distinct());
        Assert.True(faces.Count(face => face == RobotFace.EyesDown) > faces.Count / 3);
        Assert.All(Frames(Facts(working: 1)), frame => Assert.Equal(0, frame.Lamp));
    }

    [Fact]
    public void A_waiting_agent_is_surprised_under_a_pulsing_lamp_also_while_another_works()
    {
        foreach (var facts in new[] { Facts(waiting: 1), Facts(working: 1, waiting: 1, finished: 1) })
        {
            var frames = Frames(facts);

            Assert.True(TrayAnimation.Moves(facts));
            Assert.All(frames, frame => Assert.Equal(RobotFace.Surprised, frame.Face));
            Assert.True(frames.Select(frame => frame.Lamp).Distinct().Count() > 2);
            Assert.All(frames, frame => Assert.InRange(frame.Lamp, 0.16, 0.22));
        }
    }

    [Fact]
    public void A_finished_turn_lights_a_steady_lamp()
    {
        Assert.False(TrayAnimation.Moves(Facts(finished: 1)));
        Assert.Equal(RobotFace.Neutral, TrayAnimation.Still(Facts(finished: 1)).Face);
        Assert.True(TrayAnimation.Still(Facts(finished: 1)).Lamp > 0);
        Assert.Single(Frames(Facts(working: 1, finished: 1)).Select(frame => frame.Lamp).Distinct());
    }

    [Fact]
    public void Without_motion_each_state_still_has_a_look_of_its_own()
    {
        var looks = new[]
        {
            Facts(0), Facts(), Facts(working: 1), Facts(waiting: 1), Facts(finished: 1)
        }.Select(facts => TrayAnimation.Still(facts)).Select(state => (state.Face, state.Lamp > 0)).ToList();

        Assert.Equal(looks.Count, looks.Distinct().Count());
    }
}
