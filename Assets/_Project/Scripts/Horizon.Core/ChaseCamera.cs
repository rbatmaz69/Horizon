using UnityEngine;

namespace Horizon.Core
{
    /// <summary>Where the drive is watched from. Saved as a number, so append and never insert.</summary>
    public enum CameraView
    {
        /// <summary>Behind the car. The framing everything else here was tuned on.</summary>
        Near = 0,

        /// <summary>Behind it, further off and higher: more road and less car.</summary>
        Far = 1,

        /// <summary>Fixed over the bonnet.</summary>
        Bonnet = 2,

        /// <summary>Fixed behind the windscreen.</summary>
        Driver = 3,
    }

    /// <summary>
    /// Smoothed follow camera. Most of what a player calls "feel" is actually camera behaviour, so
    /// this is hand-rolled rather than delegated: we want direct control over how the framing lags
    /// behind the car and how it leads into corners.
    ///
    /// Follows a plain <see cref="Transform"/> plus an optional <see cref="Rigidbody"/> for
    /// velocity, so it has no dependency on the vehicle module.
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Rigidbody targetBody;

        [Header("Framing")]
        [Tooltip("Distance behind the target, metres.")]
        [SerializeField] private float distance = 6.5f;

        [Tooltip("Height above the target, metres.")]
        [SerializeField] private float height = 2.4f;

        [Tooltip("Height above the target that the camera aims at.")]
        [SerializeField] private float lookHeight = 1.1f;

        [Tooltip("How far behind the target's origin the tail of the body this framing was tuned on "
               + "stands, metres. Written by the setup tool from the default car's hull; see "
               + "SetBodyExtent.")]
        [SerializeField] private float referenceRear = 3.105f;

        [Tooltip("How far above the target's origin the roof of that body stands, metres.")]
        [SerializeField] private float referenceRoof = 0.805f;

        [Tooltip("How tall that body's hull is, metres. Every other body is framed in proportion to it.")]
        [SerializeField] private float referenceHeight = 1.31f;

        [Tooltip("Seconds of velocity the camera looks ahead into. Leads the car into corners.")]
        [SerializeField] private float lookAheadTime = 0.35f;

        [Header("Smoothing")]
        [Tooltip("SmoothDamp time for position at a standstill. Higher lags more and feels heavier.")]
        [SerializeField] private float positionSmoothTime = 0.16f;

        [Tooltip("SmoothDamp time at reference speed. Lower than the standstill figure: the same lag "
               + "that reads as weight when parking reads as the car floating away at speed.")]
        [SerializeField] private float positionSmoothTimeAtSpeed = 0.09f;

        [Tooltip("Rotation catch-up rate. Higher snaps harder to the aim point.")]
        [SerializeField] private float rotationSharpness = 7f;

        [Tooltip("Below this speed the camera stays behind the car's nose instead of following "
               + "velocity, so it does not swing around when rolling to a stop or reversing.")]
        [SerializeField] private float velocityAlignSpeed = 3.5f;

        [Header("Field of view")]
        [SerializeField] private float baseFieldOfView = 60f;

        [Tooltip("Degrees of FOV added by speed alone, at the reference speed.")]
        [SerializeField] private float maxFieldOfViewGain = 16f;

        [Tooltip("Speed in m/s the speed-driven cues are scaled against — the speed above which they "
               + "stop growing.\n\n"
               + "Sits just under the fastback's 65 m/s top speed on purpose. It was 40 (144 km/h), "
               + "which meant the fastest third of the car's range all looked the same from behind the "
               + "wheel; anything short of the real top speed leaves some of that flat spot in place.")]
        [SerializeField] private float fieldOfViewReferenceSpeed = 62f;

        [Header("Acceleration response")]
        [Tooltip("Longitudinal acceleration in m/s² the acceleration-driven cues are scaled against. "
               + "A traction-limited launch is about 8.")]
        [SerializeField] private float referenceAcceleration = 6f;

        [Tooltip("Degrees of FOV added at full acceleration. Small on purpose — this reads as the world "
               + "opening up, and stops being invisible the moment it can be named.")]
        [SerializeField] private float accelerationFieldOfViewGain = 4f;

        [Tooltip("Degrees of FOV removed under full braking. Less than the gain, because a closing frame "
               + "is far more noticeable than an opening one.")]
        [SerializeField] private float brakingFieldOfViewLoss = 2f;

        [Tooltip("Metres the camera falls back under full acceleration, and half that drawn in under "
               + "braking. This is the cue that makes the car look like it is pulling away from you.")]
        [SerializeField] private float accelerationDistanceGain = 0.5f;

        [Tooltip("Metres the whole rig drops by at reference speed — camera and aim point together, so "
               + "the framing angle holds and only the eye height changes.\n\n"
               + "A lower eye steepens the ground's parallax, which is the cheapest honest sense of "
               + "speed there is: it is why a kart at 60 feels faster than a saloon at 120.")]
        [SerializeField] private float heightDropAtSpeed = 0.7f;

