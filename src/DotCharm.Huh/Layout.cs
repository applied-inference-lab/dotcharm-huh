using System.Text;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// Controls how groups are arranged within a <see cref="Form"/>.
/// </summary>
public interface ILayout
{
    string View(Form form);
    int GroupWidth(Form form, Group group, int width);
}

public static class Layouts
{
    public static ILayout Default => new LayoutDefault();
    public static ILayout Stack => new LayoutStack();
    public static ILayout Columns(int columns) => new LayoutColumns(columns);
    public static ILayout Grid(int rows, int columns) => new LayoutGrid(rows, columns);
}

/// <summary>
/// Default single-page layout: displays the currently active group.
/// </summary>
public sealed class LayoutDefault : ILayout
{
    public string View(Form form)
    {
        var active = form.ActiveGroup;
        return active is null ? string.Empty : active.RenderView();
    }

    public int GroupWidth(Form form, Group group, int width) => width;
}

/// <summary>
/// Stacks all visible groups vertically on one page.
/// </summary>
public sealed class LayoutStack : ILayout
{
    public string View(Form form)
    {
        var visible = form.VisibleGroups().Select(g => g.RenderView()).ToArray();
        return visible.Length == 0 ? string.Empty : L.JoinVertical(Position.Left, visible);
    }

    public int GroupWidth(Form form, Group group, int width) => width;
}

/// <summary>
/// Arranges visible groups side-by-side in N columns.
/// </summary>
public sealed class LayoutColumns(int columns) : ILayout
{
    private readonly int _columns = Math.Max(1, columns);

    public string View(Form form)
    {
        var visible = form.VisibleGroups();
        if (visible.Count == 0) return string.Empty;

        var rows = new List<string>();
        for (var i = 0; i < visible.Count; i += _columns)
        {
            var chunk = visible.Skip(i).Take(_columns).Select(g => g.RenderView()).ToArray();
            rows.Add(L.JoinHorizontal(Position.Top, chunk));
        }
        return L.JoinVertical(Position.Left, rows.ToArray());
    }

    public int GroupWidth(Form form, Group group, int width)
        => Math.Max(1, width / _columns);
}

/// <summary>
/// Arranges visible groups in a fixed rows x columns grid.
/// </summary>
public sealed class LayoutGrid(int rows, int columns) : ILayout
{
    private readonly int _rows = Math.Max(1, rows);
    private readonly int _columns = Math.Max(1, columns);

    public string View(Form form)
    {
        var visible = form.VisibleGroups();
        if (visible.Count == 0) return string.Empty;

        var rowViews = new List<string>();
        for (var r = 0; r < _rows; r++)
        {
            var start = r * _columns;
            if (start >= visible.Count) break;
            var chunk = visible.Skip(start).Take(_columns).Select(g => g.RenderView()).ToArray();
            rowViews.Add(L.JoinHorizontal(Position.Top, chunk));
        }
        return L.JoinVertical(Position.Left, rowViews.ToArray());
    }

    public int GroupWidth(Form form, Group group, int width)
        => Math.Max(1, width / _columns);
}
