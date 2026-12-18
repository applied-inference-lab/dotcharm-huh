using System.Globalization;

namespace DotCharm.Huh;

/// <summary>
/// Built-in validation helpers for <see cref="Input"/> and <see cref="Text"/> fields.
/// </summary>
public static class Validate
{
    public static Func<string, Exception?> NotEmpty() => s =>
    {
        if (string.IsNullOrEmpty(s))
        {
            return new ValidationException("input cannot be empty");
        }
        return null;
    };

    public static Func<string, Exception?> MinLength(int min) => s =>
    {
        var runeCount = new StringInfo(s).LengthInTextElements;
        if (runeCount < min)
        {
            return new ValidationException($"input must be at least {min} characters long");
        }
        return null;
    };

    public static Func<string, Exception?> MaxLength(int max) => s =>
    {
        var runeCount = new StringInfo(s).LengthInTextElements;
        if (runeCount > max)
        {
            return new ValidationException($"input must be at most {max} characters long");
        }
        return null;
    };

    public static Func<string, Exception?> Length(int min, int max) => s =>
        MinLength(min)(s) ?? MaxLength(max)(s);

    public static Func<string, Exception?> OneOf(params string[] options)
    {
        var valid = new HashSet<string>(options, StringComparer.Ordinal);
        return value => valid.Contains(value)
            ? null
            : new ValidationException($"invalid option: {value}");
    }
}

/// <summary>
/// Exception representing a field validation failure.
/// </summary>
public sealed class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}
