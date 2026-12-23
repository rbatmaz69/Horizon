using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// The car the player drives. The one place that answers it.
    ///
    /// <para>It used to be asked with a scene search in some thirty places, which was right for as long as
    /// there was one car with a controller in the world. A rival has one as well, and a search hands back
    /// whichever it meets first: a rev counter reading somebody else's engine.</para>
    /// </summary>
    public static class PlayerVehicle
    {
        private static VehicleController current;

        /// <summary>Null until the world is there, and again once it has gone.</summary>
        public static VehicleController Current
        {
            get
            {
                if (current == null)
                {
                    current = Find(FindObjectsInactive.Exclude);
                }

                return current;
            }
        }

        /// <summary>For the tools, which look at a saved scene in which nothing has been switched on.</summary>
        public static VehicleController Find(FindObjectsInactive inactive)
        {
            VehicleController[] all = Object.FindObjectsByType<VehicleController>(inactive);
            foreach (VehicleController vehicle in all)
            {
                if (!vehicle.IsRival)
                {
                    return vehicle;
                }
            }

            return null;
        }
    }
}
