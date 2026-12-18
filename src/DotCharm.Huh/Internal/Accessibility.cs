using System.Globalization;

namespace DotCharm.Huh.Internal;

/// <summary>
/// Accessible text-only prompting helpers using <see cref="TextWriter"/> and <see cref="TextReader"/>.
/// </summary>
internal static class Accessibility
{
    public static int PromptInt(
        TextWriter output,
        TextReader input,
        string prompt,
        int low,
        int high,
        int? defaultValue)
    {
        string ValidInt(string s)
        {
            if (string.IsNullOrWhiteSpace(s) && defaultValue.HasValue)
            {
                return string.Empty;
            }
            if (!int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) || i < low || i > high)
            {
                return low == high
                    ? $"Invalid: must be {low}"
                    : $"Invalid: must be a number between {low} and {high}";
            }
            return string.Empty;
        }

        var defaultStr = defaultValue?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        var raw = PromptString(output, input, prompt, defaultStr, s =>
        {
            var err = ValidInt(s);
            return string.IsNullOrEmpty(err) ? null : new ValidationException(err);
        });

        return int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : defaultValue ?? low;
    }

    public static bool PromptBool(
        TextWriter output,
        TextReader input,
        string prompt,
        bool defaultValue)
    {
        static (bool Value, bool Valid) ParseBool(string s)
        {
            var lower = s.Trim().ToLowerInvariant();
            return lower switch
            {
                "y" or "yes" => (true, true),
                "n" or "no" => (false, true),
                _ => (false, false),
            };
        }

        var raw = PromptString(
            output,
            input,
            prompt,
            defaultValue ? "y" : "n",
            s =>
            {
                if (string.IsNullOrWhiteSpace(s)) return null;
                return ParseBool(s).Valid ? null : new ValidationException("invalid input. please try again");
            });

        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        var (val, valid) = ParseBool(raw);
        return valid ? val : defaultValue;
    }

    public static string PromptString(
        TextWriter output,
        TextReader input,
        string prompt,
        string defaultValue,
        Func<string, Exception?>? validator = null)
    {
        while (true)
        {
            output.Write(prompt);
            output.Flush();

            var line = input.ReadLine() ?? string.Empty;
            if (string.IsNullOrEmpty(line) && !string.IsNullOrEmpty(defaultValue))
            {
                line = defaultValue;
            }

            if (validator is null)
            {
                return line;
            }

            var err = validator(line);
            if (err is null)
            {
                return line;
            }

            output.WriteLine(err.Message);
            output.Flush();
        }
    }
}
