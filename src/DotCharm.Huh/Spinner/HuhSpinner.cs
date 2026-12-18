using DotCharm.Bubbles.Spinner;
using DotCharm.BubbleTea;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// A terminal spinner that runs an action or async task and displays progress using <see cref="SpinnerModel"/>.
/// </summary>
public sealed class HuhSpinner : IModel
{
    private sealed record ActionDoneMsg(Exception? Error) : IMsg;

    private readonly SpinnerModel _spinner;
    private string _title = "Loading...";
    private Func<CancellationToken, Task>? _action;
    private Style _titleStyle = L.NewStyle().Foreground(L.Color("252"));
    private bool _accessible;
    private CancellationToken _cancellationToken;
    private Exception? _error;

    public HuhSpinner()
    {
        _spinner = SpinnerModel.New(SpinnerModel.WithSpinner(Spinners.Dot));
    }

    public HuhSpinner Title(string title)
    {
        _title = title;
        return this;
    }

    public HuhSpinner Type(DotCharm.Bubbles.Spinner.Spinner spinner)
    {
        _spinner.Spinner = spinner;
        return this;
    }

    public HuhSpinner Style(Style style)
    {
        _spinner.Style = style;
        return this;
    }

    public HuhSpinner TitleStyle(Style style)
    {
        _titleStyle = style;
        return this;
    }

    public HuhSpinner Accessible(bool accessible = true)
    {
        _accessible = accessible;
        return this;
    }

    public HuhSpinner Action(Action action)
    {
        _action = _ =>
        {
            action();
            return Task.CompletedTask;
        };
        return this;
    }

    public HuhSpinner ActionAsync(Func<CancellationToken, Task> action)
    {
        _action = action;
        return this;
    }

    public Cmd? Init()
    {
        var cmds = new List<Cmd?> { _spinner.Tick };
        if (_action is not null)
        {
            var act = _action;
            var ct = _cancellationToken;
            cmds.Add(() =>
            {
                try
                {
                    act(ct).GetAwaiter().GetResult();
                    return new ActionDoneMsg(null);
                }
                catch (Exception ex)
                {
                    return new ActionDoneMsg(ex);
                }
            });
        }
        return HuhCommands.Batch(cmds.ToArray());
    }

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        switch (msg)
        {
            case ActionDoneMsg done:
                _error = done.Error;
                return (this, Tea.Quit);

            case KeyPressMsg keyMsg when keyMsg.String() == "ctrl+c":
                _error = new UserAbortedException();
                return (this, Tea.Quit);
        }

        var (_, cmd) = _spinner.Update(msg);
        return (this, cmd);
    }

    public View View() => new($"{_spinner.View()} {_titleStyle.Render(_title)}");

    public void Run(CancellationToken cancellationToken = default)
        => RunAsync(cancellationToken).GetAwaiter().GetResult();

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        _cancellationToken = cancellationToken;
        if (_accessible)
        {
            if (_action is not null)
            {
                await _action(cancellationToken);
            }
            return;
        }

        var program = new Program(this);
        await program.RunAsync(cancellationToken);
        if (_error is not null)
        {
            throw _error;
        }
    }
}

internal static class SpinnerExtensions
{
    public static readonly DotCharm.Bubbles.Spinner.Spinner? Dots = Spinners.Dot;
}
