using System.Text;

namespace vMenu.Enhanced.Data.VehicleData;

// How the text on one plate design is laid out, in the syntax SetDefaultVehicleNumberPlateTextPattern and
// raven_plates share: A is a letter, 1 is a digit, . is either, ^ makes the next character stand for itself,
// and anything else already does. An underscore is a space.
public sealed class PlateFormat
{
    private const char Letter = 'A';

    private const char Digit = '1';

    private const char Either = '.';

    private readonly List<Slot> _slots = [];

    public PlateFormat(string name, string pattern)
    {
        Name = name;

        for (var index = 0; index < pattern.Length && _slots.Count < PlateFormats.PlateLength; index++)
        {
            var character = pattern[index];

            if (character == '^' && index + 1 < pattern.Length)
            {
                _slots.Add(new Slot(pattern[++index], random: false));

                continue;
            }

            _slots.Add(new Slot(character == '_' ? ' ' : character, character is Letter or Digit or Either));
        }

        // Always the eight characters a plate holds, so the game has no reason to centre a shorter one.
        while (_slots.Count < PlateFormats.PlateLength)
        {
            _slots.Add(new Slot(' ', random: false));
        }

        var normalised = new StringBuilder(PlateFormats.PlateLength);

        foreach (var slot in _slots)
        {
            if (!slot.Random && slot.Character is Letter or Digit or Either)
            {
                normalised.Append('^');
            }

            normalised.Append(slot.Character);
        }

        Pattern = normalised.ToString();
    }

    public string Name { get; }

    public string Pattern { get; }

    // The same letters and digits spaced the way this plate wants them, or null when they do not fit it.
    // Spaces in the text are ignored.
    public string? Fit(string text)
    {
        var result = new StringBuilder(_slots.Count);
        var position = 0;

        foreach (var slot in _slots)
        {
            if (!slot.Random && slot.Character == ' ')
            {
                result.Append(' ');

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

            if (!slot.Accepts(character))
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
        var result = new StringBuilder(_slots.Count);

        foreach (var slot in _slots)
        {
            result.Append(slot.Generate(next));
        }

        return result.ToString();
    }

    private sealed class Slot(char character, bool random)
    {
        public char Character { get; } = character;

        public bool Random { get; } = random;

        public bool Accepts(char given)
        {
            if (!Random)
            {
                return given == Character;
            }

            var letter = given is >= 'A' and <= 'Z';
            var digit = given is >= '0' and <= '9';

            return Character switch
            {
                Letter => letter,
                Digit => digit,
                _ => letter || digit,
            };
        }

        public char Generate(Func<int, int> next)
        {
            if (!Random)
            {
                return Character;
            }

            // Either is a pick out of all 36, so a digit is as likely as any one letter.
            var pick = Character switch
            {
                Letter => next(26),
                Digit => 26 + next(10),
                _ => next(36),
            };

            return (char)(pick < 26 ? 'A' + pick : '0' + pick - 26);
        }
    }
}

// The plate designs. The position in the list is the game's plate index, which is the number in the
// texture's name less one: plate01 is 0 and plate05 is 4. yankton_plate is 5 and plate_mod_01 is 6.
// The names and formats are raven_plates' own while that resource runs, and the ones here otherwise.
public static class PlateFormats
{
    public const int PlateLength = 8;

    // What the game puts on a plate nobody gave a format.
    private static readonly PlateFormat Standard = new("Standard", "11AAA111");

    private static IReadOnlyList<PlateFormat>? _fromRavenPlates;

    public static IReadOnlyList<PlateFormat> BuiltIn { get; } =
    [
        new("County", " AAA111 "),
        new("FWC", "AAA  111"),
        new("Sheriff", "   11111"),
        new("Sunshine State", "AAA  A11"),
        new("City", " AAA111 "),
        new("FHP", "   1111 "),
        new("DOJ", "11111111"),
    ];

    public static IReadOnlyList<PlateFormat> Current => _fromRavenPlates ?? BuiltIn;

    // Null goes back to the built in ones.
    public static void Use(IReadOnlyList<PlateFormat>? fromRavenPlates) => _fromRavenPlates = fromRavenPlates;

    public static PlateFormat? ForStyle(int style) =>
        style >= 0 && style < Current.Count ? Current[style] : null;

    // What a plate should say once it is switched to this style. Text that fits is only respaced, a plate
    // number that does not is swapped for a new one, and anything else was written by a player and is kept.
    public static string ForNewStyle(int style, string current, Func<int, int> next)
    {
        if (ForStyle(style) is not { } format)
        {
            return current;
        }

        return Restyle(format, current, () => format.Generate(next));
    }

    public static string Restyle(PlateFormat format, string current, Func<string> replacement) =>
        format.Fit(current) ?? (LooksGenerated(current) ? replacement() : current);

    // What to put on the plate for text a player typed, which is left alone when it does not fit the format.
    public static string ForTyped(int style, string typed) =>
        ForStyle(style)?.Fit(typed) ?? typed;

    private static bool LooksGenerated(string text)
    {
        if (text.Trim().Length == 0 || Standard.Fit(text) is not null)
        {
            return true;
        }

        return FitsAny(BuiltIn, text) || FitsAny(Current, text);
    }

    private static bool FitsAny(IReadOnlyList<PlateFormat> formats, string text)
    {
        // A format of only letters would otherwise claim every name of the same length.
        if (text.IndexOfAny(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9']) < 0)
        {
            return false;
        }

        foreach (var format in formats)
        {
            if (format.Fit(text) is not null)
            {
                return true;
            }
        }

        return false;
    }
}
