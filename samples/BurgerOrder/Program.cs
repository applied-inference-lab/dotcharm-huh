using DotCharm.Huh;
using L = DotCharm.Lipgloss.Lipgloss;

var burger = string.Empty;
var toppings = new List<string>();
var level = 1;
var name = string.Empty;
var discount = false;
var notes = string.Empty;

var form = Form.NewForm(
    Form.NewGroup(
        Form.NewNote()
            .Title("Charmburger")
            .Description("Welcome to Charmburger!\nWhat can we get started for you?")
            .Next(true)
            .NextLabel("Order")
    ),
    Form.NewGroup(
        Form.NewSelect<string>()
            .Key("burger")
            .Title("Choose your burger")
            .Value(() => burger, v => burger = v)
            .Options(
                HuhOptions.NewOption("Charmburger Classic", "classic"),
                HuhOptions.NewOption("Chickwich", "chickwich"),
                HuhOptions.NewOption("Fishburger", "fish"),
                HuhOptions.NewOption("Charmpossible™ Burger", "impossible")
            ),
        Form.NewMultiSelect<string>()
            .Key("toppings")
            .Title("Toppings")
            .Description("Choose up to 4.")
            .Limit(4)
            .Value(() => toppings, v => toppings = v)
            .Options(
                HuhOptions.NewOption("Lettuce", "lettuce").Selected(true),
                HuhOptions.NewOption("Tomatoes", "tomatoes").Selected(true),
                HuhOptions.NewOption("Jalapeños", "jalapeños"),
                HuhOptions.NewOption("Cheese", "cheese"),
                HuhOptions.NewOption("Vegan Cheese", "vegan cheese"),
                HuhOptions.NewOption("Nutella", "nutella")
            ),
        Form.NewSelect<int>()
            .Key("spice")
            .Title("Spice level")
            .Value(() => level, v => level = v)
            .Options(
                HuhOptions.NewOption("Mild", 1),
                HuhOptions.NewOption("Medium", 2),
                HuhOptions.NewOption("Hot", 3)
            )
    ),
    Form.NewGroup(
        Form.NewInput()
            .Key("name")
            .Title("What's your name?")
            .Placeholder("For the order")
            .Value(() => name, v => name = v)
            .Validate(Validate.NotEmpty()),
        Form.NewText()
            .Key("notes")
            .Title("Special instructions")
            .Placeholder("Allergies, extra napkins, etc.")
            .Lines(3)
            .Value(() => notes, v => notes = v),
        Form.NewConfirm()
            .Key("discount")
            .Title("Would you like 15% off?")
            .Affirmative("Yes!")
            .Negative("No.")
            .Value(() => discount, v => discount = v)
    )
).WithTheme(Themes.Charm);

await form.RunAsync();

await Form.NewSpinner()
    .Title("Preparing your order...")
    .ActionAsync(ct => Task.Delay(1200, ct))
    .RunAsync();

var summary = L.NewStyle()
    .Border(L.RoundedBorder())
    .BorderForeground(L.Color("#7571F9"))
    .Padding(1, 2)
    .Render($"Order for {name}\nBurger: {burger}\nToppings: {string.Join(", ", toppings)}\nSpice: {level}\nDiscount: {discount}\nNotes: {notes}");

Console.WriteLine(summary);
