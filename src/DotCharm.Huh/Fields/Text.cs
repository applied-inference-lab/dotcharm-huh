using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.Bubbles.TextArea;
using DotCharm.BubbleTea;

namespace DotCharm.Huh;

/// <summary>
/// A multi-line text area field wrapping <see cref="TextAreaModel"/>.
/// </summary>
public sealed class Text : IField
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<string> _accessor = new EmbeddedAccessor<string>(string.Empty);
    private string _key = string.Empty;
    private readonly TextAreaModel _textArea;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);
    private readonly Eval<string> _placeholder = new(string.Empty);

    private Func<string, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private int _width;
    private int _height;
    private int _lines = 6;
    private bool _externalEditor;
    private string _editor = string.Empty;
    private string _editorExt = "md";

    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private TextKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().Text;

    public Text()
    {
        _textArea = TextAreaModel.New();
        _textArea.ShowLineNumbers = false;
        _textArea.SetHeight(_lines);
    }

    public Text Validate(Func<string, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    public Text Value(Func<string> getter, Action<string> setter)
        => Accessor(new DelegateAccessor<string>(getter, setter));

    public Text Value(string initialValue)
    {
        _accessor.Set(initialValue);
        _textArea.SetValue(initialValue);
        return this;
    }

    public Text Accessor(IAccessor<string> accessor)
    {
        _accessor = accessor;
        _textArea.SetValue(_accessor.Get() ?? string.Empty);
        return this;
    }

    public Text Key(string key)
    {
        _key = key;
        return this;
    }

    public Text Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Text TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Text Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Text DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Text Placeholder(string placeholder)
    {
        _placeholder.Value = placeholder;
        _placeholder.Func = null;
        _textArea.Placeholder = placeholder;
        return this;
    }

    public Text PlaceholderFunc(Func<string> func, object? bindings = null)
    {
        _placeholder.Func = func;
        _placeholder.Bindings = bindings;
        return this;
    }

    public Text Lines(int lines)
    {
        _lines = Math.Max(1, lines);
        _textArea.SetHeight(_lines);
        return this;
    }

    public Text ShowLineNumbers(bool show = true)
    {
        _textArea.ShowLineNumbers = show;
        return this;
    }

    public Text CharLimit(int limit)
    {
        _textArea.CharLimit = limit;
        return this;
    }

    public Text ExternalEditor(bool enabled = true)
    {
        _externalEditor = enabled;
        return this;
    }

    public Text Editor(params string[] editor)
    {
        _editor = string.Join(' ', editor);
        return this;
    }

    public Text EditorExtension(string ext)
    {
        _editorExt = ext.TrimStart('.');
        return this;
    }

    public Cmd? Focus()
    {
        _focused = true;
        return _textArea.Focus();
    }

    public Cmd? Blur()
    {
        _focused = false;
        var val = _textArea.Value;
        _accessor.Set(val);
        _textArea.Blur();
        _err = _validate(val);
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        _externalEditor
            ? [_keymap.NewLine, _keymap.Editor, _keymap.Prev, _keymap.Submit, _keymap.Next]
            : [_keymap.NewLine, _keymap.Prev, _keymap.Submit, _keymap.Next];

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
                _textArea.Placeholder = pm.Placeholder;
                break;

            case KeyPressMsg keyMsg:
                _err = null;
                if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    _accessor.Set(_textArea.Value);
                    return (this, HuhCommands.PrevField);
                }
                if (KeyMatcher.Matches(keyMsg, _keymap.NewLine))
                {
                    var (_, nlCmd) = _textArea.Update(new KeyPressMsg(new Key(Code: KeyCode.Enter)));
                    if (nlCmd is not null) cmds.Add(nlCmd);
                    _accessor.Set(_textArea.Value);
                    return (this, HuhCommands.Batch(cmds.ToArray()));
                }
                if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                {
                    _accessor.Set(_textArea.Value);
                    return (this, HuhCommands.NextField);
                }
                break;
        }

        var (_, taCmd) = _textArea.Update(msg);
        if (taCmd is not null) cmds.Add(taCmd);
        _accessor.Set(_textArea.Value);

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
                _textArea.Placeholder = _placeholder.Value;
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
        _textArea.Styles.Focused.Prompt = styles.TextInput.Prompt;
        _textArea.Styles.Focused.Text = styles.TextInput.Text;
        _textArea.Styles.Focused.Placeholder = styles.TextInput.Placeholder;
        _textArea.Styles.Blurred.Prompt = styles.TextInput.Prompt;
        _textArea.Styles.Blurred.Text = styles.TextInput.Text;
        _textArea.Styles.Blurred.Placeholder = styles.TextInput.Placeholder;

        var maxWidth = Math.Max(0, _width - styles.Base.GetHorizontalFrameSize());
        if (maxWidth > 0)
        {
            _textArea.SetWidth(maxWidth);
        }

        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(_title.Value))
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

        sb.Append(_textArea.View());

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
        var title = string.IsNullOrEmpty(_title.Value) ? "Text" : _title.Value;
        var prompt = styles.Title.PaddingRight(1).Render(title);
        var val = Internal.Accessibility.PromptString(writer, reader, prompt, _accessor.Get() ?? string.Empty, _validate);
        _accessor.Set(val);
        _textArea.SetValue(val);
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.Text.Clone();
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
