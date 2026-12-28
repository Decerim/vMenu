using System.Collections;
using System.Globalization;

namespace vMenu.Enhanced.Data.VehicleData;

// The plate raven_plates picked for a vehicle, as its exports describe it.
public sealed class RavenPlate
{
    public const string Resource = "raven_plates";

    public const string ConfigUpdatedEvent = "raven_plates:configUpdated";

    // Where a plate comes from when no rule names the vehicle and it only falls under the civilian plates.
    private const string CivilianSource = "default";

    private RavenPlate(int index, PlateFormat format, string? text, bool fromRule, List<int> allowed)
    {
        Index = index;
        Format = format;
        Text = text;
        FromRule = fromRule;
        Allowed = allowed;
    }

    public int Index { get; }

    public PlateFormat Format { get; }

    // Only on a plate that was issued, and then always the full eight characters.
    public string? Text { get; }

    // Whether a rule for the model, its resource or its class asked for it.
    public bool FromRule { get; }

    public List<int> Allowed { get; }

    // Null for anything that is not a plate, which is also how raven_plates says that nothing applies.
    public static RavenPlate? Parse(object? value)
    {
        if (Number(Field(value, "index")) is not { } index || Field(value, "format") is not string format)
        {
            return null;
        }

        var allowed = new List<int>();

        foreach (var entry in Items(Field(value, "allowed")))
        {
            if (Number(entry) is { } style)
            {
                allowed.Add(style);
            }
        }

        return new RavenPlate(
            index,
            new PlateFormat(Field(value, "name") as string ?? string.Empty, format),
            Field(value, "text") as string,
            Field(value, "source") as string != CivilianSource,
            allowed);
    }

    // Every plate in order of its index, or null when raven_plates has no settings to give yet.
    public static IReadOnlyList<PlateFormat>? ParseFormats(object? value)
    {
        var formats = new List<PlateFormat>();

        foreach (var entry in Items(value))
        {
            if (Number(Field(entry, "index")) != formats.Count
                || Field(entry, "name") is not string name
                || Field(entry, "format") is not string format)
            {
                return null;
            }

            formats.Add(new PlateFormat(name, format));
        }

        return formats.Count > 0 ? formats : null;
    }

    // A saved vehicle keeps its plate unless a rule rules that style out, the same as raven_plates treats a
    // vehicle a script spawned. Only then does the style change, and text a player wrote is still kept.
    public bool Overrules(int savedStyle)
    {
        if (!FromRule)
        {
            return false;
        }

        foreach (var style in Allowed)
        {
            if (style == savedStyle)
            {
                return false;
            }
        }

        return true;
    }

    // The two runtimes hand a Lua table over as different kinds of dictionary.
    private static object? Field(object? table, string key) => table switch
    {
        IDictionary<string, object?> named => named.TryGetValue(key, out var value) ? value : null,
        IDictionary loose => loose.Contains(key) ? loose[key] : null,
        _ => null,
    };

    private static IEnumerable Items(object? value) =>
        value is IEnumerable items and not string and not IDictionary and not IDictionary<string, object?>
            ? items
            : Array.Empty<object>();

    private static int? Number(object? value) =>
        value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double
            ? Convert.ToInt32(value, CultureInfo.InvariantCulture)
            : null;
}
