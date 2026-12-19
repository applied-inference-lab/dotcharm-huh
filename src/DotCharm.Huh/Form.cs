using DotCharm.Bubbles.Key;
using DotCharm.BubbleTea;
using DotCharm.Huh.Internal;

namespace DotCharm.Huh;

/// <summary>
/// A multi-page terminal form composed of <see cref="Group"/> instances.
/// Implements <see cref="IModel"/> for standalone or embedded BubbleTea execution.
/// </summary>
public sealed class Form : IModel
{
    private const int DefaultWidth = 80;

    private readonly Selector<Group> _selector;
    private readonly Dictionary<string, object?> _results = new(StringComparer.Ordinal);

    public FormState State { get; private set; } = FormState.Normal;
    public Cmd? SubmitCmd { get; set; }
    public Cmd? CancelCmd { get; set; }

    private bool _accessible;
    private bool _quitting;
    private bool _aborted;
    private int _width = DefaultWidth;
    private int _height;
    private int _autoHeight;
    private bool _hasExplicitWidth;
    private bool _hasExplicitHeight;
    private ITheme _theme = Themes.Charm;
    private bool _hasDarkBg = true;
    private HuhKeyMap _keymap = HuhKeyMap.NewDefaultKeyMap();
    private ILayout _layout = Layouts.Default;
    private bool _showHelp = true;
    private bool _showErrors = true;
    private TimeSpan? _timeout;
    private ProgramOption[] _programOptions = [];
    private TextWriter _accessibleOut = TextWriter.Null;
    private TextReader _accessibleIn = TextReader.Null;

    public Form(params Group[] groups)
    {
        _selector = new Selector<Group>(groups);
        SyncGroupSettings();
    }

    public static Form NewForm(params Group[] groups) => new(groups);
    public static Group NewGroup(params IField[] fields) => new(fields);
    public static Input NewInput() => new();
    public static Text NewText() => new();
    public static Select<T> NewSelect<T>() where T : notnull => new();
    public static MultiSelect<T> NewMultiSelect<T>() where T : notnull => new();
    public static Confirm NewConfirm() => new();
    public static Note NewNote() => new();
    public static FilePicker NewFilePicker() => new();
    public static HuhSpinner NewSpinner() => new();

    internal Group? ActiveGroup => _selector.Empty ? null : _selector.Selected();

    internal IReadOnlyList<Group> VisibleGroups()
        => _selector.Items.Where(g => !g.IsHidden()).ToList();

    public Form WithTheme(ITheme theme)
    {
        _theme = theme;
        SyncGroupSettings();
        return this;
    }

    public Form WithKeyMap(HuhKeyMap keyMap)
    {
        _keymap = keyMap;
        SyncGroupSettings();
        return this;
    }

    public Form WithLayout(ILayout layout)
    {
        _layout = layout;
        SyncGroupSettings();
        return this;
    }

    public Form WithWidth(int width)
    {
        _width = width;
        _hasExplicitWidth = true;
        SyncGroupSettings();
        return this;
    }

    public Form WithHeight(int height)
    {
        _height = height;
        _hasExplicitHeight = true;
        SyncGroupSettings();
        return this;
    }

    public Form WithAccessible(bool accessible = true)
    {
        _accessible = accessible;
        return this;
    }

    public Form WithAccessibleIO(TextWriter writer, TextReader reader)
    {
        _accessibleOut = writer;
        _accessibleIn = reader;
        return this;
    }

    public Form WithShowHelp(bool show = true)
    {
        _showHelp = show;
        SyncGroupSettings();
        return this;
    }

    public Form WithShowErrors(bool show = true)
    {
        _showErrors = show;
        SyncGroupSettings();
        return this;
    }

    public Form WithTimeout(TimeSpan timeout)
    {
        _timeout = timeout;
        return this;
    }

    public Form WithProgramOptions(params ProgramOption[] options)
    {
        _programOptions = options;
        return this;
    }

    public object? Get(string key) => _results.TryGetValue(key, out var val) ? val : null;
    public string GetString(string key) => Get(key) as string ?? string.Empty;
    public bool GetBool(string key) => Get(key) is true;
    public int GetInt(string key) => Get(key) is int i ? i : 0;

    public IReadOnlyList<Exception> Errors()
    {
        var errs = new List<Exception>();
        foreach (var g in _selector.Items)
        {
            errs.AddRange(g.Errors());
        }
        return errs;
    }

    private void SyncGroupSettings()
    {
        var visible = VisibleGroups();
        for (var i = 0; i < _selector.Total; i++)
        {
            var g = _selector.Get(i);
            g.WithTheme(_theme);
            g.WithKeyMap(_keymap);
            g.WithShowHelp(_showHelp);
            g.WithShowErrors(_showErrors);
            g.WithWidth(_layout.GroupWidth(this, g, _width));
            var effectiveH = _hasExplicitHeight ? _height : _autoHeight;
            if (effectiveH > 0) g.WithHeight(effectiveH);
            g.SetActive(i == _selector.Index);
        }

        var firstGroup = 0;
        var lastGroup = Math.Max(0, visible.Count - 1);
        for (var i = 0; i < visible.Count; i++)
        {
            visible[i].UpdatePositions(i, visible.Count, firstGroup, lastGroup);
        }
    }

