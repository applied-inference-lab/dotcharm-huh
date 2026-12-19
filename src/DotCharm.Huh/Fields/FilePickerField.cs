using System.Text;
using DotCharm.Bubbles.FilePicker;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;

namespace DotCharm.Huh;

/// <summary>
/// A file/directory picker field wrapping <see cref="FilePickerModel"/>.
/// </summary>
public sealed class FilePicker : IField
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<string> _accessor = new EmbeddedAccessor<string>(string.Empty);
    private string _key = string.Empty;
    private readonly FilePickerModel _picker;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);

    private Func<string, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private bool _picking;
    private int _width;
    private int _height = 10;

    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private FilePickerKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().FilePicker;

    public FilePicker()
    {
        _picker = FilePickerModel.New();
        _picker.Height = _height;
    }

    public FilePicker Value(Func<string> getter, Action<string> setter)
        => Accessor(new DelegateAccessor<string>(getter, setter));

    public FilePicker Value(string initialValue)
    {
        _accessor.Set(initialValue);
        return this;
    }

    public FilePicker Accessor(IAccessor<string> accessor)
    {
        _accessor = accessor;
        return this;
    }

    public FilePicker Key(string key)
    {
        _key = key;
        return this;
    }

    public FilePicker Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public FilePicker TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public FilePicker Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public FilePicker DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public FilePicker CurrentDirectory(string directory)
    {
        _picker.CurrentDirectory = directory;
        return this;
    }

    public FilePicker AllowedTypes(params string[] types)
    {
        _picker.AllowedTypes = [.. types];
        return this;
    }

    public FilePicker ShowHidden(bool show = true)
    {
        _picker.ShowHidden = show;
        return this;
    }

    public FilePicker ShowPermissions(bool show = true)
    {
        _picker.ShowPermissions = show;
        return this;
    }

    public FilePicker ShowSize(bool show = true)
    {
        _picker.ShowSize = show;
        return this;
    }

    public FilePicker Picking(bool picking = true)
    {
        _picking = picking;
        UpdateKeymapForPicking();
        return this;
    }

    public FilePicker Height(int height)
    {
        _height = Math.Max(1, height);
        _picker.Height = _height;
        return this;
    }

    public FilePicker Validate(Func<string, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    private void UpdateKeymapForPicking()
    {
        _keymap.Open.SetEnabled(!_picking);
        _keymap.Close.SetEnabled(_picking);
        _keymap.Up.SetEnabled(_picking);
        _keymap.Down.SetEnabled(_picking);
        _keymap.Select.SetEnabled(_picking);
        _keymap.Back.SetEnabled(_picking);
        _keymap.GotoTop.SetEnabled(_picking);
        _keymap.GotoBottom.SetEnabled(_picking);
        _keymap.PageUp.SetEnabled(_picking);
        _keymap.PageDown.SetEnabled(_picking);
    }

    public Cmd? Focus()
    {
        _focused = true;
        return _picker.Init();
    }

    public Cmd? Blur()
    {
        _focused = false;
        _picking = false;
        UpdateKeymapForPicking();
        _err = _validate(_accessor.Get() ?? string.Empty);
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => _picking;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        [_keymap.Open, _keymap.Close, _keymap.Up, _keymap.Down, _keymap.Select, _keymap.Back, _keymap.Prev, _keymap.Submit, _keymap.Next];

    public Cmd? Init() => _picker.Init();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        var cmds = new List<Cmd?>();

        switch (msg)
        {
            case BackgroundColorMsg bg:
                _hasDarkBg = bg.IsDark();
                break;

            case UpdateFieldMsg:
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
                break;

            case UpdateTitleMsg tm when tm.Id == _id && tm.Hash == _title.BindingsHash:
                _title.Update(tm.Title);
                break;

            case UpdateDescriptionMsg dm when dm.Id == _id && dm.Hash == _description.BindingsHash:
                _description.Update(dm.Description);
                break;

            case KeyPressMsg keyMsg:
                _err = null;
                if (!_picking)
                {
                    if (KeyMatcher.Matches(keyMsg, _keymap.Open))
                    {
                        _picking = true;
                        UpdateKeymapForPicking();
                        cmds.Add(_picker.Init());
                        return (this, HuhCommands.Batch(cmds.ToArray()));
                    }
                    if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                    {
                        return (this, HuhCommands.PrevField);
                    }
                    if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                    {
                        return (this, HuhCommands.NextField);
                    }
                    return (this, null);
                }

                if (KeyMatcher.Matches(keyMsg, _keymap.Close))
                {
                    _picking = false;
                    UpdateKeymapForPicking();
                    return (this, null);
                }
                break;
        }

        if (_picking || msg is not KeyPressMsg)
        {
            var (_, fpCmd) = _picker.Update(msg);
            if (fpCmd is not null) cmds.Add(fpCmd);

            var (selected, path) = _picker.DidSelectFile(msg);
            if (selected)
            {
                _accessor.Set(path);
                _picking = false;
                UpdateKeymapForPicking();
                cmds.Add(HuhCommands.NextField);
            }
            else
            {
                var (disabled, disabledPath) = _picker.DidSelectDisabledFile(msg);
                if (disabled)
                {
                    _err = new ValidationException($"{Path.GetFileName(disabledPath)} is not valid.");
                }
            }
        }

        return (this, HuhCommands.Batch(cmds.ToArray()));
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

        if (_picking)
        {
            sb.Append(_picker.View());
        }
        else
        {
            var current = _accessor.Get();
            sb.Append(string.IsNullOrEmpty(current)
                ? styles.TextInput.Placeholder.Render("No file selected")
                : styles.File.Render(current));
        }

        var baseStyle = styles.Base;
        if (_width > 0) baseStyle = baseStyle.Width(_width);
        if (_height > 0 && _picking) baseStyle = baseStyle.Height(_height);
        return baseStyle.Render(sb.ToString());
    }

    public View View() => new(RenderView());

    public void Run() => HuhRunner.Run(this);
    public Task RunAsync(CancellationToken cancellationToken = default) => HuhRunner.RunAsync(this, cancellationToken);

    public void RunAccessible(TextWriter writer, TextReader reader)
    {
        var styles = ActiveStyles();
        var title = string.IsNullOrEmpty(_title.Value) ? "File" : _title.Value;
        var prompt = styles.Title.PaddingRight(1).Render(title);
        var path = Internal.Accessibility.PromptString(writer, reader, prompt, _accessor.Get() ?? string.Empty, s =>
        {
            if (!File.Exists(s)) return new ValidationException($"file does not exist: {s}");
            return _validate(s);
        });
        _accessor.Set(path);
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.FilePicker.Clone();
        UpdateKeymapForPicking();
        return this;
    }

    public IField WithWidth(int width)
    {
        _width = width;
        return this;
    }

    public IField WithHeight(int height)
    {
        Height(height);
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
