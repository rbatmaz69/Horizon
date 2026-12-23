using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>Every course in the world, baked by the build from the roads as they lie.</summary>
    public sealed class RaceRouteSet : ScriptableObject
    {
        [SerializeField] private RaceRoute[] routes = new RaceRoute[0];

        public int Count => routes.Length;

        public RaceRoute this[int index] => routes[index];

        public void SetRoutes(RaceRoute[] value) => routes = value;

        public RaceRoute Find(string id)
        {
            for (int i = 0; i < routes.Length; i++)
            {
                if (routes[i].Id == id)
                {
                    return routes[i];
                }
            }

            return null;
        }
    }
}
