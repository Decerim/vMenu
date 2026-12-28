using CitizenFX.Core;
using CitizenFX.Core.Native;

using vMenu.Enhanced.Logging;

using vMenu.Legacy.Hosting;

using vMenu.Enhanced.BrokenNatives;

namespace vMenu.Enhanced.Menus.Weapons;

public sealed class CarriedWeapon
{
    public string SpawnName { get; set; } = string.Empty;

    public int Tint { get; set; }

    public List<string> Components { get; set; } = [];
}

// Changing the model builds a whole new ped, so the weapons go with the old one. This reads them
// beforehand and hands them back afterwards. It cannot be driven by PlayerPedIdChanged or
// PlayerPedModelChanged: both are polled and both fire once the swap is over, by which point the ped
// holding the weapons no longer exists.
public static class WeaponCarryOver
{
    private const string Unarmed = "weapon_unarmed";

    // What the game hands out when it is not told a number.
    private const int FallbackAmmo = 250;

    private const int ComponentTimeoutMs = 1000;

    public static List<CarriedWeapon> Capture()
    {
        var ped = API.PlayerPedId();
        var carried = new List<CarriedWeapon>();

        foreach (var category in WeaponSync.Categories)
        {
            foreach (var weapon in category.Weapons)
            {
                var hash = Hashing.Joaat(weapon.SpawnName);

                if (!NativeFixer.HasPedGotWeapon(ped, hash, 0))
                {
                    continue;
                }

                var components = new List<string>();

                foreach (var component in WeaponComponentProbe.For(hash))
                {
                    if (API.HasPedGotWeaponComponent(ped, hash, Hashing.Joaat(component.SpawnName)))
                    {
                        components.Add(component.SpawnName);
                    }
                }

                carried.Add(new CarriedWeapon
                {
                    SpawnName = weapon.SpawnName,
                    Tint = API.GetPedWeaponTintIndex(ped, hash),
                    Components = components,
                });
            }
        }

        return carried;
    }

    public static async Task RestoreAsync(List<CarriedWeapon> carried)
    {
        // Cleared first rather than added to, so a model that comes holding something of its own does not
        // leave the player with more than they had.
        API.RemoveAllPedWeapons(API.PlayerPedId(), true);

        foreach (var weapon in carried)
        {
            await GiveAsync(weapon, Hashing.Joaat(weapon.SpawnName));
        }

        // Left unarmed rather than holding whatever came last, which would otherwise be a loaded weapon
        // pointed at whoever is standing there.
        API.SetCurrentPedWeapon(API.PlayerPedId(), Hashing.Joaat(Unarmed), true);

        Log.Debug($"[Weapons] Carried {carried.Count} weapon(s) through the ped change.");
    }

    private static int MaxAmmo(uint weaponHash) =>
        NativeFixer.GetMaxAmmo(API.PlayerPedId(), weaponHash, out var ammo) ? ammo : FallbackAmmo;

    private static async Task GiveAsync(CarriedWeapon carried, uint hash)
    {
        var ped = API.PlayerPedId();

        // Handed over loaded rather than empty. A weapon given with no rounds is one the game has no reason
        // to build, and components asked of it in that state are the ones that go missing.
        API.GiveWeaponToPed(ped, hash, MaxAmmo(hash), false, false);

        foreach (var component in carried.Components)
        {
            var componentHash = Hashing.Joaat(component);

            // A component this weapon no longer takes could never report as fitted, so without this the retry
            // below spends its whole second on it before moving on.
            if (!API.DoesWeaponTakeWeaponComponent(hash, componentHash))
            {
                Log.Debug($"[Weapons] '{carried.SpawnName}' no longer takes '{component}', so it was left off.");

                continue;
            }

            if (!await FitAsync(ped, hash, componentHash))
            {
                Log.Debug($"[Weapons] '{component}' would not fit on '{carried.SpawnName}' within {ComponentTimeoutMs}ms.");
            }
        }

        if (carried.Tint > 0)
        {
            API.SetPedWeaponTintIndex(ped, hash, carried.Tint);
        }

        Fill(ped, hash);
    }

    // False when the component never took, which is the caller's cue to say so.
    private static async Task<bool> FitAsync(int ped, uint weaponHash, uint componentHash)
    {
        var deadline = API.GetGameTimer() + ComponentTimeoutMs;

        API.GiveWeaponComponentToPed(ped, weaponHash, componentHash);

        while (!API.HasPedGotWeaponComponent(ped, weaponHash, componentHash))
        {
            if (API.GetGameTimer() > deadline)
            {
                return false;
            }

            API.GiveWeaponComponentToPed(ped, weaponHash, componentHash);

            await BaseScript.Delay(0);
        }

        return true;
    }

    // We're filling ammo to the max because MK2 weapons with custom ammo is a PITA to deal with
    // it never restores properly. Stupid game.
    private static void Fill(int ped, uint weaponHash)
    {
        API.SetAmmoInClip(ped, weaponHash, API.GetMaxAmmoInClip(ped, weaponHash, false));

        var wanted = MaxAmmo(weaponHash);

        NativeFixer.SetPedAmmo(ped, weaponHash, wanted, false);

        // Setting cannot create special MK2 rounds the ped owns none of yet, only adding can.
        var missing = wanted - API.GetAmmoInPedWeapon(ped, weaponHash);

        if (missing > 0)
        {
            NativeFixer.AddAmmoToPedByType(ped, NativeFixer.GetPedAmmoTypeFromWeapon(ped, weaponHash), missing);
        }
    }
}
