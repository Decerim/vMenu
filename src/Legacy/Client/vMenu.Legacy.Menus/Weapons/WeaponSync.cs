using CitizenFX.Core;
using CitizenFX.Core.Native;

using vMenu.Enhanced.Data.Weapons;
using vMenu.Enhanced.Logging;
using vMenu.Enhanced.Serialization;

using vMenu.Legacy.Hosting;

namespace vMenu.Enhanced.Menus.Weapons;

public static class WeaponSync
{
    private static readonly List<WeaponCategory> CachedCategories = [];

    private static readonly List<WeaponComponentEntry> CachedComponents = [];

    public static IReadOnlyList<WeaponCategory> Categories => CachedCategories;

    public static IReadOnlyList<WeaponComponentEntry> Components => CachedComponents;

    // Call before building menus, so a list arriving during startup is not dropped.
    public static void RegisterEventHandlers() =>
        Script.EventHandlers[WeaponEvents.Set] += new Action<string, string>(OnReceived);

    // Call once this client has its permissions.
    public static void Request() => BaseScript.TriggerServerEvent(WeaponEvents.Request);

    private static void OnReceived(string categories, string components)
    {
        if (!ClientJson.TryDeserialize<List<WeaponCategory>>(categories, out var readCategories) || readCategories is null)
        {
            Log.Error("[Weapons] The weapons the server sent could not be read.");

            return;
        }

        // A component list that will not read costs the components, not the whole list, so it is reported
        // and left empty rather than dropping the weapons with it.
        if (!ClientJson.TryDeserialize<List<WeaponComponentEntry>>(components, out var readComponents) || readComponents is null)
        {
            Log.Error("[Weapons] The weapon components the server sent could not be read, so no weapon offers any.");

            readComponents = [];
        }

        CachedCategories.Clear();
        CachedCategories.AddRange(readCategories);

        CachedComponents.Clear();
        CachedComponents.AddRange(readComponents);

        // The probe answers "which of these components does this weapon take", so a new list makes every
        // answer it already gave meaningless.
        WeaponComponentProbe.Forget();

        Log.Debug($"[Weapons] Received {CachedCategories.Count} category/categories and {CachedComponents.Count} component(s).");
    }
}
