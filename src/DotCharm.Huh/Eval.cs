using DotCharm.BubbleTea;

namespace DotCharm.Huh;

/// <summary>
/// An evaluatable value that caches computed results keyed by a binding state hash.
/// </summary>
internal sealed class Eval<T>
{
    private T _val;
    private Func<T>? _fn;
    private object? _bindings;
    private int _bindingsHash;
    private readonly Dictionary<int, T> _cache = [];

    public Eval(T initialValue = default!)
    {
        _val = initialValue;
    }

    public T Value
    {
        get => _val;
        set => _val = value;
    }

    public Func<T>? Func
    {
        get => _fn;
        set => _fn = value;
    }

    public object? Bindings
    {
        get => _bindings;
        set => _bindings = value;
    }

    public int BindingsHash
    {
        get => _bindingsHash;
        set => _bindingsHash = value;
    }

    public bool Loading { get; set; }
    public DateTimeOffset LoadingStart { get; set; }

    public (bool ShouldUpdate, int NewHash) ShouldUpdate()
    {
        if (_fn is null)
        {
            return (false, 0);
        }

        var newHash = ComputeHash(_bindings);
        return (_bindingsHash != newHash, newHash);
    }

    public bool LoadFromCache()
    {
        if (_cache.TryGetValue(_bindingsHash, out var cached))
        {
            Loading = false;
            _val = cached;
            return true;
        }
        return false;
    }

    public void Update(T val)
    {
        _val = val;
        _cache[_bindingsHash] = val;
        Loading = false;
    }

    private static int ComputeHash(object? obj)
    {
        if (obj is Func<object?> getter)
        {
            obj = getter();
        }
        if (obj is null) return 0;
        if (obj is System.Collections.IEnumerable seq && obj is not string)
        {
            var hc = new HashCode();
            foreach (var item in seq)
            {
                hc.Add(item);
            }
            return hc.ToHashCode();
        }
        return obj.GetHashCode();
    }
}

internal sealed record UpdateTitleMsg(int Id, int Hash, string Title) : IMsg;
internal sealed record UpdateDescriptionMsg(int Id, int Hash, string Description) : IMsg;
internal sealed record UpdatePlaceholderMsg(int Id, int Hash, string Placeholder) : IMsg;
internal sealed record UpdateSuggestionsMsg(int Id, int Hash, IReadOnlyList<string> Suggestions) : IMsg;
internal sealed record UpdateOptionsMsg<T>(int Id, int Hash, IReadOnlyList<Option<T>> Options) : IMsg where T : notnull;
internal sealed record UpdateErrorMsg(int Id, Exception? Error) : IMsg;
