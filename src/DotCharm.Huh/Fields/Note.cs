using System.Text;
using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A non-interactive informational field that displays a title, description, and optional Next button.
/// </summary>
public sealed class Note : IField
{
    private readonly int _id = InternalHelpers.NextId();
    private readonly Eval<string> _title = new(string.Empty);
    private readonly Eval<string> _description = new(string.Empty);
    private string _nextLabel = "Next";

    private bool _focused;
    private bool _showNextButton;
    private bool _skip = true;

    private int _height;
    private int _width;

    private ITheme? _theme;
    private bool _hasDarkBg = true;
    private NoteKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap().Note;

    public Note Title(string title)
    {
        _title.Value = title;
        _title.Func = null;
        return this;
    }

    public Note TitleFunc(Func<string> func, object? bindings = null)
    {
        _title.Func = func;
        _title.Bindings = bindings;
        return this;
    }

    public Note Description(string description)
    {
        _description.Value = description;
        _description.Func = null;
        return this;
    }

    public Note DescriptionFunc(Func<string> func, object? bindings = null)
    {
        _description.Func = func;
        _description.Bindings = bindings;
        return this;
    }

    public Note Height(int height)
    {
        _height = height;
        return this;
    }

    public Note Next(bool show = true)
    {
        _showNextButton = show;
        return this;
    }

    public Note NextLabel(string label)
    {
        _nextLabel = label;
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
        return null;
    }

    public Exception? Error() => null;
    public bool Skip() => _skip;
    public bool Zoom() => false;

    public IReadOnlyList<KeyBinding> KeyBinds() => [_keymap.Prev, _keymap.Submit, _keymap.Next];

    public Cmd? Init() => null;

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case BackgroundColorMsg bg:
                _hasDarkBg = bg.IsDark();
                break;

            case UpdateFieldMsg:
                var cmds = new List<Cmd?>();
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
                return (this, HuhCommands.Batch(cmds.ToArray()));

            case UpdateTitleMsg titleMsg when titleMsg.Id == _id && titleMsg.Hash == _title.BindingsHash:
                _title.Update(titleMsg.Title);
                break;

            case UpdateDescriptionMsg descMsg when descMsg.Id == _id && descMsg.Hash == _description.BindingsHash:
                _description.Update(descMsg.Description);
                break;

            case KeyPressMsg keyMsg:
                if (KeyMatcher.Matches(keyMsg, _keymap.Prev))
                {
                    return (this, HuhCommands.PrevField);
                }
                return (this, HuhCommands.NextField);
        }

        return (this, null);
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
        var maxWidth = Math.Max(0, _width - styles.Card.GetHorizontalFrameSize());
        var sb = new StringBuilder();

        if (!string.IsNullOrEmpty(_title.Value) || _title.Func is not null)
        {
            sb.Append(styles.NoteTitle.Render(InternalHelpers.Wrap(_title.Value, maxWidth)));
        }
        if (!string.IsNullOrEmpty(_description.Value) || _description.Func is not null)
        {
            sb.Append('\n');
            sb.Append(InternalHelpers.Wrap(_description.Value, maxWidth));
            sb.Append('\n');
        }
        if (_showNextButton)
        {
            sb.Append('\n');
            sb.Append(styles.Next.Render(_nextLabel));
        }

        var card = styles.Card;
        if (_height > 0) card = card.Height(_height);
        if (_width > 0) card = card.Width(_width);
        return card.Render(sb.ToString());
    }

    public View View() => new(RenderView());

    public void Run() => HuhRunner.Run(this);
    public Task RunAsync(CancellationToken cancellationToken = default) => HuhRunner.RunAsync(this, cancellationToken);

    public void RunAccessible(TextWriter writer, TextReader reader)
    {
        var styles = ActiveStyles();
        if (!string.IsNullOrEmpty(_title.Value))
        {
            writer.WriteLine(styles.Title.Render(_title.Value));
        }
        if (!string.IsNullOrEmpty(_description.Value))
        {
            writer.WriteLine(_description.Value);
        }
        writer.Flush();
    }

    public IField WithTheme(ITheme theme)
    {
        _theme ??= theme;
        return this;
    }

    public IField WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap.Note.Clone();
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
        if (position.Field == position.FirstField && position.Field == position.LastField)
        {
            _skip = false;
        }
        _keymap.Prev.SetEnabled(!position.IsFirst());
        _keymap.Next.SetEnabled(!position.IsLast());
        _keymap.Submit.SetEnabled(position.IsLast());
        return this;
    }

    public string GetKey() => string.Empty;
    public object? GetValue() => null;
}
