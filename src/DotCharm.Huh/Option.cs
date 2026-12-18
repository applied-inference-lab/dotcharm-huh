namespace DotCharm.Huh;

/// <summary>
/// An option for select and multi-select fields.
/// </summary>
public sealed class Option<T> where T : notnull
{
    public string Key { get; set; }
    public T Value { get; set; }
    internal bool IsSelected { get; set; }

    public Option(string key, T value, bool selected = false)
    {
        Key = key;
        Value = value;
        IsSelected = selected;
    }

    /// <summary>
    /// Sets whether the option is initially selected and returns this option for fluent chaining.
    /// </summary>
    public Option<T> Selected(bool selected = true)
    {
        IsSelected = selected;
        return this;
    }

    public override string ToString() => Key;
}

/// <summary>
/// Factory helpers for creating <see cref="Option{T}"/> instances.
/// </summary>
public static class HuhOptions
{
    public static Option<T> NewOption<T>(string key, T value) where T : notnull
        => new(key, value);

    public static List<Option<T>> NewOptions<T>(params T[] values) where T : notnull
    {
        var list = new List<Option<T>>(values.Length);
        foreach (var v in values)
        {
            list.Add(new Option<T>(v.ToString() ?? string.Empty, v));
        }
        return list;
    }
}
