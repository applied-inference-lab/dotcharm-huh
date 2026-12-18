using DotCharm.BubbleTea;

namespace DotCharm.Huh;

public sealed record NextFieldMsg : IMsg;
public sealed record PrevFieldMsg : IMsg;
public sealed record NextGroupMsg : IMsg;
public sealed record PrevGroupMsg : IMsg;
public sealed record UpdateFieldMsg : IMsg;

/// <summary>
/// BubbleTea commands used by Huh fields and groups.
/// </summary>
public static class HuhCommands
{
    public static Cmd NextField => static () => new NextFieldMsg();
    public static Cmd PrevField => static () => new PrevFieldMsg();
    internal static Cmd NextGroup => static () => new NextGroupMsg();
    internal static Cmd PrevGroup => static () => new PrevGroupMsg();
    internal static Cmd UpdateField => static () => new UpdateFieldMsg();

    public static Cmd? Batch(params Cmd?[] cmds)
    {
        var nonNull = cmds.Where(c => c is not null).ToArray();
        if (nonNull.Length == 0) return null;
        if (nonNull.Length == 1) return nonNull[0]!;
        return Tea.Batch(nonNull!);
    }
}