        [Tooltip("Filter rate for the camera's own acceleration estimate, per second.")]
        [SerializeField] private float accelerationSmoothing = 8f;

        [Tooltip("Degrees the rig pitches at full acceleration — nose up under power, down under "
               + "braking.\n\n"
               + "Squat and dive are already modelled on the body, and PitchDamping is kept separate "
               + "from RollDamping precisely so the anti-flip damping does not kill them. This is the "
               + "frame agreeing with the car rather than a second opinion about it, which is why it is "
               + "small: at 1.2 degrees it is under the impact kick and well over the speed tremor.")]
        [SerializeField] private float accelerationPitch = 1.2f;

        [Header("Cornering")]
        [Tooltip("Lateral acceleration in m/s^2 the cornering cues are scaled against. About 0.8 g, "
               + "which is a brisk corner rather than the limit — the cues should be fully in before "
               + "the tyres are.")]
        [SerializeField] private float referenceLateralAcceleration = 8f;

        [Tooltip("Metres the rig swings towards the outside of a corner at the reference lateral "
               + "acceleration.\n\n"
               + "The honest half of the cornering cue: the camera has mass and a corner should throw "
               + "it wide, exactly as it throws the driver. Costs nothing in framing because the aim "
               + "point does not move with it.")]
        [SerializeField] private float corneringOffset = 0.35f;

        [Tooltip("Degrees the horizon rolls into a corner at the reference lateral acceleration.\n\n"
               + "<b>The one parameter here that argues with something already written down.</b> The "
               + "buffeting tremor deliberately has no roll, because roll at speed reads as a crash "
               + "rather than as velocity, and the impact kick rolls for exactly that reason. The claim "
               + "that this is different: the tremor is 11 Hz of random roll and reads as a camera being "
               + "hit, where a corner is a smooth sub-hertz tilt the driver is causing and knows the "
               + "sign of. That is an argument, not a measurement — so it is deliberately the smallest "
               + "number here and it is the first thing to set to zero if a corner starts reading as an "
               + "accident.")]
        [SerializeField] private float corneringRoll = 0.6f;

        [Tooltip("Filter rate for the lateral acceleration estimate, per second. Slower than the "
               + "longitudinal one: a corner is a sustained state and the cue must not flicker through "
               + "a quick direction change.")]
        [SerializeField] private float corneringSmoothing = 5f;

        [Tooltip("Metres the aim moves into a corner at the reference lateral acceleration, so the road "
               + "that is coming takes the middle of the frame and the car moves to the outside of it.")]
        [SerializeField] private float lookIntoCorner = 1.5f;

        [Tooltip("How fast that arrives, per second. Slow: a turn of the head and not a flick, and a quick "
               + "left-right should be over before it has begun.")]
        [SerializeField] private float lookIntoCornerRate = 2.2f;

        [Header("Other views")]
        [Tooltip("The far view's distance and height, as multiples of the near one's.")]
        [SerializeField] private float farDistance = 1.5f;

        [SerializeField] private float farHeight = 1.55f;

        [Tooltip("Field of view of the two fixed cameras at a standstill. Wider than behind the car, "
               + "because there is no car in the frame to say how fast it is going.")]
        [SerializeField] private float mountedFieldOfView = 66f;

        [Tooltip("Field of view from behind the wheel. Narrower than over the bonnet: the pillars and the "
               + "dashboard are close, and at the edge of a wide lens they are all there is to see.")]
        [SerializeField] private float driverFieldOfView = 58f;

        [Tooltip("Degrees the driver looks down, so that the instruments are in the picture. "
               + "cockpit.py measures what is left of the road at this angle.")]
        [SerializeField] private float driverPitch = 5f;

        [Tooltip("The same for the driver's head. Nearly all of it, or the dashboard slides about under the eye.")]
        [Range(0f, 1f)]
        [SerializeField] private float driverTilt = 0.88f;

        [Tooltip("How much of the car's own pitch and roll the fixed cameras take. All of it is a camera "
               + "bolted to a car, which on a phone is seasickness.")]
        [Range(0f, 1f)]
        [SerializeField] private float mountedTilt = 0.55f;

        [Tooltip("Degrees the fixed cameras turn into a corner at the reference lateral acceleration.")]
        [SerializeField] private float mountedLook = 5f;

        [Header("High-speed buffeting")]
        [Tooltip("Peak rig tremor at full speed, degrees.\n\n"
               + "Under a quarter of a degree, which is a few pixels — it is meant to be felt and not "
               + "seen. Turned up far enough to notice it stops reading as a car at speed and starts "
               + "reading as a camera with a problem, and there is no value in between that is subtle "
               + "and obvious at once.")]
        [SerializeField] private float highSpeedShake = 0.22f;