    private void CollectResults()
    {
        foreach (var g in _selector.Items)
        {
            foreach (var f in g.Fields)
            {
                var k = f.GetKey();
                if (!string.IsNullOrEmpty(k))
                {
                    _results[k] = f.GetValue();
                }
            }
        }
    }

    public Cmd? Init()
    {
        SyncGroupSettings();
        var cmds = new List<Cmd?>();
        foreach (var g in _selector.Items) cmds.Add(g.Init());
        if (!_selector.Empty) cmds.Add(_selector.Selected().FocusFirst());
        cmds.Add(HuhCommands.UpdateField);
        return HuhCommands.Batch(cmds.ToArray());
    }

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        var cmds = new List<Cmd?>();

        switch (msg)
        {
            case BackgroundColorMsg bg:
                _hasDarkBg = bg.IsDark();
                break;

            case WindowSizeMsg ws:
                if (!_hasExplicitWidth)
                {
                    _width = Math.Max(1, ws.Width - 1);
                }
                if (!_hasExplicitHeight)
                {
                    var neededHeight = 0;
                    foreach (var g in VisibleGroups())
                    {
                        neededHeight = Math.Max(neededHeight, g.RawHeight());
                    }
                    _autoHeight = Math.Min(neededHeight, Math.Max(1, ws.Height - 1));
                }
                SyncGroupSettings();
                break;

            case KeyPressMsg keyMsg when KeyMatcher.Matches(keyMsg, _keymap.Quit):
                _aborted = true;
                _quitting = true;
                State = FormState.Aborted;
                return (this, CancelCmd ?? Tea.Quit);

            case NextGroupMsg:
                return HandleNextGroup(cmds);

            case PrevGroupMsg:
                return HandlePrevGroup(cmds);
        }

        if (!_selector.Empty)
        {
            var (_, gCmd) = _selector.Selected().Update(msg);
            if (ReferenceEquals(gCmd, HuhCommands.NextGroup))
            {
                return HandleNextGroup(cmds);
            }
            if (ReferenceEquals(gCmd, HuhCommands.PrevGroup))
            {
                return HandlePrevGroup(cmds);
            }
            if (gCmd is not null) cmds.Add(gCmd);
        }

        CollectResults();
        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private (IModel Model, Cmd? Command) HandleNextGroup(List<Cmd?> cmds)
    {
        if (!AdvanceGroup(1, cmds))
        {
            CollectResults();
            _quitting = true;
            State = FormState.Completed;
            return (this, SubmitCmd ?? Tea.Quit);
        }
        SyncGroupSettings();
        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private (IModel Model, Cmd? Command) HandlePrevGroup(List<Cmd?> cmds)
    {
        AdvanceGroup(-1, cmds);
        SyncGroupSettings();
        return (this, HuhCommands.Batch(cmds.ToArray()));
    }

    private bool AdvanceGroup(int delta, List<Cmd?> cmds)
    {
        var idx = _selector.Index + delta;
        while (idx >= 0 && idx < _selector.Total)
        {
            if (!_selector.Get(idx).IsHidden())
            {
                _selector.SetIndex(idx);
                cmds.Add(delta > 0 ? _selector.Selected().FocusFirst() : _selector.Selected().FocusLast());
                cmds.Add(HuhCommands.UpdateField);
                return true;
            }
            idx += delta;
        }
        return false;
    }

    public string RenderView()
    {
        if (_quitting) return string.Empty;
        var styles = _theme.Theme(_hasDarkBg);
        return styles.Form.Base.Render(_layout.View(this));
    }

    public View View() => new(RenderView());

    public void Run() => RunAsync().GetAwaiter().GetResult();

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        if (_accessible)
        {
            if (_timeout.HasValue) throw new TimeoutUnsupportedException();
            RunAccessible(
                _accessibleOut == TextWriter.Null ? Console.Out : _accessibleOut,
                _accessibleIn == TextReader.Null ? Console.In : _accessibleIn);
            return;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (_timeout.HasValue)
        {
            cts.CancelAfter(_timeout.Value);
        }

        var program = new Program(this, _programOptions);
        try
        {
            await program.RunAsync(cts.Token);
        }
        catch (OperationCanceledException) when (_timeout.HasValue && !cancellationToken.IsCancellationRequested)
        {
            State = FormState.Aborted;
            throw new FormTimeoutException();
        }

        if (_aborted)
        {
            throw new UserAbortedException();
        }

        CollectResults();
    }

    public void RunAccessible(TextWriter writer, TextReader reader)
    {
        foreach (var group in VisibleGroups())
        {
            foreach (var field in group.Fields)
            {
                field.RunAccessible(writer, reader);
            }
        }
        CollectResults();
        State = FormState.Completed;
    }
}

/// <summary>
/// Convenience runner for executing a single <see cref="IField"/> as a standalone form.
/// </summary>
public static class HuhRunner
{
    public static void Run(IField field)
        => Form.NewForm(Form.NewGroup(field)).WithShowHelp(false).Run();

    public static Task RunAsync(IField field, CancellationToken cancellationToken = default)
        => Form.NewForm(Form.NewGroup(field)).WithShowHelp(false).RunAsync(cancellationToken);
}
