namespace Horizon.Net
{
    /// <summary>What the host has chosen. Every guest shows it, and only the host may change it.</summary>
    public struct RaceSetup
    {
        /// <summary>Index into the list of shared courses. The builds match, so the lists do.</summary>
        public byte Course;
        public byte Laps;
        public byte Class;
        public byte Weather;
        public byte Traffic;

        /// <summary>In quarters of an hour.</summary>
        public byte Quarter;
    }

    public enum RaceStage : byte
    {
        /// <summary>Nothing is running. The setup may still be changing.</summary>
        Open = 0,

        /// <summary>The field is fixed; everybody is on the grid or on the road.</summary>
        Called = 1,

        /// <summary>Everybody is home, or has been waited for long enough.</summary>
        Over = 2,
    }

    public enum RacerState : byte
    {
        Absent = 0,
        Called = 1,
        Driving = 2,
        Home = 3,
        Gone = 4,
    }

    public struct RacerRow
    {
        public byte PeerId;
        public RacerState State;

        /// <summary>Metres since the line, all laps together.</summary>
        public float Metres;
        public float Speed;

        /// <summary>Milliseconds from green to the flag. Nought until then.</summary>
        public uint Time;

        /// <summary>By this device's own clock.</summary>
        public double HeardAt;
    }

    /// <summary>
    /// One race shared by a room, on the host and on a guest alike.
    ///
    /// <para>It is a picture that is sent again and again, like the rest of the room: the host says which race
    /// this is, how long until green and how far everybody has got, five times a second. A guest says how far it
    /// has got itself, and says it until the next race. So a lost packet is a fifth of a second and never a lost
    /// start or a lost finish.</para>
    ///
    /// <para>Every device times its own car. The green light is agreed on by taking the earliest it has ever been
    /// told, because a packet can only arrive late and never early.</para>
    /// </summary>
    public sealed class RaceRoom
    {
        public const float Rate = 5f;

        /// <summary>From the host's button to green. Long enough to load a course under eight cars.</summary>
        public const double Notice = 8.0;

        /// <summary>How long the first one home waits for the last.</summary>
        public const double Patience = 90.0;

        public const int HeaderBytes = 3 + 6 + 4;
        public const int RowBytes = 1 + 1 + 4 + 2 + 4;
        public const int ClaimBytes = 1 + RowBytes - 1;

        private readonly RacerRow[] rows = new RacerRow[NetProtocol.MaxPeers];
        private readonly int[] order = new int[NetProtocol.MaxPeers];
        private double greenAt;
        private double firstHomeAt;
        private RacerRow own;

        public RaceSetup Setup;

        /// <summary>Which race this is, counted from one. Nought before the first.</summary>
        public byte Number { get; private set; }
        public RaceStage Stage { get; private set; }

        /// <summary>How many are in the race that was called last.</summary>
        public int Count { get; private set; }

        /// <summary>In the order of the grid, pole first.</summary>
        public RacerRow At(int slot) => rows[slot];

        public double SecondsToGreen(double now) => greenAt - now;

        public void Clear()
        {
            Number = 0;
            Stage = RaceStage.Open;
            Count = 0;
            own = default;
            greenAt = firstHomeAt = 0.0;
        }

        public int SlotOf(byte peerId)
        {
            for (int i = 0; i < Count; i++)
            {
                if (rows[i].PeerId == peerId)
                {
                    return i;
                }
            }

            return -1;
        }

        // --- The host -------------------------------------------------------------------------------------

        /// <summary>Fixes the field and starts the clock. <paramref name="peers"/> is the grid, pole first.</summary>
        public void Call(byte[] peers, int count, double now)
        {
            Number = Number == byte.MaxValue ? (byte)1 : (byte)(Number + 1);
            Stage = RaceStage.Called;
            Count = count;
            greenAt = now + Notice;
            firstHomeAt = 0.0;
            own = default;
            for (int i = 0; i < count; i++)
            {
                rows[i] = new RacerRow { PeerId = peers[i], State = RacerState.Called, HeardAt = now };
            }
        }

        /// <summary>A driver has left the room.</summary>
        public void Drop(byte peerId)
        {
            int slot = SlotOf(peerId);
            if (slot >= 0 && rows[slot].State != RacerState.Home && Stage == RaceStage.Called)
            {
                rows[slot].State = RacerState.Gone;
            }
        }

        /// <summary>Called once a frame on the host: is it over?</summary>
        public void Judge(double now)
        {
            if (Stage != RaceStage.Called)
            {
                return;
            }

            bool anybody = false;
            for (int i = 0; i < Count; i++)
            {
                RacerState state = rows[i].State;
                anybody |= state == RacerState.Called || state == RacerState.Driving;
                if (state == RacerState.Home && firstHomeAt <= 0.0)
                {
                    firstHomeAt = now;
                }
            }

            if (!anybody || (firstHomeAt > 0.0 && now - firstHomeAt > Patience))
            {
                Stage = RaceStage.Over;
            }
        }

        /// <summary>The host has seen enough.</summary>
        public void End()
        {
            if (Stage == RaceStage.Called)
            {
                Stage = RaceStage.Over;
            }
        }

