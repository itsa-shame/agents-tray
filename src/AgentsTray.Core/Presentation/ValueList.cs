using System.Collections;

namespace AgentsTray.Core.Presentation;

/// <summary>
///     A read-only list that compares by its items, so a row holding one stays equal across refreshes
///     while its data does (the card only rebuilds rows that changed).
/// </summary>
public sealed class ValueList<T>(IEnumerable<T> items) : IReadOnlyList<T>, IEquatable<ValueList<T>>
{
    private readonly T[] _items = [.. items];

    public static ValueList<T> Empty { get; } = new([]);

    public bool Equals(ValueList<T>? other)
    {
        return other is not null && _items.SequenceEqual(other._items);
    }

    public int Count => _items.Length;

    public T this[int index] => _items[index];

    public IEnumerator<T> GetEnumerator()
    {
        return ((IEnumerable<T>)_items).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    public override bool Equals(object? obj)
    {
        return obj is ValueList<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var item in _items) hash.Add(item);

        return hash.ToHashCode();
    }
}