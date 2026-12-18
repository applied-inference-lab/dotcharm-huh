using System.Text;
using DotCharm.Bubbles.Help;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Harmonica;
using DotCharm.Huh.Internal;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A collection of <see cref="IField"/> instances displayed together on a form page.
/// </summary>
public sealed class Group : IModel
{
    private readonly Selector<IField> _selector;
    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);
    private readonly Eval<bool> _hide = new(false);

    private bool _active;
    private int _width = 80;
    private int _height;
    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private HuhKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap();

    private bool _showHelp = true;
    private bool _showErrors = true;
    private readonly HelpModel _help = HelpModel.New();
    private readonly ViewportModel _viewport = ViewportModel.New();

    // Smooth scroll spring powered by DotCharm.Harmonica
    private readonly Spring _scrollSpring = new(1.0 / 60.0, 12.0, 1.0);
    private double _scrollY;
    private double _scrollVel;

    public Group(params IField[] fields)
    {
        _selector = new Selector<IField>(fields);
    }

    public Group Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Group TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Group Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Group DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Group WithHide(bool hide = true)
    {
        _hide.Value = hide;
        _hide.Func = null;
        return this;
    }

    public Group WithHideFunc(Func<bool> func)
    {
        _hide.Func = func;
        return this;
    }

    public Group WithShowHelp(bool show = true)
    {
        _showHelp = show;
        return this;
    }

    public Group WithShowErrors(bool show = true)
    {
        _showErrors = show;
        return this;
    }

    public Group WithTheme(ITheme theme)
    {
        _theme = theme;
        _help.Styles = ActiveStyles().Help;
        foreach (var f in _selector.Items) f.WithTheme(theme);
        return this;
    }

    public Group WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap;
        foreach (var f in _selector.Items) f.WithKeyMap(keyMap);
        return this;
    }

    public Group WithWidth(int width)
    {
        _width = width;
        _help.SetWidth(width);
        _viewport.SetWidth(width);
        foreach (var f in _selector.Items) f.WithWidth(width);
        return this;
    }

    public Group WithHeight(int height)
    {
        _height = height;
        _viewport.SetHeight(height);
        return this;
    }

    internal bool IsHidden() => _hide.Func is not null ? _hide.Func() : _hide.Value;
    internal IReadOnlyList<IField> Fields => _selector.Items;
    internal IField? FocusedField => _selector.Empty ? null : _selector.Selected();

    public IReadOnlyList<Exception> Errors()
    {
        var errs = new List<Exception>();
        foreach (var f in _selector.Items)
        {
            var e = f.Error();
            if (e is not null) errs.Add(e);
        }
        return errs;
    }

    internal void SetActive(bool active) => _active = active;

    internal Cmd? FocusFirst()
    {
        for (var i = 0; i < _selector.Total; i++)
        {
            if (!_selector.Get(i).Skip())
            {
                _selector.SetIndex(i);
                return _selector.Selected().Focus();
            }
        }
        if (!_selector.Empty)
        {
            _selector.SetIndex(0);
            return _selector.Selected().Focus();
        }
        return null;
    }

    internal Cmd? FocusLast()
    {
        for (var i = _selector.Total - 1; i >= 0; i--)
        {
            if (!_selector.Get(i).Skip())
            {
                _selector.SetIndex(i);
                return _selector.Selected().Focus();
            }
        }
        if (!_selector.Empty)
        {
            _selector.SetIndex(_selector.Total - 1);
            return _selector.Selected().Focus();
        }
        return null;
    }

    internal void UpdatePositions(int groupIndex, int groupCount, int firstGroup, int lastGroup)
    {
        var firstField = 0;
        var lastField = Math.Max(0, _selector.Total - 1);
        for (var i = 0; i < _selector.Total; i++)
        {
            if (!_selector.Get(i).Skip()) { firstField = i; break; }
        }
        for (var i = _selector.Total - 1; i >= 0; i--)
        {
            if (!_selector.Get(i).Skip()) { lastField = i; break; }
        }
        for (var i = 0; i < _selector.Total; i++)
        {
            _selector.Get(i).WithPosition(new FieldPosition(
                groupIndex, i, firstField, lastField, groupCount, firstGroup, lastGroup));
        }
    }

    public Cmd? Init()
    {
        var cmds = new List<Cmd?>();
        foreach (var f in _selector.Items)
        {
            cmds.Add(f.Init());
        }
        return HuhCommands.Batch(cmds.ToArray());
    }

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        var cmds = new List<Cmd?>();

        if (msg is BackgroundColorMsg bg)
        {
            _hasDarkBg = bg.IsDark();
        }

        if (_title.Func is not null) _title.Value = _title.Func();
        if (_description.Func is not null) _description.Value = _description.Func();

        if (_selector.Empty)
        {
            return (this, null);
        }

        switch (msg)
        {
            case NextFieldMsg:
                var blurCmd = _selector.Selected().Blur();
                if (blurCmd is not null) cmds.Add(blurCmd);

                if (_selector.Selected().Error() is not null)
                {
                    cmds.Add(_selector.Selected().Focus());
                    return (this, HuhCommands.Batch(cmds.ToArray()));
                }

                if (_selector.OnLast() || !TryFocusNextNonSkipped(cmds))
                {
                    return (this, HuhCommands.NextGroup);
                }
                cmds.Add(HuhCommands.UpdateField);
                return (this, HuhCommands.Batch(cmds.ToArray()));

            case PrevFieldMsg:
                var bCmd = _selector.Selected().Blur();
                if (bCmd is not null) cmds.Add(bCmd);

                if (_selector.OnFirst() || !TryFocusPrevNonSkipped(cmds))
                {
                    return (this, HuhCommands.PrevGroup);
                }
                cmds.Add(HuhCommands.UpdateField);
                return (this, HuhCommands.Batch(cmds.ToArray()));
        }

        var (_, fCmd) = _selector.Selected().Update(msg);
        if (fCmd is not null) cmds.Add(fCmd);

        // Broadcast non-key updates (UpdateFieldMsg, BackgroundColorMsg, UpdateTitleMsg, etc.) to sibling fields
        if (msg is not KeyPressMsg and not KeyReleaseMsg)
        {
            for (var i = 0; i < _selector.Total; i++)
            {
                if (i == _selector.Index) continue;
                var (_, sCmd) = _selector.Get(i).Update(msg);
                if (sCmd is not null) cmds.Add(sCmd);
            }
        }

        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private bool TryFocusNextNonSkipped(List<Cmd?> cmds)
    {
        for (var i = _selector.Index + 1; i < _selector.Total; i++)
        {
            if (!_selector.Get(i).Skip())
            {
                _selector.SetIndex(i);
                cmds.Add(_selector.Selected().Focus());
                return true;
            }
        }
        return false;
    }

    private bool TryFocusPrevNonSkipped(List<Cmd?> cmds)
    {
        for (var i = _selector.Index - 1; i >= 0; i--)
        {
            if (!_selector.Get(i).Skip())
            {
                _selector.SetIndex(i);
                cmds.Add(_selector.Selected().Focus());
                return true;
            }
        }
        return false;
    }

    private HuhStyles ActiveStyles() => (_theme ?? Themes.Charm).Theme(_hasDarkBg);

    public string RenderView()
    {
        var styles = ActiveStyles();
        var sb = new StringBuilder();

        if (!string.IsNullOrEmpty(_title.Value))
        {
            sb.Append(styles.Group.Title.Render(InternalHelpers.Wrap(_title.Value, _width)));
            sb.Append('\n');
        }
        if (!string.IsNullOrEmpty(_description.Value))
        {
            sb.Append(styles.Group.Description.Render(InternalHelpers.Wrap(_description.Value, _width)));
            sb.Append("\n\n");
        }

        var focused = FocusedField;
        if (focused is not null && focused.Zoom())
        {
            sb.Append(focused.View().Content);
        }
        else
        {
            var sep = styles.FieldSeparator.ToString();
            for (var i = 0; i < _selector.Total; i++)
            {
                sb.Append(_selector.Get(i).View().Content);
                if (i < _selector.Total - 1)
                {
                    sb.Append(sep);
                }
            }
        }

        var body = sb.ToString();
        if (_height > 0)
        {
            _viewport.SetWidth(Math.Max(1, _width));
            _viewport.SetHeight(_height);
            _viewport.SetContent(body);
            _scrollSpring.Update(ref _scrollY, ref _scrollVel, _viewport.YOffset);
            _viewport.SetYOffset((int)Math.Round(_scrollY));
            body = _viewport.View();
        }

        var footer = new StringBuilder();
        var errors = Errors();
        if (_showErrors && errors.Count > 0)
        {
            footer.Append('\n');
            footer.Append(styles.Focused.ErrorMessage.Render(errors[0].Message));
        }
        if (_showHelp && _active && focused is not null)
        {
            var binds = focused.KeyBinds();
            if (binds.Count > 0)
            {
                footer.Append('\n');
                footer.Append(_help.ShortHelpView(binds));
            }
        }

        var content = body + footer;
        var baseStyle = styles.Group.Base;
        if (_width > 0) baseStyle = baseStyle.Width(_width);
        return baseStyle.Render(content);
    }

    public View View() => new(RenderView());
}
