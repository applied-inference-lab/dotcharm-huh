using DotCharm.Bubbles.Help;
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

namespace DotCharm.Huh;

/// <summary>
/// Represents a theme for a Huh form.
/// </summary>
public interface ITheme
{
    HuhStyles Theme(bool isDark);
}

/// <summary>
/// Delegate-backed implementation of <see cref="ITheme"/>.
/// </summary>
public sealed class ThemeFunc(Func<bool, HuhStyles> factory) : ITheme
{
    public HuhStyles Theme(bool isDark) => factory(isDark);
}

public sealed class HuhStyles
{
    public FormStyles Form { get; set; } = new();
    public GroupStyles Group { get; set; } = new();
    public Style FieldSeparator { get; set; } = new();
    public FieldStyles Blurred { get; set; } = new();
    public FieldStyles Focused { get; set; } = new();
    public HelpStyles Help { get; set; } = new();
}

public sealed class FormStyles
{
    public Style Base { get; set; } = new();
}

public sealed class GroupStyles
{
    public Style Base { get; set; } = new();
    public Style Title { get; set; } = new();
    public Style Description { get; set; } = new();
}

public sealed class FieldStyles
{
    public Style Base { get; set; } = new();
    public Style Title { get; set; } = new();
    public Style Description { get; set; } = new();
    public Style ErrorIndicator { get; set; } = new();
    public Style ErrorMessage { get; set; } = new();

    // Select styles
    public Style SelectSelector { get; set; } = new();
    public Style Option { get; set; } = new();
    public Style NextIndicator { get; set; } = new();
    public Style PrevIndicator { get; set; } = new();

    // FilePicker styles
    public Style Directory { get; set; } = new();
    public Style File { get; set; } = new();

    // MultiSelect styles
    public Style MultiSelectSelector { get; set; } = new();
    public Style SelectedOption { get; set; } = new();
    public Style SelectedPrefix { get; set; } = new();
    public Style UnselectedOption { get; set; } = new();
    public Style UnselectedPrefix { get; set; } = new();

    // TextInput & TextArea styles
    public TextInputStyles TextInput { get; set; } = new();

    // Confirm styles
    public Style FocusedButton { get; set; } = new();
    public Style BlurredButton { get; set; } = new();

    // Card / Note styles
    public Style Card { get; set; } = new();
    public Style NoteTitle { get; set; } = new();
    public Style Next { get; set; } = new();

    internal FieldStyles Clone() => new()
    {
        Base = Base,
        Title = Title,
        Description = Description,
        ErrorIndicator = ErrorIndicator,
        ErrorMessage = ErrorMessage,
        SelectSelector = SelectSelector,
        Option = Option,
        NextIndicator = NextIndicator,
        PrevIndicator = PrevIndicator,
        Directory = Directory,
        File = File,
        MultiSelectSelector = MultiSelectSelector,
        SelectedOption = SelectedOption,
        SelectedPrefix = SelectedPrefix,
        UnselectedOption = UnselectedOption,
        UnselectedPrefix = UnselectedPrefix,
        TextInput = TextInput.Clone(),
        FocusedButton = FocusedButton,
        BlurredButton = BlurredButton,
        Card = Card,
        NoteTitle = NoteTitle,
        Next = Next,
    };
}

public sealed class TextInputStyles
{
    public Style Cursor { get; set; } = new();
    public Style CursorText { get; set; } = new();
    public Style Placeholder { get; set; } = new();
    public Style Prompt { get; set; } = new();
    public Style Text { get; set; } = new();

    internal TextInputStyles Clone() => new()
    {
        Cursor = Cursor,
        CursorText = CursorText,
        Placeholder = Placeholder,
        Prompt = Prompt,
        Text = Text,
    };
}

/// <summary>
/// Built-in Huh themes matching Charmbracelet Huh v2.
/// </summary>
public static class Themes
{
    private const int ButtonPaddingHorizontal = 2;
    private const int ButtonPaddingVertical = 0;

