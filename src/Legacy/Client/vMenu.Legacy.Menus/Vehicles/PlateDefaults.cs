using CitizenFX.Core;
using CitizenFX.Core.Native;

using vMenu.Enhanced.Data.VehicleData;

using vMenu.Legacy.Hosting;

namespace vMenu.Enhanced.Menus.Vehicles;

// Vehicles the game gives a plate of its own get one in the server's format. Every client sets the same
// patterns, because each works the text out for itself. While raven_plates runs it sets them instead, and
// vMenu takes over its names and formats.
public static class PlateDefaults
{
    private const string StopEvent = "onResourceStop";

    // raven_plates clears the patterns as it stops, so vMenu's own go in after that.
    private const int AfterStopMs = 1000;

    public static void Initialize()
    {
        Script.EventHandlers[RavenPlate.ConfigUpdatedEvent] += new Action(Refresh);
        Script.EventHandlers[StopEvent] += new Action<string>(OnResourceStop);

        Refresh();
    }

    private static void Refresh()
    {
        var formats = RavenPlates.Formats();

        PlateFormats.Use(formats);

        if (formats is not null)
        {
            return;
        }

        for (var style = 0; style < PlateFormats.BuiltIn.Count; style++)
        {
            API.SetDefaultVehicleNumberPlateTextPattern(style, PlateFormats.BuiltIn[style].Pattern);
        }
    }

    private static async void OnResourceStop(string resource)
    {
        if (resource != RavenPlate.Resource)
        {
            return;
        }

        await BaseScript.Delay(AfterStopMs);

        Refresh();
    }
}
