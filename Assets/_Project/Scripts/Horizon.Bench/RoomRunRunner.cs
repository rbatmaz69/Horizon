using System.Collections;
using Horizon.Career;
using Horizon.Game;
using Horizon.Net;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Races in a full room, once as its host and once as a guest, over a network that loses one packet in seven.
    /// It runs in real time: what is being tested is a clock that eight devices share.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class RoomRunRunner : MonoBehaviour
    {
        private RaceDirector race;
        private RivalDriver driver;
        private SpeedProfile profile;
        private RaceSession driving;
        private readonly RoadPicture road = new RoadPicture();
        private int wrong;

        private void Start() => StartCoroutine(Run());

        private void Check(string what, bool good)
        {
            Debug.Log($"[Room] {(good ? "ok  " : "WRONG")} {what}");
            wrong += good ? 0 : 1;
        }

        private static T Get<T>() where T : Object => FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private IEnumerator Run()
        {
            AudioListener.volume = 0f;
            ExceptionWatch.Begin();
            Application.targetFrameRate = 60;
            var state = new CareerState();
            CareerBook.Use(state);
            yield return Until(() => Get<StartScreen>() != null && Get<StartScreen>().WorldReady, 60f);
            race = RaceDirector.Current;
            var panels = Get<MenuPanels>();
            var starter = Get<StarterScreen>();
            panels.Show(MenuPage.CarChoice);
            yield return null;
            starter.Pick(1);
            starter.Take();
            yield return null;
            NetSession session = NetSession.Current;
            var together = Get<MultiplayerScreen>();
            var pool = Get<RemoteCarPool>();
            Check("there is a session, a race director and a pool", session != null && race != null && pool != null);

            // --- As the host ---
            RoomSimulator sim = null;
            NetSession.TransportForTests = host => sim = new RoomSimulator(host, 0.15f);
            panels.Show(MenuPage.Multiplayer);
            together.HostGame();
            yield return Until(() => session.PeerCount == 8 && session.PeerAt(7).Name == RoomSimulator.Names[6], 12f);
            Check($"{session.PeerCount} in the room", session.PeerCount == 8);
            Check("the room page is up", panels.Current == (int)MenuPage.Room);
            Check("an event of the career cannot be started from a room", !race.Begin(EventCatalog.Find("c1.first")));
            while (SharedCourses.All[session.Race.Setup.Course].Route != "city_core")
            {
                together.More(0);
            }

            together.Less(1);
            Check($"the host turned the setup to {SharedCourses.All[session.Race.Setup.Course].Name}, {session.Race.Setup.Laps} lap",
                session.Race.Setup.Laps == 1);
            together.StartRace();
            yield return Until(() => RaceDirector.IsRacing, 1f);
            Check("everybody is on the grid", RaceDirector.IsRacing && race.Shared && race.Session.Racers == 8);
            yield return Until(() => race.Session.Phase == RacePhase.Running, 12f);
            Check($"green at {race.Session.Now:0.00} s by the room's clock", race.Session.Phase == RacePhase.Running && race.Session.Now < 0.2f);
            yield return new WaitForSecondsRealtime(3f);
            int dressed = 0;
            for (int i = 0; i < pool.SlotCount; i++)
            {
                RemoteCar car = pool.At(i);
                dressed += car.InUse && car.GetComponent<VehicleBodySet>().ActiveRoot.transform.Find(CarDresser.PartsName) != null ? 1 : 0;
            }

            Check($"{pool.InUseCount} cars on the road, {dressed} of them with parts of their own", pool.InUseCount == 7 && dressed >= 4);
            Get<PauseMenu>().Toggle();
            yield return new WaitForSecondsRealtime(0.5f);
            Check("a menu does not stop the race", Time.timeScale > 0f && panels.Current == (int)MenuPage.RacePaused);
            race.Restart();
            Check("nobody can start it over alone", race.Shared && race.Session.Now > 2f);
            Get<PauseMenu>().Resume();
            yield return new WaitForSecondsRealtime(4f);
            sim.SayBye(2);
            // One goodbye in seven is lost here, and then it is the silence that says so.
            yield return Until(() => !session.PeerAt(3).InUse, 9f);
            Check("whoever leaves is out of the race and out of the room",
                session.Race.At(session.Race.SlotOf(3)).State == RacerState.Gone && !session.PeerAt(3).InUse);
            yield return Finish(session, "as the host");
            Check("the sky and the hour were given back", PlayerChoices.WeatherForNow == null);
            yield return Until(() => session.Race.Stage == RaceStage.Over, 60f);
            Check("the race is over for all", session.Race.Stage == RaceStage.Over);
            yield return new WaitForSecondsRealtime(1.5f);
            Same(session.Race, sim.RoomOf(0));

            // --- A second one from the same room, left half way ---
            together.StartRace();
            yield return Until(() => RaceDirector.IsRacing && race.Session.Phase == RacePhase.Running, 12f);
            Check("a second race starts from the same room", RaceDirector.IsRacing && race.Session.Racers == 7);
            race.Abandon();
            yield return null;
            Check("the host can leave a race and the race goes on",
                !RaceDirector.IsRacing && session.Race.Stage == RaceStage.Called
                && session.Race.At(session.Race.SlotOf(0)).State == RacerState.Gone);
            together.StartRace();
            Check("and can call it off", session.Race.Stage == RaceStage.Over);
            session.Leave();
            yield return null;
            Check("nothing is left of the room", !session.InRoom && pool.InUseCount == 0 && session.Race.Number == 0);

            // --- As a guest ---
            panels.Show(MenuPage.Multiplayer);
            NetSession.TransportForTests = host => sim = new RoomSimulator(host, 0.15f);
            session.JoinGame("simulated");
            yield return Until(() => session.Admitted, 8f);
            Check($"admitted as {session.LocalPeerId}", session.LocalPeerId == 7);
            byte course = (byte)System.Array.FindIndex(SharedCourses.All, c => c.Route == "city_core");
            sim.CallRace(new RaceSetup { Course = course, Laps = 1, Class = 0, Quarter = 90, Weather = 3 });
            yield return Until(() => RaceDirector.IsRacing, 4f);
            Check("the host called and the guest is on the grid", RaceDirector.IsRacing && race.Shared);
            yield return Until(() => race.Session.Phase == RacePhase.Running, 12f);
            double off = System.Math.Abs(session.Race.SecondsToGreen(NetSession.Clock) - sim.HostRoom.SecondsToGreen(NetSession.Clock));
            Check($"green {off * 1000.0:0} ms after the host's", off < 0.06);
            yield return Finish(session, "as a guest");
            yield return Until(() => session.Race.Stage == RaceStage.Over, 60f);
            yield return new WaitForSecondsRealtime(1.5f);
            Same(session.Race, sim.HostRoom);

            // --- And the host goes ---
            sim.CallRace(new RaceSetup { Course = course, Laps = 1, Class = 0, Quarter = 90, Weather = 3 });
            yield return Until(() => RaceDirector.IsRacing && race.Session.Phase == RacePhase.Running, 14f);
            Check("a third race runs", RaceDirector.IsRacing);
            sim.Silence(0);
            yield return Until(() => !session.InRoom, 9f);
            yield return null;
            Check($"a host that goes quiet ends the room ({session.RejectedBecause}) and the race",
                !session.InRoom && session.RejectedBecause == NetReject.Lost && !RaceDirector.IsRacing && Time.timeScale > 0f
                && PlayerChoices.WeatherForNow == null && !PlayerVehicle.Current.HeldOnLine);
            Check("and the career can be raced again", race.Begin(EventCatalog.Find("c1.first")));

            wrong += ExceptionWatch.End();
            Debug.Log($"[Room] finished, {wrong} wrong");
            EditorApplication.Exit(wrong == 0 ? 0 : 3);
        }

        private IEnumerator Finish(NetSession session, string role)
        {
            RaceSession mine = race.Session;
            float stuck = 0f;
            float end = Time.realtimeSinceStartup + 240f;
            int best = 9, worst = 0;
            while (RaceDirector.IsRacing && Time.realtimeSinceStartup < end)
            {
                stuck = mine.Now > 5f && Mathf.Abs(PlayerVehicle.Current.ForwardSpeed) < 1.5f ? stuck + Time.deltaTime : 0f;
                if (stuck > 3f && race.CanReset)
                {
                    race.ResetCar();
                    stuck = 0f;
                }

                best = Mathf.Min(best, mine.PlaceOf(0));
                worst = Mathf.Max(worst, mine.PlaceOf(0));
                yield return null;
            }

            int slot = session.Race.SlotOf(session.LocalPeerId);
            RacerRow row = session.Race.At(slot);
            Check($"{role}: home in {mine.Of(0).Time:0.00} s, listed with {row.Time} ms, between place {best} and {worst} on the way",
                !RaceDirector.IsRacing && row.State == RacerState.Home && Mathf.Abs(row.Time * 0.001f - mine.Of(0).Time) < 0.002f
                && Get<MenuPanels>().Current == (int)MenuPage.Room);
        }

        private void Same(RaceRoom one, RaceRoom other)
        {
            string table = string.Empty;
            bool same = one.Count == other.Count;
            for (int place = 0; same && place < one.Count; place++)
            {
                RacerRow a = one.At(one.Placed(place));
                RacerRow b = other.At(other.Placed(place));
                same &= a.PeerId == b.PeerId && a.Time == b.Time && a.State == b.State;
                table += $"  {place + 1}. {a.PeerId} {(a.State == RacerState.Home ? (a.Time * 0.001f).ToString("0.0") : a.State.ToString())}";
            }

            Check("both ends have the same result:" + table, same);
        }

        private void FixedUpdate()
        {
            VehicleController car = PlayerVehicle.Current;
            if (race == null || race.Session == null || car == null || race.Session.Phase == RacePhase.Over)
            {
                driver = null;
                return;
            }

            if (driver == null || driving != race.Session)
            {
                driving = race.Session;
                driver = new RivalDriver(new RivalStyle { Pace = 0.95f, Nerve = 0.7f, Bottle = 0.6f }, 0);
                profile = new SpeedProfile(race.Route, car.Config, 0.9f, race.Event.Weather == (int)WeatherPreset.Rain ? 0.82f : 1f);
                car.SetInput(driver);
            }

            road.Clear();
            if (race.Session.Phase != RacePhase.Running)
            {
                driver.Rest(false);
                return;
            }

            float at = race.Route.Project(car.transform.position, race.Session.Of(0).At, 60f, out float across);
            driver.Think(Time.fixedDeltaTime, race.Route, profile, car, car.GetComponent<Rigidbody>(), car.GetComponent<NitroSystem>(), at, across, road);
        }
    }
}