    public static ITheme Base => new ThemeFunc(ThemeBase);
    public static ITheme Charm => new ThemeFunc(ThemeCharm);
    public static ITheme Dracula => new ThemeFunc(ThemeDracula);
    public static ITheme Base16 => new ThemeFunc(ThemeBase16);
    public static ITheme Catppuccin => new ThemeFunc(ThemeCatppuccin);

    public static HuhStyles ThemeBase(bool isDark)
    {
        var t = new HuhStyles
        {
            Form = new FormStyles { Base = L.NewStyle() },
            Group = new GroupStyles { Base = L.NewStyle() },
            FieldSeparator = L.NewStyle().SetString("\n\n"),
            Help = HelpStyles.DefaultStyles(isDark),
        };

        var button = L.NewStyle()
            .Padding(ButtonPaddingVertical, ButtonPaddingHorizontal)
            .MarginRight(1);

        t.Focused.Base = L.NewStyle().PaddingLeft(1).BorderStyle(L.ThickBorder()).BorderLeft(true);
        t.Focused.Card = t.Focused.Base;
        t.Focused.ErrorIndicator = L.NewStyle().SetString(" *");
        t.Focused.ErrorMessage = L.NewStyle().SetString(" *");
        t.Focused.SelectSelector = L.NewStyle().SetString("> ");
        t.Focused.NextIndicator = L.NewStyle().MarginLeft(1).SetString("→");
        t.Focused.PrevIndicator = L.NewStyle().MarginRight(1).SetString("←");
        t.Focused.MultiSelectSelector = L.NewStyle().SetString("> ");
        t.Focused.SelectedPrefix = L.NewStyle().SetString("[•] ");
        t.Focused.UnselectedPrefix = L.NewStyle().SetString("[ ] ");
        t.Focused.FocusedButton = button.Foreground(L.Color("0")).Background(L.Color("7"));
        t.Focused.BlurredButton = button.Foreground(L.Color("7")).Background(L.Color("0"));
        t.Focused.TextInput.Placeholder = L.NewStyle().Foreground(L.Color("8"));

        t.Blurred = t.Focused.Clone();
        t.Blurred.Base = t.Blurred.Base.BorderStyle(L.HiddenBorder());
        t.Blurred.Card = t.Blurred.Base;
        t.Blurred.MultiSelectSelector = L.NewStyle().SetString("  ");
        t.Blurred.NextIndicator = L.NewStyle();
        t.Blurred.PrevIndicator = L.NewStyle();

        return t;
    }

