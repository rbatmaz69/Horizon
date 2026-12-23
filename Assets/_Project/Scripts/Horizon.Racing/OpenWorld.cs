using System;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>A camera, a drift zone, a timed stretch or a ramp, as the build found it on the road.</summary>
    [Serializable]
    public struct WorldSpot
    {
        /// <summary>A <c>SpotCatalog</c> id.</summary>
        public string Id;

        /// <summary>The stretch of road it is on. Without one it is a ramp.</summary>
        public RaceRoute Way;
        public float Gold;
        public float Silver;
        public float Bronze;
        public Vector3 Middle;
        public float Reach;

        /// <summary>Which way a ramp points; its lip is at <see cref="Middle"/>.</summary>
        public Vector3 Forward;
    }

    /// <summary>Where people with cars like that stand about, and where four of the cars stand.</summary>
    [Serializable]
    public struct MeetingPoint
    {
        public string Name;
        public int Chapter;
        public Vector3 Middle;
        public Vector3 Forward;
        public Vector3[] Stands;
        public Vector3[] Facing;
    }

    /// <summary>Everything a free drive can come across.</summary>
    public sealed class OpenWorld : MonoBehaviour
    {
        [SerializeField] private WorldSpot[] spots = new WorldSpot[0];
        [SerializeField] private MeetingPoint[] meetings = new MeetingPoint[0];

        public int SpotCount => spots.Length;
        public ref WorldSpot Spot(int index) => ref spots[index];
        public int MeetingCount => meetings.Length;
        public ref MeetingPoint Meeting(int index) => ref meetings[index];

        public void SetParts(WorldSpot[] newSpots, MeetingPoint[] newMeetings)
        {
            spots = newSpots;
            meetings = newMeetings;
        }
    }
}
