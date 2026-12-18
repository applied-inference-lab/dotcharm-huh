using DotCharm.BubbleTea;

namespace DotCharm.Huh.Tests;

public sealed class HuhUnitTests
{
    [Fact]
    public void Input_ValidatesAndBindsValue()
    {
        var name = string.Empty;
        var input = Form.NewInput()
            .Key("name")
            .Title("Your name")
            .Value(() => name, v => name = v)
            .Validate(Validate.MinLength(3));

        input.Focus();
        input.Update(new KeyPressMsg(new Key(Text: "A")));
        input.Blur();
        Assert.NotNull(input.Error());

        input.Focus();
        input.Update(new KeyPressMsg(new Key(Text: "l")));
        input.Update(new KeyPressMsg(new Key(Text: "i")));
        input.Blur();
        Assert.Null(input.Error());
        Assert.Equal("Ali", name);
    }

    [Fact]
    public void Select_NavigatesFiltersAndSelects()
    {
        var chosen = string.Empty;
        var sel = Form.NewSelect<string>()
            .Title("Framework")
            .Value(() => chosen, v => chosen = v)
            .Options(
                HuhOptions.NewOption("Alpha", "a"),
                HuhOptions.NewOption("Beta", "b"),
                HuhOptions.NewOption("Gamma", "g"));

        sel.Focus();
        Assert.Equal("a", chosen);

        sel.Update(new KeyPressMsg(new Key(Code: KeyCode.Down)));
        Assert.Equal("b", chosen);

        // Filter for Gamma
        sel.Update(new KeyPressMsg(new Key(Text: "/")));
        sel.Update(new KeyPressMsg(new Key(Text: "g")));
        Assert.Equal("g", chosen);
    }

    [Fact]
    public void MultiSelect_TogglesRespectingLimit()
    {
        var selected = new List<string>();
        var ms = Form.NewMultiSelect<string>()
            .Title("Toppings")
            .Limit(2)
            .Value(() => selected, v => selected = v)
            .Options(
                HuhOptions.NewOption("Cheese", "cheese"),
                HuhOptions.NewOption("Bacon", "bacon"),
                HuhOptions.NewOption("Onion", "onion"));

        ms.Focus();
        ms.Update(new KeyPressMsg(new Key(Text: "x")));
        ms.Update(new KeyPressMsg(new Key(Code: KeyCode.Down)));
        ms.Update(new KeyPressMsg(new Key(Text: "x")));
        ms.Update(new KeyPressMsg(new Key(Code: KeyCode.Down)));
        ms.Update(new KeyPressMsg(new Key(Text: "x"))); // Should be ignored due to Limit(2)

        Assert.Equal(2, selected.Count);
        Assert.Contains("cheese", selected);
        Assert.Contains("bacon", selected);
    }

    [Fact]
    public void Confirm_TogglesAndAccepts()
    {
        var ok = false;
        var confirm = Form.NewConfirm()
            .Title("Proceed?")
            .Value(() => ok, v => ok = v);

        confirm.Focus();
        Assert.False(ok);

        confirm.Update(new KeyPressMsg(new Key(Code: KeyCode.Left)));
        Assert.True(ok);

        var (_, cmd) = confirm.Update(new KeyPressMsg(new Key(Text: "n")));
        Assert.False(ok);
        Assert.NotNull(cmd);
    }

    [Fact]
    public void Form_MultiGroupNavigationAndResults()
    {
        var name = string.Empty;
        var confirm = false;

        var form = Form.NewForm(
            Form.NewGroup(
                Form.NewInput().Key("name").Title("Name").Value(() => name, v => name = v).Validate(Validate.NotEmpty())
            ),
            Form.NewGroup(
                Form.NewConfirm().Key("ok").Title("Confirm?").Value(() => confirm, v => confirm = v)
            )
        );

        form.Init();

        // Try advancing with empty name -> blocked by validation
        form.Update(new NextFieldMsg());
        Assert.Equal(FormState.Normal, form.State);
        Assert.NotEmpty(form.Errors());

        // Type name and advance
        form.Update(new KeyPressMsg(new Key(Text: "B")));
        var (_, cmd1) = form.Update(new NextFieldMsg());
        Assert.IsType<NextGroupMsg>(cmd1?.Invoke());
        form.Update(new NextGroupMsg());

        // Accept confirm and finish form
        form.Update(new KeyPressMsg(new Key(Text: "y")));
        var (_, cmd2) = form.Update(new NextFieldMsg());
        Assert.IsType<NextGroupMsg>(cmd2?.Invoke());
        form.Update(new NextGroupMsg());

        Assert.Equal(FormState.Completed, form.State);
        Assert.Equal("B", form.GetString("name"));
        Assert.True(form.GetBool("ok"));
    }

