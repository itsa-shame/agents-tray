using System.Runtime.Versioning;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Core.Services.Subscriptions.Protection;

namespace AgentsTray.Core.Tests.Services.Subscriptions;

/// <summary>DPAPI exists only on Windows; elsewhere these tests have nothing to check.</summary>
public class DpapiTokenProtectorTests
{
    [Fact]
    public void Round_trips_and_hides_the_token()
    {
        if (!OperatingSystem.IsWindows()) return;

        var protector = new DpapiTokenProtector();
        const string token = "sk-ant-oat01-secret-value-0123456789";

        var cipher = protector.Protect(token);

        Assert.DoesNotContain("secret", cipher);
        Assert.Equal(token, protector.Unprotect(cipher));
    }

    [Fact]
    [SupportedOSPlatform("windows")] // the lambdas below hide the guard from the analyzer
    public void Garbage_fails_with_a_clear_exception()
    {
        if (!OperatingSystem.IsWindows()) return;

        var protector = new DpapiTokenProtector();
        Assert.Throws<TokenProtectionException>(() => protector.Unprotect("AAAA"));
        Assert.Throws<TokenProtectionException>(() => protector.Unprotect("%%% not base64"));
    }
}