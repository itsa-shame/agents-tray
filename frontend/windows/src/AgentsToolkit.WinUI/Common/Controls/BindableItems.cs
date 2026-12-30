using System.Collections;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A read-only list XAML can take as ItemsSource in a NativeAOT build. WinUI wants a collection it sees as a WinRT
///     bindable vector; under NativeAOT, C#/WinRT can only give that to a type whose interop table it generated at compile
///     time, which it does for a non-generic partial class of this project, not for a view model's List&lt;T&gt;.
///     The XAML wraps every list through <see cref="Ui.Items" />.
/// </summary>
public sealed partial class BindableItems(IEnumerable items) : IList
{
    private readonly object?[] _items = items.Cast<object?>().ToArray();

    public static BindableItems Empty { get; } = new(Array.Empty<object>());

    public int Count => _items.Length;

    public bool IsFixedSize => true;

    public bool IsReadOnly => true;

    public bool IsSynchronized => false;

    public object SyncRoot => _items;

    public object? this[int index]
    {
        get => _items[index];
        set => throw new NotSupportedException("The list is read-only.");
    }

    public IEnumerator GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    public bool Contains(object? value)
    {
        return Array.IndexOf(_items, value) >= 0;
    }

    public int IndexOf(object? value)
    {
        return Array.IndexOf(_items, value);
    }

    public void CopyTo(Array array, int index)
    {
        _items.CopyTo(array, index);
    }

    public int Add(object? value)
    {
        throw new NotSupportedException("The list is read-only.");
    }

    public void Clear()
    {
        throw new NotSupportedException("The list is read-only.");
    }

    public void Insert(int index, object? value)
    {
        throw new NotSupportedException("The list is read-only.");
    }

    public void Remove(object? value)
    {
        throw new NotSupportedException("The list is read-only.");
    }

    public void RemoveAt(int index)
    {
        throw new NotSupportedException("The list is read-only.");
    }
}