    [Fact]
    public void Form_DynamicBindingsAndHiddenGroup()
    {
        var country = "US";
        var form = Form.NewForm(
            Form.NewGroup(
                Form.NewSelect<string>()
                    .Title("Country")
                    .Value(() => country, v => country = v)
                    .Options(HuhOptions.NewOption("US", "US"), HuhOptions.NewOption("CA", "CA")),
                Form.NewSelect<string>()
                    .TitleFunc(() => $"Region in {country}", (Func<object?>)(() => country))
                    .OptionsFunc(() => country == "US"
                        ? [HuhOptions.NewOption("NY", "NY")]
                        : [HuhOptions.NewOption("ON", "ON")], (Func<object?>)(() => country))
            ),
            Form.NewGroup(
                Form.NewNote().Title("US Only")
            ).WithHideFunc(() => country != "US")
        );

        static void Dispatch(Form f, Cmd? cmd)
        {
            if (cmd is null) return;
            var msg = cmd();
            if (msg is null) return;
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var prop = msg.GetType().GetProperties(flags)
                .FirstOrDefault(p => typeof(IEnumerable<Cmd>).IsAssignableFrom(p.PropertyType));
            var field = msg.GetType().GetFields(flags)
                .FirstOrDefault(fl => typeof(IEnumerable<Cmd>).IsAssignableFrom(fl.FieldType));
            if (prop?.GetValue(msg) is IEnumerable<Cmd> pCmds)
            {
                foreach (var c in pCmds) Dispatch(f, c);
            }
            else if (field?.GetValue(msg) is IEnumerable<Cmd> fCmds)
            {
                foreach (var c in fCmds) Dispatch(f, c);
            }
            else
            {
                var (_, nextCmd) = f.Update(msg);
                Dispatch(f, nextCmd);
            }
        }

        Dispatch(form, form.Init());
        Dispatch(form, form.Update(new UpdateFieldMsg()).Command);
        var viewUS = form.RenderView();
        Assert.Contains("Region in US", viewUS);

        country = "CA";
        Dispatch(form, form.Update(new UpdateFieldMsg()).Command);
        Assert.Contains("Region in CA", form.RenderView());
    }

    [Fact]
    public void Form_LayoutsRenderAllVisibleGroups()
    {
        var form = Form.NewForm(
            Form.NewGroup(Form.NewNote().Title("Col1").Description("First")),
            Form.NewGroup(Form.NewNote().Title("Col2").Description("Second"))
        ).WithLayout(Layouts.Columns(2)).WithWidth(80);

        form.Init();
        var rendered = form.RenderView();
        Assert.Contains("Col1", rendered);
        Assert.Contains("Col2", rendered);

        form.WithLayout(Layouts.Stack);
        var stacked = form.RenderView();
        Assert.Contains("Col1", stacked);
        Assert.Contains("Col2", stacked);

        form.WithLayout(Layouts.Grid(1, 2));
        var gridded = form.RenderView();
        Assert.Contains("Col1", gridded);
        Assert.Contains("Col2", gridded);
    }

    [Fact]
    public void Form_AccessibleModeStreamsWithoutConsole()
    {
        var output = new StringWriter();
        var input = new StringReader("Alice\ny\n");

        var form = Form.NewForm(
            Form.NewGroup(
                Form.NewInput().Key("user").Title("User"),
                Form.NewConfirm().Key("agree").Title("Agree?")
            )
        ).WithAccessible(true).WithAccessibleIO(output, input);

        form.Run();

        Assert.Equal(FormState.Completed, form.State);
        Assert.Equal("Alice", form.GetString("user"));
        Assert.True(form.GetBool("agree"));
        Assert.Contains("User", output.ToString());
    }

    [Fact]
    public async Task Spinner_ExecutesAsyncAction()
    {
        var ran = false;
        var spinner = Form.NewSpinner()
            .Title("Working...")
            .Accessible(true)
            .ActionAsync(async _ =>
            {
                await Task.Delay(10);
                ran = true;
            });

        await spinner.RunAsync();
        Assert.True(ran);
    }
}
