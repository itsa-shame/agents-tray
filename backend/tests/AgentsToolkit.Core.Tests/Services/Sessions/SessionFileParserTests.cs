using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class SessionFileParserTests
{
    private const string Sample = """
                                  {"pid":24120,"sessionId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee","cwd":"C:\\Users\\user",
                                   "startedAt":1794916856594,"procStart":"134393904532833804","version":"2.1.326","kind":"interactive",
                                   "entrypoint":"cli","name":"user-e6","nameSource":"derived","status":"busy","updatedAt":1794916871412}
                                  """;

    [Trait("Paths", "Windows")]
    [Fact]
    public void Reads_the_fields_claude_code_writes()
    {
        var file = SessionFileParser.Parse(Sample);

        Assert.NotNull(file);
        Assert.Equal(24120, file.Pid);
        Assert.Equal("aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee", file.SessionId);
        Assert.Equal(@"C:\Users\user", file.Cwd);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1794916856594), file.StartedAt);
        Assert.Equal(134393904532833804L, file.ProcStart);
        Assert.Equal("user-e6", file.Name);
        Assert.False(file.NameIsCustom);
        Assert.Equal(SessionStatus.Busy, file.Status);
        Assert.Equal("interactive", file.Kind);
    }

    [Theory]
    [InlineData("idle", SessionStatus.Idle)]
    [InlineData("busy", SessionStatus.Busy)]
    [InlineData("waiting", SessionStatus.Waiting)]
    [InlineData("shell", SessionStatus.Idle)]
    [InlineData("dreaming", SessionStatus.Unknown)]
    public void Maps_statuses(string status, SessionStatus expected)
    {
        var json = Sample.Replace("\"busy\"", $"\"{status}\"");
        Assert.Equal(expected, SessionFileParser.Parse(json)!.Status);
    }

    [Fact]
    public void A_name_the_user_chose_is_custom()
    {
        var json = Sample.Replace("\"derived\"", "\"user\"");
        Assert.True(SessionFileParser.Parse(json)!.NameIsCustom);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"pid":0,"sessionId":"abc"}""")]
    [InlineData("""{"pid":12,"sessionId":"../../etc"}""")]
    [InlineData("""{"pid":12}""")]
    [InlineData("""{"pid":"12","sessionId":"abc"}""")]
    public void Rejects_broken_or_unsafe_files(string json)
    {
        Assert.Null(SessionFileParser.Parse(json));
    }

    [Fact]
    public void Tolerates_missing_optional_fields_and_caps_long_text()
    {
        var json = $$"""{"pid":7,"sessionId":"abc","name":"{{new string('x', 5000)}}","cwd":"relative\\path"}""";
        var file = SessionFileParser.Parse(json);

        Assert.NotNull(file);
        Assert.Equal(200, file.Name.Length);
        Assert.Equal("", file.Cwd);
        Assert.Null(file.ProcStart);
        Assert.Equal(SessionStatus.Unknown, file.Status);
    }
}