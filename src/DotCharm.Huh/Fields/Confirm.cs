using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A boolean confirmation prompt field with affirmative and negative buttons.
/// </summary>
public sealed class Confirm : IField
{
    private readonly int _id = InternalHelpers.NextId();
    private IAccessor<bool> _accessor = new EmbeddedAccessor<bool>();
    private string _key = string.Empty;

    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);
    private string _affirmative = "Yes";
    private string _negative = "No";

    private Func<bool, Exception?> _validate = static _ => null;
    private Exception? _err;

    private bool _focused;
    private int _width;
    private int _height;
    private bool _inline;
    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private ConfirmKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().Confirm;
    private DotCharm.Lipgloss.Position _buttonAlignment = DotCharm.Lipgloss.Position.Center;

    public Confirm Validate(Func<bool, Exception?> validate)
    {
        _validate = validate;
        return this;
    }

    public Confirm Affirmative(string affirmative)
    {
        _affirmative = affirmative;
        return this;
    }

    public Confirm Negative(string negative)
    {
        _negative = negative;
        return this;
    }

    public Confirm Value(Func<bool> getter, Action<bool> setter)
        => Accessor(new DelegateAccessor<bool>(getter, setter));

    public Confirm Value(bool initialValue)
    {
        _accessor.Set(initialValue);
        return this;
    }

    public Confirm Accessor(IAccessor<bool> accessor)
    {
        _accessor = accessor;
        return this;
    }

    public Confirm Key(string key)
    {
        _key = key;
        return this;
    }

    public Confirm Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Confirm TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Confirm Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Confirm DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Confirm Inline(bool inline = true)
    {
        _inline = inline;
        return this;
    }

    public Confirm WithButtonAlignment(DotCharm.Lipgloss.Position alignment)
    {
        _buttonAlignment = alignment;
        return this;
    }

    public Cmd? Focus()
    {
        _focused = true;
        return null;
    }

    public Cmd? Blur()
    {
        _focused = false;
        _err = _validate(_accessor.Get());
        return null;
    }

    public Exception? Error() => _err;
    public bool Skip() => false;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() =>
        [_keymap.Toggle, _keymap.Prev, _keymap.Submit, _keymap.Next, _keymap.Accept, _keymap.Reject];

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
                var (updateTitle, titleHash) = _title.ShouldUpdate();
                if (updateTitle)
                {
                    _title.BindingsHash = titleHash;
                    if (!_title.LoadFromCache())
                    {
                        _title.Loading = true;
                        var fn = _title.Func!;
                        cmds.Add(() => new UpdateTitleMsg(_id, titleHash, fn()));
                    }
                }
                var (updateDesc, descHash) = _description.ShouldUpdate();
                if (updateDesc)
                {
                    _description.BindingsHash = descHash;
                    if (!_description.LoadFromCache())
                    {
                        _description.Loading = true;
                        var fn = _description.Func!;
                        cmds.Add(() => new UpdateDescriptionMsg(_id, descHash, fn()));
                    }
                }
                break;

            case UpdateTitleMsg titleMsg when titleMsg.Id == _id && titleMsg.Hash == _title.BindingsHash:
                _title.Update(titleMsg.Title);
                break;

            case UpdateDescriptionMsg descMsg when descMsg.Id == _id && descMsg.Hash == _description.BindingsHash:
                _description.Update(descMsg.Description);
                break;

            case KeyPressMsg keyMsg:
                _err = null;
                if (KeyMatcher.Matches(keyMsg, _keymap.Toggle))
                {
                    if (!string.IsNullOrEmpty(_negative))
                    {
                        _accessor.Set(!_accessor.Get());
                    }
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    cmds.Add(HuhCommands.PrevField);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Next, _keymap.Submit))
                {
                    cmds.Add(HuhCommands.NextField);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Accept))
                {
                    _accessor.Set(true);
                    cmds.Add(HuhCommands.NextField);
                }
                else if (KeyMatcher.Matches(keyMsg, _keymap.Reject))
                {
                    _accessor.Set(false);
                    cmds.Add(HuhCommands.NextField);
                }
                break;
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

        var wroteHeader = false;
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(_title.Value))
        {
            sb.Append(styles.Title.Render(InternalHelpers.Wrap(_title.Value, maxWidth)));
            wroteHeader = true;
        }
        if (_err is not null)
        {
            sb.Append(styles.ErrorIndicator.ToString());
            wroteHeader = true;
        }
        if (!string.IsNullOrEmpty(_description.Value))
        {
            var desc = styles.Description.Render(InternalHelpers.Wrap(_description.Value, maxWidth));
            if (!_inline)
            {
                sb.Append('\n');
            }
            sb.Append(desc);
            wroteHeader = true;
        }
        if (!_inline && wroteHeader)
        {
            sb.Append("\n\n");
        }

        string affirmative;
        var negative = string.Empty;
        if (!string.IsNullOrEmpty(_negative))
        {
            if (_accessor.Get())
            {
                affirmative = styles.FocusedButton.Render(_affirmative);
                negative = styles.BlurredButton.Render(_negative);
            }
            else
            {
                affirmative = styles.BlurredButton.Render(_affirmative);
                negative = styles.FocusedButton.Render(_negative);
            }
            _keymap.Reject.SetHelp("n", _negative);
        }
        else
        {
            affirmative = styles.FocusedButton.Render(_affirmative);
            _keymap.Reject.SetEnabled(false);
        }

        _keymap.Accept.SetHelp("y", _affirmative);

        var buttonsRow = string.IsNullOrEmpty(negative)
            ? affirmative
            : L.JoinHorizontal(_buttonAlignment, affirmative, negative);

        var promptWidth = L.Width(sb.ToString());
        var buttonsWidth = L.Width(buttonsRow);
        var renderWidth = Math.Max(buttonsWidth, promptWidth);

        var btnStyle = L.NewStyle().Width(renderWidth).Align(_buttonAlignment);
        sb.Append(btnStyle.Render(buttonsRow));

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
        var defaultValue = _accessor.Get();
        var opts = defaultValue ? "[Y/n]" : "[y/N]";
        var title = string.IsNullOrEmpty(_title.Value) ? "Choose" : _title.Value;
        var prompt = styles.Title.PaddingRight(1).Render($"{title} {opts}");
        _accessor.Set(Internal.Accessibility.PromptBool(writer, reader, prompt, defaultValue));
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.Confirm.Clone();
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
    public override string ToString() => _accessor.Get() ? _affirmative : _negative;
}
