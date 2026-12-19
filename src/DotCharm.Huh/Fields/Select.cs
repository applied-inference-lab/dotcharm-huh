using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.TextInput;
using DotCharm.Bubbles.Viewport;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A single-selection list field with optional live filtering and inline mode.
/// </summary>
public sealed class Select<T> : IField where T : notnull
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<T> _accessor = new EmbeddedAccessor<T>();
    private string _key = string.Empty;

    private readonly Eval<IReadOnlyList<Option<T>>> _options = new([]);
    private List<Option<T>> _filteredOptions = [];
    private int _selected;
    private bool _hasValue;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);

    private Func<T, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private bool _filtering;
    private readonly TextInputModel _filter;
    private readonly ViewportModel _viewport = ViewportModel.New();

    private int _width;
    private int _height;
    private bool _inline;
    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private SelectKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().Select;

    public Select()
    {
        _filter = TextInputModel.New();
        _filter.Prompt = "/";
    }

    public Select<T> Value(Func<T> getter, Action<T> setter)
        => Accessor(new DelegateAccessor<T>(getter, setter));

    public Select<T> Value(T initialValue)
    {
        _accessor.Set(initialValue);
        _hasValue = true;
        SyncSelectionFromValue();
        return this;
    }

    public Select<T> Accessor(IAccessor<T> accessor)
    {
        _accessor = accessor;
        _hasValue = true;
        SyncSelectionFromValue();
        return this;
    }

    public Select<T> Key(string key)
    {
        _key = key;
        return this;
    }

    public Select<T> Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Select<T> TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Select<T> TitleFunc(Func<string> func, Func<object?> bindings)
        => TitleFunc(func, (object?)bindings);

    public Select<T> Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Select<T> DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Select<T> Options(params Option<T>[] options) => Options((IReadOnlyList<Option<T>>)options);

    public Select<T> Options(IReadOnlyList<Option<T>> options)
    {
        _options.Value = options;
        _options.Func = null;
        SetOptions(options);
        return this;
    }

    public Select<T> OptionsFunc(Func<IReadOnlyList<Option<T>>> func, object? bindings = null)
    {
        _options.Func = func;
        _options.Bindings = bindings;
        return this;
    }

    public Select<T> OptionsFunc(Func<IReadOnlyList<Option<T>>> func, Func<object?> bindings)
        => OptionsFunc(func, (object?)bindings);

    public Select<T> Inline(bool inline = true)
    {
        _inline = inline;
        _keymap.Left.SetEnabled(inline);
        _keymap.Right.SetEnabled(inline);
        _keymap.Up.SetEnabled(!inline);
        _keymap.Down.SetEnabled(!inline);
        return this;
    }

    public Select<T> Height(int height)
    {
        _height = height;
        UpdateViewportHeight();
        return this;
    }

    public Select<T> Validate(Func<T, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    public (T Value, bool Ok) Hovered()
    {
        if (_filteredOptions.Count == 0 || _selected < 0 || _selected >= _filteredOptions.Count)
        {
            return (default!, false);
        }
        return (_filteredOptions[_selected].Value, true);
    }

    private void SetOptions(IReadOnlyList<Option<T>> options)
    {
        _filteredOptions = [.. options];
        if (options.Count == 0)
        {
            _selected = 0;
            UpdateViewportHeight();
            return;
        }

        var current = _accessor.Get();
        var matched = -1;
        if (_hasValue)
        {
            for (var i = 0; i < options.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(options[i].Value, current))
                {
                    matched = i;
                    break;
                }
            }
        }

        if (matched >= 0)
        {
            _selected = matched;
        }
        else
        {
            var preselected = -1;
            for (var i = 0; i < options.Count; i++)
            {
                if (options[i].IsSelected)
                {
                    preselected = i;
                    break;
                }
            }
            _selected = preselected >= 0 ? preselected : 0;
            _accessor.Set(options[_selected].Value);
        }
        UpdateViewportHeight();
    }

    private void SyncSelectionFromValue()
    {
        var current = _accessor.Get();
        for (var i = 0; i < _filteredOptions.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_filteredOptions[i].Value, current))
            {
                _selected = i;
                return;
            }
        }
        if (_selected >= _filteredOptions.Count)
        {
            _selected = Math.Max(0, _filteredOptions.Count - 1);
        }
    }

    private void ApplyFilter(string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            _filteredOptions = [.. _options.Value];
        }
        else
        {
            _filteredOptions = _options.Value
                .Where(o => o.Key.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        _selected = Math.Clamp(_selected, 0, Math.Max(0, _filteredOptions.Count - 1));
        if (_filteredOptions.Count > 0)
        {
            _accessor.Set(_filteredOptions[_selected].Value);
        }
    }

    private void UpdateViewportHeight()
    {
        var reserved = (_title.Value.Length > 0 ? 1 : 0) + (_description.Value.Length > 0 ? 1 : 0);
        var h = _height > 0
            ? Math.Max(1, _height - reserved)
            : Math.Max(1, _filteredOptions.Count);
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
        if (_filteredOptions.Count > 0 && _selected >= 0 && _selected < _filteredOptions.Count)
        {
            _accessor.Set(_filteredOptions[_selected].Value);
        }
        _err = _validate(_accessor.Get());
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        [_keymap.Up, _keymap.Down, _keymap.Left, _keymap.Right, _keymap.Filter, _keymap.SetFilter, _keymap.ClearFilter, _keymap.Prev, _keymap.Submit, _keymap.Next];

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
                SetOptions(om.Options);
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
                else if (KeyMatcher.Matches(keyMsg, _keymap.Up, _keymap.Left))
                {
                    if (_selected > 0) _selected--;
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Down, _keymap.Right))
                {
                    if (_selected < _filteredOptions.Count - 1) _selected++;
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.GotoTop))
                {
                    _selected = 0;
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.GotoBottom))
                {
                    _selected = Math.Max(0, _filteredOptions.Count - 1);
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.HalfPageUp))
                {
                    _selected = Math.Max(0, _selected - Math.Max(1, _viewport.Height / 2));
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.HalfPageDown))
                {
                    _selected = Math.Min(Math.Max(0, _filteredOptions.Count - 1), _selected + Math.Max(1, _viewport.Height / 2));
                    SelectCurrent();
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    SelectCurrent();
                    return (this, HuhCommands.PrevField);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                {
                    SelectCurrent();
                    return (this, HuhCommands.NextField);
                }
                break;
        }

        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private void SelectCurrent()
    {
        if (_filteredOptions.Count > 0 && _selected >= 0 && _selected < _filteredOptions.Count)
        {
            _accessor.Set(_filteredOptions[_selected].Value);
            _hasValue = true;
        }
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
                _title.Update(_title.Func!());
            }
        }
        var (ud, dh) = _description.ShouldUpdate();
        if (ud)
        {
            _description.BindingsHash = dh;
            if (!_description.LoadFromCache())
            {
                _description.Update(_description.Func!());
            }
        }
        var (uo, oh) = _options.ShouldUpdate();
        if (uo)
        {
            _options.BindingsHash = oh;
            if (!_options.LoadFromCache())
            {
                _options.Update(_options.Func!());
            }
            SetOptions(_options.Value);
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
            sb.Append(_inline ? " " : "\n");
        }
        else if (_err is not null)
        {
            sb.Append(styles.ErrorIndicator.ToString());
        }

        if (!string.IsNullOrEmpty(_description.Value))
        {
            sb.Append(styles.Description.Render(InternalHelpers.Wrap(_description.Value, maxWidth)));
            sb.Append(_inline ? " " : "\n");
        }

        if (_inline)
        {
            var prev = _selected > 0 ? styles.PrevIndicator.ToString() : "  ";
            var next = _selected < _filteredOptions.Count - 1 ? styles.NextIndicator.ToString() : "  ";
            var label = _filteredOptions.Count > 0 ? _filteredOptions[_selected].Key : string.Empty;
            sb.Append(prev);
            sb.Append(styles.SelectedOption.Render(label));
            sb.Append(next);
        }
        else
        {
            var optionsSb = new StringBuilder();
            var selectorW = L.Width(styles.SelectSelector.ToString());
            var blankSelector = new string(' ', Math.Max(0, selectorW));

            for (var i = 0; i < _filteredOptions.Count; i++)
            {
                var opt = _filteredOptions[i];
                if (i == _selected)
                {
                    optionsSb.Append(styles.SelectSelector.ToString());
                    optionsSb.Append(styles.SelectedOption.Render(opt.Key));
                }
                else
                {
                    optionsSb.Append(blankSelector);
                    optionsSb.Append(styles.Option.Render(opt.Key));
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
                if (_selected < _viewport.YOffset) _viewport.SetYOffset(_selected);
                else if (_selected >= _viewport.YOffset + _viewport.Height)
                    _viewport.SetYOffset(_selected - _viewport.Height + 1);
                sb.Append(_viewport.View());
            }
            else
            {
                sb.Append(optionsSb.ToString());
            }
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
        var title = string.IsNullOrEmpty(_title.Value) ? "Select" : _title.Value;
        writer.WriteLine(styles.Title.Render(title));
        for (var i = 0; i < _options.Value.Count; i++)
        {
            writer.WriteLine($"{i + 1}. {_options.Value[i].Key}");
        }
        var choice = Internal.Accessibility.PromptInt(writer, reader, "Choose: ", 1, Math.Max(1, _options.Value.Count), _selected + 1);
        _selected = choice - 1;
        SelectCurrent();
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.Select.Clone();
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
