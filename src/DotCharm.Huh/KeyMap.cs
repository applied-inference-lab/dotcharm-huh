using DotCharm.Bubbles.Key;

namespace DotCharm.Huh;

/// <summary>
/// Keybindings used to navigate and interact with forms and fields.
/// </summary>
public sealed class HuhKeyMap
{
    public KeyBinding Quit { get; set; } = new();
    public ConfirmKeyMap Confirm { get; set; } = new();
    public FilePickerKeyMap FilePicker { get; set; } = new();
    public InputKeyMap Input { get; set; } = new();
    public MultiSelectKeyMap MultiSelect { get; set; } = new();
    public NoteKeyMap Note { get; set; } = new();
    public SelectKeyMap Select { get; set; } = new();
    public TextKeyMap Text { get; set; } = new();

    public HuhKeyMap Clone() => new()
    {
        Quit = CloneBinding(Quit),
        Confirm = Confirm.Clone(),
        FilePicker = FilePicker.Clone(),
        Input = Input.Clone(),
        MultiSelect = MultiSelect.Clone(),
        Note = Note.Clone(),
        Select = Select.Clone(),
        Text = Text.Clone(),
    };

    internal static KeyBinding CloneBinding(KeyBinding b)
    {
        var copy = new KeyBinding();
        if (b.Keys.Count > 0) copy.SetKeys([.. b.Keys]);
        if (!string.IsNullOrEmpty(b.Help.Key) || !string.IsNullOrEmpty(b.Help.Desc))
            copy.SetHelp(b.Help.Key, b.Help.Desc);
        copy.SetEnabled(b.Enabled);
        return copy;
    }

