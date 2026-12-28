using vMenu.Enhanced.Data.VehicleData;
using vMenu.Enhanced.Localization;

namespace vMenu.Enhanced.Menus.Vehicles.Appearance;

// One choice in a fixed list, where the order shown is not the order the natives use.
public sealed class VehicleChoice(int value, MenuText text)
{
    // What the native wants, which is not the same as this choice's position in the list.
    public int Value { get; } = value;

    public MenuText Text { get; } = text;
}

public static class VehicleOptionTables
{
    // In the order SetVehicleWheelType numbers them, so the position in this list is the value.
    public static IReadOnlyList<string> WheelTypeKeys { get; } =
    [
        Loc.VehicleOptions.WheelTypeSports,
        Loc.VehicleOptions.WheelTypeMuscle,
        Loc.VehicleOptions.WheelTypeLowrider,
        Loc.VehicleOptions.WheelTypeSuv,
        Loc.VehicleOptions.WheelTypeOffroad,
        Loc.VehicleOptions.WheelTypeTuner,
        Loc.VehicleOptions.WheelTypeBike,
        Loc.VehicleOptions.WheelTypeHighEnd,
        Loc.VehicleOptions.WheelTypeBennysOriginal,
        Loc.VehicleOptions.WheelTypeBennysBespoke,
        Loc.VehicleOptions.WheelTypeOpenWheel,
        Loc.VehicleOptions.WheelTypeStreet,
        Loc.VehicleOptions.WheelTypeTrack,
    ];

    // Clearest to darkest, which is not the order the native numbers them in.
    public static IReadOnlyList<VehicleChoice> WindowTints { get; } =
    [
        new(4, MenuText.Key(Loc.VehicleOptions.TintStock)),
        new(0, MenuText.Key(Loc.VehicleOptions.TintNone)),
        new(5, MenuText.Key(Loc.VehicleOptions.TintLimo)),
        new(3, MenuText.Key(Loc.VehicleOptions.TintLightSmoke)),
        new(2, MenuText.Key(Loc.VehicleOptions.TintDarkSmoke)),
        new(1, MenuText.Key(Loc.VehicleOptions.TintPureBlack)),
        new(6, MenuText.Key(Loc.VehicleOptions.TintGreen)),
    ];

    // The game's own plates after the seven built in formats, for when raven_plates is not there to name them.
    private static readonly IReadOnlyList<MenuText> GamePlates =
    [
        GameLabels.GameOrLiteral("CMOD_PLA_7", "Las Venturas"),
        GameLabels.GameOrLiteral("CMOD_PLA_8", "Liberty City"),
        GameLabels.GameOrLiteral("CMOD_PLA_9", "LS Car Meet"),
        GameLabels.GameOrLiteral("CMOD_PLA_10", "LS Panic"),
        GameLabels.GameOrLiteral("CMOD_PLA_11", "LS Pounders"),
        GameLabels.GameOrLiteral("CMOD_PLA_12", "Sprunk"),
    ];

    // The position in the list is the value SetVehicleNumberPlateTextIndex wants. Worked out on every read,
    // because raven_plates can rename and add plates while the server runs.
    public static IReadOnlyList<MenuText> PlateStyles =>
    [
        .. PlateFormats.Current.Select(format => MenuText.Literal(format.Name)),
        .. GamePlates.Skip(PlateFormats.Current.Count - PlateFormats.BuiltIn.Count),
    ];

    // The position in a choice list holding this native value, or 0 when it is not there.
    public static int IndexOfValue(IReadOnlyList<VehicleChoice> choices, int value)
    {
        for (var index = 0; index < choices.Count; index++)
        {
            if (choices[index].Value == value)
            {
                return index;
            }
        }

        return 0;
    }
}
