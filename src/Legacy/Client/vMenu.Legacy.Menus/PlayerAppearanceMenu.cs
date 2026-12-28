using System.Globalization;

using CitizenFX.Core;
using CitizenFX.Core.Native;

using vMenu.Enhanced.MenuFramework;
using vMenu.Enhanced.Localization;
using vMenu.Enhanced.Menus.Players;
using vMenu.Enhanced.Menus.Players.Appearance;

using PlayerAppearancePermissions = vMenu.Enhanced.Data.Permissions.Menus.PlayerAppearance;

using vMenu.Legacy.Hosting;

using vMenu.Enhanced.BrokenNatives;

namespace vMenu.Enhanced.Menus;

// Two ways into the same wardrobe, both built by PedCustomizationRows from one row builder. The
// collections share one child menu rather than having one each: there can be dozens of them, they
// are runtime data, and MenuAPI cannot take a menu back out once it has been added.
[VMenu(
    TitleKey = Loc.PlayerAppearance.Title,
    SubtitleKey = Loc.PlayerAppearance.Subtitle,
    DescriptionKey = Loc.PlayerAppearance.LinkDescription,
    Permission = PlayerAppearancePermissions.Menu)]
public sealed class PlayerAppearanceMenu : MenuDefinition
{
    private DetachedMenu? _collectionMenu;

    private PedCollection? _collection;

    protected override void Build(MenuBuilder menu)
    {
        _collectionMenu = menu.AddDetachedMenu(
            MenuText.From(CollectionTitle),
            MenuText.Key(Loc.PlayerAppearance.CollectionSubtitle),
            child => PedCustomizationRows.Attach(child, () => PedVariationScope.ForCollection(CollectionName())),
            PlayerAppearancePermissions.Customize);

        menu.Entries.Add(new SubmenuEntry(Loc.PlayerAppearance.Customize)
        {
            MenuSubtitle = MenuText.Key(Loc.PlayerAppearance.CustomizeSubtitle),
            Gate = PlayerAppearancePermissions.Customize,
            Build = child => PedCustomizationRows.Attach(child, () => PedVariationScope.Global),
        });

        // Locked rather than hidden while the ped has only the base game's clothes, which is nearly every
        // ped that is not one of the online character models. Grouping one collection by the update it came
        // from just repeats the page above, and a row that quietly disappears reads as imagined.
        menu.Entries.Add(new SubmenuEntry(Loc.PlayerAppearance.Collections)
        {
            LockedDescription = MenuText.Key(Loc.PlayerAppearance.CollectionsLocked),
            MenuSubtitle = MenuText.Key(Loc.PlayerAppearance.CollectionsSubtitle),
            Gate = MenuGate.Permission(PlayerAppearancePermissions.Customize) & MenuGate.When(HasSeveralCollections),
            Behaviour = GateBehaviour.Lock,
            Build = BuildCollectionList,
        });

        menu.Entries.Add(new ConfirmButtonEntry(Loc.PlayerAppearance.Reset)
        {
            ConfirmationDescription = MenuText.Key(Loc.PlayerAppearance.ResetConfirm),
            Gate = PlayerAppearancePermissions.Customize,
            OnConfirmed = _ => Reset(),
        });

        menu.OnOpened = _ =>
        {
            // The hint is worth saying once per visit, not once per session, so a player who forgot it half an
            // hour ago is told again the next time they put a helmet on.
            PedVisorHint.Reset();

            // Whether the collections row is open depends on the ped, and the player changes that in another
            // menu entirely. Gates are only re-evaluated on a refresh, and nothing else would ask for one.
            MenuRegistry.RefreshAll();
        };
    }

    // Read on open rather than once, because which collections exist depends entirely on which ped the
    // player is wearing, and they can change that from another menu between visits.
    private void BuildCollectionList(MenuBuilder menu)
    {
        menu.AddRange(CollectionRows());

        menu.OnOpened = _ => menu.ReplaceEntries(CollectionRows());
    }

    private List<MenuEntry> CollectionRows()
    {
        var rows = new List<MenuEntry>();

        foreach (var collection in PedCollections.All(API.PlayerPedId()))
        {
            var current = collection;

            rows.Add(new ButtonEntry
            {
                Text = Name(current),
                Label = MenuText.Literal($"#{current.Index.ToString(CultureInfo.InvariantCulture)}"),
                Description = MenuText.Key(
                    Loc.PlayerAppearance.CollectionRowDescription,
                    ("name", Name(current))),
                Gate = PlayerAppearancePermissions.Customize,
                OnSelected = _ =>
                {
                    _collection = current;

                    _collectionMenu?.Open();
                },
            });
        }

        return rows.Count > 0
            ? rows
            :
            [
                new ButtonEntry(Loc.PlayerAppearance.Empty),
            ];
    }

    // A collection is the content pack a piece of clothing came from, not a preset outfit. Nearly every
    // ped only has the base game's, because DLC clothing was almost all made for the online character
    // models, and for those peds this page would just repeat Ped Customization.
    private static bool HasSeveralCollections() => PedCollections.All(API.PlayerPedId()).Count > 1;

    private static void Reset()
    {
        var ped = API.PlayerPedId();

        API.SetPedDefaultComponentVariation(ped);
        NativeFixer.ClearAllPedProps(ped, false);

        Notifications.Success(MenuText.Key(Loc.PlayerAppearance.ResetDone));
    }

    private static MenuText Name(PedCollection collection) => collection.IsBaseGame
        ? MenuText.Key(Loc.PlayerAppearance.BaseCollection)
        : MenuText.Literal(collection.Name);

    private string CollectionName() => _collection?.Name ?? string.Empty;

    private string CollectionTitle() => _collection is { IsBaseGame: false } collection
        ? collection.Name
        : Localizer.Current.Get(Loc.PlayerAppearance.BaseCollection);

}
