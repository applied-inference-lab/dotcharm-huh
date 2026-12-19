using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.TextInput;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A single-line text input field wrapping <see cref="TextInputModel"/>.
/// </summary>
public sealed class Input : IField
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<string> _accessor = new EmbeddedAccessor<string>(string.Empty);
    private string _key = string.Empty;
    private readonly TextInputModel _textInput;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);
    private readonly Eval<string> _placeholder = new(string.Empty);
    private readonly Eval<IReadOnlyList<string>> _suggestions = new([]);

    private Func<string, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private int _width;
    private int _height;
    private bool _inline;
    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private InputKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().Input;

    public Input()
    {
        _textInput = TextInputModel.New();
        _textInput.Prompt = "> ";
        _textInput.ShowSuggestions = true;
    }

    public Input Validate(Func<string, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    public Input Value(Func<string> getter, Action<string> setter)
        => Accessor(new DelegateAccessor<string>(getter, setter));

    public Input Value(string initialValue)
    {
        _accessor.Set(initialValue);
        _textInput.SetValue(initialValue);
        return this;
    }

    public Input Accessor(IAccessor<string> accessor)
    {
        _accessor = accessor;
        _textInput.SetValue(_accessor.Get() ?? string.Empty);
        return this;
    }

    public Input Key(string key)
    {
        _key = key;
        return this;
    }

    public Input Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Input TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Input Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Input DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Input Placeholder(string placeholder)
    {
        _placeholder.Value = placeholder;
        _placeholder.Func = null;
        _textInput.Placeholder = placeholder;
        return this;
    }

    public Input PlaceholderFunc(Func<string> func, object? bindings = null)
    {
        _placeholder.Func = func;
        _placeholder.Bindings = bindings;
        return this;
    }

    public Input Suggestions(params string[] suggestions)
    {
        _suggestions.Value = suggestions;
        _suggestions.Func = null;
        _textInput.SetSuggestions(suggestions);
        return this;
    }

    public Input SuggestionsFunc(Func<IReadOnlyList<string>> func, object? bindings = null)
    {
        _suggestions.Func = func;
        _suggestions.Bindings = bindings;
        return this;
    }

    public Input Prompt(string prompt)
    {
        _textInput.Prompt = prompt;
        return this;
    }

    public Input CharLimit(int limit)
    {
        _textInput.CharLimit = limit;
        return this;
    }

    public Input EchoMode(EchoMode mode)
    {
        _textInput.EchoMode = mode;
        return this;
    }

    public Input Password(bool enabled = true)
    {
        _textInput.EchoMode = enabled ? DotCharm.Bubbles.TextInput.EchoMode.Password : DotCharm.Bubbles.TextInput.EchoMode.Normal;
        return this;
    }

    public Input Inline(bool inline = true)
    {
        _inline = inline;
        return this;
    }

    public Cmd? Focus()
    {
        _focused = true;
        return _textInput.Focus();
    }

    public Cmd? Blur()
    {
        _focused = false;
        var val = _textInput.Value;
        _accessor.Set(val);
        _textInput.Blur();
        _err = _validate(val);
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        [_keymap.AcceptSuggestion, _keymap.Prev, _keymap.Submit, _keymap.Next];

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

            case UpdatePlaceholderMsg pm when pm.Id == _id && pm.Hash == _placeholder.BindingsHash:
                _placeholder.Update(pm.Placeholder);
                _textInput.Placeholder = pm.Placeholder;
                break;

            case UpdateSuggestionsMsg sm when sm.Id == _id && sm.Hash == _suggestions.BindingsHash:
                _suggestions.Update(sm.Suggestions);
                _textInput.SetSuggestions(sm.Suggestions);
                break;

            case KeyPressMsg keyMsg:
                _err = null;
                if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    _accessor.Set(_textInput.Value);
                    return (this, HuhCommands.PrevField);
                }
                if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                {
                    _accessor.Set(_textInput.Value);
                    return (this, HuhCommands.NextField);
                }
                break;
        }

        var (_, tiCmd) = _textInput.Update(msg);
        if (tiCmd is not null) cmds.Add(tiCmd);
        _accessor.Set(_textInput.Value);

        return (this, HuhCommands.Batch(cmds.ToArray()));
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
        var (up, ph) = _placeholder.ShouldUpdate();
        if (up)
        {
            _placeholder.BindingsHash = ph;
            if (!_placeholder.LoadFromCache())
            {
                var fn = _placeholder.Func!;
                cmds.Add(() => new UpdatePlaceholderMsg(_id, ph, fn()));
            }
            else
            {
                _textInput.Placeholder = _placeholder.Value;
            }
        }
        var (us, sh) = _suggestions.ShouldUpdate();
        if (us)
        {
            _suggestions.BindingsHash = sh;
            if (!_suggestions.LoadFromCache())
            {
                var fn = _suggestions.Func!;
                cmds.Add(() => new UpdateSuggestionsMsg(_id, sh, fn()));
            }
            else
            {
                _textInput.SetSuggestions(_suggestions.Value);
            }
        }
    }

    private FieldStyles ActiveStyles()
    {
        var theme = _theme ?? Themes.Charm;
        var styles = theme.Theme(_hasDarkBg);
        return _focused ? styles.Focused : styles.Blurred;
    }

    private void ApplyStyles(FieldStyles styles)
    {
        _textInput.Styles.Focused.Prompt = styles.TextInput.Prompt;
        _textInput.Styles.Focused.Text = styles.TextInput.Text;
        _textInput.Styles.Focused.Placeholder = styles.TextInput.Placeholder;
        _textInput.Styles.Blurred.Prompt = styles.TextInput.Prompt;
        _textInput.Styles.Blurred.Text = styles.TextInput.Text;
        _textInput.Styles.Blurred.Placeholder = styles.TextInput.Placeholder;
    }

    public string RenderView()
    {
        var styles = ActiveStyles();
        ApplyStyles(styles);

        var maxWidth = Math.Max(0, _width - styles.Base.GetHorizontalFrameSize());
        if (maxWidth > 0)
        {
            var promptWidth = L.Width(_textInput.Prompt);
            _textInput.SetWidth(Math.Max(1, maxWidth - promptWidth));
        }

        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(_title.Value))
        {
            sb.Append(styles.Title.Render(InternalHelpers.Wrap(_title.Value, maxWidth)));
            if (_err is not null)
            {
                sb.Append(styles.ErrorIndicator.ToString());
            }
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

        sb.Append(_textInput.View());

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
        var title = string.IsNullOrEmpty(_title.Value) ? "Input" : _title.Value;
        var prompt = styles.Title.PaddingRight(1).Render(title);
        var val = Internal.Accessibility.PromptString(writer, reader, prompt, _accessor.Get() ?? string.Empty, _validate);
        _accessor.Set(val);
        _textInput.SetValue(val);
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.Input.Clone();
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
