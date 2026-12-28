using CitizenFX.Core;
using CitizenFX.Core.Native;

using vMenu.Enhanced.BrokenNatives;
using vMenu.Enhanced.Data.VehicleData;
using vMenu.Enhanced.Logging;
using vMenu.Enhanced.Menus.Vehicles.Appearance;
using vMenu.Enhanced.Serialization;

using vMenu.Legacy.Hosting;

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
        string.Equals(API.GetResourceState(RavenPlate.Resource), "started", StringComparison.OrdinalIgnoreCase);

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
            || !API.DoesEntityExist(vehicle)
            || NativeFixer.GetEntityModel(vehicle) != hash
            || API.GetVehiclePlateType(vehicle) == NoPlates
            || plate.Index >= API.GetNumberOfVehicleNumberPlates())
        {
            return;
        }

        API.SetVehicleNumberPlateText(vehicle, TextOf(plate));
        API.SetVehicleNumberPlateTextIndex(vehicle, plate.Index);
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
        plate.Text ?? plate.Format.Generate(max => API.GetRandomIntInRange(0, max));

    private static async Task<RavenPlate?> RequestAsync(uint hash)
    {
        if (Call("IssuePlate", hash) is not Task<object> pending)
        {
            return null;
        }

        return await Task.WhenAny(pending, BaseScript.Delay(IssueTimeoutMs)) == pending
            ? RavenPlate.Parse(await pending)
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

    // What Exports["raven_plates"] does, without needing the dynamic binder. An export that waits, as
    // IssuePlate does, answers with a Task<object>.
    private static object? Call(string export, params object[] args)
    {
        object? function = null;

        BaseScript.TriggerEvent(
            $"__cfx_export_{RavenPlate.Resource}_{export}",
            new Action<object>(found => function = found));

        return function is CallbackDelegate callback ? callback(args) : null;
    }
}