    public static HuhStyles ThemeCharm(bool isDark)
    {
        var t = ThemeBase(isDark);
        var lightDark = L.LightDark(isDark);

        var normalFg = lightDark(L.Color("252"), L.Color("235"));
        var indigo = lightDark(L.Color("#5A56E0"), L.Color("#7571F9"));
        var cream = lightDark(L.Color("#FFFDF5"), L.Color("#FFFDF5"));
        var fuchsia = L.Color("#F780E2");
        var green = lightDark(L.Color("#02BA84"), L.Color("#02BF87"));
        var red = lightDark(L.Color("#FF4672"), L.Color("#ED567A"));

        t.Focused.Base = t.Focused.Base.BorderForeground(L.Color("238"));
        t.Focused.Card = t.Focused.Base;
        t.Focused.Title = t.Focused.Title.Foreground(indigo).Bold(true);
        t.Focused.NoteTitle = t.Focused.NoteTitle.Foreground(indigo).Bold(true).MarginBottom(1);
        t.Focused.Directory = t.Focused.Directory.Foreground(indigo);
        t.Focused.Description = t.Focused.Description.Foreground(lightDark(L.Color(""), L.Color("243")));
        t.Focused.ErrorIndicator = t.Focused.ErrorIndicator.Foreground(red);
        t.Focused.ErrorMessage = t.Focused.ErrorMessage.Foreground(red);
        t.Focused.SelectSelector = t.Focused.SelectSelector.Foreground(fuchsia);
        t.Focused.NextIndicator = t.Focused.NextIndicator.Foreground(fuchsia);
        t.Focused.PrevIndicator = t.Focused.PrevIndicator.Foreground(fuchsia);
        t.Focused.Option = t.Focused.Option.Foreground(normalFg);
        t.Focused.MultiSelectSelector = t.Focused.MultiSelectSelector.Foreground(fuchsia);
        t.Focused.SelectedOption = t.Focused.SelectedOption.Foreground(green);
        t.Focused.SelectedPrefix = L.NewStyle().Foreground(lightDark(L.Color("#02CF92"), L.Color("#02A877"))).SetString("✓ ");
        t.Focused.UnselectedPrefix = L.NewStyle().Foreground(lightDark(L.Color(""), L.Color("243"))).SetString("• ");
        t.Focused.UnselectedOption = t.Focused.UnselectedOption.Foreground(normalFg);
        t.Focused.FocusedButton = t.Focused.FocusedButton.Foreground(cream).Background(fuchsia);
        t.Focused.Next = t.Focused.FocusedButton;
        t.Focused.BlurredButton = t.Focused.BlurredButton.Foreground(normalFg).Background(lightDark(L.Color("237"), L.Color("252")));

        t.Focused.TextInput.Cursor = t.Focused.TextInput.Cursor.Foreground(green);
        t.Focused.TextInput.Placeholder = t.Focused.TextInput.Placeholder.Foreground(lightDark(L.Color("248"), L.Color("238")));
        t.Focused.TextInput.Prompt = t.Focused.TextInput.Prompt.Foreground(fuchsia);

        t.Blurred = t.Focused.Clone();
        t.Blurred.Base = t.Focused.Base.BorderStyle(L.HiddenBorder());
        t.Blurred.Card = t.Blurred.Base;
        t.Blurred.NextIndicator = L.NewStyle();
        t.Blurred.PrevIndicator = L.NewStyle();

        t.Group.Title = t.Focused.Title;
        t.Group.Description = t.Focused.Description;
        return t;
    }

    public static HuhStyles ThemeDracula(bool isDark)
    {
        var t = ThemeBase(isDark);

        var background = L.Color("#282a36");
        var selection = L.Color("#44475a");
        var foreground = L.Color("#f8f8f2");
        var comment = L.Color("#6272a4");
        var green = L.Color("#50fa7b");
        var purple = L.Color("#bd93f9");
        var red = L.Color("#ff5555");
        var yellow = L.Color("#f1fa8c");

        t.Focused.Base = t.Focused.Base.BorderForeground(selection);
        t.Focused.Card = t.Focused.Base;
        t.Focused.Title = t.Focused.Title.Foreground(purple);
        t.Focused.NoteTitle = t.Focused.NoteTitle.Foreground(purple);
        t.Focused.Description = t.Focused.Description.Foreground(comment);
        t.Focused.ErrorIndicator = t.Focused.ErrorIndicator.Foreground(red);
        t.Focused.Directory = t.Focused.Directory.Foreground(purple);
        t.Focused.File = t.Focused.File.Foreground(foreground);
        t.Focused.ErrorMessage = t.Focused.ErrorMessage.Foreground(red);
        t.Focused.SelectSelector = t.Focused.SelectSelector.Foreground(yellow);
        t.Focused.NextIndicator = t.Focused.NextIndicator.Foreground(yellow);
        t.Focused.PrevIndicator = t.Focused.PrevIndicator.Foreground(yellow);
        t.Focused.Option = t.Focused.Option.Foreground(foreground);
        t.Focused.MultiSelectSelector = t.Focused.MultiSelectSelector.Foreground(yellow);
        t.Focused.SelectedOption = t.Focused.SelectedOption.Foreground(green);
        t.Focused.SelectedPrefix = t.Focused.SelectedPrefix.Foreground(green);
        t.Focused.UnselectedOption = t.Focused.UnselectedOption.Foreground(foreground);
        t.Focused.UnselectedPrefix = t.Focused.UnselectedPrefix.Foreground(comment);
        t.Focused.FocusedButton = t.Focused.FocusedButton.Foreground(yellow).Background(purple).Bold(true);
        t.Focused.BlurredButton = t.Focused.BlurredButton.Foreground(foreground).Background(background);

        t.Focused.TextInput.Cursor = t.Focused.TextInput.Cursor.Foreground(yellow);
        t.Focused.TextInput.Placeholder = t.Focused.TextInput.Placeholder.Foreground(comment);
        t.Focused.TextInput.Prompt = t.Focused.TextInput.Prompt.Foreground(yellow);

        t.Blurred = t.Focused.Clone();
        t.Blurred.Base = t.Blurred.Base.BorderStyle(L.HiddenBorder());
        t.Blurred.Card = t.Blurred.Base;
        t.Blurred.NextIndicator = L.NewStyle();
        t.Blurred.PrevIndicator = L.NewStyle();

        t.Group.Title = t.Focused.Title;
        t.Group.Description = t.Focused.Description;
        return t;
    }

