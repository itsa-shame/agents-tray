using System.Reflection;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     The plain values of the item a control is bound to — strings, numbers, booleans, enums, times — and, one level
///     down, those of the records it holds (<c>SessionItem.Row</c> → <c>Row.Working</c>, <c>Row.PercentText</c>), so a
///     test can read what a row shows without the row naming each part. Commands, lists and the texts are left out.
/// </summary>
public static class ModelProps
{
    private const int MaxValues = 48;
    private const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;

    public static IReadOnlyDictionary<string, object?> Of(object model)
    {
        var values = new Dictionary<string, object?>();
        foreach (var (name, value) in Read(model))
        {
            if (values.Count >= MaxValues) break;

            if (Plain(value) is (true, var plain))
            {
                values[name] = plain;
                continue;
            }

            if (value is null || !IsRecord(value.GetType())) continue;

            foreach (var (innerName, innerValue) in Read(value))
                if (values.Count < MaxValues && Plain(innerValue) is (true, var innerPlain))
                    values[$"{name}.{innerName}"] = innerPlain;
        }

        return values;
    }

    private static IEnumerable<(string Name, object? Value)> Read(object model)
    {
        foreach (var property in model.GetType().GetProperties(Public))
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0) continue;

            object? value;
            try
            {
                value = property.GetValue(model);
            }
            catch (TargetInvocationException)
            {
                continue;
            }

            yield return (property.Name, value);
        }
    }

    private static (bool IsPlain, object? Value) Plain(object? value)
    {
        return value switch
        {
            null => (false, null),
            string or bool or int or long or double or float or decimal => (true, value),
            Enum => (true, value.ToString()),
            DateTimeOffset time => (true, time.ToString("O")),
            DateTime time => (true, time.ToString("O")),
            _ => (false, null)
        };
    }

    /// <summary>A C# record: the compiler gives it a protected EqualityContract.</summary>
    private static bool IsRecord(Type type)
    {
        return type.GetProperty("EqualityContract", BindingFlags.NonPublic | BindingFlags.Instance) is not null;
    }
}