        public void Write(ref NetWriter writer, double now)
        {
            writer.Byte(Number);
            writer.Byte((byte)Stage);
            writer.Byte((byte)Count);
            writer.Byte(Setup.Course);
            writer.Byte(Setup.Laps);
            writer.Byte(Setup.Class);
            writer.Byte(Setup.Weather);
            writer.Byte(Setup.Traffic);
            writer.Byte(Setup.Quarter);
            double left = (greenAt - now) * 1000.0;
            writer.UInt32(unchecked((uint)(int)System.Math.Max(-1e9, System.Math.Min(1e9, left))));
            for (int i = 0; i < Count; i++)
            {
                writer.Byte(rows[i].PeerId);
                WriteRow(ref writer, rows[i]);
            }
        }

        /// <summary>What one guest says about itself.</summary>
        public void ReadClaim(byte peerId, ref NetReader reader, double now)
        {
            if (!reader.Has(ClaimBytes) || reader.Byte() != Number)
            {
                return;
            }

            int slot = SlotOf(peerId);
            if (slot < 0 || Stage != RaceStage.Called)
            {
                return;
            }

            RacerRow row = ReadRow(ref reader, now);

            // Home is home: a packet from before the flag can still arrive after it.
            if (rows[slot].State == RacerState.Home || row.State < RacerState.Called)
            {
                return;
            }

            row.PeerId = peerId;
            rows[slot] = row;
        }

        // --- A guest --------------------------------------------------------------------------------------

        public void Read(ref NetReader reader, double now)
        {
            if (!reader.Has(HeaderBytes))
            {
                return;
            }

            byte number = reader.Byte();
            var stage = (RaceStage)reader.Byte();
            int count = reader.Byte();
            if (count > NetProtocol.MaxPeers || !reader.Has(HeaderBytes - 3 + count * RowBytes))
            {
                return;
            }

            // Out of order: the race before this one, or this one before it was over.
            if (Number != 0 && number != Number && (byte)(Number - number) < 128)
            {
                return;
            }

            bool fresh = number != Number;
            if (!fresh && stage < Stage)
            {
                return;
            }

            Setup.Course = reader.Byte();
            Setup.Laps = reader.Byte();
            Setup.Class = reader.Byte();
            Setup.Weather = reader.Byte();
            Setup.Traffic = reader.Byte();
            Setup.Quarter = reader.Byte();
            double green = now + unchecked((int)reader.UInt32()) / 1000.0;
            greenAt = fresh ? green : System.Math.Min(greenAt, green);
            Number = number;
            Stage = stage;
            Count = count;
            if (fresh)
            {
                own = default;
            }

            for (int i = 0; i < count; i++)
            {
                byte peer = reader.Byte();
                RacerRow row = ReadRow(ref reader, now);
                row.PeerId = peer;
                if (fresh || rows[i].State != RacerState.Home || row.State == RacerState.Home)
                {
                    rows[i] = row;
                }
            }
        }

        /// <summary>Whether this device has anything to say about the race that is on.</summary>
        public bool HasClaim => Number != 0 && own.State != RacerState.Absent;

        public void WriteClaim(ref NetWriter writer)
        {
            writer.Byte(Number);
            WriteRow(ref writer, own);
        }

        // --- Both ----------------------------------------------------------------------------------------

        /// <summary>How far this device's own car has got.</summary>
        public void Tell(byte ownPeerId, RacerState state, float metres, float speed, uint time, double now)
        {
            if (own.State == RacerState.Home)
            {
                return;
            }

            own = new RacerRow
            {
                PeerId = ownPeerId, State = state, Metres = metres, Speed = speed, Time = time, HeardAt = now,
            };

            int slot = SlotOf(ownPeerId);
            if (slot >= 0 && Stage == RaceStage.Called)
            {
                rows[slot] = own;
            }
        }

        /// <summary>The slot of whoever is in this place, counted from nought.</summary>
        public int Placed(int place)
        {
            for (int i = 0; i < Count; i++)
            {
                int at = i - 1;
                while (at >= 0 && Ahead(rows[i], rows[order[at]]))
                {
                    order[at + 1] = order[at];
                    at--;
                }

                order[at + 1] = i;
            }

            return order[place];
        }

        private static bool Ahead(in RacerRow a, in RacerRow b)
        {
            bool aHome = a.State == RacerState.Home;
            bool bHome = b.State == RacerState.Home;
            if (aHome && bHome)
            {
                return a.Time < b.Time;
            }

            if (aHome != bHome)
            {
                return aHome;
            }

            bool aGone = a.State == RacerState.Gone;
            bool bGone = b.State == RacerState.Gone;
            return aGone != bGone ? bGone : a.Metres > b.Metres;
        }

        private static void WriteRow(ref NetWriter writer, in RacerRow row)
        {
            writer.Byte((byte)row.State);
            writer.Single(row.Metres);
            writer.UInt16((ushort)System.Math.Max(0f, System.Math.Min(6000f, row.Speed * 10f)));
            writer.UInt32(row.Time);
        }

        private static RacerRow ReadRow(ref NetReader reader, double now)
        {
            var row = new RacerRow
            {
                State = (RacerState)reader.Byte(), Metres = reader.Single(), Speed = reader.UInt16() * 0.1f,
                Time = reader.UInt32(), HeardAt = now,
            };

            if (row.State > RacerState.Gone || float.IsNaN(row.Metres) || float.IsInfinity(row.Metres))
            {
                row.State = RacerState.Gone;
                row.Metres = 0f;
            }

            return row;
        }
    }
}
