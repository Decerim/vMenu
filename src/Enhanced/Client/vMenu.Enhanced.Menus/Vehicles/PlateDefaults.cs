using CitizenFX.FiveM.Client;

using vMenu.Enhanced.Data.VehicleData;

namespace vMenu.Enhanced.Menus.Vehicles;

// Vehicles the game gives a plate of its own get one in the server's format. Every client sets the same
// patterns, because each works the text out for itself.
public static class PlateDefaults
{
    public static void Initialize()
    {
        for (var style = 0; style < PlateFormats.All.Count; style++)
        {
            Native.SetDefaultVehicleNumberPlateTextPattern(style, PlateFormats.All[style].Pattern);
        }
    }
}
