using Horizon.Input;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Switches the headlights on when it gets dark and brightens the tail lights under braking.
    ///
    /// Reads the time of day from <see cref="RenderSettings.sun"/> rather than from
    /// <c>Horizon.Atmosphere</c>. The sun intensity is already the thing that decides whether it looks
    /// like night, and going through RenderSettings keeps this module free of a dependency that would
    /// point the wrong way up the assembly list.
    /// </summary>
    public sealed class VehicleLights : MonoBehaviour
    {
        [Tooltip("Realtime headlight beams. Kept to two — additional realtime lights are the most "
               + "expensive thing on this car for a mobile GPU.")]
        [SerializeField] private Light[] headlights = new Light[0];

        [Tooltip("Renderer carrying the body mesh, so the light submeshes can be made to glow.")]
        [SerializeField] private Renderer bodyRenderer;

        [Tooltip("Submesh index of the headlight panels on the body mesh.")]
        [SerializeField] private int headlightMaterialIndex = 2;

        [Tooltip("Submesh index of the reversing lenses, which are carved out of the tail clusters.")]
        [SerializeField] private int reverseMaterialIndex = 5;

        [Tooltip("What a reversing lamp looks like lit. White, because it is the one lamp on this car "
               + "that is — and bright enough to bloom, which is what the tone map and the bloom "
               + "together were put in for.")]
        [SerializeField] private Color reverseColor = new Color(1f, 0.97f, 0.90f);

        [Tooltip("Its brightness lit and unlit. Off is under 1 and deliberately not dark: the lens sits "
               + "inside the red tail-light unit now, and an unlit reversing lens there is clear glass in "
               + "front of a reflector. At 0.22 — the value it had while it stood on the tail panel by "
               + "itself, where reading as the panel was the point — it came out darker than the red "
               + "beside it and read as a dead segment of the lamp.")]
        [SerializeField] private float reverseGlow = 2.6f;

        [SerializeField] private float reverseOffGlow = 0.55f;

        [Tooltip("Submesh index of the left indicator; the right one is after it. Only a modelled car has them.")]
        [SerializeField] private int indicatorMaterialIndex = 9;

        [SerializeField] private Color indicatorColor = new Color(1f, 0.42f, 0.03f);
        [SerializeField] private float indicatorGlow = 3.0f;
        [SerializeField] private float indicatorOffGlow = 0.42f;

        [Tooltip("Submesh index of the tail light panels.")]
        [SerializeField] private int taillightMaterialIndex = 3;

        [Header("Night detection")]
        [Tooltip("Sun intensity below which the headlights come on.")]
        [SerializeField] private float nightSunIntensity = 0.35f;

        [Tooltip("Sun intensity the lights stay on until. The gap to nightSunIntensity is hysteresis — "
               + "without it, dusk sits on the threshold and the lamps flicker.")]
        [SerializeField] private float dawnSunIntensity = 0.45f;

        [Tooltip("Shared cover probe. Found automatically if left empty.")]
        [SerializeField] private VehicleCover cover;

        [Tooltip("The controller, for telling braking apart from reversing. Found automatically.")]
        [SerializeField] private VehicleController controller;

        [Header("Lamp brightness")]
        [SerializeField] private Color headlightColor = new Color(1f, 0.96f, 0.84f);
        [SerializeField] private Color taillightColor = new Color(1f, 0.10f, 0.06f);

        [Tooltip("Tail light glow while coasting.")]
        [SerializeField] private float taillightIdleGlow = 0.5f;

        [Tooltip("Tail light glow at full brake.")]
        [SerializeField] private float taillightBrakeGlow = 3.2f;

        [Tooltip("Headlight lens brightness once lit.")]
        [SerializeField] private float headlightGlow = 2.4f;

        [Tooltip("Headlight lens brightness while off — dark glass, not black.")]
        [SerializeField] private float headlightOffGlow = 0.35f;

        /// <summary>
        /// The lamp lenses are unlit materials, so their brightness *is* their base colour — driven
        /// above 1 it reads as a lit lamp and blooms. This used to write _EmissionColor into URP Lit
        /// materials, which silently did nothing because the _EMISSION keyword would not stay on the
        /// asset. Unlit needs no keyword, so there is nothing left to go wrong.
        /// </summary>
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private MaterialPropertyBlock headlightBlock;
        private MaterialPropertyBlock taillightBlock;
        private float smoothedBrake;
        private float reverseAmount;
        private MaterialPropertyBlock reverseBlock;
        private float headlightAmount;
        private MaterialPropertyBlock indicatorBlock;
        private VehicleSignals signals;
        private float leftAmount;
        private float rightAmount;

        /// <summary>True while the headlights are lit.</summary>
        public bool HeadlightsOn { get; private set; }

        private float flashedAt = -10f;

        /// <summary>Twice with the full beam: come on, then.</summary>
        public void Flash() => flashedAt = Time.time;

        /// <summary>What the headlamps are filled with: the lens and the light it throws.</summary>
        public Color LampColour
        {
            get => headlightColor;
            set
            {
                headlightColor = value;
                foreach (Light beam in headlights)
                {
                    if (beam != null)
                    {
                        beam.color = value;
                    }
                }
            }
        }

        private void Awake()
        {
            headlightBlock = new MaterialPropertyBlock();
            taillightBlock = new MaterialPropertyBlock();

            if (cover == null)
            {
                cover = GetComponentInParent<VehicleCover>();
            }

            if (controller == null)
            {
                controller = GetComponentInParent<VehicleController>();
            }

            signals = GetComponentInParent<VehicleSignals>();
        }

        private void Update()
        {
            HeadlightsOn = IsDark() || (cover != null && cover.IsCovered);
            float flash = Time.time - flashedAt;
            bool flashing = flash < 0.6f;
            if (flashing)
            {
                // Twice: on by day, and by night off and on again.
                bool pulse = flash % 0.3f < 0.17f;
                HeadlightsOn = pulse != HeadlightsOn;
                headlightAmount = pulse ? 1.6f : 0f;
            }

            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null && headlights[i].enabled != HeadlightsOn)
                {
                    headlights[i].enabled = HeadlightsOn;
                }
            }

            if (bodyRenderer == null)
            {
                return;
            }

            // The lenses follow the eased cover amount rather than the beams' on/off, so driving into a
            // bore brings them up over the portal instead of snapping at one frame. EngineAudio already
            // reads the same eased value for its reverb, from the same probe.
            float lit = HeadlightsOn ? 1f : 0f;
            if (cover != null)
            {
                lit = Mathf.Max(lit, cover.CoverAmount);
            }

            headlightAmount = flashing ? headlightAmount : Mathf.MoveTowards(headlightAmount, lit, 3f * Time.deltaTime);

            // The brake pedal doubles as reverse below walking pace, and the controller is the only
            // thing that knows which of the two is happening. Reading the raw pedal lit the brake lamps
            // at full glow while reversing out of a parking spot.
            float brake = controller != null
                ? controller.BrakeInput
                : Mathf.Clamp01(DriveInput.Current.Brake);

            // Ease the brake glow so tapping the brake does not strobe.
            smoothedBrake = Mathf.MoveTowards(smoothedBrake, Mathf.Clamp01(brake), 6f * Time.deltaTime);

            // <b>Read off the controller and never off the pedal.</b> The brake pedal doubles as reverse
            // below walking pace, so a lamp driven by the pedal would light every time anybody stopped —
            // which is the fault recorded a dozen lines above about the brake lamps, and it is waiting
            // here for exactly the same reason. IsReversing is the one thing that can tell the two
            // apart.
            //
            // Eased faster than the brake: a reversing lamp is a state rather than a pressure, and what
            // it has to do is come on decisively when the car changes direction.
            float reversing = controller != null && controller.IsReversing ? 1f : 0f;
            reverseAmount = Mathf.MoveTowards(reverseAmount, reversing, 8f * Time.deltaTime);

            // A filament takes a moment to come and to go.
            int side = signals != null && signals.Lit ? signals.Indicating : 0;
            leftAmount = Mathf.MoveTowards(leftAmount, side < 0 ? 1f : 0f, 14f * Time.deltaTime);
            rightAmount = Mathf.MoveTowards(rightAmount, side > 0 ? 1f : 0f, 14f * Time.deltaTime);

            PushLampGlow();
        }

        private void PushIndicator(int slot, float amount)
        {
            indicatorBlock.SetColor(BaseColorId, indicatorColor * Mathf.Lerp(indicatorOffGlow, indicatorGlow, amount));
            bodyRenderer.SetPropertyBlock(indicatorBlock, slot);
        }

        /// <summary>
        /// Writes the current lamp brightness onto the body renderer's two lens slots.
        ///
        /// <para>Split out of <see cref="Update"/> so <see cref="SetBody"/> can push it the instant a
        /// body is swapped in. A property block lives on the renderer, not on this component, so a newly
        /// activated body has never been written to and draws its lenses at the material's flat authored
        /// colour — one frame of a car whose headlights are off at midnight.</para>
        /// </summary>
        private void PushLampGlow()
        {
            if (bodyRenderer == null)
            {
                return;
            }

            // Lazily, because SetBody can be called before Awake has run.
            headlightBlock ??= new MaterialPropertyBlock();
            taillightBlock ??= new MaterialPropertyBlock();
            reverseBlock ??= new MaterialPropertyBlock();
            indicatorBlock ??= new MaterialPropertyBlock();

            float tailGlow = Mathf.Lerp(taillightIdleGlow, taillightBrakeGlow, smoothedBrake);
            taillightBlock.SetColor(BaseColorId, taillightColor * tailGlow);
            bodyRenderer.SetPropertyBlock(taillightBlock, taillightMaterialIndex);

            float headGlow = Mathf.LerpUnclamped(headlightOffGlow, headlightGlow, headlightAmount);
            headlightBlock.SetColor(BaseColorId, headlightColor * headGlow);
            bodyRenderer.SetPropertyBlock(headlightBlock, headlightMaterialIndex);

            // Guarded on the slot count, because a body that folded its lamps away has no such slot —
            // and SetPropertyBlock past the end of the materials array throws. Every player body is
            // built uncompacted so this is always true today; the guard is for the day one is not.
            int slots = SlotCount();
            if (indicatorMaterialIndex + 1 < slots)
            {
                PushIndicator(indicatorMaterialIndex, leftAmount);
                PushIndicator(indicatorMaterialIndex + 1, rightAmount);
            }

            if (reverseMaterialIndex < slots)
            {
                float reverseLevel = Mathf.Lerp(reverseOffGlow, reverseGlow, reverseAmount);
                reverseBlock.SetColor(BaseColorId, reverseColor * reverseLevel);
                bodyRenderer.SetPropertyBlock(reverseBlock, reverseMaterialIndex);
            }
        }

        /// <summary>Counted once a body: sharedMaterials hands out a new array each time it is asked.</summary>
        private int SlotCount()
        {
            if (counted != bodyRenderer)
            {
                counted = bodyRenderer;
                slotCount = bodyRenderer.sharedMaterials.Length;
            }

            return slotCount;
        }

        private Renderer counted;
        private int slotCount;

        /// <summary>
        /// Points the lamps at a different body — the renderer whose lens submeshes to glow, and the
        /// beams that belong to it.
        ///
        /// <para>Called by <c>VehicleBodySet</c> when the player picks another car. The submesh indices
        /// are deliberately <i>not</i> parameters: every player body is built uncompacted by
        /// <c>CarMeshBuilder.BuildBody</c>, so the lenses are at 2 and 3 on all five. Only a body built
        /// through the traffic path would need them looked up, and a player body must never be.</para>
        ///
        /// <para>The old beams are switched off on the way past. They belong to a GameObject that is
        /// about to be deactivated, so they would go dark anyway — but not until the deactivation
        /// happens, and doing it here means the order of the two does not matter.</para>
        /// </summary>
        public void SetBody(Renderer renderer, Light[] beams)
        {
            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null)
                {
                    headlights[i].enabled = false;
                }
            }

            bodyRenderer = renderer;
            headlights = beams ?? new Light[0];

            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null)
                {
                    headlights[i].enabled = HeadlightsOn;
                }
            }

            PushLampGlow();
        }

        /// <summary>
        /// Night from the sun's own intensity rather than from the clock, with hysteresis: the lights
        /// come on below <see cref="nightSunIntensity"/> and only go off again above
        /// <see cref="dawnSunIntensity"/>. A single threshold sits right in the middle of dusk, where
        /// the sun is changing slowly, and the lamps chatter across it for minutes.
        /// </summary>
        private bool IsDark()
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                return false;
            }

            if (!sun.enabled)
            {
                return true;
            }

            float threshold = HeadlightsOn ? dawnSunIntensity : nightSunIntensity;
            return sun.intensity < threshold;
        }

    }
}
