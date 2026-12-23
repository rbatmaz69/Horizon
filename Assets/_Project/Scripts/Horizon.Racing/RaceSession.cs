using System;
using Horizon.Career;
using UnityEngine;

namespace Horizon.Racing
{
    public enum RacePhase
    {
        Grid = 0,
        Lights = 1,
        Running = 2,
        Over = 3,
    }

    public enum RaceDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    /// <summary>
    /// The rules of one race: the lights, the laps, who is where, who is out and when it is over. It moves
    /// nobody and draws nothing. Racer nought is the player, if there is one.
    /// </summary>
    public sealed class RaceSession
    {
        /// <summary>A mountain duel is over early when one of the two has gone.</summary>
        public const float DuelLead = 180f;

        /// <summary>What one close pass is worth on a motorway run, seconds.</summary>
        public const float PassWorth = 0.8f;

        private readonly RaceTracker[] trackers;
        private readonly int[] order;
        private readonly int[] place;
        private readonly float[] speeds;
        private float lights;
        private float lightsFor;

        public RaceRoute Route { get; }
        public RaceMode Mode { get; }
        public int Laps { get; }
        public int Racers => trackers.Length;
        public RacePhase Phase { get; private set; }

        /// <summary>Seconds since the green light.</summary>
        public float Now { get; private set; }

        /// <summary>3, 2, 1 while the lights count, and nought once they are green.</summary>
        public int Count => Phase == RacePhase.Lights && lightsFor - lights < 3.5f ? Mathf.Clamp(Mathf.CeilToInt(lightsFor - lights), 1, 3) : 0;

        public DriftScore Drift { get; } = new DriftScore();
        public int ClosePasses { get; private set; }

        /// <summary>The player moved before the light in a drag race.</summary>
        public bool FalseStart { get; private set; }

        /// <summary>Raised with the racer that is out.</summary>
        public event Action<int> KnockedOut;

        /// <summary>Raised when the player has completed a lap, with the lap's time.</summary>
        public event Action<float> PlayerLap;
        public event Action Green;
        public event Action Ended;

        public RaceSession(RaceRoute route, RaceMode mode, int laps, int racers)
        {
            Route = route;
            Mode = mode;
            Laps = mode == RaceMode.Knockout ? Mathf.Max(1, racers - 1) : route.Loop ? Mathf.Max(1, laps) : 1;
            trackers = new RaceTracker[racers];
            order = new int[racers];
            place = new int[racers];
            speeds = new float[racers];
            for (int i = 0; i < racers; i++)
            {
                trackers[i] = new RaceTracker(route, Laps);
                order[i] = i;
                place[i] = i + 1;
            }
        }

        public RaceTracker Of(int racer) => trackers[racer];

        /// <summary>1 is in front.</summary>
        public int PlaceOf(int racer) => place[racer];

        public int RacerAt(int position) => order[Mathf.Clamp(position - 1, 0, order.Length - 1)];

        public void PlaceOnGrid(int racer, float at, float across)
        {
            trackers[racer].Begin(at, across);
        }

        public void StartLights(float seconds)
        {
            Phase = RacePhase.Lights;
            lights = 0f;
            lightsFor = seconds;
            Now = 0f;
            ClosePasses = 0;
            FalseStart = false;
            Drift.Restart();
            Sort();
        }

        public void ClosePass()
        {
            if (Phase == RacePhase.Running)
            {
                ClosePasses++;
            }
        }

        /// <summary>The clock as the player sees it: a motorway run takes off what close passes earned.</summary>
        public float Clock => Mode == RaceMode.Highway ? Mathf.Max(0f, Now - ClosePasses * PassWorth) : Now;

        /// <summary>
        /// The same against a clock that is not this session's to run: seconds since green, below nought before it.
        /// </summary>
        public void TickTo(float sinceGreen)
        {
            if (Phase == RacePhase.Lights)
            {
                lights = lightsFor + sinceGreen;
                if (sinceGreen >= 0f)
                {
                    Phase = RacePhase.Running;
                    Green?.Invoke();
                }
            }
            else if (Phase == RacePhase.Running)
            {
                Now = Mathf.Max(Now, sinceGreen);
            }
        }

        /// <summary>What a car on another device says about itself.</summary>
        public void Hear(int racer, float total, float home, bool gone, float dt)
        {
            if (Phase == RacePhase.Running)
            {
                bool was = trackers[racer].Out;
                trackers[racer].Hear(total, home, gone, dt, Now, Laps);
                if (trackers[racer].Out && !was)
                {
                    KnockedOut?.Invoke(racer);
                }
            }
        }

        /// <summary>Over, whoever is still out there.</summary>
        public void Stop()
        {
            if (Phase != RacePhase.Over)
            {
                End();
            }
        }

        /// <summary>Counts the lights and the clock. Called first in a step.</summary>
        public void Tick(float dt)
        {
            if (Phase == RacePhase.Lights)
            {
                lights += dt;
                if (lights >= lightsFor)
                {
                    Phase = RacePhase.Running;
                    Green?.Invoke();
                }
            }
            else if (Phase == RacePhase.Running)
            {
                Now += dt;
            }
        }

