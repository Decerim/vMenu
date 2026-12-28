using vMenu.Enhanced.MenuFramework;
using vMenu.Enhanced.Localization;
using vMenu.Enhanced.Menus.Misc;

using DisplaySettingsPermissions = vMenu.Enhanced.Data.Permissions.Menus.DisplaySettings;

namespace vMenu.Enhanced.Menus;

[VMenu(
    TitleKey = Loc.DisplaySettings.Title,
    SubtitleKey = Loc.DisplaySettings.Subtitle,
    DescriptionKey = Loc.DisplaySettings.LinkDescription)]
public sealed class DisplaySettingsMenu : MenuDefinition
{
    protected override void Build(MenuBuilder menu)
    {
        // The sliders are gated on state the submenu changes, and opening a menu re-gates nothing.
        TimecycleState.Changed += () => MenuRegistry.Refresh(menu.Menu);
        TimecycleFavorites.Changed += () => MenuRegistry.Refresh(menu.Menu);

        menu.Entries.Add(new CheckboxEntry(Loc.DisplaySettings.MenuRightAlignment)
        {
            ReadState = () => UserPreferences.IsRightAligned,
            OnChanged = changed => UserPreferences.SetRightAligned(changed.Checked),
        });

        menu.Entries.Add(new SubmenuEntry(Loc.DisplaySettings.Timecycles)
        {
            MenuSubtitle = MenuText.Key(Loc.DisplaySettings.TimecycleSubtitle),
            Gate = DisplaySettingsPermissions.Timecycles,
            Build = Timecycles.Build,
        });

        menu.Entries.Add(new SubmenuEntry(Loc.DisplaySettings.TimecycleFavorites)
        {
            MenuSubtitle = MenuText.Key(Loc.DisplaySettings.TimecycleFavorites),
            Gate = DisplaySettingsPermissions.Timecycles,
            ReadEnabled = () => TimecycleFavorites.Count > 0,
            Build = TimecycleFavoritesMenu.Build,
        });

        menu.Entries.Add(new SliderEntry(
            Loc.DisplaySettings.TimecycleIntensity,
            TimecycleState.MinIntensity,
            TimecycleState.MaxIntensity)
        {
            Gate = DisplaySettingsPermissions.Timecycles & MenuGate.When(() => TimecycleState.AnyActive),
            Behaviour = GateBehaviour.Hide,
            ReadPosition = () => TimecycleState.Intensity,
            OnMoved = moved => TimecycleState.SetIntensity(moved.NewPosition),
        });
    }

    private static readonly TimecycleFilterMenu Timecycles = new(false);

    private static readonly TimecycleFilterMenu TimecycleFavoritesMenu = new(true);
}
