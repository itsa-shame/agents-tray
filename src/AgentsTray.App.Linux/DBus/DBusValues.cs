using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.DBus;

/// <summary>
/// Writes one D-Bus value. <see cref="MessageWriter"/> is a mutable ref struct, so it always travels by
/// reference: a copy would put its bytes into the shared buffer while the original writer's position stays
/// behind, and the next value would overwrite them. The bus then sees a body that does not match its
/// signature and disconnects the sender.
/// </summary>
internal delegate void ValueWriter(ref MessageWriter writer);

/// <summary>A named property and how to write its value (a variant: signature, then the value).</summary>
internal readonly record struct DBusProperty(string Name, ValueWriter Write);

/// <summary>Replies and dictionaries shared by the StatusNotifierItem and the DBusMenu.</summary>
internal static class DBusValues
{
    public const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>Sends a method reply; a null signature means an empty body.</summary>
    public static void Reply(MethodContext context, string? signature, ValueWriter? write = null)
    {
        if (context.NoReplyExpected)
        {
            return;
        }

        var writer = context.CreateReplyWriter(signature);
        try
        {
            write?.Invoke(ref writer);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>a{sv}: each property's name, then its variant.</summary>
    public static void WriteDictionary(ref MessageWriter writer, IReadOnlyList<DBusProperty> properties)
    {
        var dictionary = writer.WriteDictionaryStart();
        foreach (var property in properties)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString(property.Name);
            property.Write(ref writer);
        }

        writer.WriteDictionaryEnd(dictionary);
    }

    /// <summary>org.freedesktop.DBus.Properties Get / GetAll over a fixed property list (read-only, so no Set).</summary>
    public static void ReplyProperties(MethodContext context, IReadOnlyList<DBusProperty> properties)
    {
        switch (context.Request.MemberAsString)
        {
            case "GetAll":
                Reply(context, "a{sv}", (ref MessageWriter writer) => WriteDictionary(ref writer, properties));
                break;
            case "Get":
                var reader = context.Request.GetBodyReader();
                reader.ReadString();
                var name = reader.ReadString();
                var found = properties.FirstOrDefault(p => p.Name == name);
                if (found.Write is null)
                {
                    context.ReplyError("org.freedesktop.DBus.Error.UnknownProperty", name);
                    return;
                }

                Reply(context, "v", found.Write);
                break;
            default:
                context.ReplyUnknownMethodError();
                break;
        }
    }
}
