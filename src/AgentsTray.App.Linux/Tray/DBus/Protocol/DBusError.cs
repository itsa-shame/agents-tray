namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>An ERROR reply: the dispatcher sends it instead of a method return when a handler answers with one.</summary>
internal sealed record DBusError(string Name, string Message) : IDBusMessage
{
    private const string Prefix = "org.freedesktop.DBus.Error.";

    /// <summary>Not used: the dispatcher sends errors through Tmds' ReplyError, which writes the text itself.</summary>
    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }

    public static DBusError UnknownMethod(string? interfaceName, string member)
    {
        return new DBusError(Prefix + "UnknownMethod",
            $"No method {member} in {(string.IsNullOrEmpty(interfaceName) ? "any interface" : interfaceName)}");
    }

    public static DBusError UnknownInterface(string interfaceName)
    {
        return new DBusError(Prefix + "UnknownInterface", interfaceName);
    }

    public static DBusError UnknownProperty(string name)
    {
        return new DBusError(Prefix + "UnknownProperty", name);
    }

    public static DBusError PropertyReadOnly(string name)
    {
        return new DBusError(Prefix + "PropertyReadOnly", name);
    }

    /// <summary>The call's body does not match the method's arguments.</summary>
    public static DBusError InvalidArgs(string message)
    {
        return new DBusError(Prefix + "InvalidArgs", message);
    }

    /// <summary>The handler failed; the details are in the app's log.</summary>
    public static DBusError Failed(string message)
    {
        return new DBusError(Prefix + "Failed", message);
    }
}