    public static HuhStyles ThemeBase16(bool isDark)
    {
        var t = ThemeBase(isDark);

        t.Focused.Base = t.Focused.Base.BorderForeground(L.Color("8"));
        t.Focused.Card = t.Focused.Base;
        t.Focused.Title = t.Focused.Title.Foreground(L.Color("6"));
        t.Focused.NoteTitle = t.Focused.NoteTitle.Foreground(L.Color("6"));
        t.Focused.Directory = t.Focused.Directory.Foreground(L.Color("6"));
        t.Focused.Description = t.Focused.Description.Foreground(L.Color("8"));
        t.Focused.ErrorIndicator = t.Focused.ErrorIndicator.Foreground(L.Color("9"));
        t.Focused.ErrorMessage = t.Focused.ErrorMessage.Foreground(L.Color("9"));
        t.Focused.SelectSelector = t.Focused.SelectSelector.Foreground(L.Color("3"));
        t.Focused.NextIndicator = t.Focused.NextIndicator.Foreground(L.Color("3"));
        t.Focused.PrevIndicator = t.Focused.PrevIndicator.Foreground(L.Color("3"));
        t.Focused.Option = t.Focused.Option.Foreground(L.Color("7"));
        t.Focused.MultiSelectSelector = t.Focused.MultiSelectSelector.Foreground(L.Color("3"));
        t.Focused.SelectedOption = t.Focused.SelectedOption.Foreground(L.Color("2"));
        t.Focused.SelectedPrefix = t.Focused.SelectedPrefix.Foreground(L.Color("2"));
        t.Focused.UnselectedOption = t.Focused.UnselectedOption.Foreground(L.Color("7"));
        t.Focused.FocusedButton = t.Focused.FocusedButton.Foreground(L.Color("7")).Background(L.Color("5"));
        t.Focused.BlurredButton = t.Focused.BlurredButton.Foreground(L.Color("7")).Background(L.Color("0"));

        t.Focused.TextInput.Cursor = t.Focused.TextInput.Cursor.Foreground(L.Color("5"));
        t.Focused.TextInput.Placeholder = t.Focused.TextInput.Placeholder.Foreground(L.Color("8"));
        t.Focused.TextInput.Prompt = t.Focused.TextInput.Prompt.Foreground(L.Color("3"));

        t.Blurred = t.Focused.Clone();
        t.Blurred.Base = t.Blurred.Base.BorderStyle(L.HiddenBorder());
        t.Blurred.Card = t.Blurred.Base;
        t.Blurred.NoteTitle = t.Blurred.NoteTitle.Foreground(L.Color("8"));
        t.Blurred.Title = t.Blurred.NoteTitle.Foreground(L.Color("8"));
        t.Blurred.TextInput.Prompt = t.Blurred.TextInput.Prompt.Foreground(L.Color("8"));
        t.Blurred.TextInput.Text = t.Blurred.TextInput.Text.Foreground(L.Color("7"));
        t.Blurred.NextIndicator = L.NewStyle();
        t.Blurred.PrevIndicator = L.NewStyle();

        t.Group.Title = t.Focused.Title;
        t.Group.Description = t.Focused.Description;
        return t;
    }

