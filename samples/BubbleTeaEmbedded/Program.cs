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

    public EmbeddedAppModel()
    {
        _form = Form.NewForm(
            Form.NewGroup(
                Form.NewInput().Title("Name").Value(() => _name, v => _name = v),
                Form.NewSelect<string>().Title("Role").Value(() => _role, v => _role = v)
                    .Options(HuhOptions.NewOption("Engineer", "Engineer"), HuhOptions.NewOption("Designer", "Designer"))
            )
        ).WithWidth(44).WithShowHelp(true);
    }

    public Cmd? Init() => _form.Init();

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        var (_, cmd) = _form.Update(msg);
        if (_form.State != FormState.Normal)
        {
            return (this, Tea.Quit);
        }
        return (this, cmd);
    }

    public View View()
    {
        var preview = L.NewStyle()
            .Border(L.RoundedBorder())
            .BorderForeground(L.Color("#02BF87"))
            .Padding(1, 2)
            .Width(32)
            .Render($"Live Profile Preview\n\nName: {_name}\nRole: {_role}");

        return new View(L.JoinHorizontal(DotCharm.Lipgloss.Position.Top, _form.RenderView(), "  ", preview));
    }
}
