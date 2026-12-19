using DotCharm.BubbleTea;
using DotCharm.Huh;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

var model = new EmbeddedAppModel();
await Tea.NewProgram(model).RunAsync();

file sealed class EmbeddedAppModel : IModel
{
    private readonly Form _form;
    private string _name = "World";
    private string _role = "Engineer";
    private int _terminalWidth = 80;

    public EmbeddedAppModel()
    {
        _form = Form.NewForm(
            Form.NewGroup(
                Form.NewInput().Title("Name").Value(() => _name, v => _name = v),
                Form.NewSelect<string>().Title("Role").Value(() => _role, v => _role = v)
                    .Options(HuhOptions.NewOption("Engineer", "Engineer"), HuhOptions.NewOption("Designer", "Designer"))
            )
        ).WithWidth(38).WithShowHelp(true);
    }

    public Cmd? Init() => _form.Init();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is WindowSizeMsg ws)
        {
            _terminalWidth = ws.Width;
            _form.WithWidth(Math.Max(24, Math.Min(42, ws.Width - 36)));
        }

        var (_, cmd) = _form.Update(msg);
        if (_form.State != FormState.Normal)
        {
            return (this, Tea.Quit);
        }
        return (this, cmd);
    }

    public View View()
    {
        var previewWidth = Math.Max(24, Math.Min(34, _terminalWidth - 44));
        var preview = L.NewStyle()
            .Border(L.RoundedBorder())
            .BorderForeground(L.Color("#02BF87"))
            .Padding(1, 2)
            .Width(previewWidth)
            .Render($"Live Profile Preview\n\nName: {_name}\nRole: {_role}");

        var body = L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, _form.RenderView(), "  ", preview);
        return new View(body) { AltScreen = true };
    }
}
