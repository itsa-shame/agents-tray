namespace AgentsToolkit.Core.Services.Remote.Helpers;

/// <summary>A server's address as ssh takes it: an IPv6 address without the brackets a user may have typed around it.</summary>
public static class SshAddresses
{
    public static string Bare(string address)
    {
        return address is ['[', .., ']'] ? address[1..^1] : address;
    }
}
