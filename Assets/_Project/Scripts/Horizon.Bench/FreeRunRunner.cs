using System.Collections;
using System.IO;
using Horizon.Career;
using Horizon.Game;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Drives every challenge of the open world once in a car of its chapter, stands at every meeting point, and
    /// has it out with a rival, all with nothing but what the game itself does. Pictures go beside the project.
    /// </summary>
    [DefaultExecutionOrder(-16)]
    public sealed class FreeRunRunner : MonoBehaviour
    {
        private static readonly int[] Cars = { 7, 7, 13, 0, 0, 5 };
        private static readonly CarClass[] Tops = { CarClass.D, CarClass.D, CarClass.C, CarClass.B, CarClass.B, CarClass.A };

        private readonly RoadPicture road = new RoadPicture();
        private RivalDriver driver;
        private SpeedProfile profile;
        private RaceRoute route;
        private float at;
        private int wrong;
        private float told;

        private void Start() => StartCoroutine(Run());

        private static T Get<T>() where T : Object => FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private void Check(string what, bool good)
        {
            Debug.Log($"[Free] {(good ? "ok  " : "WRONG")} {what}");
            wrong += good ? 0 : 1;
        }

        private IEnumerator Run()
        {
            AudioListener.volume = 0f;
            ExceptionWatch.Begin();
            Time.maximumDeltaTime = 1f;
            CareerBook.Use(new CareerState());
            StartScreen start = null;
            float until = Time.realtimeSinceStartup + 60f;
            while ((start == null || !start.WorldReady) && Time.realtimeSinceStartup < until)
            {
                start = Get<StartScreen>();
                yield return null;
            }

            Get<MenuPanels>().Show(MenuPage.CarChoice);
            yield return null;
            Get<StarterScreen>().Pick(1);
            yield return null;
            Get<StarterScreen>().Take();
            yield return null;
            start.Drive();
            yield return null;
            Check("driving", Time.timeScale > 0f && CareerBook.State.Begun);

            VehicleController car = PlayerVehicle.Current;
            VehicleBodySet garage = car.GetComponentInParent<VehicleBodySet>();
            OpenWorld open = Get<OpenWorld>();
            SpotDirector spots = SpotDirector.Current;
            FreeRoam roam = FreeRoam.Current;
            Get<TrafficDirector>().Share = 0f;
            string only = BenchArguments.Value("-only");

            for (int i = 0; i < open.SpotCount && (only.Length == 0 || only.StartsWith("spot")); i++)
            {
                WorldSpot spot = open.Spot(i);
                if (only.Length > 4 && !spot.Id.StartsWith(only))
                {
                    continue;
                }

                SpotSpec spec = SpotCatalog.Find(spot.Id);
                VehicleConfig config = Instantiate(garage.ConfigOf(Cars[spec.Chapter]));
                CarTuning.BringTo(config, CarClasses.CeilingOf(Tops[spec.Chapter]));
                garage.Select(Cars[spec.Chapter], 0);
                car.SetConfig(config);
                float from = Time.time;
                if (spec.Kind == SpotKind.Jump)
                {
                    Vector3 run = spot.Middle - spot.Forward * 34f;
                    yield return Put(car, run, spot.Forward, 27f);
                    driver = null;
                    car.SetInput(new Straight());
                    yield return For(4f, () => spots.DoneAt > from);
                }
                else
                {
                    Along(car, spot.Way, 1f);
                    yield return Put(car, route.PointAt(1f, route.LineAt(1f)), route.ForwardAt(1f), spec.Kind == SpotKind.Speed ? 35f : 18f);
                    yield return For(150f, () => spots.DoneAt > from || at > route.Length - 4f);
                }

                bool done = spots.DoneAt > from && spots.Done == spec;
                // Nobody is asked to drift here, only whether the zone was noticed.
                Check($"{spec.Id,-16} {(done ? SpotDirector.Words(spec.Kind, spots.DoneValue) : "nothing"),-12} gold "
                      + $"{SpotDirector.Words(spec.Kind, spot.Gold),-10} bronze {SpotDirector.Words(spec.Kind, spot.Bronze),-10} "
                      + $"stars {(done ? spots.DoneStars : -1)} at {car.transform.position:0}", done);
            }

            for (int i = 0; i < open.MeetingCount && (only.Length == 0 || only == "meet"); i++)
            {
                MeetingPoint point = open.Meeting(i);
                driver = null;
                car.SetInput(new Still());
                yield return Put(car, point.Middle + point.Forward * 5f, -point.Forward, 0f);
                yield return For(4f, () => false);
                Check($"meeting {point.Name}: at {roam.AtMeeting}, cars there {Standing()}", roam.AtMeeting == i && Standing() == 4);
                Picture("FreePreview_Meeting" + point.Name, point.Middle + point.Forward * 13f
                    + Vector3.Cross(Vector3.up, point.Forward) * 7f + Vector3.up * 2.6f, point.Middle - point.Forward * 4f + Vector3.up);
            }

            if (only.Length == 0 || only == "duel")
            {
                VehicleConfig config = Instantiate(garage.ConfigOf(5));
                CarTuning.BringTo(config, 640);
                garage.Select(5, 0);
                car.SetConfig(config);
                RaceRoute way = Get<RaceWorld>().Routes.Find("ebental_out");
                Along(car, way, 300f);
                yield return Put(car, way.PointAt(300f, way.LineAt(300f)), way.ForwardAt(300f), 20f);
                float wait = Time.time;
                yield return For(60f, () => roam.Roaming != null);
                Debug.Log($"[Free]      somebody turned up after {Time.time - wait:0} s by himself: {roam.Roaming != null}");
                if (roam.Roaming == null)
                {
                    roam.Send(RivalCatalog.Mira, "ebental_out", at);
                }

                yield return For(60f, () => roam.InReach != null);
                Check("caught up with a rival out for a drive", roam.InReach != null);
                Picture("FreePreview_Duel", car.transform.position - car.transform.forward * 7f + Vector3.up * 2.4f,
                    roam.Roaming != null ? roam.Roaming.transform.position + Vector3.up : car.transform.position);
                roam.Act();
                yield return For(4f, () => roam.Duel != null);
                Check("the flash was answered", roam.Duel != null);
                CarTuning.BringTo(config, 900);
                car.SetConfig(config);
                Along(car, way, at);
                int before = CareerBook.State.Credits;
                yield return For(150f, () => roam.Duel == null);
                Check($"the duel ended with a lead of {roam.Lead:0} m and paid {CareerBook.State.Credits - before}",
                    roam.Duel == null && CareerBook.State.Credits > before);
            }

            foreach (string id in only.Length == 0 || only == "dress" ? new[] { "c1.first", "c3.ring", "c4.north", "c5.bahce" } : new string[0])
            {
                EventSpec spec = EventCatalog.Find(id);
                if (spec == null)
                {
                    continue;
                }

                driver = null;
                RaceDirector race = RaceDirector.Current;
                race.Begin(spec);
                yield return For(1f, () => false);
                RaceRoute course = race.Route;
                CourseDressing dressing = Get<RaceWorld>().Dressing;
                float line = course.StartAt;
                Picture($"FreePreview_Dress_{id}_Start", course.PointAt(line - 26f, 3f) + Vector3.up * 2.6f,
                    course.CentreAt(line + 12f) + Vector3.up * 2f);
                float bend = line + 60f;
                while (bend < course.Length - 60f && Mathf.Abs(course.BendAt(bend)) < 1f / 45f)
                {
                    bend += 4f;
                }

                Vector3 there = course.PointAt(bend - 45f, 0f);
                yield return Put(car, there, course.ForwardAt(bend - 45f), 0f);
                yield return For(1.5f, () => false);
                Picture($"FreePreview_Dress_{id}_Bend", there + Vector3.up * 2f, course.CentreAt(bend + 6f) + Vector3.up);
                Check($"dressing of {id}: {dressing.Placed} things, {dressing.Standing} found ground so far",
                    dressing.Placed > 8 && dressing.Standing > 2);
                race.Abandon();
                yield return For(0.5f, () => false);
                start.Drive();
                yield return null;
            }

            wrong += ExceptionWatch.End();
            Debug.Log($"[Free] finished, {wrong} wrong");
            Time.captureDeltaTime = 0f;
            EditorApplication.Exit(wrong == 0 ? 0 : 3);
        }

        private static int Standing()
        {
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                n += Get<RaceWorld>().Rival(i).Parked ? 1 : 0;
            }

            return n;
        }

        private void Along(VehicleController car, RaceRoute on, float from)
        {
            route = on;
            at = from;
            driver = new RivalDriver(new RivalStyle { Pace = 1f, Nerve = 0.8f }, 0);
            profile = new SpeedProfile(on, car.Config, 0.915f);
            car.SetInput(driver);
        }

        private IEnumerator Put(VehicleController car, Vector3 ground, Vector3 forward, float speed)
        {
            // Once to have the ground loaded, and once to be on it.
            Vector3 spot = ground + Vector3.up * (VehicleController.RideHeightOf(car.Config) + 0.08f);
            Quaternion turn = Quaternion.LookRotation(forward, Vector3.up);
            Time.captureDeltaTime = 0.02f;
            for (int i = 0; i < 12; i++)
            {
                car.PlaceRolling(spot, turn, 0f);
                Get<Horizon.Core.ChaseCamera>().SnapToTarget();
                yield return null;
            }

            car.PlaceRolling(spot, turn, speed);
            if (car.TryGetComponent(out FuelTank tank))
            {
                tank.FillFully();
            }
        }

        private static IEnumerator For(float seconds, System.Func<bool> done)
        {
            Time.captureDeltaTime = 0.06f;
            float until = Time.time + seconds;
            while (Time.time < until && !done())
            {
                yield return null;
            }

            Time.captureDeltaTime = 0f;
        }

        private static void Picture(string name, Vector3 eye, Vector3 target)
        {
            Camera camera = Camera.main;
            Transform rig = camera.transform;
            Vector3 was = rig.position;
            Quaternion turned = rig.rotation;
            rig.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            var into = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = into;
            camera.Render();
            RenderTexture.active = into;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            rig.SetPositionAndRotation(was, turned);
            Destroy(into);
            Destroy(picture);
        }

        private void FixedUpdate()
        {
            VehicleController car = PlayerVehicle.Current;
            if (driver == null || route == null || car == null)
            {
                return;
            }

            road.Clear();
            RivalCar other = FreeRoam.Current != null ? FreeRoam.Current.Roaming : null;
            if (other != null)
            {
                road.Add(new RoadObstacle
                {
                    Position = other.transform.position, Velocity = other.transform.forward * other.Speed,
                    HalfLength = 2.3f, HalfWidth = 1.05f, Racer = 1,
                });
            }

            if (BenchArguments.Value("-trace").Length > 0 && Time.fixedTime >= told)
            {
                told = Time.fixedTime + 1f;
                Debug.Log($"[Free]      {at:0} m, {car.SpeedKmh:0} km/h, wants {profile.PaceAt(at) * 3.6f:0}, "
                          + $"{car.transform.position:0}, wheels {car.GroundedWheelCount}");
            }

            at = route.Project(car.transform.position, at, 60f, out float across);
            driver.Think(Time.fixedDeltaTime, route, profile, car, car.GetComponent<Rigidbody>(),
                car.GetComponent<NitroSystem>(), at, across, road);
        }

        private sealed class Straight : Horizon.Input.IDriveInput
        {
            public float Steer => 0f;
            public float Throttle => 1f;
            public float Brake => 0f;
            public bool Handbrake => false;
        }

        private sealed class Still : Horizon.Input.IDriveInput
        {
            public float Steer => 0f;
            public float Throttle => 0f;
            public float Brake => 0f;
            public bool Handbrake => true;
        }
    }
}
