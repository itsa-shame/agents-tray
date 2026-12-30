using System.Text;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

/// <summary>Splits a Windows command line the way CommandLineToArgvW and the C runtime do.</summary>
public static class WindowsCommandLine
{
    public static IReadOnlyList<string> Split(string commandLine)
    {
        var arguments = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;
        var i = 0;
        // argv[0] ends at the first space outside quotes; backslashes are literal in it.
        while (i < commandLine.Length && (inQuotes || !char.IsWhiteSpace(commandLine[i])))
        {
            if (commandLine[i] == '"')
                inQuotes = !inQuotes;
            else
                current.Append(commandLine[i]);

            hasToken = true;
            i++;
        }

        Flush(arguments, current, ref hasToken);
        inQuotes = false;
        while (i < commandLine.Length)
        {
            var c = commandLine[i];
            if (char.IsWhiteSpace(c) && !inQuotes)
            {
                Flush(arguments, current, ref hasToken);
                i++;
                continue;
            }

            hasToken = true;
            if (c == '\\')
            {
                var slashes = 0;
                while (i < commandLine.Length && commandLine[i] == '\\')
                {
                    slashes++;
                    i++;
                }

                if (i < commandLine.Length && commandLine[i] == '"')
                {
                    current.Append('\\', slashes / 2);
                    if (slashes % 2 == 1)
                    {
                        current.Append('"');
                        i++;
                    }
                }
                else
                {
                    current.Append('\\', slashes);
                }

                continue;
            }

            if (c == '"')
            {
                if (inQuotes && i + 1 < commandLine.Length && commandLine[i + 1] == '"')
                {
                    current.Append('"');
                    i += 2;
                    continue;
                }

                inQuotes = !inQuotes;
                i++;
                continue;
            }

            current.Append(c);
            i++;
        }

        Flush(arguments, current, ref hasToken);
        return arguments;
    }

    private static void Flush(List<string> arguments, StringBuilder current, ref bool hasToken)
    {
        if (hasToken) arguments.Add(current.ToString());

        current.Clear();
        hasToken = false;
    }
}