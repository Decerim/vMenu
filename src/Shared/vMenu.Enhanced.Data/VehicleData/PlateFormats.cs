using System.Text;

namespace vMenu.Enhanced.Data.VehicleData;

// How the text on one plate design is laid out. In a pattern A is a letter, 1 is a digit and anything else
// stands for itself, which is also how SetDefaultVehicleNumberPlateTextPattern reads it.
public sealed class PlateFormat(string name, string pattern)
{
    public string Name { get; } = name;

    // Always the eight characters a plate holds, so the game has no reason to centre a shorter one.
    public string Pattern { get; } = pattern.PadRight(PlateFormats.PlateLength);

    // The same letters and digits spaced the way this plate wants them, or null when they do not fit it.
    // Spaces in the text are ignored.
    public string? Fit(string text)
    {
        var result = new StringBuilder(Pattern.Length);
        var position = 0;

        foreach (var slot in Pattern)
        {
            if (slot is not ('A' or '1'))
            {
                result.Append(slot);

                continue;
            }

            while (position < text.Length && text[position] == ' ')
            {
                position++;
            }

            if (position == text.Length)
            {
                return null;
            }

            var character = char.ToUpperInvariant(text[position++]);

            if (slot == 'A' ? character is < 'A' or > 'Z' : character is < '0' or > '9')
            {
                return null;
            }

            result.Append(character);
        }

        return text.Substring(position).Trim().Length == 0 ? result.ToString() : null;
    }

    // Takes the random source as a function, answering from 0 up to but not including what it is given.
    public string Generate(Func<int, int> next)
    {
        var result = new StringBuilder(Pattern.Length);

        foreach (var slot in Pattern)
        {
            result.Append(slot switch
            {
                'A' => (char)('A' + next(26)),
                '1' => (char)('0' + next(10)),
                _ => slot,
            });
        }

        return result.ToString();
    }
}

// The server's own plate designs. The position in the list is the game's plate index, which is the number
// in the texture's name less one: plate01 is 0 and plate05 is 4. yankton_plate is 5 and plate_mod_01 is 6.
public static class PlateFormats
{
    public const int PlateLength = 8;

    // What the game puts on a plate nobody gave a format.
    private static readonly PlateFormat Standard = new("Standard", "11AAA111");

    public static IReadOnlyList<PlateFormat> All { get; } =
    [
        new("Florida County", " AAA111 "),
        new("FWC", "AAA  111"),
        new("Florida Sheriff", "   11111"),
        new("Florida Sunshine State", "AAA  A11"),
        new("Florida City", " AAA111 "),
        new("FHP", "   1111 "),
        new("DOJ", "11111111"),
    ];

    public static PlateFormat? ForStyle(int style) =>
        style >= 0 && style < All.Count ? All[style] : null;

    // What a plate should say once it is switched to this style. Text that fits is only respaced, a plate
    // number that does not is swapped for a new one, and anything else was written by a player and is kept.
    public static string ForNewStyle(int style, string current, Func<int, int> next)
    {
        if (ForStyle(style) is not { } format)
        {
            return current;
        }

        return format.Fit(current) ?? (LooksGenerated(current) ? format.Generate(next) : current);
    }

    // What to put on the plate for text a player typed, which is left alone when it does not fit the format.
    public static string ForTyped(int style, string typed) =>
        ForStyle(style)?.Fit(typed) ?? typed;

    private static bool LooksGenerated(string text)
    {
        if (text.Trim().Length == 0 || Standard.Fit(text) is not null)
        {
            return true;
        }

        foreach (var format in All)
        {
            if (format.Fit(text) is not null)
            {
                return true;
            }
        }

        return false;
    }
}