        [Tooltip("Speed fraction at which the tremor starts coming in. Below this there is nothing: a "
               + "car is not buffeted at town speeds, and a shake down there reads as a rough camera.")]
        [Range(0f, 1f)]
        [SerializeField] private float shakeOnsetSpeedFraction = 0.45f;

        [Tooltip("Tremor frequency, Hz. Fast enough to read as vibration rather than as the camera "
               + "wandering.")]
        [SerializeField] private float shakeFrequency = 11f;

        [Header("Impacts")]
        [Tooltip("Peak rig kick from a full-severity impact, degrees.\n\n"
               + "Two orders louder than the buffeting tremor above, and the two are not the same cue "
               + "wearing different numbers. The tremor exists to be felt and not seen; a crash is the "
               + "one moment in this game where the frame is allowed to be visibly hit.")]
        [SerializeField] private float impactShake = 2.6f;

        [Tooltip("How fast an impact kick dies away, per second. High: a hit is an event with an end, "
               + "and a shake that outstays it reads as the camera having come loose.")]
        [SerializeField] private float impactShakeDecay = 6.5f;

        [Tooltip("Impact kick frequency, Hz. Deliberately lower than the tremor's — a structure ringing "
               + "rather than air buffeting.")]
        [SerializeField] private float impactShakeFrequency = 24f;

        [Header("Obstacles")]
        [Tooltip("Layers the camera will not sit inside. Leave empty to disable the check.")]
        [SerializeField] private LayerMask obstacleMask;

        [SerializeField] private float obstacleProbeRadius = 0.35f;

        private Camera cameraComponent;
        private Vector3 followVelocity;
        private Vector3 smoothedBackward;

        /// <summary>
        /// The camera measures acceleration itself rather than being handed the vehicle's.
        ///
        /// <para><see cref="Horizon.Core"/> has no references by design, and this class deliberately
        /// takes a bare <see cref="Transform"/> and <see cref="Rigidbody"/> so it can follow anything.
        /// Differentiating the velocity it already reads keeps that true and costs one subtraction —
        /// an interface to import the number would be more machinery for the same value.</para>
        /// </summary>
        private float smoothedAcceleration;

        /// <summary>Ceiling on the camera's own acceleration estimate, m/s².</summary>
        private const float AccelerationClamp = 8f;

        /// <summary>Ceiling on the lateral estimate, m/s². Above the grip of any car in the garage.</summary>
        private const float LateralClamp = 14f;

        /// <summary>How fast the FOV opens up, per second.</summary>
        private const float FovOpenRate = 7f;

        /// <summary>How fast it closes again. Deliberately far slower — see UpdateFieldOfView.</summary>
        private const float FovCloseRate = 1.8f;

        private float previousSpeed;
        private bool hasPreviousSpeed;

        /// <summary>
        /// Sideways acceleration in m/s^2, positive to the target's right, filtered.
        ///
        /// <para>Measured here rather than imported for the reason given on
        /// <see cref="smoothedAcceleration"/>: this class takes a bare Transform and Rigidbody so it can
        /// follow anything, and the velocity it already reads carries this too. The vehicle publishes a
        /// better number — <c>LateralG</c> is built from real yaw rate — but taking it would mean an
        /// interface, a push and a component to own it, for a cue that a subtraction already answers.
        /// </para>
        /// </summary>
        private float smoothedLateral;

        private Vector3 previousVelocity;
        private bool hasPreviousVelocity;

        /// <summary>
        /// The smoothed aim, before the tremor is added.
        ///
        /// <para>Kept apart from <c>transform.rotation</c> so the offset cannot feed itself: writing the
        /// shaken rotation back would make next frame's Slerp start from a shaken pose and smooth the
        /// tremor into the aim, which turns a vibration into a slow wander.</para>
        /// </summary>
        private Quaternion smoothedRotation = Quaternion.identity;

        /// <summary>
        /// How hard the rig is still ringing from the last impact, 0 to 1.
        ///
        /// <para><b>Kept apart from the buffeting tremor for the reason that one is kept apart from
        /// <c>transform.rotation</c>.</b> Folding an impact into <see cref="highSpeedShake"/> would put
        /// a crash through <see cref="shakeOnsetSpeedFraction"/> — so hitting a wall at 30 km/h, which is
        /// below the onset, would shake the camera by nothing at all. The two cues answer different
        /// questions and only share the line they are applied on.</para>
        /// </summary>
        private float impactRinging;

        /// <summary>Where in the ring's own noise this impact started, so two hits do not line up.</summary>
        private float impactSeed;

        /// <summary>
        /// The followed body's tail and roof, and how tall it is against the reference — see
        /// <see cref="SetBodyExtent"/>. Until that has been called the rig frames the reference body.
        /// </summary>
        private bool hasBodyExtent;

        private float bodyRear;

        private float bodyRoof;

        private float bodyScale = 1f;