        public void Follow(int racer, Vector3 position, float along, float dt)
        {
            speeds[racer] = along;
            if (Phase == RacePhase.Lights)
            {
                if (racer == 0 && Mode == RaceMode.Drag && along > 0.7f)
                {
                    FalseStart = true;
                }

                return;
            }

            if (Phase == RacePhase.Running && trackers[racer].Follow(position, along, dt, Now, Laps) && racer == 0)
            {
                PlayerLap?.Invoke(trackers[0].LastLap);
            }
        }

        public void Move(int racer, float at, float across, float along, float dt)
        {
            speeds[racer] = along;
            if (Phase == RacePhase.Running)
            {
                trackers[racer].Move(at, across, along, dt, Now, Laps);
            }
        }

        /// <summary>Sorts the field and asks whether anybody is out or it is all over. Called last in a step.</summary>
        public void Judge(bool hasPlayer)
        {
            if (Phase != RacePhase.Running)
            {
                return;
            }

            Sort();
            if (Mode == RaceMode.Knockout)
            {
                Eliminate();
            }

            bool over;
            if (hasPlayer)
            {
                over = trackers[0].Finished || trackers[0].Out;
                if (Mode == RaceMode.Knockout && !over)
                {
                    over = Left() <= 1;
                }

                if (Mode == RaceMode.Touge && Racers == 2 && !over && Now > 12f)
                {
                    over = Mathf.Abs(trackers[0].Total - trackers[1].Total) > DuelLead;
                }
            }
            else
            {
                over = true;
                for (int i = 0; i < trackers.Length; i++)
                {
                    over &= trackers[i].Finished || trackers[i].Out;
                }
            }

            if (over)
            {
                End();
            }
        }

        private void End()
        {
            Drift.Bank();
            for (int i = 0; i < trackers.Length; i++)
            {
                trackers[i].Expect(Now, speeds[i], Laps);
            }

            Phase = RacePhase.Over;
            Sort();
            Ended?.Invoke();
        }

        private int Left()
        {
            int left = 0;
            for (int i = 0; i < trackers.Length; i++)
            {
                left += trackers[i].Out ? 0 : 1;
            }

            return left;
        }

        /// <summary>Whoever is last when everybody else has crossed the line is out.</summary>
        private void Eliminate()
        {
            int left = Left();
            if (left <= 1)
            {
                return;
            }

            int round = Racers - left + 1;
            int across = 0;
            int last = -1;
            int latest = -1;
            for (int i = 0; i < trackers.Length; i++)
            {
                if (trackers[i].Out)
                {
                    continue;
                }

                if (trackers[i].LapsDone >= round)
                {
                    across++;
                    latest = latest < 0 || trackers[i].LapBegan > trackers[latest].LapBegan ? i : latest;
                }
                else
                {
                    last = i;
                }
            }

            // The last two in one step: then it is whoever was later over the line.
            last = across == left ? latest : last;
            if (across >= left - 1 && last >= 0)
            {
                trackers[last].KnockOut(Now);
                Sort();
                KnockedOut?.Invoke(last);
            }
        }

        private void Sort()
        {
            for (int i = 1; i < order.Length; i++)
            {
                int racer = order[i];
                int at = i - 1;
                while (at >= 0 && Ahead(racer, order[at]))
                {
                    order[at + 1] = order[at];
                    at--;
                }

                order[at + 1] = racer;
            }

            for (int i = 0; i < order.Length; i++)
            {
                place[order[i]] = i + 1;
            }
        }

        private bool Ahead(int a, int b)
        {
            RaceTracker x = trackers[a];
            RaceTracker y = trackers[b];
            if (x.Out != y.Out)
            {
                return y.Out;
            }

            if (x.Out)
            {
                return x.Time > y.Time;
            }

            // Settled by a lead rather than at the line: then the lead is what counts.
            if (x.Finished && y.Finished && x.Time != y.Time)
            {
                return x.Time < y.Time;
            }

            if (x.Finished != y.Finished)
            {
                return x.Finished;
            }

            return x.Total > y.Total;
        }

        /// <summary>Seconds from the racer in front to this one, or below nought while nobody can say.</summary>
        public float GapBehind(int front, int back)
        {
            float when = trackers[front].WhenAt(trackers[back].Total);
            return when < 0f ? -1f : Mathf.Max(0f, Now - when);
        }

        /// <summary>
        /// What a rival should drive like against the player just now. It closes a little when behind and waits a
        /// little when in front, never more than a twenty-fifth, and not at all when the player asked for hard.
        /// </summary>
        public float PushFor(int racer, RaceDifficulty difficulty)
        {
            float band = difficulty == RaceDifficulty.Hard ? 0f : difficulty == RaceDifficulty.Easy ? 0.04f : 0.03f;
            float ahead = trackers[racer].Total - trackers[0].Total;
            return 1f - band * Mathf.Clamp(ahead / 220f, -1f, 1f);
        }

        /// <summary>
        /// Turns an event's 0.66 to 0.92 into the share of the car's best a rival drives at: from 0.79, which
        /// somebody new to a touch screen can beat, to 0.99, which has to be driven for.
        /// </summary>
        public static float ShareOf(float pace, RaceDifficulty difficulty) =>
            Mathf.Clamp(0.79f + (pace - 0.66f) * 0.77f
                        + (difficulty == RaceDifficulty.Easy ? -0.055f : difficulty == RaceDifficulty.Hard ? 0.035f : 0f),
                0.70f, 1.01f);
    }
}
