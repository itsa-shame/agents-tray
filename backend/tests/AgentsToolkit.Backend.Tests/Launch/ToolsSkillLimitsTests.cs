using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.MachineHost.Launch;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>The skill tells the agents the limits the backend holds them to.</summary>
public sealed class ToolsSkillLimitsTests
{
    [Fact]
    public void The_skill_names_the_limits_as_they_are()
    {
        var (headless, times) = (new HeadlessLimits(), new OpenedSessionTimes());

        Assert.Equal(TimeSpan.FromHours(1), headless.Window);
        Assert.Contains(
            $"{OpenedSessions.MaxSessions} opened sessions in {times.Window.TotalMinutes:0} minutes, " +
            $"{headless.AtOnce} runs at once, {headless.InWindow} runs an hour", ToolsSkill.Text, StringComparison.Ordinal);
    }
}
