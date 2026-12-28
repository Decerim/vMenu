namespace vMenu.Enhanced.Data.PlayerState;

public static class PlayerStateKeys
{
    // Written by the server. Read by the noclip smoke.
    public const string NoClip = "vMenu:noclip";

    // Written by the server.
    public const string Freecam = "vMenu:freecam";

    // Written by the server.
    public const string Staff = "vMenu:staff";


    // Written by the client, so the pilot and co-pilot take turns without asking the server.
    public const string AircraftWeapons = "vMenu:aircraftWeapons";

    public const string MoveSpeed = "vMenu:moveSpeed";

    public const string SwimSpeed = "vMenu:swimSpeed";
}
