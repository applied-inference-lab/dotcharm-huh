using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.TextInput;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A multi-selection list field with toggling, limits, select-all/none, and live filtering.
/// </summary>
public sealed class MultiSelect<T> : IField where T : notnull
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<List<T>> _accessor = new EmbeddedAccessor<List<T>>([]);
    private string _key = string.Empty;

    private readonly Eval<IReadOnlyList<Option<T>>> _options = new([]);
    private List<Option<T>> _filteredOptions = [];
    private int _cursor;
    private int _limit;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);

    private Func<List<T>, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private bool _filtering;
    private readonly TextInputModel _filter;
    private readonly ViewportModel _viewport = ViewportModel.New();

    private int _width;
    private int _height;
    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private MultiSelectKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().MultiSelect;

    public MultiSelect()
    {
        _filter = TextInputModel.New();
        _filter.Prompt = "/";
    }

    public MultiSelect<T> Value(Func<List<T>> getter, Action<List<T>> setter)
        => Accessor(new DelegateAccessor<List<T>>(getter, setter));

    public MultiSelect<T> Accessor(IAccessor<List<T>> accessor)
    {
        _accessor = accessor;
        SyncSelectionsFromAccessor();
        return this;
    }

    public MultiSelect<T> Key(string key)
    {
        _key = key;
        return this;
    }

    public MultiSelect<T> Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public MultiSelect<T> TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public MultiSelect<T> Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public MultiSelect<T> DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public MultiSelect<T> Options(params Option<T>[] options) => Options((IReadOnlyList<Option<T>>)options);

    public MultiSelect<T> Options(IReadOnlyList<Option<T>> options)
    {
        _options.Value = options;
        _options.Func = null;
        _filteredOptions = [.. options];
        SyncAccessorFromOptions();
        UpdateViewportHeight();
        return this;
    }

    public MultiSelect<T> OptionsFunc(Func<IReadOnlyList<Option<T>>> func, object? bindings = null)
    {
        _options.Func = func;
        _options.Bindings = bindings;
        return this;
    }

    public MultiSelect<T> Limit(int limit)
    {
        _limit = Math.Max(0, limit);
        return this;
    }

    public MultiSelect<T> Height(int height)
    {
        _height = height;
        UpdateViewportHeight();
        return this;
    }

    public MultiSelect<T> Validate(Func<List<T>, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    public (T Value, bool Ok) Hovered()
    {
        if (_filteredOptions.Count == 0 || _cursor < 0 || _cursor >= _filteredOptions.Count)
        {
            return (default!, false);
        }
        return (_filteredOptions[_cursor].Value, true);
    }

    private void SyncSelectionsFromAccessor()
    {
        var current = _accessor.Get();
        foreach (var opt in _options.Value)
        {
            opt.IsSelected = current.Contains(opt.Value);
        }
    }

    private void SyncAccessorFromOptions()
    {
        var selected = _options.Value.Where(o => o.IsSelected).Select(o => o.Value).ToList();
        _accessor.Set(selected);
    }

    private void ToggleCurrent()
    {
        if (_filteredOptions.Count == 0 || _cursor < 0 || _cursor >= _filteredOptions.Count) return;
        var opt = _filteredOptions[_cursor];
        if (opt.IsSelected)
        {
            opt.IsSelected = false;
        }
        else if (_limit == 0 || _options.Value.Count(o => o.IsSelected) < _limit)
        {
            opt.IsSelected = true;
        }
        SyncAccessorFromOptions();
    }

    private void ApplyFilter(string query)
    {
        _filteredOptions = string.IsNullOrEmpty(query)
            ? [.. _options.Value]
            : _options.Value.Where(o => o.Key.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, _filteredOptions.Count - 1));
    }

    private void UpdateViewportHeight()
    {
        var reserved = (_title.Value.Length > 0 ? 1 : 0) + (_description.Value.Length > 0 ? 1 : 0);
        var h = _height > 0 ? Math.Max(1, _height - reserved) : Math.Max(1, _filteredOptions.Count);
        _viewport.SetHeight(h);
    }

    public Cmd? Focus()
    {
        _focused = true;
        return null;
    }

    public Cmd? Blur()
    {
        _focused = false;
        SyncAccessorFromOptions();
        _err = _validate(_accessor.Get());
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        [_keymap.Toggle, _keymap.Up, _keymap.Down, _keymap.Filter, _keymap.SetFilter, _keymap.ClearFilter, _keymap.SelectAll, _keymap.SelectNone, _keymap.Prev, _keymap.Submit, _keymap.Next];

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        var cmds = new List<Cmd?>();

        switch (msg)
        {
            case BackgroundColorMsg bg:
                _hasDarkBg = bg.IsDark();
                break;

            case UpdateFieldMsg:
                EvaluateDynamicBindings(cmds);
                break;

            case UpdateTitleMsg tm when tm.Id == _id && tm.Hash == _title.BindingsHash:
                _title.Update(tm.Title);
                break;

            case UpdateDescriptionMsg dm when dm.Id == _id && dm.Hash == _description.BindingsHash:
                _description.Update(dm.Description);
                break;

            case UpdateOptionsMsg<T> om when om.Id == _id && om.Hash == _options.BindingsHash:
                _options.Update(om.Options);
                _filteredOptions = [.. om.Options];
                SyncAccessorFromOptions();
                UpdateViewportHeight();
                break;

            case KeyPressMsg keyMsg:
                _err = null;
                if (_filtering)
                {
                    if (KeyMatcher.Matches(keyMsg, _keymap.SetFilter))
                    {
                        SetFiltering(false);
                        break;
                    }
                    var (_, fCmd) = _filter.Update(msg);
                    if (fCmd is not null) cmds.Add(fCmd);
                    ApplyFilter(_filter.Value);
                    break;
                }

                if (KeyMatcher.Matches(keyMsg, _keymap.Filter))
                {
                    SetFiltering(true);
                    cmds.Add(_filter.Focus());
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.ClearFilter))
                {
                    _filter.SetValue(string.Empty);
                    ApplyFilter(string.Empty);
                    _keymap.ClearFilter.SetEnabled(false);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Toggle))
                {
                    ToggleCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.SelectAll))
                {
                    var allSelected = _filteredOptions.All(o => o.IsSelected);
                    foreach (var opt in _filteredOptions)
                    {
                        opt.IsSelected = !allSelected;
                    }
                    SyncAccessorFromOptions();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Up))
                {
                    if (_cursor > 0) _cursor--;
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Down))
                {
                    if (_cursor < _filteredOptions.Count - 1) _cursor++;
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.GotoTop))
                {
                    _cursor = 0;
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.GotoBottom))
                {
                    _cursor = Math.Max(0, _filteredOptions.Count - 1);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.HalfPageUp))
                {
                    _cursor = Math.Max(0, _cursor - Math.Max(1, _viewport.Height / 2));
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.HalfPageDown))
                {
                    _cursor = Math.Min(Math.Max(0, _filteredOptions.Count - 1), _cursor + Math.Max(1, _viewport.Height / 2));
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    return (this, HuhCommands.PrevField);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                {
                    return (this, HuhCommands.NextField);
                }
                break;
        }

        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private void SetFiltering(bool filtering)
    {
        _filtering = filtering;
        _keymap.Filter.SetEnabled(!filtering);
        _keymap.SetFilter.SetEnabled(filtering);
        _keymap.ClearFilter.SetEnabled(!filtering && !string.IsNullOrEmpty(_filter.Value));
        if (!filtering) _filter.Blur();
    }

    private void EvaluateDynamicBindings(List<Cmd?> cmds)
    {
        var (ut, th) = _title.ShouldUpdate();
        if (ut)
        {
            _title.BindingsHash = th;
            if (!_title.LoadFromCache())
            {
                var fn = _title.Func!;
                cmds.Add(() => new UpdateTitleMsg(_id, th, fn()));
            }
        }
        var (ud, dh) = _description.ShouldUpdate();
        if (ud)
        {
            _description.BindingsHash = dh;
            if (!_description.LoadFromCache())
            {
                var fn = _description.Func!;
                cmds.Add(() => new UpdateDescriptionMsg(_id, dh, fn()));
            }
        }
        var (uo, oh) = _options.ShouldUpdate();
        if (uo)
        {
            _options.BindingsHash = oh;
            if (!_options.LoadFromCache())
            {
                var fn = _options.Func!;
                cmds.Add(() => new UpdateOptionsMsg<T>(_id, oh, fn()));
            }
            else
            {
                _filteredOptions = [.. _options.Value];
                SyncAccessorFromOptions();
                UpdateViewportHeight();
            }
        }
    }

    private FieldStyles ActiveStyles()
    {
        var theme = _theme ?? Themes.Charm;
        var styles = theme.Theme(_hasDarkBg);
        return _focused ? styles.Focused : styles.Blurred;
    }

    public string RenderView()
    {
        var styles = ActiveStyles();
        var maxWidth = Math.Max(0, _width - styles.Base.GetHorizontalFrameSize());

        var sb = new StringBuilder();
        if (_filtering)
        {
            sb.Append(_filter.View());
            sb.Append('\n');
        }
        else if (!string.IsNullOrEmpty(_title.Value))
        {
            sb.Append(styles.Title.Render(InternalHelpers.Wrap(_title.Value, maxWidth)));
            if (_err is not null) sb.Append(styles.ErrorIndicator.ToString());
            sb.Append('\n');
        }
        else if (_err is not null)
        {
            sb.Append(styles.ErrorIndicator.ToString());
        }

        if (!string.IsNullOrEmpty(_description.Value))
        {
            sb.Append(styles.Description.Render(InternalHelpers.Wrap(_description.Value, maxWidth)));
            sb.Append('\n');
        }

        var optionsSb = new StringBuilder();
        var selectorW = L.Width(styles.MultiSelectSelector.ToString());
        var blankSelector = new string(' ', Math.Max(0, selectorW));

        for (var i = 0; i < _filteredOptions.Count; i++)
        {
            var opt = _filteredOptions[i];
            optionsSb.Append(i == _cursor ? styles.MultiSelectSelector.ToString() : blankSelector);
            if (opt.IsSelected)
            {
                optionsSb.Append(styles.SelectedPrefix.ToString());
                optionsSb.Append(styles.SelectedOption.Render(opt.Key));
            }
            else
            {
                optionsSb.Append(styles.UnselectedPrefix.ToString());
                optionsSb.Append(styles.UnselectedOption.Render(opt.Key));
            }
            if (i < _filteredOptions.Count - 1)
            {
                optionsSb.Append('\n');
            }
        }

        if (_height > 0 && _filteredOptions.Count > _viewport.Height)
        {
            _viewport.SetWidth(Math.Max(1, maxWidth));
            _viewport.SetContent(optionsSb.ToString());
            if (_cursor < _viewport.YOffset) _viewport.SetYOffset(_cursor);
            else if (_cursor >= _viewport.YOffset + _viewport.Height)
                _viewport.SetYOffset(_cursor - _viewport.Height + 1);
            sb.Append(_viewport.View());
        }
        else
        {
            sb.Append(optionsSb.ToString());
        }

        var baseStyle = styles.Base;
        if (_width > 0) baseStyle = baseStyle.Width(_width);
        if (_height > 0) baseStyle = baseStyle.Height(_height);
        return baseStyle.Render(sb.ToString());
    }

    public View View() => new(RenderView());

    public void Run() => HuhRunner.Run(this);
    public Task RunAsync(CancellationToken cancellationToken = default) => HuhRunner.RunAsync(this, cancellationToken);

    public void RunAccessible(TextWriter writer, TextReader reader)
    {
        var styles = ActiveStyles();
        var title = string.IsNullOrEmpty(_title.Value) ? "MultiSelect" : _title.Value;
        writer.WriteLine(styles.Title.Render(title));
        for (var i = 0; i < _options.Value.Count; i++)
        {
            var mark = _options.Value[i].IsSelected ? "[x]" : "[ ]";
            writer.WriteLine($"{i + 1}. {mark} {_options.Value[i].Key}");
        }
        var raw = Internal.Accessibility.PromptString(writer, reader, "Choose numbers (comma-separated): ", string.Empty);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            foreach (var opt in _options.Value) opt.IsSelected = false;
            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (int.TryParse(part, out var idx) && idx >= 1 && idx <= _options.Value.Count)
                {
                    _options.Value[idx - 1].IsSelected = true;
                }
            }
            SyncAccessorFromOptions();
        }
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.MultiSelect.Clone();
        return this;
    }

    public IField WithWidth(int width)
    {
        _width = width;
        return this;
    }

    public IField WithHeight(int height)
    {
        _height = height;
        UpdateViewportHeight();
        return this;
    }

    public IField WithPosition(FieldPosition position)
    {
        _keymap.Prev.SetEnabled(!position.IsFirst());
        _keymap.Next.SetEnabled(!position.IsLast());
        _keymap.Submit.SetEnabled(position.IsLast());
        return this;
    }

    public string GetKey() => _key;
    public object? GetValue() => _accessor.Get();
}
