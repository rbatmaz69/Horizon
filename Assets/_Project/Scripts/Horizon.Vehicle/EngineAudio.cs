using Horizon.Core;
using Horizon.Input;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Engine sound, synthesised at runtime — the project carries no audio files, and a generated
    /// harmonic stack is both cheaper and more controllable than a recorded loop.
    ///
    /// All of it is generated in code — the engine voices at <c>Awake</c> and again whenever the player changes
    /// car, see <c>RebuildClips</c> and <see cref="EngineSynth"/>; the rest once, because none of it depends on
    /// which engine is fitted:
    ///
    /// <list type="bullet">
    /// <item><b>Two engine voices</b> — the same note played with a different amount of anger, crossfaded
    /// on load. An engine being worked does not get louder so much as it gets <i>rougher</i>, and no gain
    /// curve on a single clip reproduces that. Each, and the pipe behind it, is a pair for low and high revs.
    /// Revs come from the drivetrain's own gearbox, because the drop on each upshift is most of what makes it
    /// sound like a car.</item>
    /// <item><b>The exhaust</b> — a bang on a hard upshift and a crackle on lift-off, both gated so
    /// they stay events rather than tics.</item>
    /// <item><b>The turbo</b> — a whistle tracking boost and a dump valve when the throttle shuts, both
    /// silent unless the car's config says it has a turbocharger. This is the layer that separates the
    /// two Japanese coupés from the six-cylinder saloon they otherwise share a firing order with.</item>
    /// <item><b>Tyre squeal</b> — on how far the car is sliding rather than how fast it is going, which
    /// is what makes the friction circle audible instead of merely visible.</item>
    /// </list>
    ///
    /// <para><b>What is per car and what is not.</b> Everything about the <i>engine</i> — its firing
    /// note, its rumble, its rolloff, its pitch range, its turbo — comes from <c>VehicleConfig</c>, so a
    /// new car is a new asset and not new code. The thresholds in this file are about the model rather
    /// than the machine: what counts as a hard shift, how long a valve waits before it may speak again.
    /// Those are the same on every car because they describe the rules, not the engine.</para>
    ///
    /// <para><b>There was a wind layer and it was removed on purpose.</b> A speed-driven wind bed
    /// rose with the square of speed and swept its pitch from 0.85 to 1.3 as it went, so every
    /// acceleration came with a whoosh over the engine — which is what it sounds like from outside a
    /// car, not from in one. Wind that only appears when the car is already fast, or that ducks under
    /// throttle, was considered and is worse: the first is a layer you never hear and the second
    /// swells when you lift off, which is backwards. If wind comes back it should come back as
    /// something the player can hear *through*, not over.</para>
    ///
    /// <para><b>It came back once, as a place rather than as a speed, and it was removed again.</b> A
    /// world-ambience layer put wind on the mountains, water at the shores, birds in the woods and
    /// insects in the night, none of it driven by anything the driver did — which is exactly what the
    /// paragraph above asks for, and it was still wrong. Wind and water together were irritating under
    /// an engine however carefully they were separated from each other, and birdsong with nothing
    /// visible to have made it read as a notification arriving rather than as a wood. The rule that
    /// came out of it is on the audio section of <c>CLAUDE.md</c>: the car is the subject, so anything
    /// in this mix that is not the car is competing with it, and what conveys the world is what the car
    /// does in it — the tyres, the body, the roof overhead.</para>
    ///
    /// <para>The turbo whistle is the layer most likely to be mistaken for that one coming back, and
    /// the reasons it is not are set out on <c>VehicleConfig.TurboWhistle</c> — chiefly that it is
    /// driven by boost rather than by road speed, so it dies the moment the driver lifts.</para>
    /// </summary>
    public sealed class EngineAudio : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;

        [Tooltip("The off-load voice: the engine cruising or trailing.")]
        [SerializeField] private AudioSource engineSource;

        [Tooltip("The on-load voice, crossfaded against the other one. Same clip length, same pitch — "
               + "what differs is the harmonic content, which is what makes an engine sound like it is "
               + "working rather than merely loud.")]
        [SerializeField] private AudioSource engineLoadSource;

        [Tooltip("One-shots: the bang on a hard upshift, the crackle on overrun, the dump valve.")]
        [SerializeField] private AudioSource exhaustSource;

        [Tooltip("The continuous exhaust note, looping — the firing pulses through the pipe's low "
               + "resonances and nothing else. Behind the driver, where an exhaust is.")]
        [SerializeField] private AudioSource exhaustToneSource;

        [Header("The same three at high revs")]
        [SerializeField] private AudioSource engineHighSource;
        [SerializeField] private AudioSource engineLoadHighSource;
        [SerializeField] private AudioSource exhaustToneHighSource;

        [Header("One-shots and tyres")]
        [Tooltip("The gearbox taking the next gear. On its own source because it is pitched.")]
        [SerializeField] private AudioSource shiftSource;

        [Tooltip("The scrub of a tyre that is well past its limit, under the squeal.")]
        [SerializeField] private AudioSource skidSource;

        [Tooltip("Tyre squeal, looping, driven by how far the car is sliding.")]
        [SerializeField] private AudioSource tyreSource;

        [Tooltip("The turbo's whistle, looping, driven by boost. Silent on a naturally aspirated car — "
               + "see VehicleConfig.TurboWhistle.")]
        [SerializeField] private AudioSource turboSource;

        [Header("Engine")]
        [SerializeField] private float idleVolume = 0.24f;
        [SerializeField] private float loadVolume = 0.52f;

        [Tooltip("How fast revs follow the wheels. Deliberately slow: a heavy flywheel takes its time, "
               + "and the lag is a large part of why the car sounds big.")]
        [SerializeField] private float revSmoothing = 4.5f;

        [Tooltip("Longitudinal acceleration in m/s² that counts as the engine working flat out. A "
               + "traction-limited launch is about 8.")]
        [SerializeField] private float loadReferenceAcceleration = 6f;

        [Tooltip("How much of the load blend comes from the car actually gaining speed, 0 to 1.\n\n"
               + "Load used to be throttle and revs only — intent and engine speed, neither of which "
               + "knows whether the car is going anywhere. Pulling away on the flat and leaning on the "
               + "throttle against a hill sounded identical, which is the one comparison where an engine "
               + "has something to say.")]
        [Range(0f, 1f)]
        [SerializeField] private float accelerationLoadWeight = 0.3f;

        [Tooltip("How far the engine note falls while the box is between gears, as a fraction of the "
               + "idle-to-redline span. The gearbox has cut the drive, so the engine is spinning down "
               + "against nothing — hearing that fall is what makes a shift an event rather than a gap.")]
        [Range(0f, 0.3f)]
        [SerializeField] private float shiftPitchDrop = 0.08f;

        [Header("Under cover")]
        [Tooltip("Shared cover probe. Found automatically if left empty.")]
        [SerializeField] private VehicleCover cover;

        [Tooltip("The hall round the car, faded in under cover. This is what actually sells being inside a "
               + "tunnel — more than the darkness does.")]
        [SerializeField] private AudioReverbZone hall;

        [Tooltip("How much louder the engine gets with walls around it.")]
        [SerializeField] private float coveredEngineBoost = 0.3f;

        [Header("Exhaust")]
        [Tooltip("Ceiling for the continuous exhaust layer, in the same relationship to the config's "
               + "ExhaustLevel that whistleVolume has to TurboWhistle: this is the mix decision, that "
               + "one is the car's share of it.")]
        [Range(0f, 1f)] [SerializeField] private float exhaustVolume = 0.62f;

        [Tooltip("An upshift bangs only if the throttle is at least this far open. A gentle change "
               + "through town should be silent — a car that barks on every shift stops being a car "
               + "with a temper and becomes a car with a tic.")]
        [Range(0f, 1f)] [SerializeField] private float bangThrottle = 0.75f;

        [Tooltip("...and only above this fraction of the redline. The two together are what 'a hard "
               + "shift' means.")]
        [Range(0f, 1f)] [SerializeField] private float bangRevs = 0.62f;

        [SerializeField] private float bangVolume = 0.55f;

        [Tooltip("Lift off above this fraction of the redline and the exhaust crackles for as long as "
               + "the revs stay up.")]
        [Range(0f, 1f)] [SerializeField] private float overrunRevs = 0.60f;

        [Tooltip("Average seconds between overrun pops. Jittered per pop, because a metronome does not "
               + "sound like an exhaust.")]
        [SerializeField] private float overrunInterval = 0.11f;

        [SerializeField] private float overrunVolume = 0.22f;

        [Tooltip("The gearbox itself. Quiet: it is there to give a gear change an edge, not to be listened to.")]
        [Range(0f, 1f)] [SerializeField] private float shiftVolume = 0.20f;

        [Header("Turbo")]
        [Tooltip("Ceiling for the whistle: what a car with TurboWhistle = 1 reaches at full boost.\n\n"
               + "The split is deliberate. This is a mix decision and is the same for every car; the "
               + "config's TurboWhistle is that car's fraction of it. Without a ceiling here the biggest "
               + "turbo in the game would peak at 1.0 against an engine that tops out at 0.80, so the "
               + "car most defined by its engine would be the one you could not hear it in.")]
        [Range(0f, 1f)] [SerializeField] private float whistleVolume = 0.45f;

        [Tooltip("Ceiling for the dump valve, in the same relationship to BlowOffLevel. Kept just under "
               + "the shift bang's 0.55: the valve is the louder event on a turbocharged car but it "
               + "should not be the loudest thing the car does.")]
        [Range(0f, 1f)] [SerializeField] private float blowOffVolume = 0.48f;

        [Tooltip("Boost has to have been at least this high for shutting the throttle to be worth a "
               + "dump-valve report. Below it there is nothing in the pipes to dump, and a valve that "
               + "chirps every time you come off the throttle in traffic is a tic, exactly like an "
               + "exhaust that bangs on every shift.")]
        [Range(0f, 1f)] [SerializeField] private float blowOffBoost = 0.42f;

        [Tooltip("Throttle below which the valve counts as shut.")]
        [Range(0f, 0.5f)] [SerializeField] private float blowOffThrottle = 0.12f;

        [Tooltip("Seconds before it may fire again. A gear change is a lift and a shift arriving one "
               + "frame apart, and without this it is two reports.")]
        [SerializeField] private float blowOffCooldown = 0.30f;

        [Header("Tyres")]
        [Tooltip("Sideways speed at the rear axle, m/s, at which the squeal is at full volume.\n\n"
               + "Down from 6 when the car became an arcade car. A tyre at its limit is sliding by "
               + "about tan(peak slip angle) times road speed, which for a six-degree tyre is a tenth "
               + "of it — so at 55 km/h a car right on the edge of its grip was reaching a quarter of "
               + "this figure, and the volume goes as the square, which is silence. The car got harder "
               + "to unstick and the sound of being at the limit went with it, which is the wrong way "
               + "round: the more planted the car, the more the driver needs telling where the edge "
               + "is.\n\n"
               + "A deliberate slide is far past this and saturates, which is correct — a handbrake "
               + "turn should be the loudest thing the tyres do.")]
        [SerializeField] private float squealFullSlip = 3.5f;

        [SerializeField] private float squealVolume = 0.34f;

        [SerializeField] private float skidVolume = 0.40f;

        private const int SampleRate = 44100;

        private float revs;
        private float smoothedThrottle;
        private float load;

        /// <summary>Was the box between gears last frame, so a shift can be caught on its first one.</summary>
        private bool wasShifting;

        private float overrunTimer;

        /// <summary>Boost in the plenum, 0-1. Not a pressure in bar — a fraction of what this turbo makes.</summary>
        private float boostPressure;

        /// <summary>So the dump valve fires on the edge of the lift rather than for every frame after it.</summary>
        private bool wasOnBoost;

        private float blowOffTimer;

        /// <summary>Own xorshift stream, so the crackle does not depend on what else rolled a die.</summary>
        private uint random = 0x51ED2701u;

        private AudioClip bangClip;

        private AudioClip shiftClip;

        /// <summary>
        /// The engine's six clips, kept so that <see cref="RebuildClips"/> can destroy them. A generated
        /// <c>AudioClip</c> is an engine object and not managed memory, and somebody swapping cars in the
        /// garage would leak a few megabytes of them in a minute.
        /// </summary>
        private readonly AudioClip[] voices = new AudioClip[VoiceCount];

        private readonly AudioSource[] voiceSources = new AudioSource[VoiceCount];

        private const int VoiceCount = 6;

        private EngineVoiceSpec spec;

        /// <summary>What the worker is building, or has built. Replaced when another car is asked for.</summary>
        private volatile VoiceJob job;

        private float lowFiring = 1f;
        private float highFiring = 1f;

        private float settled;
        private float squeal;
        private float skid;

        private AudioClip blowOffClip;

        /// <summary>Current revs, 0-1. Useful for a HUD later.</summary>
        public float Revs => revs;

        /// <summary>Selected gear, straight from the drivetrain. There is no separate audio gearbox.</summary>
        public int Gear => vehicle != null ? vehicle.Gear : 1;

        /// <summary>
        /// Boost in the plenum, 0-1 — a fraction of what this turbo makes, not a pressure in bar.
        ///
        /// <para><b>Published rather than modelled twice.</b> <c>BoostGauge</c> draws this, and the
        /// alternative was a boost model of its own somewhere in <c>Horizon.Game</c> or in the
        /// drivetrain. <see cref="UpdateTurbo"/> sets out at length why the number lives here; what
        /// matters for a reader is that the needle and the whistle are then the same number, so a
        /// dial that says the turbo is on song cannot disagree with an engine that sounds like it is
        /// not. It is zero, always, on a car <see cref="VehicleConfig.IsTurbocharged"/> rejects.</para>
        ///
        /// <para>Already smoothed — it is an exponential chase at the car's own spool rate, driven
        /// from this component's <c>Update</c> and therefore frame-paced. <b>A reader should not
        /// smooth it again:</b> that would be lag the car does not have, and collapse is four times
        /// as fast as build precisely so a lift reads as a lift.</para>
        /// </summary>
        public float Boost01 => boostPressure;

        /// <summary>How hard the engine is being worked, 0 to 1. The music steps back for it.</summary>
        public float Load => load;

        private void Awake()
        {
            if (vehicle == null)
            {
                vehicle = GetComponentInParent<VehicleController>();
            }

            if (cover == null)
            {
                cover = GetComponentInParent<VehicleCover>();
            }

            voiceSources[0] = engineSource;
            voiceSources[1] = engineHighSource;
            voiceSources[2] = engineLoadSource;
            voiceSources[3] = engineLoadHighSource;
            voiceSources[4] = exhaustToneSource;
            voiceSources[5] = exhaustToneHighSource;
            RebuildClips();

            if (skidSource != null)
            {
                skidSource.clip = BuildSkidClip();
                skidSource.loop = true;
                AudioLevels.SetVehicleVolume(skidSource, 0f);
                skidSource.Play();
            }

            if (tyreSource != null)
            {
                tyreSource.clip = BuildSquealClip();
                tyreSource.loop = true;
                AudioLevels.SetVehicleVolume(tyreSource, 0f);
                tyreSource.Play();
            }

            // Always playing, at zero on a car with no turbo. Starting and stopping the source on
            // demand would put the whistle's phase wherever the clip happened to be left, and a tone
            // restarting mid-cycle is a click on the one layer in this file with an actual pitch.
            if (turboSource != null)
            {
                turboSource.clip = BuildTurboClip();
                turboSource.loop = true;
                AudioLevels.SetVehicleVolume(turboSource, 0f);
                turboSource.Play();
            }

            // Built once and fired with PlayOneShot, so overlapping pops mix instead of cutting each
            // other off — an overrun is several bangs deep.
            bangClip = BuildBangClip();
            blowOffClip = BuildBlowOffClip();
            shiftClip = BuildShiftClip();
        }

        /// <summary>
        /// How long the note takes to die when the tank runs out, seconds.
        ///
        /// <para><b>A fade, not a cut.</b> Every source here is a looping waveform, and dropping a
        /// periodic signal to zero part-way through a cycle is a click — the same fact the whole file
        /// is built around, and the reason the drone is a whole number of cycles at the sample rate.
        /// A third of a second is an engine dying; much longer and it is an engine being turned down.
        /// The same ramp runs backwards when the tank is filled, which is a plausible restart.</para>
        /// </summary>
        private const float IgnitionFade = 0.35f;

        private float runGain = 1f;

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            float throttle = Mathf.Clamp01(DriveInput.Current.Throttle);
            TakeVoices();

            // A dead engine has to stop making a noise, and it does not do so on its own. Revs fall to
            // zero and the pitch follows them down, but the level is idleVolume plus a load term — so
            // without this the car sits silent on the tacho, motionless on the road, and audibly idling
            // in the speaker.
            //
            // Applied as a gain on the engine and exhaust layers rather than as an early return out of
            // this method, and that distinction matters: a coasting car still squeals its tyres, and the
            // reverb still has to follow the car out of a tunnel. Both of those live below.
            float running = vehicle != null && vehicle.IsOutOfFuel ? 0f : 1f;
            runGain = Mathf.MoveTowards(runGain, running, deltaTime / IgnitionFade);
            smoothedThrottle = Mathf.MoveTowards(smoothedThrottle, throttle, 4f * deltaTime);

            float coverAmount = cover != null ? cover.CoverAmount : 0f;
            float targetRevs = ResolveRevs();

            revs = Mathf.Lerp(revs, targetRevs, 1f - Mathf.Exp(-revSmoothing * deltaTime));

            // Throttle and revs say what is being asked for; acceleration says whether the road is
            // giving it. The third term is what separates a car that is pulling from one that is merely
            // revving, and the weights are scaled so the sum still reaches 1 at full effort.
            float effort = 1f - accelerationLoadWeight;
            float pulling = vehicle != null
                ? Mathf.Clamp01(vehicle.LongitudinalAcceleration
                    / Mathf.Max(0.01f, loadReferenceAcceleration))
                : 0f;

            load = Mathf.Clamp01(
                effort * (smoothedThrottle * 0.65f + revs * 0.45f)
                + accelerationLoadWeight * pulling);

            VehicleConfig config = vehicle != null ? vehicle.Config : null;

            // Heard as how often it fires, which is what both clips of a pair are played at.
            float firing = EngineSynth.FiringAt(spec, revs);

            // Nothing ticks over like a clock. Gone with the first breath of throttle.
            float idling = Mathf.Clamp01(1f - revs * 8f) * (1f - smoothedThrottle);
            float lope = (Mathf.PerlinNoise(Time.time * 2.6f, 0.5f) - 0.5f)
                * 2f * idling * (config != null ? config.IdleLope : 0.5f);
            firing *= 1f + lope * 0.09f;

            // Drop off during the shift. The gearbox has cut the torque, so the engine should go
            // quiet for that moment too — it is half of why a gear change registers.
            //
            // The other half is the pitch. An engine uncoupled from the wheels falls away, and until
            // this was here the 0.35 s of zero drive the drivetrain really does produce was audible
            // only as a dip in volume — the one moment in a full-throttle pull with an actual edge on
            // it, rendered as the note going quiet and carrying on.
            if (vehicle != null && vehicle.IsShifting)
            {
                load *= 0.35f;
                firing -= (spec.RedlineHz - spec.IdleHz) * shiftPitchDrop;
            }
            // Renamed from "boost" when the turbo arrived: in a file that now models plenum pressure,
            // one name for two things is a bug waiting for whoever reads it next.
            float coverGain = 1f + coveredEngineBoost * coverAmount;

            // An engine held where it is stops being news. It draws back over some seconds, and comes
            // forward again with the first movement of the foot.
            bool steady = load < 0.5f && Mathf.Abs(throttle - smoothedThrottle) < 0.02f;
            settled = Mathf.MoveTowards(settled, steady ? 1f : 0f, deltaTime * (steady ? 0.16f : 2.5f));

            float level = (idleVolume + loadVolume * load) * (1f - 0.35f * settled) * (1f + lope * 0.25f)
                          * coverGain * runGain;
            float exhaustLevel = config != null ? config.ExhaustLevel : 0.55f;

            // The pipe is loudest when the engine is working and never silent, because an exhaust does not
            // stop existing when you lift.
            float pipe = exhaustVolume * exhaustLevel * (0.30f + 0.70f * load) * (1f - 0.35f * settled)
                         * coverGain * runGain;

            float high = EngineSynth.HighShare(revs);
            SetVoices(0, firing, level * (1f - load), high);
            SetVoices(2, firing, level * load, high);
            SetVoices(4, firing, pipe, high);

            UpdateHall(coverAmount);

            // Before the exhaust, because the dump valve is a thing the exhaust source plays and it
            // wants this frame's boost rather than the last one's.
            UpdateTurbo(deltaTime, throttle, coverGain, config);

            UpdateExhaust(deltaTime, throttle, coverGain);
            UpdateTyres(deltaTime);
        }

        /// <summary>One voice, low and high: the same note, and a share of it each.</summary>
        private void SetVoices(int first, float firing, float level, float high)
        {
            AudioSource low = voiceSources[first];
            AudioSource top = voiceSources[first + 1];
            if (low != null)
            {
                low.pitch = firing / lowFiring;
                AudioLevels.SetVehicleVolume(low, level * (1f - high));
            }

            if (top != null)
            {
                top.pitch = firing / highFiring;
                AudioLevels.SetVehicleVolume(top, level * high);
            }
        }

        /// <summary>
        /// The hall round the car. Everything the car does is in it: with the reverb on one engine voice alone, a
        /// tunnel went quiet as the driver put a foot down.
        ///
        /// <para>How long it rings is how closed in the car is. A bridge is a slap, a gallery is half a
        /// tunnel, and only a bore has the whole of it.</para>
        /// </summary>
        private void UpdateHall(float coverAmount)
        {
            if (hall == null)
            {
                return;
            }

            bool under = coverAmount > 0.01f;
            if (hall.enabled != under)
            {
                hall.enabled = under;
            }

            if (!under)
            {
                return;
            }

            float closed = cover != null ? cover.Enclosure : 1f;
            hall.room = Mathf.RoundToInt(Mathf.Lerp(-4500f, Mathf.Lerp(-1500f, -650f, closed), coverAmount));
            hall.decayTime = Mathf.Lerp(0.7f, 2.4f, closed);
            hall.reverbDelay = Mathf.Lerp(0.008f, 0.028f, closed);
        }

        /// <summary>
        /// The bang on a hard upshift, and the crackle when you lift off with the revs up.
        ///
        /// <para>Both gated, and the gates are the whole design. A car that barks on every gear change
        /// is not a car with a temper, it is a car with a tic — the fourth one is already wallpaper and
        /// the fortieth is an irritation. Full throttle near the redline is rare enough that it stays an
        /// event, and it is exactly the moment the driver is asking for it.</para>
        ///
        /// <para>The overrun is deliberately irregular. An exhaust popping on a metronome sounds like a
        /// metronome; jittering the interval is most of what makes it read as unburnt fuel lighting off
        /// rather than as a sound effect on a timer.</para>
        /// </summary>
        private void UpdateExhaust(float deltaTime, float throttle, float boost)
        {
            if (exhaustSource == null || bangClip == null || vehicle == null)
            {
                return;
            }

            bool shifting = vehicle.IsShifting;
            float crackle = vehicle.Config != null ? vehicle.Config.ExhaustCrackle : 1f;

            // The first frame of the shift, not every frame of it.
            if (shifting && !wasShifting && shiftSource != null)
            {
                shiftSource.pitch = 0.94f + 0.12f * NextFloat();
                AudioLevels.PlayVehicleOneShot(shiftSource, shiftClip, shiftVolume * (0.35f + 0.65f * throttle) * boost);
            }

            if (shifting && !wasShifting && throttle >= bangThrottle && revs >= bangRevs && crackle > 0.2f)
            {
                AudioLevels.PlayVehicleOneShot(exhaustSource, bangClip, bangVolume * crackle * boost);
                Banged?.Invoke();
            }

            wasShifting = shifting;

            // Overrun: revs up, foot off, not mid-shift.
            if (!shifting && throttle < 0.05f && revs >= overrunRevs && crackle > 0.01f)
            {
                overrunTimer -= deltaTime;

                if (overrunTimer <= 0f)
                {
                    // Quieter than a shift bang and quieter still as the revs fall away.
                    float fade = Mathf.InverseLerp(overrunRevs, 1f, revs);
                    AudioLevels.PlayVehicleOneShot(
                        exhaustSource, bangClip, overrunVolume * crackle * boost * (0.4f + 0.6f * fade));
                    Crackled?.Invoke();

                    overrunTimer = overrunInterval * (0.55f + NextFloat() * 1.1f) / Mathf.Max(0.3f, crackle);
                }
            }
            else
            {
                overrunTimer = 0f;
            }
        }

        /// <summary>
        /// The turbocharger: a whistle that tracks boost, and a dump valve when the throttle shuts.
        ///
        /// <para><b>Boost is modelled here rather than in the drivetrain, and that is deliberate.</b>
        /// <c>VehicleController</c> already has a torque curve, and the hole at the bottom of a
        /// turbocharged engine's range is expressed there as the shape of <c>TorqueByRpm</c> — flat
        /// until a third of the way up and then everything at once. Adding a second boost model that
        /// fed back into the physics would be two gearboxes again, the mistake <see cref="ResolveRevs"/>
        /// documents. What this needs is not torque, it is a number that rises and falls the way plenum
        /// pressure does so the noise can follow it, and that is cheap and local.</para>
        ///
        /// <para><b>The asymmetry is the whole feel.</b> Boost builds at
        /// <c>TurboSpoolRate</c> and collapses at four times it. Spooling is a turbine accelerating
        /// against inertia; a closed throttle is a wall. Make the two rates equal and what you have is a
        /// volume envelope on a tone, which sounds like a synthesiser and not like a compressor.</para>
        ///
        /// <para>Squared for level, like <see cref="UpdateTyres"/>: barely there at part load, singing
        /// at full boost. The alternative is a car that whistles gently through every roundabout, which
        /// is the failure mode of the wind layer this file's own summary explains was deleted.</para>
        /// </summary>
        private void UpdateTurbo(float deltaTime, float throttle, float coverGain, VehicleConfig config)
        {
            float whistle = config != null ? config.TurboWhistle : 0f;
            float valve = config != null ? config.BlowOffLevel : 0f;

            // A naturally aspirated car pays for none of this, and — more to the point — cannot
            // accumulate boost that a later swap into a turbocharged body would inherit.
            //
            // The test is the config's own, not the pair of comparisons that used to stand here:
            // BoostGauge asks the same question to decide whether to draw a dial at all, and two
            // spellings of "has a turbo" is exactly the kind of duplicate this project keeps paying
            // for. See VehicleConfig.IsTurbocharged.
            if (config == null || !config.IsTurbocharged)
            {
                boostPressure = 0f;
                wasOnBoost = false;

                if (turboSource != null)
                {
                    AudioLevels.SetVehicleVolume(turboSource, 0f);
                }

                return;
            }

            // Exhaust energy: revs above the spool point, and only as much of it as the driver is
            // asking for. Throttle alone would have the turbo on full song at 900 rpm; revs alone would
            // have it screaming on a trailing overrun, which is the one moment it must not.
            float available = Mathf.InverseLerp(config.TurboSpoolRevs, 1f, revs) * smoothedThrottle;

            float rate = available > boostPressure
                ? config.TurboSpoolRate
                : config.TurboSpoolRate * 4f;

            boostPressure = Mathf.Lerp(boostPressure, available, 1f - Mathf.Exp(-rate * deltaTime));

            if (turboSource != null)
            {
                AudioLevels.SetVehicleVolume(
                    turboSource,
                    whistleVolume * whistle * boostPressure * boostPressure * coverGain);

                // An octave below the car's note at the bottom to the note itself at full boost. A
                // compressor's whistle is its shaft speed, so it rises with boost and not with rpm —
                // which is why the pitch here is not simply the engine's.
                float note = config.TurboNotePitch;
                turboSource.pitch = Mathf.Lerp(note * 0.5f, note, boostPressure);
            }

            UpdateBlowOff(deltaTime, throttle, coverGain, valve);
        }

        /// <summary>
        /// The dump valve: shut the throttle with boost still in the pipes and it has to go somewhere.
        ///
        /// <para>Fires on the <i>edge</i> — the frame the throttle closes — rather than for as long as
        /// it stays closed, and only if boost had actually built. Both gates are the argument
        /// <see cref="UpdateExhaust"/> makes about the shift bang: a valve that chirps every time you
        /// come off the throttle in a town is not a car with a turbo, it is a car with a hiccup.</para>
        ///
        /// <para>A shift counts as a lift. The drivetrain cuts the drive for <c>ShiftTime</c> and a real
        /// gearbox shuts the throttle to do it, so an upshift under load is exactly when this should
        /// speak — and on a hard one it lands alongside the exhaust bang, which is what an upshift in a
        /// turbocharged car actually sounds like.</para>
        /// </summary>
        private void UpdateBlowOff(float deltaTime, float throttle, float coverGain, float valve)
        {
            blowOffTimer -= deltaTime;

            bool onBoost = boostPressure >= blowOffBoost;
            bool shut = throttle < blowOffThrottle || (vehicle != null && vehicle.IsShifting);

            if (wasOnBoost && shut && valve > 0.001f && blowOffTimer <= 0f && exhaustSource != null
                && blowOffClip != null)
            {
                // Scaled by how much boost there was to lose, so a lift at the top of third is a report
                // and a lift at part load is a sigh.
                AudioLevels.PlayVehicleOneShot(
                    exhaustSource,
                    blowOffClip,
                    blowOffVolume * valve * (0.35f + 0.65f * boostPressure) * coverGain);
                blowOffTimer = blowOffCooldown;
            }

            wasOnBoost = onBoost && !shut;
        }

        /// <summary>
        /// What sliding rubber says, from what each tyre is actually doing.
        ///
        /// <para>Two noises, because there are two: a squeal while the tread is still gripping and letting go, and
        /// under it a scrub once it has given up. <b>Only on tarmac</b> — rubber does not sing on grass, and for as
        /// long as this read one number for the whole car it did. In the wet it hardly sings either.
        /// <c>ContactAudio</c> has what a slide sounds like on anything loose.</para>
        /// </summary>
        private void UpdateTyres(float deltaTime)
        {
            if (vehicle == null)
            {
                return;
            }

            // The rear of the car says how far it is sliding, and the wheels say on what.
            float worst = 0f;
            float paved = 0f;
            int down = 0;
            for (int i = 0; i < VehicleController.WheelSlipCount; i++)
            {
                if (!vehicle.TryGetWheelContact(i, out VehicleController.WheelContact contact))
                {
                    continue;
                }

                down++;
                if (contact.Surface == SurfaceKind.Asphalt)
                {
                    paved += 1f;
                    worst = Mathf.Max(worst, contact.SlipSpeed);
                }
            }

            paved = down > 0 ? paved / down : 0f;
            float full = Mathf.Max(0.1f, squealFullSlip);
            float slip = Mathf.Clamp01(Mathf.Max(vehicle.RearSlip, worst * 0.6f) / full) * paved;
            float past = Mathf.Clamp01((Mathf.Max(vehicle.RearSlip * 0.8f, worst) - full * 0.8f) / (full * 2f)) * paved;
            float dry = 1f - 0.75f * Mathf.Clamp01(vehicle.RoadWetness);

            // Squared, so a tyre on the edge whispers and one properly alight howls.
            float follow = 1f - Mathf.Exp(-18f * deltaTime);
            squeal = Mathf.Lerp(squeal, slip * slip * dry * (1f - 0.45f * past), follow);
            skid = Mathf.Lerp(skid, past, follow);

            if (tyreSource != null)
            {
                AudioLevels.SetVehicleVolume(tyreSource, squealVolume * squeal);
                tyreSource.pitch = Mathf.Lerp(0.82f, 1.18f, slip);
            }

            if (skidSource != null)
            {
                AudioLevels.SetVehicleVolume(skidSource, skidVolume * skid);
                skidSource.pitch = Mathf.Lerp(0.85f, 1.15f, past);
            }
        }

        /// <summary>Raised on a hard upshift, for the exhaust flame to fire on.</summary>
        public event System.Action Banged;

        /// <summary>Raised on each overrun pop. A smaller flame than <see cref="Banged"/>.</summary>
        public event System.Action Crackled;

        private float NextFloat()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;

            return (random >> 8) * (1f / 16777216f);
        }

        /// <summary>
        /// Builds the engine's voices again for whatever car this is now.
        ///
        /// <para>Called from <c>Awake</c> and by <c>VehicleBodySet.Select</c> — a diesel and a turbocharged six
        /// are different notes and not one note at two pitches.</para>
        ///
        /// <para><b>On a worker thread.</b> It is a quarter of a second of arithmetic on a phone, and it used to
        /// be done between two frames. The old engine is heard until the new one is ready.</para>
        /// </summary>
        public void RebuildClips()
        {
            var next = new VoiceJob { Spec = SpecOf(vehicle != null ? vehicle.Config : null) };
            job = next;
            System.Threading.ThreadPool.QueueUserWorkItem(Synthesise, next);
        }

        private sealed class VoiceJob
        {
            public EngineVoiceSpec Spec;
            public readonly float[][] Samples = new float[VoiceCount][];
            public volatile bool Done;
        }

        private static void Synthesise(object state)
        {
            var work = (VoiceJob)state;
            for (int i = 0; i < VoiceCount; i++)
            {
                work.Samples[i] = EngineSynth.Build(work.Spec, (EngineSynth.Voice)(i / 2), (i & 1) != 0);
            }

            work.Done = true;
        }

        private void TakeVoices()
        {
            VoiceJob done = job;
            if (done == null || !done.Done)
            {
                return;
            }

            job = null;
            spec = done.Spec;
            lowFiring = EngineSynth.ClipFiring(spec, false);
            highFiring = EngineSynth.ClipFiring(spec, true);

            for (int i = 0; i < VoiceCount; i++)
            {
                AudioClip old = voices[i];
                AudioClip clip = AudioClip.Create(VoiceNames[i], EngineSynth.Length, 1, EngineSynth.SampleRate, false);
                clip.SetData(done.Samples[i], 0);
                voices[i] = clip;

                // Assign, then Play: assigning a clip to a playing source stops it, and it does not resume by
                // itself. That once left every car without an engine after a visit to the garage.
                AudioSource source = voiceSources[i];
                if (source != null)
                {
                    source.clip = clip;
                    source.loop = true;
                    AudioLevels.SetVehicleVolume(source, 0f);
                    source.Play();
                }

                // After the source points at the new one: destroying a clip that is held is a stall at best.
                if (old != null)
                {
                    Destroy(old);
                }
            }
        }

        private static readonly string[] VoiceNames =
        {
            "EngineLow", "EngineHigh", "EngineLoadLow", "EngineLoadHigh", "ExhaustLow", "ExhaustHigh",
        };

        /// <summary>What the synthesis needs to know about a car. Public for the tool that writes samples of it.</summary>
        public static EngineVoiceSpec SpecOf(VehicleConfig config)
        {
            bool own = config == null;
            if (own)
            {
                config = ScriptableObject.CreateInstance<VehicleConfig>();
            }

            var made = new EngineVoiceSpec
            {
                IdleHz = config.EngineFundamentalHz * config.IdlePitch,
                RedlineHz = config.EngineFundamentalHz * config.RedlinePitch,
                Cylinders = Mathf.Max(2, config.Cylinders),
                Layout = config.Layout,
                PitchHz = config.ExhaustPitchHz,
                ClatterHz = config.ExhaustClatterHz,
                Ring = config.ExhaustRing,
                Rasp = config.ExhaustRasp,
                Boom = config.ExhaustBoom,
                Noise = config.CombustionNoise,
                Drive = config.ExhaustDrive,
                IntakeHz = config.IntakeHz,
                IntakeLevel = config.IntakeLevel,
            };

            if (own)
            {
                DestroyImmediate(config);
            }

            return made;
        }

        /// <summary>
        /// Takes the revs straight from the vehicle's own gearbox.
        ///
        /// This used to model a second, invented gearbox purely for the sound. Now that the drivetrain
        /// has real ratios there is exactly one gearbox, and the note follows the machine instead of
        /// running alongside it and gradually disagreeing.
        /// </summary>
        private float ResolveRevs()
        {
            if (vehicle == null || vehicle.Config == null)
            {
                return 0.15f + smoothedThrottle * 0.4f;
            }

            VehicleConfig config = vehicle.Config;
            float span = Mathf.Max(1f, config.RedlineRpm - config.IdleRpm);

            // Zero at idle rather than at zero rpm, so the pitch range maps onto the usable band.
            return Mathf.Clamp01((vehicle.EngineRpm - config.IdleRpm) / span);
        }

        /// <summary>
        /// One exhaust report: a hard crack over a short thump.
        ///
        /// <para>Two things in a fifth of a second. The crack is noise under an exponential decay, and
        /// it is what carries over the engine; the thump is a 70 Hz sine falling to 45, and it is what
        /// you feel rather than hear. A bang made of only the first is a hiss and only the second is a
        /// door closing.</para>
        ///
        /// <para>No loop-point care needed here, unlike every other clip in this file — a one-shot is
        /// over before it can meet its own tail. It does need to *end* at silence, though, or
        /// PlayOneShot clips it into a click, hence the decay running the full length.</para>
        /// </summary>
        private static AudioClip BuildBangClip()
        {
            const float seconds = 0.22f;
            int count = Mathf.RoundToInt(SampleRate * seconds);
            var samples = new float[count];

            uint state = 0x9E3779B9u;
            float lowpass = 0f;
            float peak = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;

                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;

                float white = (state / (float)uint.MaxValue) * 2f - 1f;

                // Band-passed by taking a low-passed copy away from the raw noise: what is left is the
                // mid, which is where a crack lives. A full-band burst sounds like static.
                lowpass += (white - lowpass) * 0.25f;
                float crack = (white - lowpass) * Mathf.Exp(-t * 22f);

                // The thump, dropping in pitch as it decays the way a pressure pulse does.
                float thumpHz = Mathf.Lerp(70f, 45f, t);
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * (i / (float)SampleRate))
                              * Mathf.Exp(-t * 14f) * 0.8f;

                float value = crack + thump;

                // Sharp attack, but not instantaneous: a true step is a click in its own right.
                value *= Mathf.Min(1f, i / (SampleRate * 0.002f));

                samples[i] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }

            if (peak > 0.0001f)
            {
                float scale = 0.9f / peak;
                for (int i = 0; i < count; i++)
                {
                    samples[i] *= scale;
                }
            }

            AudioClip clip = AudioClip.Create("ExhaustBang", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Tyre squeal: narrow-band noise, resonant enough to have a pitch.
        ///
        /// <para>A squeal is not a hiss. What makes rubber sing is a resonance — the tread block
        /// stick-slipping at a frequency the carcass rings at — so this is noise pushed through a
        /// resonant band around 1.1 kHz rather than a filtered wash. The residual noise around it is
        /// the scrub, and dropping it entirely gives a test tone.</para>
        ///
        /// <para>Looped, so the tail is crossfaded into the head exactly as the old wind bed's was —
        /// otherwise it ticks once a second, which is the failure mode this file already documents.</para>
        /// </summary>
        private static AudioClip BuildSquealClip()
        {
            const int fade = 4096;
            int generated = SampleRate + fade;
            var raw = new float[generated];

            uint state = 0x2545F491u;

            // A simple two-pole resonator. Q high enough to have a note, low enough to still be noise.
            float resonance = 0.985f;
            float centre = 2f * Mathf.PI * 1100f / SampleRate;
            float a1 = -2f * resonance * Mathf.Cos(centre);
            float a2 = resonance * resonance;
            float y1 = 0f;
            float y2 = 0f;

            for (int i = 0; i < generated; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;

                float white = (state / (float)uint.MaxValue) * 2f - 1f;

                float y = white - a1 * y1 - a2 * y2;
                y2 = y1;
                y1 = y;

                // The ring plus a little of the raw scrub under it.
                raw[i] = y * 0.35f + white * 0.12f;
            }

            var samples = new float[SampleRate];
            System.Array.Copy(raw, samples, SampleRate);

            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                samples[i] = samples[i] * t + raw[SampleRate + i] * (1f - t);
            }

            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }

            if (peak > 0.0001f)
            {
                float scale = 0.8f / peak;
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] *= scale;
                }
            }

            AudioClip clip = AudioClip.Create("TyreSqueal", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// A tyre that has let go: a coarse tearing below the squeal, with the chatter of the tread in it.
        /// </summary>
        private static AudioClip BuildSkidClip()
        {
            const int fade = 4096;
            int length = SampleRate * 2;
            var raw = new float[length + fade];
            uint state = 0x5BD1E995u;
            Resonator carcass = Resonator.At(430f, 0.965f);
            Resonator tread = Resonator.At(760f, 0.95f);
            float chatter = 0f;

            for (int i = 0; i < raw.Length; i++)
            {
                float white = NextUnit(ref state) * 2f - 1f;
                chatter += (white - chatter) * 0.004f;
                raw[i] = (carcass.Step(white) * 0.30f + tread.Step(white) * 0.20f + white * 0.06f)
                         * (0.7f + Mathf.Clamp(chatter * 9f, -0.5f, 0.8f));
            }

            var samples = new float[length];
            System.Array.Copy(raw, samples, length);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                samples[i] = samples[i] * t + raw[length + i] * (1f - t);
            }

            Normalize(samples, 0.85f);
            AudioClip clip = AudioClip.Create("TyreSkid", length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>The next gear going in: a dull knock, and a smaller one just behind it.</summary>
        private static AudioClip BuildShiftClip()
        {
            int length = SampleRate / 5;
            var samples = new float[length];
            uint state = 0x3AD8025Fu;
            Resonator box = Resonator.At(190f, 0.9955f);
            Resonator lever = Resonator.At(820f, 0.985f);
            int second = (int)(SampleRate * 0.045f);

            for (int i = 0; i < length; i++)
            {
                float white = NextUnit(ref state) * 2f - 1f;
                float strike = i < 90 ? white : i >= second && i < second + 60 ? white * 0.55f : 0f;
                float tail = 1f - i / (float)length;
                samples[i] = (box.Step(strike) * 0.7f + lever.Step(strike) * 0.35f) * tail * tail;
            }

            Normalize(samples, 0.9f);
            AudioClip clip = AudioClip.Create("GearShift", length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// One second of turbo whistle: a tone with two partials and the air going past it.
        ///
        /// <para>Tonal rather than filtered noise, which is where this differs from
        /// <see cref="BuildSquealClip"/>. A tyre squealing is a resonance in something that is mostly
        /// scrubbing; a compressor whistle is a shaft frequency you could hum, and pushing noise through
        /// a very high-Q filter to fake that gives a warble instead of a note.</para>
        ///
        /// <para><b>1800 Hz, and any whole number would do.</b> The loop rule this file lives by is a
        /// whole number of cycles in exactly one second — an integer frequency satisfies it outright.
        /// The engine drone needs its fundamental divisible by four only because it carries components
        /// at half and quarter order; there are none here. The noise bed does not loop on its own, so it
        /// gets the crossfaded tail the squeal uses.</para>
        ///
        /// <para>Partials at a third and an eighth: enough to stop it being a test tone, little enough
        /// that pitching it down an octave does not turn it into a hum.</para>
        /// </summary>
        private static AudioClip BuildTurboClip()
        {
            const float note = 1800f;
            const int fade = 4096;

            int generated = SampleRate + fade;
            var raw = new float[generated];

            uint state = 0x1B873593u;
            float lowpass = 0f;
            float highpass = 0f;

            for (int i = 0; i < generated; i++)
            {
                float cycles = i / (float)SampleRate * note;

                float value = Mathf.Sin(2f * Mathf.PI * cycles)
                              + Mathf.Sin(2f * Mathf.PI * cycles * 2f) * 0.33f
                              + Mathf.Sin(2f * Mathf.PI * cycles * 3f) * 0.12f;

                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;

                float white = (state / (float)uint.MaxValue) * 2f - 1f;

                // The air through the compressor housing: a band from roughly 2.5 to 8 kHz, and thin.
                //
                // <b>The band matters more than the level does.</b> The first version of this ran the
                // noise from about 400 Hz up, which put a fifth of the layer's energy straight on top of
                // the engine's own harmonics — a whistle that muddied the drone every time it appeared,
                // which is the wind layer this file deleted wearing a different hat. Measured: 22% of
                // the clip's energy below 1.5 kHz then, 6% now, and nine tenths of it concentrated on
                // the note. Broadband noise under a whistle reads as tape hiss; a whistle with nothing
                // around it reads as a signal generator; this is the narrow strip between them.
                lowpass += (white - lowpass) * 0.75f;
                highpass += (lowpass - highpass) * 0.36f;

                raw[i] = value * 0.30f + (lowpass - highpass) * 0.14f;
            }

            var samples = new float[SampleRate];
            System.Array.Copy(raw, samples, SampleRate);

            // The tonal part is exactly periodic over the second, so crossfading it with itself is the
            // identity. All this actually does is close the noise.
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                samples[i] = samples[i] * t + raw[SampleRate + i] * (1f - t);
            }

            Normalize(samples, 0.85f);

            AudioClip clip = AudioClip.Create("TurboWhistle", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// One dump-valve report: pressurised air let go at once.
        ///
        /// <para><b>Deliberately not <see cref="BuildBangClip"/> with a different envelope.</b> A bang is
        /// a mid crack over a 70 Hz thump — a pressure pulse, something you feel. This is only air:
        /// no low end at all, a slower attack, and a tail four times as long, because a valve empties a
        /// plenum rather than detonating. Give it a thump and it stops being a hiss and becomes a
        /// second, worse exhaust note.</para>
        ///
        /// <para>The hiss darkens as it decays, which is the tell. Pressure falls, the flow slows, and
        /// the noise loses its top — a spectrally static burst sounds like someone opening a valve on a
        /// tank that never empties.</para>
        ///
        /// <para>Measured, the result puts 94% of its energy above 3 kHz and under 1% below 1.5 kHz,
        /// which is what "only air" means here. Subtracting a lagged copy of white noise is already a
        /// high-pass; adding a further rumble blocker on top was tried and moved energy <i>down</i>
        /// into the engine's range, so there is deliberately nothing else in this loop.</para>
        /// </summary>
        private static AudioClip BuildBlowOffClip()
        {
            const float seconds = 0.32f;

            int count = Mathf.RoundToInt(SampleRate * seconds);
            var samples = new float[count];

            uint state = 0x27D4EB2Fu;
            float lowpass = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;

                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;

                float white = (state / (float)uint.MaxValue) * 2f - 1f;

                // Coefficient falling from bright to dull over the burst: subtracting a low-passed copy
                // leaves the top, and letting the copy get slower takes the top away with it.
                float cutoff = Mathf.Lerp(0.42f, 0.10f, t);
                lowpass += (white - lowpass) * cutoff;

                float hiss = white - lowpass;

                // 30 ms of opening, then a long decay. A dump valve is a mechanism moving, not a spark.
                float attack = Mathf.Min(1f, i / (SampleRate * 0.030f));

                samples[i] = hiss * attack * Mathf.Exp(-t * 5.5f);
            }

            Normalize(samples, 0.9f);

            AudioClip clip = AudioClip.Create("BlowOff", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Scales a buffer so its loudest sample sits at <paramref name="peak"/>.</summary>
        private static void Normalize(float[] samples, float peak)
        {
            float loudest = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                loudest = Mathf.Max(loudest, Mathf.Abs(samples[i]));
            }

            if (loudest <= 0.0001f)
            {
                return;
            }

            float scale = peak / loudest;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= scale;
            }
        }

        /// <summary>A two-pole resonator. The same one <see cref="BuildSquealClip"/> writes out inline.</summary>
        private struct Resonator
        {
            private float a1;
            private float a2;
            private float y1;
            private float y2;

            public static Resonator At(float hz, float resonance)
            {
                float w = 2f * Mathf.PI * Mathf.Clamp(hz, 20f, SampleRate * 0.45f) / SampleRate;
                float r = Mathf.Clamp(resonance, 0f, 0.9999f);

                return new Resonator { a1 = -2f * r * Mathf.Cos(w), a2 = r * r };
            }

            public float Step(float x)
            {
                float y = x - a1 * y1 - a2 * y2;
                y2 = y1;
                y1 = y;
                return y;
            }
        }

        private static float NextUnit(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state / (float)uint.MaxValue;
        }

    }
}
