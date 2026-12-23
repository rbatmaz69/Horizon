using Horizon.Atmosphere;
using Horizon.Core;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The room the garage shows the car in: a turntable under studio light, turned with a finger.
    ///
    /// <para><b>What stands on it is a copy of the car the player is driving, not that car.</b> The garage can be
    /// opened in the middle of a drive, and a car lifted out of a bend and put back is a car that has been
    /// teleported. The copy is made of the player car's own body, wheels and paint, so it cannot disagree
    /// with what is waiting outside.</para>
    ///
    /// <para>The room is four kilometres under the world and uses the game's own camera and the game's own sun,
    /// for the reasons <see cref="PhotoMode"/> and <see cref="TimeOfDayController.Studio"/> give.</para>
    /// </summary>
    public sealed class GarageStage : MonoBehaviour
    {
        [SerializeField] private Transform turntable;
        [SerializeField] private Transform deck;

        [Tooltip("The lens, in degrees. Long, because a car photographed close with a wide one has a nose.")]
        [SerializeField] private float fieldOfView = 27f;

        [Tooltip("Metres from the camera to the turntable for a car of 4.6 m. Longer cars push it back.")]
        [SerializeField] private float distance = 11.6f;

        [Tooltip("How far across the screen the car stands, from -1 to 1. Right of the middle, because the "
               + "choices are on the left.")]
        [SerializeField] private float across = 0.39f;

        [SerializeField] private float along = 0.02f;
        [SerializeField] private float dragDegrees = 0.28f;
        [SerializeField] private float idleTurn = 7f;

        private const float FirstYaw = 214f;
        private const float FirstPitch = 9f;

        private GameObject copy;
        private float carLength = 4.6f;
        private float yaw = FirstYaw;
        private float pitch = FirstPitch;
        private float spin;
        private float untouched;
        private bool dragging;

        private Camera view;
        private ChaseCamera rig;
        private TimeOfDayController clock;
        private float restoreFieldOfView = 60f;

        public bool Active { get; private set; }

        public void Enter(VehicleBodySet bodySet)
        {
            if (!Active)
            {
                view = view != null ? view : Camera.main;
                rig = rig != null ? rig : FindFirstObjectByType<ChaseCamera>();
                clock = clock != null ? clock : FindFirstObjectByType<TimeOfDayController>();
                if (view == null)
                {
                    return;
                }

                Active = true;
                restoreFieldOfView = view.fieldOfView;
                gameObject.SetActive(true);
                WorldStreamingDriver.Hold = true;
                if (rig != null)
                {
                    rig.enabled = false;
                }

                Horizon.World.Backdrop.SetShown(false);
                if (clock != null)
                {
                    clock.Studio = true;
                }

                yaw = FirstYaw;
                pitch = FirstPitch;
                spin = 0f;
                untouched = 0f;
            }

            Show(bodySet);
            Place(view);
        }

        public void Leave()
        {
            if (!Active)
            {
                return;
            }

            Active = false;
            WorldStreamingDriver.Hold = false;
            Clear();
            gameObject.SetActive(false);
            Horizon.World.Backdrop.SetShown(true);

            if (clock != null)
            {
                clock.Studio = false;
            }

            if (view != null)
            {
                view.fieldOfView = restoreFieldOfView;
            }

            if (rig != null)
            {
                rig.enabled = true;
                rig.SnapToTarget();
            }
        }

        public void Drag(Vector2 delta)
        {
            dragging = true;
            untouched = 0f;
            float turn = -delta.x * dragDegrees;
            yaw += turn;
            spin = turn / Mathf.Max(0.004f, Time.unscaledDeltaTime);
            pitch = Mathf.Clamp(pitch - delta.y * dragDegrees * 0.5f, 2f, 34f);
        }

        private void LateUpdate()
        {
            if (!Active)
            {
                return;
            }

            float step = Time.unscaledDeltaTime;
            if (!dragging)
            {
                untouched += step;
                yaw += spin * step;
                spin = Mathf.MoveTowards(spin * Mathf.Exp(-2.6f * step), 0f, step);
                yaw += idleTurn * Mathf.SmoothStep(0f, 1f, (untouched - 2.5f) / 2f) * step;
            }

            dragging = false;
            Place(view);
        }

        /// <summary>Stands the camera somewhere else, for a picture of a car by itself.</summary>
        public void ShowFrom(float fromYaw, float fromPitch, float acrossTheScreen)
        {
            yaw = fromYaw;
            pitch = fromPitch;
            across = acrossTheScreen;
        }

        /// <summary>Public for the preview, which has to photograph the room through the lens the game uses.</summary>
        public void Place(Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            if (turntable != null)
            {
                turntable.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }

            float back = distance * Mathf.Lerp(1f, carLength / 4.6f, 1f);
            float half = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * back;
            Quaternion turn = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 focus = transform.position + Vector3.up * 0.72f;

            camera.fieldOfView = fieldOfView;
            camera.transform.rotation = turn;
            camera.transform.position = focus
                                        - turn * Vector3.forward * back
                                        - turn * Vector3.right * (across * half * camera.aspect)
                                        - turn * Vector3.up * (along * half);
        }

        /// <summary>Copies the car as it stands now onto the turntable.</summary>
        public void Show(VehicleBodySet bodySet)
        {
            Clear();
            if (bodySet == null || bodySet.ActiveRoot == null || deck == null)
            {
                return;
            }

            VehicleConfig config = bodySet.ActiveConfig;
            carLength = Mathf.Max(3.5f, bodySet.ActiveHull.size.z);

            copy = new GameObject("CarOnShow");
            copy.transform.SetParent(deck, false);

            // Standing on its springs: a quarter of the car on each, and the hub a wheel's radius up.
            float sag = config.Mass * 9.81f * 0.25f / Mathf.Max(1f, config.SuspensionStiffness);
            float drop = config.SuspensionRestLength - sag;
            copy.transform.localPosition = new Vector3(
                0f, config.WheelRadius + drop - config.WheelAnchorLocal(0).y, 0f);

            GameObject body = Instantiate(bodySet.ActiveRoot, copy.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            Silence(body);

            ContactShade shade = bodySet.Shade;
            if (shade != null)
            {
                shade.LayUnder(copy.transform, deck, config);
            }

            for (int i = 0; i < 4; i++)
            {
                MeshFilter wheel = bodySet.WheelFilter(i);
                if (wheel == null)
                {
                    continue;
                }

                GameObject stand = Instantiate(wheel.gameObject, copy.transform);
                stand.transform.localPosition = config.WheelAnchorLocal(i) - Vector3.up * drop;
                stand.transform.localRotation = Quaternion.Euler(0f, i < 2 ? -17f : 0f, 0f);
            }
        }

        private static void Silence(GameObject body)
        {
            foreach (ParticleSystem puff in body.GetComponentsInChildren<ParticleSystem>(true))
            {
                puff.gameObject.SetActive(false);
            }

            foreach (Behaviour part in body.GetComponentsInChildren<Behaviour>(true))
            {
                part.enabled = false;
            }
        }

        public void Clear()
        {
            if (copy == null)
            {
                return;
            }

            copy.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(copy);
            }
            else
            {
                DestroyImmediate(copy);
            }

            copy = null;
        }

        public void SetTurntable(Transform table, Transform top)
        {
            turntable = table;
            deck = top;
        }
    }
}
