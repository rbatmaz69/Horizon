using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>Something else on the road that a rival has to go round: the traffic, the player, another rival.</summary>
    public struct RoadObstacle
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float HalfLength;
        public float HalfWidth;

        /// <summary>The racer it is, or -1 for the traffic.</summary>
        public int Racer;
    }

    /// <summary>What is on the road near the race, filled once a step by whoever runs it.</summary>
    public sealed class RoadPicture
    {
        public readonly RoadObstacle[] Items = new RoadObstacle[48];

        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Add(in RoadObstacle item)
        {
            if (Count < Items.Length)
            {
                Items[Count++] = item;
            }
        }
    }
}