    public static HuhKeyMap NewDefaultKeyMap() => new()
    {
        Quit = new KeyBinding(KeyBinding.WithKeys("ctrl+c")),
        Input = new InputKeyMap
        {
            AcceptSuggestion = new KeyBinding(KeyBinding.WithKeys("ctrl+e"), KeyBinding.WithHelp("ctrl+e", "complete")),
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("enter", "tab"), KeyBinding.WithHelp("enter", "next")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
        },
        FilePicker = new FilePickerKeyMap
        {
            GotoTop = new KeyBinding(KeyBinding.WithKeys("g"), KeyBinding.WithHelp("g", "first"), KeyBinding.WithDisabled()),
            GotoBottom = new KeyBinding(KeyBinding.WithKeys("G"), KeyBinding.WithHelp("G", "last"), KeyBinding.WithDisabled()),
            PageUp = new KeyBinding(KeyBinding.WithKeys("K", "pgup"), KeyBinding.WithHelp("pgup", "page up"), KeyBinding.WithDisabled()),
            PageDown = new KeyBinding(KeyBinding.WithKeys("J", "pgdown"), KeyBinding.WithHelp("pgdown", "page down"), KeyBinding.WithDisabled()),
            Back = new KeyBinding(KeyBinding.WithKeys("h", "backspace", "left", "esc"), KeyBinding.WithHelp("h", "back"), KeyBinding.WithDisabled()),
            Select = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "select"), KeyBinding.WithDisabled()),
            Up = new KeyBinding(KeyBinding.WithKeys("up", "k", "ctrl+k", "ctrl+p"), KeyBinding.WithHelp("↑", "up"), KeyBinding.WithDisabled()),
            Down = new KeyBinding(KeyBinding.WithKeys("down", "j", "ctrl+j", "ctrl+n"), KeyBinding.WithHelp("↓", "down"), KeyBinding.WithDisabled()),
            Open = new KeyBinding(KeyBinding.WithKeys("l", "right", "enter"), KeyBinding.WithHelp("enter", "open")),
            Close = new KeyBinding(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "close"), KeyBinding.WithDisabled()),
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("tab"), KeyBinding.WithHelp("tab", "next")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
        },
        Text = new TextKeyMap
        {
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("tab", "enter"), KeyBinding.WithHelp("enter", "next")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
            NewLine = new KeyBinding(KeyBinding.WithKeys("alt+enter", "ctrl+j"), KeyBinding.WithHelp("alt+enter / ctrl+j", "new line")),
            Editor = new KeyBinding(KeyBinding.WithKeys("ctrl+e"), KeyBinding.WithHelp("ctrl+e", "open editor")),
        },
        Select = new SelectKeyMap
        {
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("enter", "tab"), KeyBinding.WithHelp("enter", "select")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
            Up = new KeyBinding(KeyBinding.WithKeys("up", "k", "ctrl+k", "ctrl+p"), KeyBinding.WithHelp("↑", "up")),
            Down = new KeyBinding(KeyBinding.WithKeys("down", "j", "ctrl+j", "ctrl+n"), KeyBinding.WithHelp("↓", "down")),
            Left = new KeyBinding(KeyBinding.WithKeys("h", "left"), KeyBinding.WithHelp("←", "left"), KeyBinding.WithDisabled()),
            Right = new KeyBinding(KeyBinding.WithKeys("l", "right"), KeyBinding.WithHelp("→", "right"), KeyBinding.WithDisabled()),
            Filter = new KeyBinding(KeyBinding.WithKeys("/"), KeyBinding.WithHelp("/", "filter")),
            SetFilter = new KeyBinding(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "set filter"), KeyBinding.WithDisabled()),
            ClearFilter = new KeyBinding(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "clear filter"), KeyBinding.WithDisabled()),
            HalfPageUp = new KeyBinding(KeyBinding.WithKeys("ctrl+u"), KeyBinding.WithHelp("ctrl+u", "½ page up")),
            HalfPageDown = new KeyBinding(KeyBinding.WithKeys("ctrl+d"), KeyBinding.WithHelp("ctrl+d", "½ page down")),
            GotoTop = new KeyBinding(KeyBinding.WithKeys("home", "g"), KeyBinding.WithHelp("g/home", "go to start")),
            GotoBottom = new KeyBinding(KeyBinding.WithKeys("end", "G"), KeyBinding.WithHelp("G/end", "go to end")),
        },
        MultiSelect = new MultiSelectKeyMap
        {
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("enter", "tab"), KeyBinding.WithHelp("enter", "confirm")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
            Toggle = new KeyBinding(KeyBinding.WithKeys("space", "x"), KeyBinding.WithHelp("x", "toggle")),
            Up = new KeyBinding(KeyBinding.WithKeys("up", "k", "ctrl+p"), KeyBinding.WithHelp("↑", "up")),
            Down = new KeyBinding(KeyBinding.WithKeys("down", "j", "ctrl+n"), KeyBinding.WithHelp("↓", "down")),
            Filter = new KeyBinding(KeyBinding.WithKeys("/"), KeyBinding.WithHelp("/", "filter")),
            SetFilter = new KeyBinding(KeyBinding.WithKeys("enter", "esc"), KeyBinding.WithHelp("esc", "set filter"), KeyBinding.WithDisabled()),
            ClearFilter = new KeyBinding(KeyBinding.WithKeys("esc"), KeyBinding.WithHelp("esc", "clear filter"), KeyBinding.WithDisabled()),
            HalfPageUp = new KeyBinding(KeyBinding.WithKeys("ctrl+u"), KeyBinding.WithHelp("ctrl+u", "½ page up")),
            HalfPageDown = new KeyBinding(KeyBinding.WithKeys("ctrl+d"), KeyBinding.WithHelp("ctrl+d", "½ page down")),
            GotoTop = new KeyBinding(KeyBinding.WithKeys("home", "g"), KeyBinding.WithHelp("g/home", "go to start")),
            GotoBottom = new KeyBinding(KeyBinding.WithKeys("end", "G"), KeyBinding.WithHelp("G/end", "go to end")),
            SelectAll = new KeyBinding(KeyBinding.WithKeys("ctrl+a"), KeyBinding.WithHelp("ctrl+a", "select all")),
            SelectNone = new KeyBinding(KeyBinding.WithKeys("ctrl+a"), KeyBinding.WithHelp("ctrl+a", "select none"), KeyBinding.WithDisabled()),
        },
        Note = new NoteKeyMap
        {
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("enter", "tab"), KeyBinding.WithHelp("enter", "next")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
        },
        Confirm = new ConfirmKeyMap
        {
            Prev = new KeyBinding(KeyBinding.WithKeys("shift+tab"), KeyBinding.WithHelp("shift+tab", "back")),
            Next = new KeyBinding(KeyBinding.WithKeys("enter", "tab"), KeyBinding.WithHelp("enter", "next")),
            Submit = new KeyBinding(KeyBinding.WithKeys("enter"), KeyBinding.WithHelp("enter", "submit")),
            Toggle = new KeyBinding(KeyBinding.WithKeys("h", "l", "right", "left"), KeyBinding.WithHelp("←/→", "toggle")),
            Accept = new KeyBinding(KeyBinding.WithKeys("y", "Y"), KeyBinding.WithHelp("y", "Yes")),
            Reject = new KeyBinding(KeyBinding.WithKeys("n", "N"), KeyBinding.WithHelp("n", "No")),
        },
    };
}

