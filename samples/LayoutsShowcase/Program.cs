using DotCharm.Huh;

var form = Form.NewForm(
    Form.NewGroup(
        Form.NewInput().Key("host").Title("Host").Placeholder("localhost"),
        Form.NewInput().Key("port").Title("Port").Placeholder("8080")
    ).Title("Server"),
    Form.NewGroup(
        Form.NewSelect<string>().Key("env").Title("Environment")
            .Options(HuhOptions.NewOption("Development", "dev"), HuhOptions.NewOption("Production", "prod")),
        Form.NewConfirm().Key("tls").Title("Enable TLS?")
    ).Title("Security")
)
.WithLayout(Layouts.Columns(2))
.WithTheme(Themes.Dracula);

await form.RunAsync();
Console.WriteLine($"Server={form.GetString("host")}:{form.GetString("port")} Env={form.GetString("env")} TLS={form.GetBool("tls")}");