        /// <summary>
        /// Tells the rig how big the car it follows is: how far its tail stands behind the target's origin,
        /// how far its roof stands above it, and how tall its hull is, metres.
        ///
        /// <para><b>The framing was tuned on one body and measured from the middle of it.</b> The
        /// distance, the height and the aim all hang off the target's origin, which is mid-wheelbase, so
        /// they are right for exactly the car they were set against. A 7.36 m pickup's tail stood a metre
        /// nearer the lens than the fastback's and its tail lamps were off the bottom of the frame; a van
        /// filled the view of the road ahead.</para>
        ///
        /// <para><b>So the reference framing is scaled about the corner where the body's tail meets its
        /// roof, by how much taller the body is.</b> Camera and aim both move, by the same similarity, so
        /// the pitch is unchanged and the back of a van comes out the same size in the frame as the back
        /// of the fastback — standing further off and higher, which is also what puts the road ahead back
        /// over its roof. For the reference body the scale is one and every term reduces to the plain
        /// distance, height and aim.</para>
        ///
        /// <para><b>The first version translated instead</b>: the reference offset from the tail and the
        /// roof, with the aim raised by the roof's difference. The pickup's lamps stayed on the bottom
        /// edge and the van and the off-roader went off it, because raising the aim lifts the whole view
        /// and a taller body then hangs out of the bottom of it. A translation cannot keep a picture when
        /// the thing in it is a different size; only a scale can.</para>
        ///
        /// <para>Pushed in rather than read, for the reason <see cref="Shake"/> is: this assembly has no
        /// references and follows a bare <see cref="Transform"/>. Call <see cref="SnapToTarget"/> after it
        /// when the swap should not be seen as a glide. A hull with no height — no body selected — leaves
        /// the reference framing in place rather than collapsing the rig onto the car.</para>
        /// </summary>
        public void SetBodyExtent(float rearBehindOrigin, float roofAboveOrigin, float hullHeight)
        {
            hasBodyExtent = hullHeight > 0.01f;
            bodyRear = rearBehindOrigin;
            bodyRoof = roofAboveOrigin;
            bodyScale = hasBodyExtent ? hullHeight / Mathf.Max(0.01f, referenceHeight) : 1f;
        }

        /// <summary>Assigns the follow target. Called by the scene bootstrap.</summary>
        public void SetTarget(Transform newTarget, Rigidbody newTargetBody = null)
        {
            target = newTarget;
            targetBody = newTargetBody;
            SnapToTarget();
        }

        /// <summary>
        /// Kicks the rig, as an impact of the given severity 0 to 1.
        ///
        /// <para><b>Pushed in rather than pulled, and that is the assembly layout rather than a
        /// preference.</b> <c>Horizon.Core</c> has no references by design and this class takes a bare
        /// <see cref="Transform"/> so it can follow anything — so it cannot ask a vehicle whether it has
        /// just hit something. <c>Horizon.Game</c> is where the camera and the car are both in scope,
        /// and <c>SpeedAtmosphere</c> is the existing example of exactly this shape.</para>
        ///
        /// <para>The strongest hit wins rather than the sum accumulating. A car scraping down a barrier
        /// reports a contact every few frames, and adding them would ring the camera harder the longer
        /// the scrape went on — which is the opposite of what is happening to the car.</para>
        /// </summary>
        public void Shake(float severity)
        {
            severity = Mathf.Clamp01(severity);
            if (severity <= impactRinging)
            {
                return;
            }

            impactRinging = severity;

            // Moved on every hit so a second impact does not resume the first one's waveform, which
            // would make two knocks a tenth of a second apart read as one long one.
            impactSeed = Random.value * 100f;
        }

        /// <summary>How many views there are to step through.</summary>
        public const int ViewCount = 4;

        private const float ChaseNearPlane = 0.3f;

        /// <summary>The dashboard is thirty centimetres from the lens.</summary>
        private const float MountedNearPlane = 0.05f;

        private CameraView view = CameraView.Near;
        private bool lookBack;
        private float cornerLook;
        private Vector3 bonnetMount = new Vector3(0f, 0.75f, 0.9f);
        private Vector3 driverMount = new Vector3(-0.4f, 0.55f, 0.1f);

        /// <summary>
        /// Which camera. Between the two behind the car the rig glides; to and from a fixed one it cuts,
        /// because the way between them leads through the back seat.
        /// </summary>
        public CameraView View
        {
            get => view;
            set
            {
                if (view == value)
                {
                    return;
                }

                bool cut = IsMounted || value == CameraView.Bonnet || value == CameraView.Driver;
                view = value;
                if (cut)
                {
                    SnapToTarget();
                }
            }
        }

        /// <summary>Looks behind for as long as it is set. A cut both ways, as a mirror is.</summary>
        public bool LookBack
        {
            get => lookBack;
            set
            {
                if (lookBack != value)
                {
                    lookBack = value;
                    SnapToTarget();
                }
            }
        }

        private bool IsMounted => view == CameraView.Bonnet || view == CameraView.Driver;