    public static HuhStyles ThemeCatppuccin(bool isDark)
    {
        var t = ThemeBase(isDark);

        // Catppuccin Mocha (dark) vs Latte (light) hex palette
        var baseCol = L.Color(isDark ? "#1e1e2e" : "#eff1f5");
        var text = L.Color(isDark ? "#cdd6f4" : "#4c4f69");
        var subtext1 = L.Color(isDark ? "#bac2de" : "#5c5f77");
        var subtext0 = L.Color(isDark ? "#a6adc8" : "#6c6f85");
        var overlay1 = L.Color(isDark ? "#7f849c" : "#8c8fa1");
        var overlay0 = L.Color(isDark ? "#6c7086" : "#9ca0b0");
        var green = L.Color(isDark ? "#a6e3a1" : "#40a02b");
        var red = L.Color(isDark ? "#f38ba8" : "#d20f39");
        var pink = L.Color(isDark ? "#f5c2e7" : "#ea76cb");
        var mauve = L.Color(isDark ? "#cba6f7" : "#8839ef");
        var cursor = L.Color(isDark ? "#f5e0dc" : "#dc8a78");

        t.Focused.Base = t.Focused.Base.BorderForeground(subtext1);
        t.Focused.Card = t.Focused.Base;
        t.Focused.Title = t.Focused.Title.Foreground(mauve);
        t.Focused.NoteTitle = t.Focused.NoteTitle.Foreground(mauve);
        t.Focused.Directory = t.Focused.Directory.Foreground(mauve);
        t.Focused.Description = t.Focused.Description.Foreground(subtext0);
        t.Focused.ErrorIndicator = t.Focused.ErrorIndicator.Foreground(red);
        t.Focused.ErrorMessage = t.Focused.ErrorMessage.Foreground(red);
        t.Focused.SelectSelector = t.Focused.SelectSelector.Foreground(pink);
        t.Focused.NextIndicator = t.Focused.NextIndicator.Foreground(pink);
        t.Focused.PrevIndicator = t.Focused.PrevIndicator.Foreground(pink);
        t.Focused.Option = t.Focused.Option.Foreground(text);
        t.Focused.MultiSelectSelector = t.Focused.MultiSelectSelector.Foreground(pink);
        t.Focused.SelectedOption = t.Focused.SelectedOption.Foreground(green);
        t.Focused.SelectedPrefix = t.Focused.SelectedPrefix.Foreground(green);
        t.Focused.UnselectedPrefix = t.Focused.UnselectedPrefix.Foreground(text);
        t.Focused.UnselectedOption = t.Focused.UnselectedOption.Foreground(text);
        t.Focused.FocusedButton = t.Focused.FocusedButton.Foreground(baseCol).Background(pink);
        t.Focused.BlurredButton = t.Focused.BlurredButton.Foreground(text).Background(baseCol);

        t.Focused.TextInput.Cursor = t.Focused.TextInput.Cursor.Foreground(cursor);
        t.Focused.TextInput.Placeholder = t.Focused.TextInput.Placeholder.Foreground(overlay0);
        t.Focused.TextInput.Prompt = t.Focused.TextInput.Prompt.Foreground(pink);

        t.Blurred = t.Focused.Clone();
        t.Blurred.Base = t.Blurred.Base.BorderStyle(L.HiddenBorder());
        t.Blurred.Card = t.Blurred.Base;

        t.Help.Ellipsis = t.Help.Ellipsis.Foreground(subtext0);
        t.Help.ShortKey = t.Help.ShortKey.Foreground(subtext0);
        t.Help.ShortDesc = t.Help.ShortDesc.Foreground(overlay1);
        t.Help.ShortSeparator = t.Help.ShortSeparator.Foreground(subtext0);
        t.Help.FullKey = t.Help.FullKey.Foreground(subtext0);
        t.Help.FullDesc = t.Help.FullDesc.Foreground(overlay1);
        t.Help.FullSeparator = t.Help.FullSeparator.Foreground(subtext0);

        t.Group.Title = t.Focused.Title;
        t.Group.Description = t.Focused.Description;
        return t;
    }
}
