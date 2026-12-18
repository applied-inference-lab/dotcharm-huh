using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Huh.Tests;

public sealed partial class GoldenParityTests
{
    [GeneratedRegex(@"\x1b\[[0-9;]*[a-zA-Z]")]
    private static partial Regex AnsiRegex();

    private static string StripAnsi(string input)
        => AnsiRegex().Replace(input, string.Empty);

    private static string NormalizeLines(string input)
        => string.Join('\n', StripAnsi(input).Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()));

    private static Dictionary<string, string> LoadGolden()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "golden_renders.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? throw new InvalidOperationException("Failed to deserialize golden_renders.json");
    }

    private static Dictionary<string, string> RenderAllDotCharm()
    {
        var n = Form.NewNote().Title("Welcome").Description("This is a note.").Next(true);
        n.WithWidth(60);
        n.Focus();

        var c = Form.NewConfirm().Title("Are you sure?").Affirmative("Yes!").Negative("No.");
        c.WithWidth(60);
        c.Focus();

        var inp = Form.NewInput().Title("What's your name?").Placeholder("Charm");
        inp.WithWidth(60);
        inp.Focus();

        var txt = Form.NewText().Title("Bio").Placeholder("Tell us about yourself").Lines(4);
        txt.WithWidth(60);
        txt.Focus();

        var sel = Form.NewSelect<string>()
            .Title("Choose your burger")
            .Options(
                HuhOptions.NewOption("Charmburger Classic", "classic"),
                HuhOptions.NewOption("Chickwich", "chickwich"),
                HuhOptions.NewOption("Fishburger", "fish"));
        sel.WithWidth(60);
        sel.Focus();

        var msel = Form.NewMultiSelect<string>()
            .Title("Toppings")
            .Options(
                HuhOptions.NewOption("Lettuce", "lettuce").Selected(true),
                HuhOptions.NewOption("Tomatoes", "tomatoes"),
                HuhOptions.NewOption("Jalapenos", "jalapenos").Selected(true));
        msel.WithWidth(60);
        msel.Focus();

        var actual = new Dictionary<string, string>
        {
            ["note_focused"] = n.RenderView(),
            ["confirm_focused"] = c.RenderView(),
            ["input_focused"] = inp.RenderView(),
            ["text_focused"] = txt.RenderView(),
            ["select_focused"] = sel.RenderView(),
            ["multiselect_focused"] = msel.RenderView(),
        };

        var themes = new (string Name, ITheme Theme)[]
        {
            ("charm", Themes.Charm),
            ("dracula", Themes.Dracula),
            ("catppuccin", Themes.Catppuccin),
            ("base16", Themes.Base16),
            ("base", Themes.Base),
        };

        foreach (var (name, theme) in themes)
        {
            var f = Form.NewForm(
                Form.NewGroup(
                    Form.NewSelect<string>()
                        .Title("Burger")
                        .Options(HuhOptions.NewOption("Classic", "classic"), HuhOptions.NewOption("Veggie", "veggie")),
                    Form.NewConfirm().Title("Fries with that?")
                )
            ).WithTheme(theme).WithWidth(60).WithShowHelp(false);
            f.Init();
            actual[$"form_theme_{name}"] = f.RenderView();
        }

        return actual;
    }

    [Fact]
    public void AllFieldsAndThemes_MatchGoHuhV2Structure()
    {
        var golden = LoadGolden();
        var actual = RenderAllDotCharm();

        foreach (var (key, expected) in golden)
        {
            Assert.True(actual.ContainsKey(key), $"Missing key {key}");
            var expectedPlain = NormalizeLines(expected);
            var actualPlain = NormalizeLines(actual[key]);

            // Verify every non-empty content token from Go huh is present in DotCharm.Huh
            var expectedTokens = expectedPlain.Split(['\n', ' '], StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 1 && t.Any(char.IsLetterOrDigit))
                .Distinct();
            foreach (var token in expectedTokens)
            {
                Assert.Contains(token, actualPlain);
            }
        }
    }

    [Fact]
    public void GenerateSideBySideComparisonScreenshots()
    {
        var golden = LoadGolden();
        var actual = RenderAllDotCharm();

        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var screenshotsDir = Path.Combine(repoRoot, "docs", "screenshots");
        Directory.CreateDirectory(screenshotsDir);

        foreach (var (key, goAnsi) in golden)
        {
            var csAnsi = actual[key];
            var svg = BuildSideBySideSvg(key, NormalizeLines(goAnsi), NormalizeLines(csAnsi));
            File.WriteAllText(Path.Combine(screenshotsDir, $"{key}.svg"), svg);
        }

        Assert.True(File.Exists(Path.Combine(screenshotsDir, "form_theme_charm.svg")));
    }

    private static string BuildSideBySideSvg(string title, string goText, string csText)
    {
        var goLines = goText.Split('\n');
        var csLines = csText.Split('\n');
        var maxLines = Math.Max(goLines.Length, csLines.Length);
        var height = 80 + maxLines * 18;
        var width = 980;

        var sb = new StringBuilder();
        sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">");
        sb.AppendLine("  <rect width=\"100%\" height=\"100%\" rx=\"10\" fill=\"#1e1e2e\"/>");
        sb.AppendLine($"  <text x=\"20\" y=\"28\" fill=\"#cba6f7\" font-family=\"Consolas, monospace\" font-size=\"15\" font-weight=\"bold\">Comparison: {WebUtility.HtmlEncode(title)}</text>");
        sb.AppendLine("  <text x=\"20\" y=\"52\" fill=\"#a6e3a1\" font-family=\"Consolas, monospace\" font-size=\"13\" font-weight=\"bold\">Go charmbracelet/huh v2</text>");
        sb.AppendLine("  <text x=\"500\" y=\"52\" fill=\"#89b4fa\" font-family=\"Consolas, monospace\" font-size=\"13\" font-weight=\"bold\">.NET 11 DotCharm.Huh</text>");
        sb.AppendLine($"  <line x1=\"485\" y1=\"38\" x2=\"485\" y2=\"{height - 16}\" stroke=\"#45475a\" stroke-width=\"1\"/>");

        for (var i = 0; i < maxLines; i++)
        {
            var y = 74 + i * 18;
            if (i < goLines.Length)
            {
                sb.AppendLine($"  <text x=\"20\" y=\"{y}\" fill=\"#cdd6f4\" font-family=\"Consolas, monospace\" font-size=\"12\" xml:space=\"preserve\">{WebUtility.HtmlEncode(goLines[i])}</text>");
            }
            if (i < csLines.Length)
            {
                sb.AppendLine($"  <text x=\"500\" y=\"{y}\" fill=\"#cdd6f4\" font-family=\"Consolas, monospace\" font-size=\"12\" xml:space=\"preserve\">{WebUtility.HtmlEncode(csLines[i])}</text>");
            }
        }

        sb.AppendLine("</svg>");
        return sb.ToString();
    }
}
