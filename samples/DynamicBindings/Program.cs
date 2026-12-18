using DotCharm.Huh;

var country = "United States";
var region = string.Empty;

var regionsByCountry = new Dictionary<string, string[]>
{
    ["United States"] = ["New York", "California", "Texas", "Washington"],
    ["Canada"] = ["Ontario", "Quebec", "British Columbia"],
    ["Japan"] = ["Tokyo", "Osaka", "Kyoto"],
};

var form = Form.NewForm(
    Form.NewGroup(
        Form.NewSelect<string>()
            .Title("Country")
            .Value(() => country, v => country = v)
            .Options(
                HuhOptions.NewOption("United States", "United States"),
                HuhOptions.NewOption("Canada", "Canada"),
                HuhOptions.NewOption("Japan", "Japan")
            ),
        Form.NewSelect<string>()
            .TitleFunc(() => $"Region in {country}", (Func<object?>)(() => country))
            .OptionsFunc(() => regionsByCountry[country]
                .Select(r => HuhOptions.NewOption(r, r))
                .ToList(), (Func<object?>)(() => country))
            .Value(() => region, v => region = v)
    )
).WithTheme(Themes.Catppuccin);

await form.RunAsync();
Console.WriteLine($"Selected: {region}, {country}");
