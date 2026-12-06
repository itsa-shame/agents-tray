namespace AgentsTray.App.Linux.Tray.DBus.Standard.Signals;

/// <summary>The bus daemon's NameOwnerChanged(name, old owner, new owner); an empty new owner means the name went away.</summary>
internal sealed record NameOwnerChangedSignal(string Name, string OldOwner, string NewOwner)
    : IDBusSignal<NameOwnerChangedSignal>
{
    public static string Interface => StandardNames.Bus;

    public static string Member => "NameOwnerChanged";

    public static NameOwnerChangedSignal Decode(IDBusReader reader)
    {
        return new NameOwnerChangedSignal(reader.ReadString(), reader.ReadString(), reader.ReadString());
    }

    public void Encode(IDBusWriter writer)
    {
        throw new NotImplementedException();
    }
}