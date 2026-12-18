namespace DotCharm.Huh.Internal;

/// <summary>
/// Helper for managing an indexed selection over a list of items.
/// </summary>
internal sealed class Selector<T>
{
    private readonly List<T> _items;
    private int _index;

    public Selector(IEnumerable<T> items)
    {
        _items = [.. items];
    }

    public void Append(T item) => _items.Add(item);

    public void Next()
    {
        if (_index < _items.Count - 1)
        {
            _index++;
        }
    }

    public void Prev()
    {
        if (_index > 0)
        {
            _index--;
        }
    }

    public bool OnFirst() => _index == 0;
    public bool OnLast() => _items.Count > 0 && _index == _items.Count - 1;
    public T Selected() => _items[_index];
    public int Index => _index;
    public bool Empty => _items.Count == 0;
    public int Total => _items.Count;

    public void SetIndex(int i)
    {
        if (i < 0 || i >= _items.Count)
        {
            return;
        }
        _index = i;
    }

    public T Get(int i) => _items[i];
    public void Set(int i, T item) => _items[i] = item;
    public IReadOnlyList<T> Items => _items;

    public void Range(Func<int, T, bool> func)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (!func(i, _items[i]))
            {
                break;
            }
        }
    }

    public void ReverseRange(Func<int, T, bool> func)
    {
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            if (!func(i, _items[i]))
            {
                break;
            }
        }
    }
}
