using System.Collections.Generic;
using Horizon.Game;
using Horizon.Net;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The rest of a full room, over a network that loses packets. To the game it is a socket; behind it seven
    /// drivers speak the real protocol and follow the real course, with one of them the host if the game is not.
    /// </summary>
    public sealed class RoomSimulator : INetTransport
    {
        private const int Drivers = 7;

        private sealed class Driver
        {
            public byte Peer;
            public readonly RaceRoom Room = new RaceRoom();
            public PeerInfo Info;
            public readonly byte[] Look = new byte[NetProtocol.LookBytes];
            public float Speed;
            public float Metres;
            public uint Home;
            public byte Race;
            public bool Quiet;
        }

        private struct Packet
        {
            public double Due;
            public byte[] Data;
            public int Channel;
        }

        private readonly bool gameIsHost;
        private readonly float loss;
        private readonly System.Random dice = new System.Random(4);
        private readonly Driver[] drivers = new Driver[Drivers];
        private readonly List<Packet> toGame = new List<Packet>();
        private readonly byte[] buffer = new byte[NetProtocol.MaxDatagramBytes];
        private float slow, fast, race;
        private uint gameToken;
        private PeerInfo gameInfo;
        private readonly byte[] gameLook = new byte[NetProtocol.LookBytes];
        private CarSnapshot gameCar;
        private bool gameSeen;

        public RoomSimulator(bool gameIsHost, float loss)
        {
            this.gameIsHost = gameIsHost;
            this.loss = loss;
            for (int i = 0; i < Drivers; i++)
            {
                var driver = new Driver { Peer = (byte)(gameIsHost ? i + 1 : i), Speed = 27f + 2.2f * i };
                driver.Info = new PeerInfo
                {
                    PeerId = driver.Peer, Token = 1000u + (uint)i, Body = (byte)(i * 2 % 18), Paint = (byte)i, InUse = true,
                    Name = Names[i], Index = (ushort)(380 + 60 * i),
                };
                NetLook.Pack(driver.Look, i, RivalLook.Of(77 + i, 0.8f, Names[i].ToUpperInvariant()));
                drivers[i] = driver;
            }
        }

        public static readonly string[] Names = { "Ada", "Berk", "Cem", "Dilan", "Ebru", "Finn", "Greta" };

        public NetRole Role { get; private set; }
        public NetStatus Status { get; private set; }
        public string LastError => string.Empty;
        public int ChannelCount => gameIsHost ? Drivers : 0;
        public bool GameAdmitted => gameToken != 0u;
        public RaceRoom HostRoom => drivers[0].Room;
        public RaceRoom RoomOf(int driver) => drivers[driver].Room;

        /// <summary>One driver stops talking, or the host does.</summary>
        public void Silence(int driver) => drivers[driver].Quiet = true;

        /// <summary>One driver says goodbye.</summary>
        public void SayBye(int driver)
        {
            NetWriter writer = NetWire.BeginDatagram(buffer, NetMessage.Bye, drivers[driver].Peer, 0, 0);
            Post(writer.Offset, driver, certain: true);
            drivers[driver].Quiet = true;
        }

        public void CallRace(in RaceSetup setup)
        {
            HostRoom.Setup = setup;
            HostRoom.Call(new byte[] { 3, 1, 7, 0, 2, 4, 5, 6 }, 8, NetSession.Clock);
        }

        public void StartHost()
        {
            Role = NetRole.Host;
            Status = NetStatus.Connected;
        }

        public void StartGuest(string address)
        {
            Role = NetRole.Guest;
            Status = NetStatus.Connected;
        }

        public void Stop()
        {
            Role = NetRole.Offline;
            Status = NetStatus.Idle;
        }

        public void Dispose() => Stop();

        public void Send(byte[] data, int length, int channel)
        {
            for (int i = 0; i < Drivers; i++)
            {
                if ((!gameIsHost && i > 0) || (channel >= 0 && channel != i) || dice.NextDouble() < loss
                    || !NetWire.BeginRead(data, length, out NetMessage kind, out byte _, out byte _, out byte _, out ushort _,
                        out NetReader reader))
                {
                    continue;
                }

                if (gameIsHost && kind == NetMessage.Race)
                {
                    drivers[i].Room.Read(ref reader, NetSession.Clock);
                }
                else if (!gameIsHost && kind == NetMessage.RaceClaim)
                {
                    HostRoom.ReadClaim(GamePeer, ref reader, NetSession.Clock);
                }
                else if (!gameIsHost && kind == NetMessage.Snapshots)
                {
                    gameSeen = NetWire.ReadSnapshot(ref reader, out gameCar);
                }
                else if (!gameIsHost && kind == NetMessage.Hello)
                {
                    gameToken = reader.UInt32();
                    gameInfo = new PeerInfo { PeerId = GamePeer, Token = gameToken, Body = reader.Byte(), Paint = reader.Byte(), Name = "Me" };
                    reader.Skip(NetProtocol.NameBytes + NetProtocol.BuildBytes);
                    gameInfo.Index = reader.UInt16();
                    reader.FixedStringBytes(gameLook, NetProtocol.LookBytes);
                }
            }
        }

        private const byte GamePeer = 7;

        public int Receive(byte[] into, out int channel)
        {
            for (int i = 0; i < toGame.Count; i++)
            {
                if (toGame[i].Due <= NetSession.Clock)
                {
                    byte[] data = toGame[i].Data;
                    channel = toGame[i].Channel;
                    toGame.RemoveAt(i);
                    System.Array.Copy(data, into, data.Length);
                    return data.Length;
                }
            }

            channel = 0;
            return 0;
        }

        private void Post(int length, int driver, bool certain = false)
        {
            if (drivers[driver].Quiet || (!certain && dice.NextDouble() < loss))
            {
                return;
            }

            var copy = new byte[length];
            System.Array.Copy(buffer, copy, length);
            toGame.Add(new Packet
            {
                Due = NetSession.Clock + 0.004 + 0.03 * dice.NextDouble(), Data = copy, Channel = gameIsHost ? driver : 0,
            });
        }

        public void Tick(float dt)
        {
            double now = NetSession.Clock;
            foreach (Driver driver in drivers)
            {
                Move(driver, now);
            }

            if (!gameIsHost)
            {
                HostRoom.Judge(now);
            }

            slow += dt;
            fast += dt;
            race += dt;
            if (fast >= 1f / NetProtocol.SendRate)
            {
                fast = 0f;
                SendCars();
            }

            if (race >= 1f / RaceRoom.Rate)
            {
                race = 0f;
                SendRace(now);
            }

            if (slow >= 1f)
            {
                slow = 0f;
                SendWho();
            }
        }

        private static RaceRoute RouteOf(RaceRoom room) =>
            RaceDirector.Current != null && room.Number != 0
                ? RaceDirector.Current.RouteOf(RaceDirector.SpecOf(room.Setup, null).Route) : null;

        private void Move(Driver driver, double now)
        {
            RaceRoom room = driver.Room;
            if (room.Number == 0 || room.SlotOf(driver.Peer) < 0)
            {
                return;
            }

            if (driver.Race != room.Number)
            {
                driver.Race = room.Number;
                driver.Metres = 0f;
                driver.Home = 0u;
            }

            RaceRoute route = RouteOf(room);
            float whole = route.LapLength * (route.Loop ? room.Setup.Laps : 1);
            var own = (float)-room.SecondsToGreen(now);
            if (own > 0f && driver.Home == 0u)
            {
                driver.Metres = own * driver.Speed;
                if (driver.Metres >= whole)
                {
                    driver.Metres = whole;
                    driver.Home = (uint)(1000f * whole / driver.Speed);
                }
            }

            room.Tell(driver.Peer, own <= 0f ? RacerState.Called : driver.Home > 0u ? RacerState.Home : RacerState.Driving,
                driver.Metres, own <= 0f ? 0f : driver.Speed, driver.Home, now);
        }

        private CarSnapshot CarOf(Driver driver)
        {
            RaceRoute route = RouteOf(driver.Room);
            var car = new CarSnapshot { PeerId = driver.Peer, Body = driver.Info.Body, Paint = driver.Info.Paint, Rotation = Quaternion.identity };
            VehicleController game = PlayerVehicle.Current;
            if (route == null)
            {
                // Lined up in front of whoever is looking.
                Transform at = game.transform;
                car.Position = at.position + at.forward * (9f + 7f * driver.Peer) + at.right * (driver.Peer % 2 == 0 ? 2f : -2f);
                car.Rotation = at.rotation;
                return car;
            }

            float along = route.Wrap(route.StartAt - 7f - 5f * driver.Room.SlotOf(driver.Peer) + driver.Metres);
            Vector3 forward = route.ForwardAt(along);
            car.Position = route.PointAt(along, driver.Peer % 2 == 0 ? 2f : -2f) + Vector3.up * 0.8f;
            car.Rotation = Quaternion.LookRotation(forward, Vector3.up);
            car.Velocity = forward * (driver.Metres > 0f && driver.Home == 0u ? driver.Speed : 0f);
            car.Flags = CarFlags.Headlights;
            return car;
        }

        private void SendCars()
        {
            if (PlayerVehicle.Current == null)
            {
                return;
            }

            if (gameIsHost)
            {
                for (int i = 0; i < Drivers; i++)
                {
                    NetWriter one = NetWire.BeginDatagram(buffer, NetMessage.Snapshots, drivers[i].Peer, 1, 0);
                    NetWire.WriteSnapshot(ref one, CarOf(drivers[i]));
                    Post(one.Offset, i);
                }

                return;
            }

            byte count = (byte)(Drivers + (gameSeen ? 1 : 0));
            NetWriter all = NetWire.BeginDatagram(buffer, NetMessage.Snapshots, 0, count, 0);
            for (int i = 0; i < Drivers; i++)
            {
                NetWire.WriteSnapshot(ref all, CarOf(drivers[i]));
            }

            if (gameSeen)
            {
                gameCar.PeerId = GamePeer;
                NetWire.WriteSnapshot(ref all, gameCar);
            }

            Post(all.Offset, 0);
        }

        private void SendRace(double now)
        {
            for (int i = 0; i < Drivers; i++)
            {
                if (!drivers[i].Room.HasClaim || (!gameIsHost && i == 0))
                {
                    continue;
                }

                NetWriter claim = NetWire.BeginDatagram(buffer, NetMessage.RaceClaim, drivers[i].Peer, 1, 0);
                drivers[i].Room.WriteClaim(ref claim);
                if (gameIsHost)
                {
                    Post(claim.Offset, i);
                }
                else if (!drivers[i].Quiet)
                {
                    var reader = new NetReader(buffer, NetProtocol.HeaderBytes, claim.Offset - NetProtocol.HeaderBytes);
                    HostRoom.ReadClaim(drivers[i].Peer, ref reader, now);
                }
            }

            if (gameIsHost)
            {
                return;
            }

            NetWriter writer = NetWire.BeginDatagram(buffer, NetMessage.Race, 0, (byte)HostRoom.Count, 0);
            HostRoom.Write(ref writer, now);
            for (int i = 1; i < Drivers; i++)
            {
                var reader = new NetReader(buffer, NetProtocol.HeaderBytes, writer.Offset - NetProtocol.HeaderBytes);
                drivers[i].Room.Read(ref reader, now);
            }

            Post(writer.Offset, 0);
        }

        private void SendWho()
        {
            if (gameIsHost)
            {
                for (int i = 0; i < Drivers; i++)
                {
                    NetWriter hello = NetWire.BeginDatagram(buffer, NetMessage.Hello, 0, 1, 0);
                    NetWire.WriteHello(ref hello, drivers[i].Info, drivers[i].Look, Application.version);
                    Post(hello.Offset, i);
                }

                return;
            }

            NetWriter writer = NetWire.BeginDatagram(
                buffer, NetMessage.Room, 0, (byte)(Drivers + (gameToken != 0u ? 1 : 0)), 0);
            writer.Single(21f);
            writer.Byte(0);
            writer.Byte(0);
            writer.Byte(0);
            writer.Byte(0);
            for (int i = 0; i < Drivers; i++)
            {
                NetWire.WritePeer(ref writer, drivers[i].Info, drivers[i].Look);
            }

            if (gameToken != 0u)
            {
                NetWire.WritePeer(ref writer, gameInfo, gameLook);
            }

            Post(writer.Offset, 0);
        }
    }
}
