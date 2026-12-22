namespace Horizon.World
{
    /// <summary>
    /// What a settlement's ordinary houses are built like. One per town, so a place can be told from the
    /// next one by its houses and not only by what its ground is doing.
    /// </summary>
    public enum BuildingStyle
    {
        /// <summary>Rendered walls under a gable. See <see cref="BuildingMeshes.AddHouse"/>.</summary>
        Plain,

        /// <summary>Alpine. See <see cref="ChaletMeshes"/>.</summary>
        Chalet,
    }
}
