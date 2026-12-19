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

        // Type name and advance synchronously to Group 2
        form.Update(new KeyPressMsg(new Key(Text: "B")));
        form.Update(new NextFieldMsg());

        // Accept confirm and finish form synchronously
        form.Update(new KeyPressMsg(new Key(Text: "y")));
        form.Update(new NextFieldMsg());

        Assert.Equal(FormState.Completed, form.State);
        Assert.Equal("B", form.GetString("name"));
        Assert.True(form.GetBool("ok"));
    }

    [Fact]
    public void Form_TabNavigationIsSynchronousAcrossMultipleSelects()
    {
        var form = Form.NewForm(
            Form.NewGroup(
                Form.NewSelect<string>().Key("s1").Title("First")
                    .Options(HuhOptions.NewOption("A", "a")),
                Form.NewSelect<string>().Key("s2").Title("Second")
                    .Options(HuhOptions.NewOption("B", "b"))
            )
        );

        form.Init();
        var view1 = form.RenderView();
        // Press Tab once: should immediately focus "Second" in the same Update call
        form.Update(new KeyPressMsg(new Key(Code: KeyCode.Tab)));
        var view2 = form.RenderView();
        Assert.NotEqual(view1, view2);

        // Press Shift+Tab: should immediately go back to "First"
        form.Update(new KeyPressMsg(new Key(Code: KeyCode.Tab, Mod: KeyMod.Shift)));
        Assert.Equal(view1, form.RenderView());

        // Press Tab to "Second", then Enter on last field to submit immediately
        form.Update(new KeyPressMsg(new Key(Code: KeyCode.Tab)));
        form.Update(new KeyPressMsg(new Key(Code: KeyCode.Enter)));
        Assert.Equal(FormState.Completed, form.State);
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

        form.Init();
        var viewUS = form.RenderView();
        Assert.Contains("Region in US", viewUS);

        // Pressing Down in Country immediately updates Country to "CA" and re-evaluates Region
        form.Update(new KeyPressMsg(new Key(Code: KeyCode.Down)));
        Assert.Contains("Region in CA", form.RenderView());
        Assert.Contains("ON", form.RenderView());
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
