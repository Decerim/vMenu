using CitizenFX.FiveM.Client;
using CitizenFX.FiveM.Shared.Exports;

using vMenu.Enhanced.Data.VehicleData;
using vMenu.Enhanced.Logging;
using vMenu.Enhanced.Menus.Vehicles.Appearance;
using vMenu.Enhanced.Serialization;

namespace vMenu.Enhanced.Menus.Vehicles;

// raven_plates decides which plate a spawned vehicle gets. It leaves vMenu's vehicles alone in return, so
// everything vMenu spawns has to come through here. Without that resource running nothing here does anything.
public static class RavenPlates
{
    // GetVehiclePlateType's answer for a model with nowhere to show a plate.
    private const int NoPlates = 3;

    // raven_plates only answers a refused request by saying nothing.
    private const int IssueTimeoutMs = 3000;

    public static bool IsRunning =>
        string.Equals(Native.GetResourceState(RavenPlate.Resource), "started", StringComparison.OrdinalIgnoreCase);

    // Null when raven_plates is not running or is still waiting for its settings.
    public static IReadOnlyList<PlateFormat>? Formats() =>
        Try(() => RavenPlate.ParseFormats(Call("GetPlates")));

    // The plate for a model, with text no other vehicle has. Null when raven_plates has nothing to say about
    // it. Never throws, so it can be left running while the vehicle is still being made.
    public static async Task<RavenPlate?> IssueAsync(uint hash)
    {
        // Answered on the spot, so a model without a plate costs no trip to the server.
        if (ForModel(hash) is not { } plate)
        {
            return null;
        }

        try
        {
            return await RequestAsync(hash) ?? plate;
        }
        catch (Exception exception)
        {
            Log.Error($"[Plates] {RavenPlate.Resource} could not issue a plate: {exception.Message}");

            return plate;
        }
    }

    public static void Apply(int vehicle, uint hash) => _ = ApplyAsync(vehicle, hash, IssueAsync(hash));

    public static async Task ApplyAsync(int vehicle, uint hash, Task<RavenPlate?> issued)
    {
        if (await issued is not { } plate
            || !Native.DoesEntityExist(vehicle)
            || Native.GetEntityModel(vehicle) != hash
            || Native.GetVehiclePlateType(vehicle) == NoPlates
            || plate.Index >= Native.GetNumberOfVehicleNumberPlates())
        {
            return;
        }

        Native.SetVehicleNumberPlateText(vehicle, TextOf(plate));
        Native.SetVehicleNumberPlateTextIndex(vehicle, plate.Index);
    }

    // The appearance to spawn a saved vehicle with, which is a copy whenever the plate has to differ.
    public static async Task<VehicleAppearance> ForSavedAsync(VehicleAppearance saved)
    {
        if (ForModel(saved.ModelHash) is not { } wanted || !wanted.Overrules(saved.PlateStyle))
        {
            return saved;
        }

        var plate = await IssueAsync(saved.ModelHash) ?? wanted;

        if (ClientJson.Deserialize<VehicleAppearance>(ClientJson.Serialize(saved)) is not { } copy)
        {
            return saved;
        }

        copy.PlateStyle = plate.Index;
        copy.PlateText = PlateFormats.Restyle(plate.Format, saved.PlateText, () => TextOf(plate));

        return copy;
    }

    private static RavenPlate? ForModel(uint hash) =>
        Try(() => RavenPlate.Parse(Call("GetPlateForModel", hash)));

    // Made up here when the server never got to it, which only loses the promise that it is unique.
    private static string TextOf(RavenPlate plate) =>
        plate.Text ?? plate.Format.Generate(max => Native.GetRandomIntInRange(0, max));

    private static async Task<RavenPlate?> RequestAsync(uint hash)
    {
        // The answer is the list of everything the export returned.
        var pending = Exports().Call<Task<object?[]?>>("IssuePlate", hash);

        return await Task.WhenAny(pending, API.Delay(IssueTimeoutMs)) == pending
            && await pending is { Length: > 0 } answer
            ? RavenPlate.Parse(answer[0])
            : null;
    }

    private static T? Try<T>(Func<T?> read)
        where T : class
    {
        if (!IsRunning)
        {
            return null;
        }

        try
        {
            return read();
        }
        catch (Exception exception)
        {
            Log.Error($"[Plates] {RavenPlate.Resource} did not answer: {exception.Message}");

            return null;
        }
    }

    private static object? Call(string export, params object[] args) => Exports().Call<object?>(export, args);

    // The runtime keeps the functions it looked up, and those are dead once raven_plates has restarted.
    private static BaseExportAccessor Exports()
    {
        var exports = API.Exports[RavenPlate.Resource];

        exports.ResetFunctionCache();

        return exports;
    }
}
