namespace Horizon.Game
{
    /// <summary>
    /// Every page the menu can show, in the order <see cref="MenuPanels"/> holds them.
    ///
    /// <para><b>This enum is the contract between the builder and the runtime.</b> The page a button opens is
    /// baked into its saved UnityEvent as a plain integer, so the builder and the component have to agree on
    /// which integer means which panel. <c>MenuUiSetup</c> asserts it as it registers each page. The order may
    /// change, because the same build that reads this enum writes every button; it is in no save.</para>
    /// </summary>
    public enum MenuPage
    {
        /// <summary>The front page: Drive, and the way into everything else.</summary>
        Start = 0,

        /// <summary>The car on its turntable, with body, paint and wheels as three tabs.</summary>
        Garage = 1,

        /// <summary>Where to begin, at what hour and under what sky.</summary>
        Trip = 2,

        /// <summary>Controls, display and sound as three tabs.</summary>
        Settings = 3,

        /// <summary>The menu in the middle of a drive.</summary>
        Paused = 4,

        /// <summary>Which version is running, and the newer one if there is one.</summary>
        Update = 5,

        /// <summary>The whole world in plan. The whole screen, so its height is not checked.</summary>
        Map = 6,

        /// <summary>Hosting a game on this network, or joining one.</summary>
        Multiplayer = 7,

        /// <summary>Who is in the room. A page of its own because both together do not fit on a screen.</summary>
        Room = 8,

        /// <summary>A free camera round the parked car. The whole screen, like the map.</summary>
        Photo = 9,

        /// <summary>What this player has done.</summary>
        Journey = 10,

        /// <summary>The HUD with its controls ready to be dragged. The whole screen again.</summary>
        Layout = 11,

        /// <summary>The first car. Shown once in a career, and before anything else.</summary>
        CarChoice = 12,

        /// <summary>All fifty levels and what each one brings.</summary>
        Ladder = 13,

        /// <summary>The events of a chapter on the left, the chosen one on the right.</summary>
        Events = 14,

        Result = 15,

        /// <summary>The pause menu while a race is on.</summary>
        RacePaused = 16,

        Tuning = 17,

        /// <summary>Bodywork, paint and everything that glows.</summary>
        Looks = 18,
    }
}
