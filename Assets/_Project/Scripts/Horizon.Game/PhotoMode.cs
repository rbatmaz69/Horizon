using System.Collections;
using System.IO;
using Horizon.Atmosphere;
using Horizon.Core;
using Horizon.Vehicle;
using Horizon.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// A free camera round the parked car, with the HUD gone and the clock in the player's hand.
    ///
    /// <para><b>CLAUDE.md has listed this under "later" since the concept was written, and the reason to
    /// build it now is that the world finally earns it.</b> A photo mode is a claim that the game is
    /// worth looking at from an angle the chase camera never offers — and until there was a horizon, a
    /// sky driven by the hour, signs on the roads and a line of poles going into the fog, the honest
    /// answer to that claim was no.</para>
    ///
    /// <para><b>It takes the rig over rather than adding a camera.</b> A second camera would need its
    /// own <c>UniversalAdditionalCameraData</c>, its own antialiasing mode, its own renderer index and
    /// its own far plane — four settings that would agree with the game's until somebody changed one,
    /// and the symptom would be a photograph of a world the player never sees. <c>ChaseCamera</c> is
    /// switched off and its transform is driven directly, so the picture goes through the same post
    /// stack, the same FXAA and the same backdrop as the frame it was taken from.</para>
    ///
    /// <para><b>Everything runs on unscaled time.</b> The whole of this happens at
    /// <c>timeScale</c> zero — that is what a pause is — so a drag integrated against
    /// <c>Time.deltaTime</c> would move the camera by exactly nothing. Same rule the input router and
    /// the menu widgets already follow.</para>
    ///
    /// <para><b>The shutter drops the canvas for one frame and puts it back.</b> Unity's own
    /// <c>ScreenCapture</c> photographs the composited frame, and this game's canvas is
    /// <c>ScreenSpaceOverlay</c> — which URP composites after the post stack — so the sliders would be
    /// in the picture. Toggling <c>Canvas.enabled</c> rather than the GameObject leaves every layout
    /// and every selection untouched, which is what makes it safe to do sixty times a session.</para>
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        [Tooltip("The canvas the controls live on, dropped for the one frame the shutter fires in.")]
        [SerializeField] private Canvas canvas;

        [SerializeField] private Slider distanceSlider;
        [SerializeField] private Slider heightSlider;
        [SerializeField] private Slider fieldOfViewSlider;
        [SerializeField] private Slider hourSlider;
        [SerializeField] private Text hourLabel;
        [SerializeField] private Text shotLabel;

        [Tooltip("How far open the lens is. Nought is everything sharp.")]
        [SerializeField] private Slider apertureSlider;

        [SerializeField] private Image[] filterRows = new Image[0];
        [SerializeField] private Color chosenTint = Color.white;
        [SerializeField] private Color otherTint = Color.white;

        [Tooltip("Holds a blur and the grades, all of them switched on. The build strips the shaders of every "
               + "effect that is in no profile, so one made only at run time would do nothing on a phone.")]
        [SerializeField] private VolumeProfile photoProfile;

        [Tooltip("The baked map, for what each region wants photographed.")]
        [SerializeField] private WorldMap map;

        public static readonly string[] FilterNames = { "Natural", "Warm", "Cool", "Mono", "Faded", "Vivid" };

        // Exposure, contrast, saturation, temperature, tint. The first is what the game itself is graded with.
        private static readonly float[,] Grades =
        {
            { 0.5f, 10f, 8f, 0f, 0f },
            { 0.55f, 12f, 12f, 28f, 6f },
            { 0.5f, 12f, 0f, -26f, -4f },
            { 0.55f, 26f, -100f, 0f, 0f },
            { 0.7f, -20f, -34f, 10f, 4f },
            { 0.5f, 26f, 42f, 4f, 0f },
        };

        private Volume grade;
        private int filter;

        /// <summary>Degrees of orbit per unit of drag, at a 1080-unit reference height.</summary>
        [SerializeField] private float dragDegrees = 0.22f;

        [Tooltip("Degrees a second the showcase orbit turns at. Slow — the start screen is something "
               + "you look at while deciding, not a title sequence.")]
        [SerializeField] private float showcaseTurn = 5f;

        [Tooltip("Where the showcase stands: metres back, metres up, and the lens. Fixed rather than "
               + "read off the photo page's sliders, which belong to a page nobody has opened.")]
        [SerializeField] private Vector3 showcaseStand = new Vector3(10.5f, 1.35f, 44f);

        [Tooltip("How far the camera is pushed sideways, as a share of its distance, so the car does "
               + "not sit behind the menu panel. Positive puts the car left of centre.")]
        [SerializeField] private float showcaseBias = -0.30f;

        [Tooltip("Between two shots of the start screen. Behind the menu, so the menu never blinks.")]
        [SerializeField] private Image dip;

        /// <summary>How far the pitch may be pushed either way. Short of the poles, where a look-at spins.</summary>
        [SerializeField] private float pitchLimit = 78f;

        /// <summary>
        /// The rig and the clock, found rather than wired.
        ///
        /// <para>Both live in the world scene and this component is on the Bootstrap canvas, so there is
        /// nothing for the setup tool to assign — the same bind <c>PauseMenu</c> is in, and it is
        /// resolved the same way. Looked up on the way in rather than in <c>Awake</c>, because the world
        /// is loaded additively and neither exists on the first frame.</para>
        /// </summary>
        private ChaseCamera rig;

        private TimeOfDayController clock;
        private Camera view;
        private Transform car;
        private float yaw;
        private float pitch = 12f;
        private float distance = 8f;
        private float height = 1.4f;
        private float fieldOfView = 55f;
        private float restoreFieldOfView = 60f;
        private bool active;
        private bool controls = true;
        private bool shooting;

        /// <summary>Called by the page as it opens and closes. Wired to the panel's own events.</summary>
        /// <param name="value">Whether the camera is being flown by hand.</param>
        /// <param name="useControls">
        /// Whether the photo page's own sliders are driving it.
        ///
        /// <para><b>False is the start screen, and it is the whole reason this flag exists.</b> That
        /// screen wants exactly what this class already does — take the rig over, orbit the parked car,
        /// give it back — and nothing else here. Left true it would read four sliders that belong to a
        /// page nobody has opened, and one of them writes the clock: the hour the player chose would be
        /// dragged to the photo page's default the moment the game started. Two classes that both fly
        /// the camera would be the second opinion this project keeps refusing.</para>
        /// </param>
        public void SetActive(bool value, bool useControls = true)
        {
            if (value == active && useControls == controls)
            {
                return;
            }

            controls = useControls;
            active = value;

            if (active)
            {
                Enter();
            }
            else
            {
                Leave();
            }
        }

        /// <summary>Orbits. Called by the drag surface behind the controls.</summary>
        public void Drag(Vector2 delta)
        {
            if (!active)
            {
                return;
            }

            // Scaled by the canvas's own reference height rather than by pixels, so a drag across a
            // phone and a drag across a tablet turn the camera by the same amount.
            yaw += delta.x * dragDegrees;
            pitch = Mathf.Clamp(pitch - delta.y * dragDegrees, -pitchLimit, pitchLimit);
        }

        public void SelectFilter(int index)
        {
            filter = Mathf.Clamp(index, 0, FilterNames.Length - 1);
            for (int i = 0; i < filterRows.Length; i++)
            {
                filterRows[i].color = i == filter ? chosenTint : otherTint;
            }

            Develop();
        }

        /// <summary>Puts the filter and the aperture on the camera, in a volume over the game's own.</summary>
        private void Develop()
        {
            if (photoProfile == null || !controls)
            {
                return;
            }

            if (grade == null)
            {
                var holder = new GameObject("PhotoGrade");
                holder.transform.SetParent(transform, false);
                grade = holder.AddComponent<Volume>();
                grade.isGlobal = true;
                grade.priority = 50f;

                // Copied, because the profile is an asset and would keep whatever is written into it here.
                grade.profile = Instantiate(photoProfile);
                VolumeProfile copy = grade.profile;
                for (int i = 0; i < copy.components.Count; i++)
                {
                    copy.components[i] = Instantiate(copy.components[i]);
                }
            }

            grade.enabled = active;
            if (grade.profile.TryGet(out ColorAdjustments colours))
            {
                colours.postExposure.Override(Grades[filter, 0]);
                colours.contrast.Override(Grades[filter, 1]);
                colours.saturation.Override(Grades[filter, 2]);
            }

            if (grade.profile.TryGet(out WhiteBalance white))
            {
                white.temperature.Override(Grades[filter, 3]);
                white.tint.Override(Grades[filter, 4]);
            }

            if (grade.profile.TryGet(out DepthOfField blur))
            {
                // From just behind the car, so the car is always the sharp thing in the picture.
                float open = apertureSlider != null ? apertureSlider.value : 0f;
                float from = distance + 3.5f;
                blur.active = open > 0.02f;
                blur.mode.Override(DepthOfFieldMode.Gaussian);
                blur.gaussianStart.Override(from);
                blur.gaussianEnd.Override(from + Mathf.Lerp(140f, 12f, Mathf.Sqrt(open)));
                blur.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, open));
            }
        }

        /// <summary>Takes the picture. Wired to the shutter.</summary>
        public void Shoot()
        {
            if (active && !shooting)
            {
                StartCoroutine(Capture());
            }
        }

        /// <summary>
        /// Puts a camera where the showcase orbit would have it, at a given yaw.
        ///
        /// <para><b>Public for one caller, and the argument is the one this project keeps making.</b>
        /// <c>HudPreviewRenderer</c> has to photograph the start screen over the world, and nothing here
        /// ticks outside Play mode — so the tool either asks this class where the camera goes or carries
        /// its own copy of the distance, the height, the lens and the sideways bias. A copy agrees until
        /// the first retune and then photographs a framing the game does not use, which is exactly what
        /// <c>FuelGauge.LayOutFace</c> and <c>VehicleCover.RoofedAt</c> are public for.</para>
        /// </summary>
        public void ShowcaseAt(Camera camera, Transform target, float atYaw)
        {
            view = camera;
            car = target;
            controls = false;
            yaw = atYaw;

            ApplyShowcaseStand();
            Place();
        }

        /// <summary>The showcase's fixed framing. One place, read by the orbit and by the preview.</summary>
        private void ApplyShowcaseStand()
        {
            distance = showcaseStand.x;
            height = showcaseStand.y;
            fieldOfView = showcaseStand.z;
        }

        private void Enter()
        {
            if (view == null)
            {
                view = Camera.main;
            }

            if (view == null)
            {
                return;
            }

            if (rig == null)
            {
                rig = FindFirstObjectByType<ChaseCamera>();
            }

            if (clock == null)
            {
                clock = FindFirstObjectByType<TimeOfDayController>();
            }

            car = Resolve();

            if (rig != null)
            {
                rig.enabled = false;
            }

            // Started from where the chase camera already is, so opening the page does not throw the
            // world round. The yaw is the rig's own, which is behind the car by construction.
            yaw = view.transform.eulerAngles.y;
            restoreFieldOfView = view.fieldOfView;

            if (controls)
            {
                Sync();
                if (shotLabel != null)
                {
                    shotLabel.text = string.Empty;
                }

                SelectFilter(filter);
            }

            Place();
        }

        private const float OrbitSeconds = 14f;
        private const float GlideSeconds = 11f;
        private const float GlideSpeed = 9f;
        private const float GlideHeight = 4.6f;
        private const float DipSeconds = 0.55f;

        private Horizon.World.TrafficNetwork roads;
        private Vector3 filmedAt;
        private float shotTime;
        private bool gliding;
        private int lane = -1;
        private float laneFrom;

        /// <summary>
        /// The start screen's camera: round the car, then along the road it stands on, and round again from the
        /// other side. Returns true while it is flying the road itself.
        /// </summary>
        private bool Film(float step)
        {
            if (car == null)
            {
                return false;
            }

            if ((car.position - filmedAt).sqrMagnitude > 25f)
            {
                filmedAt = car.position;
                shotTime = 0f;
                gliding = false;
                lane = FindGlide();
            }

            shotTime += step;
            float length = gliding ? GlideSeconds : OrbitSeconds;
            if (lane >= 0 && shotTime > length)
            {
                shotTime = 0f;
                gliding = !gliding;
                yaw += 140f;
            }

            if (dip != null)
            {
                float edge = Mathf.Min(shotTime, length - shotTime) / DipSeconds;
                Color colour = dip.color;
                colour.a = lane >= 0 ? 1f - Mathf.Clamp01(edge) : 0f;
                dip.color = colour;
                dip.enabled = colour.a > 0f;
            }

            if (!gliding || view == null)
            {
                return false;
            }

            float at = laneFrom + shotTime * GlideSpeed;
            roads.GetLane(lane, at, out Vector3 here, out Vector3 _);
            roads.GetLane(lane, at + 26f, out Vector3 there, out Vector3 _);
            view.transform.position = here + Vector3.up * GlideHeight;
            view.transform.rotation = Quaternion.LookRotation(there + Vector3.up * 2.6f - view.transform.position);
            view.fieldOfView = 52f;
            return true;
        }

        /// <summary>
        /// The nearest lane with a flight's length of open road on it, or none. The circuits have no lanes and a
        /// tunnel has no view, and there the camera stays with the car.
        /// </summary>
        private int FindGlide()
        {
            if (roads == null)
            {
                TrafficDirector traffic = FindFirstObjectByType<TrafficDirector>();
                roads = traffic != null ? traffic.Network : null;
            }

            if (roads == null)
            {
                return -1;
            }

            const float reach = GlideSeconds * GlideSpeed + 30f;
            int best = -1;
            float bestSqr = 90f * 90f;
            for (int i = 0; i < roads.LaneCount; i++)
            {
                float length = roads.LengthOf(i);
                if (roads.NodeOf(i) >= 0 || length < reach)
                {
                    continue;
                }

                for (float at = 0f; at <= length - reach; at += 15f)
                {
                    roads.GetLane(i, at, out Vector3 point, out Vector3 _);
                    float sqr = (point - car.position).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        best = i;
                        laneFrom = at;
                    }
                }
            }

            if (best < 0)
            {
                return -1;
            }

            for (float at = 0f; at <= reach; at += 20f)
            {
                roads.GetLane(best, laneFrom + at, out Vector3 point, out Vector3 _);
                if (VehicleCover.RoofedAt(point, Vector3.up, 14f, Physics.DefaultRaycastLayers, out float _))
                {
                    return -1;
                }
            }

            return best;
        }

        private void Leave()
        {
            if (grade != null)
            {
                grade.enabled = false;
            }

            filmedAt = Vector3.positiveInfinity;
            if (dip != null)
            {
                dip.enabled = false;
            }

            if (rig != null)
            {
                rig.enabled = true;
                rig.SnapToTarget();
            }

            if (view != null)
            {
                view.fieldOfView = restoreFieldOfView;
            }

            if (canvas != null)
            {
                canvas.enabled = true;
            }
        }

        /// <summary>Reads the four sliders into the state the camera is placed from.</summary>
        private void Sync()
        {
            if (distanceSlider != null)
            {
                distanceSlider.SetValueWithoutNotify(distance);
            }

            if (heightSlider != null)
            {
                heightSlider.SetValueWithoutNotify(height);
            }

            if (fieldOfViewSlider != null)
            {
                fieldOfViewSlider.SetValueWithoutNotify(fieldOfView);
            }

            if (hourSlider != null && clock != null)
            {
                hourSlider.SetValueWithoutNotify(clock.TimeOfDayHours);
            }

            WriteHour();
        }

        private void LateUpdate()
        {
            if (!active)
            {
                return;
            }

            if (!controls)
            {
                // Unscaled, because the whole of the start screen happens at timeScale zero.
                if (Film(Time.unscaledDeltaTime))
                {
                    return;
                }

                yaw += showcaseTurn * Time.unscaledDeltaTime;

                ApplyShowcaseStand();
                Place();
                return;
            }

            if (distanceSlider != null)
            {
                distance = distanceSlider.value;
            }

            if (heightSlider != null)
            {
                height = heightSlider.value;
            }

            if (fieldOfViewSlider != null)
            {
                fieldOfView = fieldOfViewSlider.value;
            }

            if (hourSlider != null && clock != null
                && !Mathf.Approximately(hourSlider.value, clock.TimeOfDayHours))
            {
                clock.TimeOfDayHours = hourSlider.value;
                clock.Apply();
                WriteHour();
            }

            Develop();
            Place();
        }

        /// <summary>Puts the camera on its orbit and points it at the car.</summary>
        private void Place()
        {
            if (view == null)
            {
                return;
            }

            if (car == null)
            {
                car = Resolve();

                if (car == null)
                {
                    return;
                }
            }

            Vector3 focus = car.position + Vector3.up * height;
            Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);

            // The camera is moved sideways while its aim is held, which is what puts the subject off
            // centre — swinging the aim instead would keep the car in the middle and merely point
            // somewhere else. Only the showcase does it: on the photo page the subject belongs where
            // the player put it.
            float sideways = controls ? 0f : showcaseBias * distance;

            view.transform.position = focus
                                      - (turn * Vector3.forward) * distance
                                      + (turn * Vector3.right) * sideways;

            view.transform.rotation = turn;
            view.fieldOfView = fieldOfView;
        }

        /// <summary>
        /// The player's own car.
        ///
        /// <para>By type, which is safe here for the reason the other seventeen of these are: a remote
        /// car in a room carries no <c>VehicleController</c> at all, so there is never more than one in
        /// a scene to choose between.</para>
        /// </summary>
        private Transform Resolve()
        {
            var vehicle = FindFirstObjectByType<VehicleController>();
            return vehicle != null ? vehicle.transform : null;
        }

        private void WriteHour()
        {
            if (hourLabel == null || clock == null)
            {
                return;
            }

            int hours = Mathf.FloorToInt(clock.TimeOfDayHours);
            int minutes = Mathf.FloorToInt((clock.TimeOfDayHours - hours) * 60f);

            hourLabel.text = $"{hours:00}:{minutes:00}";
        }

        /// <summary>
        /// Drops the canvas, waits for the frame to finish, photographs it and puts the canvas back.
        ///
        /// <para><c>WaitForEndOfFrame</c> rather than a frame count, because that is the only point at
        /// which the back buffer holds a finished picture — and it still fires at <c>timeScale</c> zero,
        /// which is where the whole of this runs.</para>
        /// </summary>
        private IEnumerator Capture()
        {
            shooting = true;

            if (canvas != null)
            {
                canvas.enabled = false;
            }

            yield return new WaitForEndOfFrame();

            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();

            if (canvas != null)
            {
                canvas.enabled = true;
            }

            if (shot != null)
            {
                int motif = MotifInView();
                if (motif >= 0)
                {
                    PhotoAlbum.KeepThumb(motif, shot);
                }

                byte[] png = shot.EncodeToPNG();
                Destroy(shot);

                string file = $"Horizon_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
                bool gallery = PhotoAlbum.ToGallery(png, file);
                if (!gallery)
                {
                    File.WriteAllBytes(Path.Combine(Application.persistentDataPath, file), png);
                }

                PlayerChoices.AddPhoto();
                string said = gallery
                    ? UiText.Of("Saved to your gallery")
                    : string.Format(UiText.Of("Saved {0}"), file);
                if (motif >= 0 && Rewards.Found(
                        PhotoAlbum.KeyOf(map.RegionNameOf(motif)), "Motif photographed: {0}", map.MotifNameOf(motif)))
                {
                    said = string.Format(UiText.Of("Motif photographed: {0}"), UiText.Of(map.MotifNameOf(motif)));
                }

                if (motif >= 0 && clock != null)
                {
                    TaskDirector.Photographed(map.RegionNameOf(motif), clock.TimeOfDayHours, PlayerChoices.WeatherNow);
                }

                if (shotLabel != null)
                {
                    shotLabel.text = said;
                }
            }

            shooting = false;
        }

        /// <summary>The region whose motif is in this picture, near enough to be its subject, or -1.</summary>
        private int MotifInView()
        {
            for (int i = 0; map != null && view != null && i < map.MotifCount; i++)
            {
                Vector3 at = map.MotifAt(i);
                Vector3 seen = view.WorldToViewportPoint(at);
                if (seen.z < 1f || seen.z > 400f || seen.x < 0.06f || seen.x > 0.94f || seen.y < 0.04f || seen.y > 0.96f)
                {
                    continue;
                }

                // Something in the way counts only if it is well short of it: the motif is a point inside a
                // thing, and the ray meets the thing first.
                Vector3 from = view.transform.position;
                float metres = (at - from).magnitude;
                if (metres < 25f || !Physics.Raycast(from, (at - from) / metres, metres - 25f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
