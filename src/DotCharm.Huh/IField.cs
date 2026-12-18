using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// Represents the current lifecycle state of a <see cref="Form"/>.
/// </summary>
public enum FormState
{
    Normal = 0,
    Completed = 1,
    Aborted = 2,
}

public sealed class UserAbortedException() : Exception("user aborted");
public sealed class FormTimeoutException() : Exception("timeout");
public sealed class TimeoutUnsupportedException() : Exception("timeout is not supported in accessible mode");

/// <summary>
/// Positional information about a field within its group and form.
/// </summary>
public readonly record struct FieldPosition(
    int Group,
    int Field,
    int FirstField,
    int LastField,
    int GroupCount,
    int FirstGroup,
    int LastGroup)
{
    public bool IsFirst() => Field == FirstField && Group == FirstGroup;
    public bool IsLast() => Field == LastField && Group == LastGroup;
}

/// <summary>
/// A primitive input or display control within a <see cref="Form"/>.
/// </summary>
public interface IField : IModel
{
    Cmd? Blur();
    Cmd? Focus();
    Exception? Error();
    void Run();
    Task RunAsync(CancellationToken cancellationToken = default);
    void RunAccessible(TextWriter writer, TextReader reader);
    bool Skip();
    bool Zoom();
    IReadOnlyList<KeyBinding> KeyBinds();
    IField WithTheme(ITheme theme);
    IField WithKeyMap(HuhKeyMap keyMap);
    IField WithWidth(int width);
    IField WithHeight(int height);
    IField WithPosition(FieldPosition position);
    string GetKey();
    object? GetValue();
}

internal static class InternalHelpers
{
    private static int _lastId;

    public static int NextId() => Interlocked.Increment(ref _lastId);

    public static string Wrap(string s, int limit)
    {
        if (limit <= 0 || string.IsNullOrEmpty(s))
        {
            return s;
        }
        return L.NewStyle().Width(limit).Render(s);
    }
}
