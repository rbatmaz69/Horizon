using System.Collections.Generic;
using Horizon.Net;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Eight devices race through a bad network, two hundred times over: packets are lost, late, doubled and out of
    /// order, every device has a clock of its own, one driver leaves and one is cut off for four seconds. In the end
    /// all of them have to tell the same story.
    /// </summary>
    public static class RaceRoomCheck
    {
        private const int Peers = 8;
        private const float Course = 3000f;
        private const int Leaver = 5;
        private const int CutOff = 6;

        private struct Packet
        {
            public double Due;
            public byte[] Data;
            public int Length;
            public int From;
            public int To;
        }

        [MenuItem("Tools/Horizon/Validate Shared Races", priority = 62)]
        public static void Validate()
        {
            var faults = new List<string>();
            double worstGreen = 0.0;
            float worstLag = 0f;
            int runs = 0, sent = 0, lost = 0, biggest = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                Run(seed, seed % 4 == 0 ? 0.4f : 0.2f, faults, ref worstGreen, ref worstLag, ref sent, ref lost, ref biggest);
                runs++;
            }

            string found = faults.Count > 0 ? "\n  " + string.Join("\n  ", faults.GetRange(0, Mathf.Min(12, faults.Count))) : string.Empty;
            string text = $"[Horizon] Shared races: {runs} pairs of races with {Peers} devices, {lost} of {sent} packets lost. "
                          + $"Green was agreed on to {worstGreen * 1000.0:0} ms, somebody's distance was at worst {worstLag:0} m "
                          + $"behind, the largest packet is {biggest} bytes, {faults.Count} faults.{found}";
            if (faults.Count > 0)
            {
                Debug.LogError(text);
            }
            else
            {
                Debug.Log(text);
            }
        }

        private static void Run(
            int seed, float loss, List<string> faults, ref double worstGreen, ref float worstLag, ref int sent, ref int lost,
            ref int biggest)
        {
            var dice = new System.Random(seed);
            var rooms = new RaceRoom[Peers];
            var offsets = new double[Peers];
            var speeds = new float[Peers];
            var metres = new float[Peers];
            var home = new uint[Peers];
            var seen = new byte[Peers];
            var heard = new double[Peers];
            for (int i = 0; i < Peers; i++)
            {
                rooms[i] = new RaceRoom();
                offsets[i] = dice.NextDouble() * 5000.0;
            }

            rooms[0].Setup = new RaceSetup { Course = (byte)(seed % 26), Laps = 3, Class = 2, Weather = 3, Traffic = 1, Quarter = 88 };
            var air = new List<Packet>();
            var grid = new byte[Peers];
            void Fail(string what) => faults.Add($"seed {seed}: {what}");

            void Post(int from, int to, double now, byte[] data, int length, ref int all, ref int gone)
            {
                all++;
                if (dice.NextDouble() < loss)
                {
                    gone++;
                    return;
                }

                int copies = dice.NextDouble() < 0.03 ? 2 : 1;
                for (int i = 0; i < copies; i++)
                {
                    // Mostly quick, now and then a tenth of a second.
                    double late = 0.003 + 0.02 * dice.NextDouble() + (dice.NextDouble() < 0.1 ? 0.12 * dice.NextDouble() : 0.0);
                    var copy = new byte[length];
                    System.Array.Copy(data, copy, length);
                    air.Add(new Packet { Due = now + late, Data = copy, Length = length, From = from, To = to });
                }
            }

            double time = 0.0;
            var buffer = new byte[NetProtocol.MaxDatagramBytes];
            for (int race = 1; race <= 2; race++)
            {
                for (byte i = 0; i < Peers; i++)
                {
                    grid[i] = (byte)((i + seed + race) % Peers);
                    metres[i] = 0f;
                    home[i] = 0u;
                    speeds[i] = 42f + 14f * (float)dice.NextDouble();
                }

                double called = time;
                bool withLeaver = race == 1;
                int racers = withLeaver ? Peers : Peers - 1;
                if (!withLeaver)
                {
                    int at = 0;
                    for (int i = 0; i < Peers; i++)
                    {
                        if (grid[i] != Leaver)
                        {
                            grid[at++] = grid[i];
                        }
                    }
                }

                rooms[0].Call(grid, racers, time + offsets[0]);
                double green = called + RaceRoom.Notice;
                bool left = false, dropped = false;
                double nextSend = time;
                while (time < called + 200.0)
                {
                    time += 1.0 / 60.0;
                    for (int i = air.Count - 1; i >= 0; i--)
                    {
                        if (air[i].Due > time)
                        {
                            continue;
                        }

                        Packet packet = air[i];
                        air.RemoveAt(i);
                        if (!NetWire.BeginRead(packet.Data, packet.Length, out NetMessage kind, out byte version, out byte _,
                                out byte _, out ushort _, out NetReader reader) || version != NetProtocol.Version)
                        {
                            Fail("a packet could not be read");
                            continue;
                        }

                        double clock = time + offsets[packet.To];
                        if (kind == NetMessage.Race && packet.To != 0)
                        {
                            rooms[packet.To].Read(ref reader, clock);
                        }
                        else if (kind == NetMessage.RaceClaim && packet.To == 0)
                        {
                            heard[packet.From] = time;
                            rooms[0].ReadClaim((byte)packet.From, ref reader, clock);
                        }
                    }

                    double since = time - green;
                    if (withLeaver && !left && since > 20.0)
                    {
                        left = true;
                        rooms[0].Drop(Leaver);
                    }

                    bool cut = withLeaver && since > 10.0 && since < 14.0;
                    if (cut && !dropped && time - heard[CutOff] > NetProtocol.PeerTimeout)
                    {
                        dropped = true;
                        rooms[0].Drop(CutOff);
                    }

                    for (int i = 0; i < Peers; i++)
                    {
                        if (i == Leaver && (left || !withLeaver))
                        {
                            continue;
                        }

                        RaceRoom room = rooms[i];
                        double clock = time + offsets[i];
                        if (room.Number != race || room.SlotOf((byte)i) < 0)
                        {
                            continue;
                        }

                        seen[i] = (byte)race;
                        double own = -room.SecondsToGreen(clock);
                        if (own < 0.0)
                        {
                            room.Tell((byte)i, RacerState.Called, 0f, 0f, 0u, clock);
                            continue;
                        }

                        if (metres[i] < Course)
                        {
                            metres[i] = Mathf.Min(Course, (float)own * speeds[i]);
                            if (metres[i] >= Course)
                            {
                                home[i] = (uint)(1000f * Course / speeds[i]);
                            }
                        }

                        room.Tell((byte)i, home[i] > 0u ? RacerState.Home : RacerState.Driving, metres[i], speeds[i], home[i], clock);
                    }

                    rooms[0].Judge(time + offsets[0]);
                    if (time < nextSend)
                    {
                        continue;
                    }

                    nextSend = time + 1.0 / RaceRoom.Rate;
                    NetWriter writer = NetWire.BeginDatagram(buffer, NetMessage.Race, 0, (byte)rooms[0].Count, 0);
                    rooms[0].Write(ref writer, time + offsets[0]);
                    biggest = Mathf.Max(biggest, writer.Offset);
                    for (int i = 1; i < Peers; i++)
                    {
                        if (!(cut && i == CutOff))
                        {
                            Post(0, i, time, buffer, writer.Offset, ref sent, ref lost);
                        }
                    }

                    for (int i = 1; i < Peers; i++)
                    {
                        if (!rooms[i].HasClaim || (cut && i == CutOff) || (i == Leaver && (left || !withLeaver)))
                        {
                            continue;
                        }

                        NetWriter claim = NetWire.BeginDatagram(buffer, NetMessage.RaceClaim, (byte)i, 1, 0);
                        rooms[i].WriteClaim(ref claim);
                        Post(i, 0, time, buffer, claim.Offset, ref sent, ref lost);
                    }

                    if (since > 25.0 && since < 40.0)
                    {
                        for (int i = 1; i < Peers; i++)
                        {
                            int slot = rooms[i].SlotOf(0);
                            if (slot >= 0 && i != Leaver)
                            {
                                RacerRow row = rooms[i].At(slot);
                                float guess = row.Metres + row.Speed * Mathf.Min(0.6f, (float)(time + offsets[i] - row.HeardAt));
                                worstLag = Mathf.Max(worstLag, metres[0] - guess);
                            }
                        }
                    }

                    bool all = rooms[0].Stage == RaceStage.Over;
                    for (int i = 1; i < Peers; i++)
                    {
                        all &= i == Leaver || rooms[i].Stage == RaceStage.Over;
                    }

                    if (all)
                    {
                        break;
                    }
                }

                for (int i = 0; i < Peers; i++)
                {
                    if (i == Leaver)
                    {
                        continue;
                    }

                    if (seen[i] != race)
                    {
                        Fail($"device {i} never started race {race}");
                    }

                    RaceRoom room = rooms[i];
                    worstGreen = System.Math.Max(worstGreen, System.Math.Abs(room.SecondsToGreen(time + offsets[i]) - (green - time)));
                    if (room.Stage != RaceStage.Over)
                    {
                        Fail($"race {race} never ended on device {i}");
                        continue;
                    }

                    if (room.Setup.Course != rooms[0].Setup.Course || room.Setup.Quarter != 88 || room.Setup.Laps != 3)
                    {
                        Fail($"device {i} raced on another course");
                    }

                    for (int place = 0; place < racers; place++)
                    {
                        RacerRow mine = room.At(room.Placed(place));
                        RacerRow host = rooms[0].At(rooms[0].Placed(place));
                        if (mine.PeerId != host.PeerId || mine.Time != host.Time || mine.State != host.State)
                        {
                            Fail($"race {race}: device {i} has {mine.PeerId} ({mine.State}, {mine.Time}) in place {place + 1}, "
                                 + $"the host {host.PeerId} ({host.State}, {host.Time})");
                        }

                        if (host.State == RacerState.Home && host.Time != home[host.PeerId])
                        {
                            Fail($"race {race}: {host.PeerId} was timed {home[host.PeerId]} and listed with {host.Time}");
                        }

                        if (host.State != RacerState.Home && !(withLeaver && host.PeerId == Leaver))
                        {
                            Fail($"race {race}: {host.PeerId} drove to the flag and is listed as {host.State}");
                        }
                    }
                }

                time += 5.0;
            }
        }
    }
}
