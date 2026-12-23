using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>How far round one racer is. The player's and a rival's are the same.</summary>
    public sealed class RaceTracker
    {
        /// <summary>Metres between two noted times. What a gap in seconds is read from.</summary>
        private const float NoteEvery = 25f;

        /// <summary>Further off the tarmac than this and the way is not being driven any more.</summary>
        private const float OffCourse = 22f;

        private readonly RaceRoute route;
        private readonly float[] notes;
        private int noted;
        private float backwards;
        private float astray;

        public float At { get; private set; }
        public float Across { get; private set; }

        /// <summary>Metres since the line, all laps together. Below nought on the grid.</summary>
        public float Total { get; private set; }

        public float Furthest { get; private set; }
        public int LapsDone { get; private set; }
        public float LapBegan { get; private set; }
        public float LastLap { get; private set; }
        public float BestLap { get; private set; }

        public bool Finished { get; private set; }
        public bool Out { get; private set; }

        /// <summary>Seconds from the green light to the flag.</summary>
        public float Time { get; private set; }

        public bool WrongWay => backwards > 1.2f;

        /// <summary>It has left the course and gained nothing since. Only going back to it counts.</summary>
        public bool Astray => astray > 1.5f;

        public RaceTracker(RaceRoute route, int laps)
        {
            this.route = route;
            notes = new float[Mathf.CeilToInt(route.LapLength * laps / NoteEvery) + 2];
        }

        public void Begin(float at, float across)
        {
            At = route.Wrap(at);
            Across = across;
            Total = Furthest = route.Loop ? route.Delta(route.StartAt, At) : At - route.StartAt;
            LapsDone = 0;
            LapBegan = LastLap = BestLap = 0f;
            Finished = Out = false;
            Time = 0f;
            noted = 0;
            backwards = astray = 0f;
        }

        /// <summary>Takes the car's place. <paramref name="now"/> counts from the green light.</summary>
        /// <returns>True on the step a lap was completed.</returns>
        public bool Follow(Vector3 position, float along, float dt, float now, int laps)
        {
            float at = route.Project(position, At, 40f, out float across);
            float off = Mathf.Abs(across) - route.HalfAt(at);
            float up = Mathf.Abs(position.y - route.CentreAt(at).y);
            if (off > OffCourse || up > 14f)
            {
                astray += dt;
                Across = across;
                return false;
            }

            astray = 0f;
            return Move(at, across, along, dt, now, laps);
        }

        /// <summary>The same for a car whose place is known already.</summary>
        public bool Move(float at, float across, float along, float dt, float now, int laps) =>
            Move(at, across, along, dt, now, laps, Total + route.Delta(At, at));

        private bool Move(float at, float across, float along, float dt, float now, int laps, float total)
        {
            float before = Total;
            Total = total;
            At = at;
            Across = across;
            backwards = along < -2f ? backwards + dt : 0f;
            if (Total <= Furthest || Finished || Out)
            {
                return false;
            }

            float share(float mark) => Mathf.Clamp01((mark - before) / Mathf.Max(0.001f, Total - before));
            while (noted < notes.Length && Total >= noted * NoteEvery)
            {
                notes[noted] = now - dt * (1f - share(noted * NoteEvery));
                noted++;
            }

            Furthest = Total;
            float lap = route.LapLength;
            if (Total < (LapsDone + 1) * lap)
            {
                return false;
            }

            float crossed = now - dt * (1f - share((LapsDone + 1) * lap));
            LastLap = crossed - LapBegan;
            BestLap = BestLap <= 0f ? LastLap : Mathf.Min(BestLap, LastLap);
            LapBegan = crossed;
            LapsDone++;
            if (LapsDone >= laps)
            {
                Finished = true;
                Time = crossed;
            }

            return true;
        }

        /// <summary>
        /// For a car on another device, which times itself: how far it says it is, and when it came in, or nought.
        /// </summary>
        public void Hear(float total, float home, bool gone, float dt, float now, int laps)
        {
            if (Finished || Out)
            {
                return;
            }

            if (home > 0f)
            {
                Total = Furthest = laps * route.LapLength;
                LapsDone = laps;
                Time = home;
                Finished = true;
                return;
            }

            if (gone)
            {
                KnockOut(now);
                return;
            }

            // It is not home until it says so, however far a guess at its speed has carried it.
            total = Mathf.Min(total, laps * route.LapLength - 0.5f);
            Move(route.Wrap(route.StartAt + total), 0f, 0f, dt, now, laps, total);
        }

        public void KnockOut(float now)
        {
            Out = true;
            Time = now;
        }

        /// <summary>For a rival still driving when the player is done: when it would have come in.</summary>
        public void Expect(float now, float speed, int laps)
        {
            if (Finished || Out)
            {
                return;
            }

            float left = Mathf.Max(0f, laps * route.LapLength - Total);
            float average = now > 5f ? Mathf.Max(8f, Furthest / now) : 25f;
            Time = now + left / Mathf.Max(8f, 0.3f * speed + 0.7f * average);
            Finished = true;
        }

        /// <summary>When it was <paramref name="total"/> metres along, or below nought for not yet.</summary>
        public float WhenAt(float total)
        {
            float at = total / NoteEvery;
            int from = (int)at;
            if (total < 0f || from + 1 >= noted)
            {
                return -1f;
            }

            return Mathf.Lerp(notes[from], notes[from + 1], at - from);
        }
    }
}
