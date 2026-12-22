namespace Horizon.World
{
    /// <summary>
    /// What the houses of a town look like. One per town, so a street says where it is before any sign
    /// does. Appended, never inserted: nothing saves it, but the order is the order of the previews.
    /// </summary>
    public enum BuildingStyle
    {
        /// <summary>Rendered walls under a tiled roof. Nowhere in particular.</summary>
        Plain,

        /// <summary>Boarded gables and flowered balconies: Talheim. See <see cref="ChaletMeshes"/>.</summary>
        Chalet,

        /// <summary>Stepped brick gables and dark timber frames: Seeburg. See <see cref="HanseMeshes"/>.</summary>
        Hanse,

        /// <summary>Mansards, villas and towers: Hochstadt. See <see cref="CityMeshes"/>.</summary>
        City,

        /// <summary>White cubes, blue woodwork and bays over the street: Yalıköy. See <see cref="AegeanMeshes"/>.</summary>
        Aegean,
    }
}
