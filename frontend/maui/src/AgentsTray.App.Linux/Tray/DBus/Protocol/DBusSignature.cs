namespace AgentsTray.App.Linux.Tray.DBus.Protocol;

/// <summary>D-Bus type signatures: a body's signature is its values' complete types one after another ("u(ia{sv}av)").</summary>
internal static class DBusSignature
{
    private const string BasicCodes = "ybnqiuxtdsogh";

    /// <summary>The complete types in order; a malformed signature is <see cref="InvalidDataException" />.</summary>
    public static IReadOnlyList<string> Split(string signature)
    {
        var types = new List<string>();
        for (var start = 0; start < signature.Length;)
        {
            var end = EndOf(signature, start);
            types.Add(signature[start..end]);
            start = end;
        }

        return types;
    }

    /// <summary>Where the complete type that starts at <paramref name="start" /> ends (exclusive).</summary>
    private static int EndOf(string signature, int start)
    {
        if (start >= signature.Length) throw Malformed(signature);

        return signature[start] switch
        {
            'a' => EndOf(signature, start + 1),
            '(' => EndOfGroup(signature, start + 1, ')'),
            '{' => EndOfGroup(signature, start + 1, '}'),
            'v' => start + 1,
            var code when BasicCodes.Contains(code) => start + 1,
            _ => throw Malformed(signature)
        };
    }

    private static int EndOfGroup(string signature, int start, char close)
    {
        var next = start;
        while (next < signature.Length && signature[next] != close) next = EndOf(signature, next);

        return next < signature.Length ? next + 1 : throw Malformed(signature);
    }

    private static InvalidDataException Malformed(string signature)
    {
        return new InvalidDataException($"Malformed D-Bus signature \"{signature}\"");
    }
}