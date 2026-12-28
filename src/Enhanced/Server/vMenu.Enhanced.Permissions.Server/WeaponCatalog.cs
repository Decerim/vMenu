using System.Text.Json;

using vMenu.Enhanced.Data.Weapons;
using vMenu.Enhanced.Logging;

namespace vMenu.Enhanced.Permissions.Server;

public static partial class WeaponCatalog
{
    internal const string ConfigFile = "config/weapons.json";

    private const string Unarmed = "weapon_unarmed";

    private static readonly JsonDocumentOptions ParseOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly List<WeaponCategory> Categories = [];

    internal static void Load(string? contents)
    {
        Categories.Clear();

        if (string.IsNullOrWhiteSpace(contents))
        {
            Log.Warning($"[Permissions] No {ConfigFile} found. Weapons cannot be named or kept through a ped change.");
            return;
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(contents, ParseOptions);
        }
        catch (JsonException exception)
        {
            Log.Error($"[Permissions] {ConfigFile} could not be parsed, so weapons cannot be named or kept through a ped change: {exception.Message}");
            return;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                Log.Error($"[Permissions] {ConfigFile} has to hold a single object of categories, so weapons cannot be named or kept through a ped change.");
                return;
            }

            Register(document.RootElement);
        }
    }

    private static void Register(JsonElement root)
    {
        var claimedWeapons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var property in root.EnumerateObject())
        {
            var name = property.Name.Trim();

            if (property.Value.ValueKind != JsonValueKind.Object)
            {
                Log.Warning($"[Permissions] Skipping weapon category '{name}': its value has to be a list of weapon spawn names and the text to show for them.");
                continue;
            }

            var weapons = Claim(property.Value, name, claimedWeapons);

            if (weapons.Count == 0)
            {
                Log.Warning($"[Permissions] Skipping weapon category '{name}': it has no weapons in it.");
                continue;
            }

            Categories.Add(new WeaponCategory { Name = name, Weapons = weapons });

            Log.Debug($"[Permissions] Weapon category '{name}' holds {weapons.Count} weapon(s).");
        }
    }

    private static List<WeaponEntry> Claim(JsonElement weapons, string category, HashSet<string> claimedWeapons)
    {
        var kept = new List<WeaponEntry>();

        foreach (var weapon in weapons.EnumerateObject())
        {
            if (weapon.Name.Trim().ToLowerInvariant() is not { Length: > 0 } spawnName)
            {
                continue;
            }

            if (spawnName == Unarmed)
            {
                Log.Warning($"[Permissions] Skipping '{Unarmed}' in weapon category '{category}': every player always has it.");
                continue;
            }

            if (weapon.Value.ValueKind != JsonValueKind.String)
            {
                Log.Warning($"[Permissions] Skipping '{spawnName}' in weapon category '{category}': the text to show for it has to be written in quotes.");
                continue;
            }

            if (!claimedWeapons.Add(spawnName))
            {
                Log.Warning($"[Permissions] '{spawnName}' is listed in more than one weapon category, so it stays in the first one.");
                continue;
            }

            var label = weapon.Value.GetString()?.Trim();

            kept.Add(new WeaponEntry
            {
                SpawnName = spawnName,
                Label = string.IsNullOrEmpty(label) ? spawnName : label,
            });
        }

        return kept;
    }
}
