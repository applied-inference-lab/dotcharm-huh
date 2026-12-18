namespace DotCharm.Huh;

/// <summary>
/// Provides read/write access to field values.
/// </summary>
public interface IAccessor<T>
{
    T Get();
    void Set(T value);
}

/// <summary>
/// Basic in-memory accessor, acting as the default accessor for fields.
/// </summary>
public sealed class EmbeddedAccessor<T> : IAccessor<T>
{
    private T _value;

    public EmbeddedAccessor(T initialValue = default!)
    {
        _value = initialValue;
    }

    public T Get() => _value;

    public void Set(T value) => _value = value;
}

/// <summary>
/// Delegate-backed accessor allowing a field's value to be bound to an external variable or property.
/// </summary>
public sealed class DelegateAccessor<T> : IAccessor<T>
{
    private readonly Func<T> _getter;
    private readonly Action<T> _setter;

    public DelegateAccessor(Func<T> getter, Action<T> setter)
    {
        _getter = getter ?? throw new ArgumentNullException(nameof(getter));
        _setter = setter ?? throw new ArgumentNullException(nameof(setter));
    }

    public T Get() => _getter();

    public void Set(T value) => _setter(value);
}
