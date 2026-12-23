using System.IO;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The player's own best lap, driving beside them.
    ///
    /// <para>It is a row of poses, ten a second, and nothing else: no controller, no collider and no sound, for
    /// the reasons <see cref="RemoteCar"/> gives. A lap is written down while it is driven and kept if it is
    /// faster than the one there was. Without a file the first counted lap is kept, because a best time from
    /// before there were ghosts would otherwise have to be beaten to see one.</para>
    /// </summary>
    public sealed class LapGhost : MonoBehaviour
    {
        [SerializeField] private Material material;

        private const float Interval = 0.1f;

        // Half an hour. A lap longer than that is somebody having a picnic.
        private const int Most = 18000;
        private const int Stamp = 0x48475431;

        private struct Pose
        {
            public Vector3 At;
            public Quaternion Turn;
        }

        private sealed class Lap
        {
            public readonly Pose[] Poses = new Pose[Most];
            public int Count;
            public float Seconds;
            public int Body;
            public int Rim;
        }

        private Lap driving;
        private Lap best;
        private string loadedFor;
        private LapTiming circuit;
        private VehicleController vehicle;
        private VehicleBodySet bodies;

        private GameObject car;
        private MeshFilter shell;
        private MeshRenderer shellRenderer;
        private readonly MeshFilter[] wheels = new MeshFilter[4];
        private Material ink;
        private int builtBody = -1;
        private int builtRim = -1;

        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        public void SetMaterial(Material value)
        {
            material = value;
        }

        private void OnEnable()
        {
            LapTiming.Started += OnStarted;
            LapTiming.Finished += OnFinished;
        }

        private void OnDisable()
        {
            LapTiming.Started -= OnStarted;
            LapTiming.Finished -= OnFinished;
        }

        private void OnStarted(LapTiming timing)
        {
            vehicle = vehicle != null ? vehicle : FindFirstObjectByType<VehicleController>();
            bodies = bodies != null ? bodies : vehicle != null ? vehicle.GetComponent<VehicleBodySet>() : null;
            if (bodies == null)
            {
                return;
            }

            circuit = timing;
            driving = driving ?? new Lap();
            driving.Count = 0;
            driving.Body = bodies.ActiveBody;
            driving.Rim = bodies.ActiveRim;

            if (loadedFor != timing.CircuitName)
            {
                loadedFor = timing.CircuitName;
                best = best ?? new Lap();
                if (!Read(PathOf(loadedFor), best))
                {
                    best.Count = 0;
                }
            }
        }

        private void OnFinished(LapTiming timing, bool fastest)
        {
            if (timing != circuit || driving == null || driving.Count < 2 || best == null)
            {
                return;
            }

            if (fastest)
            {
                Notices.Post(string.Format(UiText.Of("Best lap: {0}"), JourneyScreen.Clock(timing.Last)));
            }

            driving.Seconds = timing.Last;
            if (best.Count > 1 && best.Seconds <= driving.Seconds)
            {
                return;
            }

            Lap was = best;
            best = driving;
            driving = was;
            Write(PathOf(timing.CircuitName), best);
        }

        private void LateUpdate()
        {
            if (circuit == null || !circuit.Timing || vehicle == null)
            {
                Show(false);
                return;
            }

            float now = circuit.Current;
            if (driving.Count < Most && now >= driving.Count * Interval)
            {
                driving.Poses[driving.Count++] = new Pose
                {
                    At = vehicle.transform.position,
                    Turn = vehicle.transform.rotation,
                };
            }

            float place = now / Interval;
            int from = (int)place;
            if (!PlayerChoices.Ghost || best == null || from + 1 >= best.Count)
            {
                Show(false);
                return;
            }

            Build();
            Pose a = best.Poses[from], b = best.Poses[from + 1];
            float t = place - from;
            car.transform.SetPositionAndRotation(Vector3.Lerp(a.At, b.At, t), Quaternion.Slerp(a.Turn, b.Turn, t));

            // Gone where the player's own car is, or half of every lap would be driven inside it.
            float apart = (car.transform.position - vehicle.transform.position).magnitude;
            float strength = Mathf.Clamp01((apart - 2f) / 7f);
            ink.SetFloat(StrengthId, strength);
            Show(strength > 0.01f);
        }

        private void Show(bool visible)
        {
            if (car != null && car.activeSelf != visible)
            {
                car.SetActive(visible);
            }
        }

        private void Build()
        {
            if (car == null)
            {
                car = new GameObject("LapGhost");
                car.transform.SetParent(transform, false);
                ink = new Material(material);
                shell = Part("Shell");
                shellRenderer = shell.GetComponent<MeshRenderer>();
                for (int i = 0; i < wheels.Length; i++)
                {
                    wheels[i] = Part("Wheel" + i);
                }
            }

            if (builtBody == best.Body && builtRim == best.Rim)
            {
                return;
            }

            builtBody = best.Body;
            builtRim = best.Rim;
            Dress(shell, bodies.BodyMeshOf(builtBody));

            VehicleConfig config = bodies.ConfigOf(builtBody);
            Mesh own = bodies.WheelMeshOf(builtBody);
            Mesh rim = builtRim > 0 ? bodies.WheelMeshOf(builtRim - 1) : own;
            for (int i = 0; i < wheels.Length; i++)
            {
                Dress(wheels[i], rim != null ? rim : own);
                float sag = config.Mass * 9.81f * 0.25f / Mathf.Max(1f, config.SuspensionStiffness);
                wheels[i].transform.localPosition =
                    config.WheelAnchorLocal(i) - Vector3.up * (config.SuspensionRestLength - sag);
                float fit = own.bounds.size.y / Mathf.Max(0.01f, wheels[i].sharedMesh.bounds.size.y);
                wheels[i].transform.localScale = Vector3.one * fit;
            }
        }

        private MeshFilter Part(string name)
        {
            var part = new GameObject(name);
            part.transform.SetParent(car.transform, false);
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.AddComponent<MeshFilter>();
        }

        private void Dress(MeshFilter part, Mesh mesh)
        {
            part.sharedMesh = mesh;
            var slots = new Material[mesh != null ? mesh.subMeshCount : 0];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = ink;
            }

            part.GetComponent<MeshRenderer>().sharedMaterials = slots;
        }

        // By a plain number and not by the name, which has a cedilla in it on one circuit of two.
        private static string PathOf(string circuitName)
        {
            uint hash = 2166136261;
            for (int i = 0; i < circuitName.Length; i++)
            {
                hash = (hash ^ circuitName[i]) * 16777619;
            }

            return Path.Combine(Application.persistentDataPath, $"ghost_{hash:x8}.bin");
        }

        private static void Write(string path, Lap lap)
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Stamp);
                writer.Write(lap.Body);
                writer.Write(lap.Rim);
                writer.Write(lap.Seconds);
                writer.Write(lap.Count);
                for (int i = 0; i < lap.Count; i++)
                {
                    Pose pose = lap.Poses[i];
                    writer.Write(pose.At.x);
                    writer.Write(pose.At.y);
                    writer.Write(pose.At.z);
                    writer.Write(pose.Turn.x);
                    writer.Write(pose.Turn.y);
                    writer.Write(pose.Turn.z);
                    writer.Write(pose.Turn.w);
                }
            }
        }

        private bool Read(string path, Lap lap)
        {
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                using (var reader = new BinaryReader(File.OpenRead(path)))
                {
                    if (reader.ReadInt32() != Stamp)
                    {
                        return false;
                    }

                    lap.Body = Mathf.Clamp(reader.ReadInt32(), 0, bodies.BodyCount - 1);
                    lap.Rim = Mathf.Clamp(reader.ReadInt32(), 0, bodies.BodyCount);
                    lap.Seconds = reader.ReadSingle();
                    lap.Count = Mathf.Clamp(reader.ReadInt32(), 0, Most);
                    for (int i = 0; i < lap.Count; i++)
                    {
                        lap.Poses[i].At = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        lap.Poses[i].Turn = new Quaternion(
                            reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    }
                }

                return true;
            }
            catch (IOException)
            {
                // Cut short by the app being killed while it was written. The next lap replaces it.
                return false;
            }
        }
    }
}
