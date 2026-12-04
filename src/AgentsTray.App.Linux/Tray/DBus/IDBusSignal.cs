namespace AgentsTray.App.Linux.Tray.DBus;

/// <summary>A signal: one this app sends (LayoutUpdated, NewIcon) or one it listens to (NameOwnerChanged).</summary>
internal interface IDBusSignal<TSelf> : IDBusMessage<TSelf>
    where TSelf : IDBusSignal<TSelf>
{
    static abstract string Interface { get; }

    static abstract string Member { get; }
}