        /// <summary>Where the two fixed cameras stand on this body, from the target's origin.</summary>
        public void SetMounts(Vector3 bonnet, Vector3 driver)
        {
            bonnetMount = bonnet;
            driverMount = driver;
        }

        private float seatHeight;
        private float seatFieldOfView;

        /// <summary>
        /// Moves the driver's eye up by so many metres and widens their view by so many degrees. The
        /// player's own choice, added to what the car asks for.
        /// </summary>
        public void SetSeat(float height, float fieldOfView)
        {
            seatHeight = height;
            seatFieldOfView = fieldOfView;
        }

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            if (cameraComponent != null)
            {
                cameraComponent.fieldOfView = baseFieldOfView;
            }
        }

        private void Start()
        {
            SnapToTarget();
        }

        /// <summary>Jumps straight to the ideal pose, skipping the smoothing. Avoids a fly-in on load.</summary>
        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            smoothedBackward = -target.forward;
            followVelocity = Vector3.zero;

            // A respawn moves the car without accelerating it. Left alone, the next frame would
            // differentiate the whole of the old speed and fire every cue at once.
            smoothedAcceleration = 0f;
            previousSpeed = 0f;
            hasPreviousSpeed = false;

            smoothedLateral = 0f;
            previousVelocity = Vector3.zero;
            hasPreviousVelocity = false;
            cornerLook = 0f;

            if (cameraComponent == null)
            {
                cameraComponent = GetComponent<Camera>();
            }

            if (cameraComponent != null)
            {
                cameraComponent.nearClipPlane = IsMounted ? MountedNearPlane : ChaseNearPlane;
                cameraComponent.fieldOfView = WantedFieldOfView();
            }

            if (IsMounted || lookBack)
            {
                PlaceFixed();
                return;
            }

            Vector3 desired = ComputeDesiredPosition(out Vector3 aimPoint);
            smoothedRotation = Quaternion.LookRotation(aimPoint - desired, Vector3.up);
            transform.SetPositionAndRotation(desired, smoothedRotation);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            UpdateAcceleration();

            cornerLook = Mathf.Lerp(
                cornerLook, LateralFraction(), 1f - Mathf.Exp(-lookIntoCornerRate * Time.deltaTime));

            if (IsMounted || lookBack)
            {
                PlaceFixed();
                UpdateFieldOfView();
                return;
            }

            Vector3 desired = ComputeDesiredPosition(out Vector3 aimPoint);

            // Damping tightens as the car gets faster, so the rig stops trailing at speed.
            float smoothTime = Mathf.Lerp(
                positionSmoothTime, positionSmoothTimeAtSpeed, ShapedSpeedFraction());

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desired,
                ref followVelocity,
                smoothTime);

            Vector3 toAim = aimPoint - transform.position;
            if (toAim.sqrMagnitude > 0.0001f)
            {
                Quaternion wanted = Quaternion.LookRotation(toAim, Vector3.up);
                smoothedRotation = Quaternion.Slerp(
                    smoothedRotation,
                    wanted,
                    1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
            }

            transform.rotation = smoothedRotation * LeanOffset() * ShakeOffset() * ImpactOffset();

            UpdateFieldOfView();
        }

        /// <summary>
        /// Places a camera that is part of the car: the two fixed views, and the look back.
        ///
        /// <para>No smoothing on the position. The target is interpolated, and a lens thirty centimetres
        /// from a dashboard that lags by one of them is inside it.</para>
        /// </summary>
        private void PlaceFixed()
        {
            Vector3 ahead = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            Quaternion level = ahead.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(ahead, Vector3.up)
                : target.rotation;

            if (lookBack)
            {
                float rear = hasBodyExtent ? bodyRear : referenceRear;
                float roof = hasBodyExtent ? bodyRoof : referenceRoof;

                if (IsMounted)
                {
                    // From the tail, so there is no car in the way.
                    transform.SetPositionAndRotation(
                        target.TransformPoint(new Vector3(0f, roof * 0.8f, -rear - 0.1f)),
                        level * Quaternion.Euler(4f, 180f, 0f));
                    return;
                }

                // From in front of the car, looking over it at what is behind.
                float scale = hasBodyExtent ? bodyScale : 1f;
                Vector3 pivot = target.position + Vector3.up * roof;
                Vector3 desired = target.position + level * new Vector3(0f, 0f, rear + scale * 3.6f)
                                + Vector3.up * (roof + scale * 1.5f);
                desired = ResolveObstacles(pivot, desired);

                transform.SetPositionAndRotation(
                    desired, Quaternion.LookRotation(pivot - desired, Vector3.up) * Quaternion.Euler(-6f, 0f, 0f));
                return;
            }

            bool driver = view == CameraView.Driver;
            Vector3 mount = driver ? driverMount + Vector3.up * seatHeight : bonnetMount;
            Quaternion facing = Quaternion.Slerp(level, target.rotation, driver ? driverTilt : mountedTilt)
                                * Quaternion.Euler(driver ? driverPitch : 3f, mountedLook * cornerLook, 0f);

            transform.SetPositionAndRotation(
                target.TransformPoint(mount), facing * ShakeOffset() * ImpactOffset());
        }

        /// <summary>Flat speed as a 0..1 fraction of <see cref="fieldOfViewReferenceSpeed"/>.</summary>
        private float SpeedFraction()
        {
            if (targetBody == null)
            {
                return 0f;
            }

            Vector3 velocity = targetBody.linearVelocity;
            float speed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            return Mathf.Clamp01(speed / Mathf.Max(1f, fieldOfViewReferenceSpeed));
        }

        /// <summary>
        /// The speed fraction shaped so the cues bite hardest where they are needed most.
        ///
        /// <para>Straight speed is the wrong curve, and the reason is what the eye is doing. Below about
        /// 100 km/h the world supplies plenty of its own motion and the camera should stay out of the
        /// way; above it the frame fills with distant geometry that barely moves, and 200 km/h ends up
        /// looking like 120. A linear ramp spends most of its travel in the half of the range that did
        /// not need it and arrives at the top with nothing left.</para>
        ///
        /// <para>t^1.5 is gentler than linear at a potter, matches it through the middle, and puts the
        /// remaining half of its travel above 150 km/h. Written as t·√t because that is one square root
        /// against Pow's logarithm, in a method called every frame.</para>
        /// </summary>
        private float ShapedSpeedFraction()
        {
            float t = SpeedFraction();
            return t * Mathf.Sqrt(t);
        }

        /// <summary>
        /// Differentiates the target's flat speed into <see cref="smoothedAcceleration"/>, in m/s².
        ///
        /// <para>Flat speed rather than the full velocity, so cresting a rise is not read as braking.
        /// Unsigned along the direction of travel: reversing away from a standstill is a gain, and
        /// pretending otherwise would swing the rig the wrong way every time the car backs up.</para>
        /// </summary>
        private void UpdateAcceleration()
        {
            float deltaTime = Time.deltaTime;
            if (targetBody == null || deltaTime <= 0f)
            {
                smoothedAcceleration = 0f;
                smoothedLateral = 0f;
                hasPreviousVelocity = false;
                return;
            }

            Vector3 velocity = targetBody.linearVelocity;
            float speed = new Vector3(velocity.x, 0f, velocity.z).magnitude;

            if (!hasPreviousSpeed)
            {
                previousSpeed = speed;
                hasPreviousSpeed = true;
                UpdateLateral(new Vector3(velocity.x, 0f, velocity.z), deltaTime);
                return;
            }

            float raw = (speed - previousSpeed) / deltaTime;
            previousSpeed = speed;

            UpdateLateral(new Vector3(velocity.x, 0f, velocity.z), deltaTime);

            // Clamped before the filter: a kerb strike is real but it is not acceleration, and letting
            // the spike through would leave its tail in the frame for a tenth of a second afterwards.
            raw = Mathf.Clamp(raw, -AccelerationClamp, AccelerationClamp);

            smoothedAcceleration = Mathf.Lerp(
                smoothedAcceleration,
                raw,
                1f - Mathf.Exp(-accelerationSmoothing * deltaTime));
        }

        /// <summary>Acceleration as a signed 0..±1 fraction of <see cref="referenceAcceleration"/>.</summary>
        private float AccelerationFraction() =>
            Mathf.Clamp(smoothedAcceleration / Mathf.Max(0.01f, referenceAcceleration), -1f, 1f);

        /// <summary>
        /// Differentiates the flat velocity across the direction of travel, in m/s^2.
        ///
        /// <para>Across the <i>heading</i> rather than across the car's own right, so a car sideways in
        /// a drift is not reported as cornering hard: what this cue is about is the path bending, and a
        /// slide is the path going straight while the nose does not. Below walking pace there is no
        /// meaningful heading to measure against and the estimate is let go, or a car being nudged
        /// around a car park swings the rig.</para>
        /// </summary>
        private void UpdateLateral(Vector3 flatVelocity, float deltaTime)
        {
            if (!hasPreviousVelocity)
            {
                previousVelocity = flatVelocity;
                hasPreviousVelocity = true;
                return;
            }

            Vector3 change = (flatVelocity - previousVelocity) / deltaTime;
            previousVelocity = flatVelocity;

            float raw = 0f;
            if (flatVelocity.sqrMagnitude > velocityAlignSpeed * velocityAlignSpeed)
            {
                Vector3 heading = flatVelocity.normalized;
                raw = Vector3.Dot(change, Vector3.Cross(Vector3.up, heading));

                // Clamped before the filter, for the reason the longitudinal one is: a kerb strike is a
                // real sideways acceleration and it is not cornering.
                raw = Mathf.Clamp(raw, -LateralClamp, LateralClamp);
            }

            smoothedLateral = Mathf.Lerp(
                smoothedLateral, raw, 1f - Mathf.Exp(-corneringSmoothing * deltaTime));
        }

        /// <summary>Lateral acceleration as a signed 0..±1 fraction of the reference.</summary>
        private float LateralFraction() =>
            Mathf.Clamp(smoothedLateral / Mathf.Max(0.01f, referenceLateralAcceleration), -1f, 1f);

        /// <summary>
        /// A steady lean: the horizon rolls into a corner and the frame pitches with the throttle.
        ///
        /// <para>Kept apart from <see cref="ShakeOffset"/> and <see cref="ImpactOffset"/> and applied in
        /// the same chain, so none of the three can feed the smoothed aim. This one is sub-hertz where
        /// those are 11 and 24 Hz, which is the whole argument for it being allowed to roll at all.</para>
        /// </summary>
        private Quaternion LeanOffset()
        {
            float lateral = LateralFraction();
            float pitch = -accelerationPitch * AccelerationFraction();
            float roll = -corneringRoll * lateral;

            if (Mathf.Abs(pitch) < 0.0005f && Mathf.Abs(roll) < 0.0005f)
            {
                return Quaternion.identity;
            }

            return Quaternion.Euler(pitch, 0f, roll);
        }

        /// <summary>
        /// A small rotational tremor that fades in with speed — the rig being buffeted.
        ///
        /// <para>This is the one cue that says "fast" without moving the framing: FOV, rig height and
        /// damping all change what is composed, and past a point that becomes a look rather than a
        /// sensation. A tremor adds no composition at all, which is why it can carry the very top of
        /// the range where the others have run out of travel.</para>
        ///
        /// <para>Perlin rather than a sine, on two decorrelated lines: a sine at a fixed frequency beats
        /// against the frame rate and reads as a wobble with a period, which is worse than no shake.
        /// Noise has no period to find. Pitch and yaw only — rolling the horizon at speed reads as a
        /// crash, not as velocity.</para>
        /// </summary>
        private Quaternion ShakeOffset()
        {
            if (highSpeedShake <= 0f)
            {
                return Quaternion.identity;
            }

            float onset = Mathf.InverseLerp(shakeOnsetSpeedFraction, 1f, SpeedFraction());
            if (onset <= 0f)
            {
                return Quaternion.identity;
            }

            // Smoothstepped so the tremor arrives without a threshold the player could feel it cross.
            float amount = highSpeedShake * Mathf.SmoothStep(0f, 1f, onset);

            float t = Time.time * shakeFrequency;
            float pitch = (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f;
            float yaw = (Mathf.PerlinNoise(0f, t + 37f) - 0.5f) * 2f;

            return Quaternion.Euler(pitch * amount, yaw * amount, 0f);
        }

        /// <summary>
        /// The decaying kick from the last impact, and the tick that decays it.
        ///
        /// <para><b>Roll is included here where the tremor deliberately excludes it.</b> That comment
        /// says rolling the horizon at speed reads as a crash rather than as velocity — which is exactly
        /// the reading wanted when there has just been one. It is the cue that tells a bang apart from
        /// a bump in the road.</para>
        ///
        /// <para>Decayed in the same call that reads it, because this runs once per frame from
        /// <c>LateUpdate</c> and a separate tick would be a second place to forget.</para>
        /// </summary>
        private Quaternion ImpactOffset()
        {
            if (impactRinging <= 0.0005f)
            {
                impactRinging = 0f;
                return Quaternion.identity;
            }

            float amount = impactShake * impactRinging;

            float t = Time.time * impactShakeFrequency + impactSeed;
            float pitch = (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f;
            float yaw = (Mathf.PerlinNoise(0f, t + 53f) - 0.5f) * 2f;
            float roll = (Mathf.PerlinNoise(t + 91f, t) - 0.5f) * 2f;

            impactRinging *= Mathf.Exp(-impactShakeDecay * Time.deltaTime);

            return Quaternion.Euler(pitch * amount, yaw * amount, roll * amount);
        }

        private Vector3 ComputeDesiredPosition(out Vector3 aimPoint)
        {
            Vector3 velocity = targetBody != null ? targetBody.linearVelocity : Vector3.zero;
            Vector3 flatVelocity = new Vector3(velocity.x, 0f, velocity.z);
            float speed = flatVelocity.magnitude;

            // Blend from "behind the nose" to "behind the direction of travel" as speed rises. At
            // low speed, following velocity would let the camera whip around during manoeuvring.
            Vector3 wantedBackward = -target.forward;
            if (speed > 0.01f)
            {
                float alignment = Mathf.Clamp01(speed / Mathf.Max(0.01f, velocityAlignSpeed));
                Vector3 travelBackward = -flatVelocity / speed;

                // Reversing must not put the camera in front of the car.
                if (Vector3.Dot(travelBackward, -target.forward) > 0f)
                {
                    wantedBackward = Vector3.Slerp(wantedBackward, travelBackward, alignment);
                }
            }

            smoothedBackward = Vector3.Slerp(
                smoothedBackward,
                wantedBackward,
                1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));

            // Camera and aim point drop together. Lowering only the camera would tip the framing
            // *upward* — the aim stays at lookHeight while the eye sinks toward it — so the lower the
            // camera got, the less road surface was left in the frame. Which is the opposite of the
            // point: the road is the thing whose motion is being read.
            float heightDrop = heightDropAtSpeed * ShapedSpeedFraction();

            // The reference framing, scaled about the followed body's tail-top corner — see SetBodyExtent.
            // The aim is scaled with the camera, so for a longer body it sits a little ahead of the origin.
            float rear = hasBodyExtent ? bodyRear : referenceRear;
            float roof = hasBodyExtent ? bodyRoof : referenceRoof;
            float scale = hasBodyExtent ? bodyScale : 1f;
            float aimAhead = scale * referenceRear - rear;
            float aimHeight = roof + scale * (lookHeight - referenceRoof);

            Vector3 pivot = target.position - smoothedBackward * aimAhead
                          + Vector3.up * (aimHeight - heightDrop);
            aimPoint = pivot + flatVelocity * lookAheadTime
                     + Vector3.Cross(smoothedBackward, Vector3.up) * (lookIntoCorner * cornerLook);

            // Under power the rig falls back and the car pulls away from the camera; braking draws it
            // in. Half the travel on the braking side, because the frame closing is the more noticeable
            // of the two directions.
            float acceleration01 = AccelerationFraction();
            bool far = view == CameraView.Far;
            float rigDistance = rear + scale * (distance * (far ? farDistance : 1f) - referenceRear)
                + accelerationDistanceGain
                * (acceleration01 > 0f ? acceleration01 : acceleration01 * 0.5f);

            float rigHeight = roof + scale * (height * (far ? farHeight : 1f) - referenceRoof) - heightDrop;

            // The rig swings towards the outside of the corner. The aim point is deliberately left
            // where it is, so this changes where the camera is standing and not what it is looking at —
            // a corner throws the camera wide, it does not make it look somewhere else.
            Vector3 across = Vector3.Cross(Vector3.up, smoothedBackward);
            Vector3 swing = across * (corneringOffset * LateralFraction());

            Vector3 desired = target.position + smoothedBackward * rigDistance
                            + Vector3.up * rigHeight + swing;

            return ResolveObstacles(pivot, desired);
        }

        /// <summary>Pulls the camera in if geometry sits between it and the car.</summary>
        private Vector3 ResolveObstacles(Vector3 pivot, Vector3 desired)
        {
            if (obstacleMask.value == 0)
            {
                return desired;
            }

            Vector3 direction = desired - pivot;
            float length = direction.magnitude;
            if (length < 0.01f)
            {
                return desired;
            }

            direction /= length;

            if (Physics.SphereCast(
                    pivot,
                    obstacleProbeRadius,
                    direction,
                    out RaycastHit hit,
                    length,
                    obstacleMask,
                    QueryTriggerInteraction.Ignore))
            {
                return pivot + direction * Mathf.Max(0.5f, hit.distance);
            }

            return desired;
        }

        private void UpdateFieldOfView()
        {
            if (cameraComponent == null)
            {
                return;
            }

            float wanted = WantedFieldOfView();

            // Asymmetric, and this is the whole point of the change rather than a detail of it. Opening
            // promptly under power and closing slowly on the overrun is what turns a lift-off into
            // something the player sees relax; the symmetric rate it replaces made both directions
            // equally unnoticeable.
            float rate = wanted > cameraComponent.fieldOfView ? FovOpenRate : FovCloseRate;

            cameraComponent.fieldOfView = Mathf.Lerp(
                cameraComponent.fieldOfView,
                wanted,
                1f - Mathf.Exp(-rate * Time.deltaTime));
        }

        /// <summary>The field of view this speed and this acceleration ask for, unsmoothed.</summary>
        private const float PushGain = 5.5f;

        /// <summary>0 to 1: something is shoving the car from behind. Opens the lens a little further.</summary>
        public float Push01 { get; set; }

        private float WantedFieldOfView()
        {
            float speedGain = maxFieldOfViewGain * ShapedSpeedFraction() + PushGain * Push01;

            // The second term is the one that makes acceleration visible. Speed alone changes smoothly,
            // so a frame driven by it is never seen changing; this one is only there while the car is
            // actually gaining, which is exactly when there is something to say.
            float acceleration01 = AccelerationFraction();
            float accelerationGain = acceleration01 > 0f
                ? accelerationFieldOfViewGain * acceleration01
                : brakingFieldOfViewLoss * acceleration01;

            if (view == CameraView.Driver)
            {
                return driverFieldOfView + seatFieldOfView + 0.35f * (speedGain + accelerationGain);
            }

            return IsMounted
                ? mountedFieldOfView + 0.6f * (speedGain + accelerationGain)
                : baseFieldOfView + speedGain + accelerationGain;
        }
    }
}
