using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>What the world holds for racing: its courses, and the rivals' cars waiting out of sight.</summary>
    public sealed class RaceWorld : MonoBehaviour
    {
        [SerializeField] private RaceRouteSet routes;
        [SerializeField] private RivalCar[] rivals = new RivalCar[0];
        [SerializeField] private CourseDressing dressing;

        public RaceRouteSet Routes => routes;
        public CourseDressing Dressing => dressing;
        public int RivalCount => rivals.Length;

        public RivalCar Rival(int index) => rivals[index];

        public void SetParts(RaceRouteSet newRoutes, RivalCar[] cars, CourseDressing newDressing)
        {
            routes = newRoutes;
            rivals = cars;
            dressing = newDressing;
        }
    }
}