public sealed class InputKeyMap
{
    public KeyBinding AcceptSuggestion { get; set; } = new();
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();

    public InputKeyMap Clone() => new()
    {
        AcceptSuggestion = HuhKeyMap.CloneBinding(AcceptSuggestion),
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Submit = HuhKeyMap.CloneBinding(Submit),
    };
}

public sealed class TextKeyMap
{
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding NewLine { get; set; } = new();
    public KeyBinding Editor { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();

    public TextKeyMap Clone() => new()
    {
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        NewLine = HuhKeyMap.CloneBinding(NewLine),
        Editor = HuhKeyMap.CloneBinding(Editor),
        Submit = HuhKeyMap.CloneBinding(Submit),
    };
}

public sealed class SelectKeyMap
{
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Up { get; set; } = new();
    public KeyBinding Down { get; set; } = new();
    public KeyBinding HalfPageUp { get; set; } = new();
    public KeyBinding HalfPageDown { get; set; } = new();
    public KeyBinding GotoTop { get; set; } = new();
    public KeyBinding GotoBottom { get; set; } = new();
    public KeyBinding Left { get; set; } = new();
    public KeyBinding Right { get; set; } = new();
    public KeyBinding Filter { get; set; } = new();
    public KeyBinding SetFilter { get; set; } = new();
    public KeyBinding ClearFilter { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();

    public SelectKeyMap Clone() => new()
    {
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Up = HuhKeyMap.CloneBinding(Up),
        Down = HuhKeyMap.CloneBinding(Down),
        HalfPageUp = HuhKeyMap.CloneBinding(HalfPageUp),
        HalfPageDown = HuhKeyMap.CloneBinding(HalfPageDown),
        GotoTop = HuhKeyMap.CloneBinding(GotoTop),
        GotoBottom = HuhKeyMap.CloneBinding(GotoBottom),
        Left = HuhKeyMap.CloneBinding(Left),
        Right = HuhKeyMap.CloneBinding(Right),
        Filter = HuhKeyMap.CloneBinding(Filter),
        SetFilter = HuhKeyMap.CloneBinding(SetFilter),
        ClearFilter = HuhKeyMap.CloneBinding(ClearFilter),
        Submit = HuhKeyMap.CloneBinding(Submit),
    };
}

public sealed class MultiSelectKeyMap
{
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Up { get; set; } = new();
    public KeyBinding Down { get; set; } = new();
    public KeyBinding HalfPageUp { get; set; } = new();
    public KeyBinding HalfPageDown { get; set; } = new();
    public KeyBinding GotoTop { get; set; } = new();
    public KeyBinding GotoBottom { get; set; } = new();
    public KeyBinding Toggle { get; set; } = new();
    public KeyBinding Filter { get; set; } = new();
    public KeyBinding SetFilter { get; set; } = new();
    public KeyBinding ClearFilter { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();
    public KeyBinding SelectAll { get; set; } = new();
    public KeyBinding SelectNone { get; set; } = new();

    public MultiSelectKeyMap Clone() => new()
    {
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Up = HuhKeyMap.CloneBinding(Up),
        Down = HuhKeyMap.CloneBinding(Down),
        HalfPageUp = HuhKeyMap.CloneBinding(HalfPageUp),
        HalfPageDown = HuhKeyMap.CloneBinding(HalfPageDown),
        GotoTop = HuhKeyMap.CloneBinding(GotoTop),
        GotoBottom = HuhKeyMap.CloneBinding(GotoBottom),
        Toggle = HuhKeyMap.CloneBinding(Toggle),
        Filter = HuhKeyMap.CloneBinding(Filter),
        SetFilter = HuhKeyMap.CloneBinding(SetFilter),
        ClearFilter = HuhKeyMap.CloneBinding(ClearFilter),
        Submit = HuhKeyMap.CloneBinding(Submit),
        SelectAll = HuhKeyMap.CloneBinding(SelectAll),
        SelectNone = HuhKeyMap.CloneBinding(SelectNone),
    };
}

public sealed class FilePickerKeyMap
{
    public KeyBinding Open { get; set; } = new();
    public KeyBinding Close { get; set; } = new();
    public KeyBinding GotoTop { get; set; } = new();
    public KeyBinding GotoBottom { get; set; } = new();
    public KeyBinding PageUp { get; set; } = new();
    public KeyBinding PageDown { get; set; } = new();
    public KeyBinding Back { get; set; } = new();
    public KeyBinding Select { get; set; } = new();
    public KeyBinding Up { get; set; } = new();
    public KeyBinding Down { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();

    public FilePickerKeyMap Clone() => new()
    {
        Open = HuhKeyMap.CloneBinding(Open),
        Close = HuhKeyMap.CloneBinding(Close),
        GotoTop = HuhKeyMap.CloneBinding(GotoTop),
        GotoBottom = HuhKeyMap.CloneBinding(GotoBottom),
        PageUp = HuhKeyMap.CloneBinding(PageUp),
        PageDown = HuhKeyMap.CloneBinding(PageDown),
        Back = HuhKeyMap.CloneBinding(Back),
        Select = HuhKeyMap.CloneBinding(Select),
        Up = HuhKeyMap.CloneBinding(Up),
        Down = HuhKeyMap.CloneBinding(Down),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Next = HuhKeyMap.CloneBinding(Next),
        Submit = HuhKeyMap.CloneBinding(Submit),
    };
}

public sealed class NoteKeyMap
{
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();

    public NoteKeyMap Clone() => new()
    {
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Submit = HuhKeyMap.CloneBinding(Submit),
    };
}

public sealed class ConfirmKeyMap
{
    public KeyBinding Next { get; set; } = new();
    public KeyBinding Prev { get; set; } = new();
    public KeyBinding Toggle { get; set; } = new();
    public KeyBinding Submit { get; set; } = new();
    public KeyBinding Accept { get; set; } = new();
    public KeyBinding Reject { get; set; } = new();

    public ConfirmKeyMap Clone() => new()
    {
        Next = HuhKeyMap.CloneBinding(Next),
        Prev = HuhKeyMap.CloneBinding(Prev),
        Toggle = HuhKeyMap.CloneBinding(Toggle),
        Submit = HuhKeyMap.CloneBinding(Submit),
        Accept = HuhKeyMap.CloneBinding(Accept),
        Reject = HuhKeyMap.CloneBinding(Reject),
    };
}
