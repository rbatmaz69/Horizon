using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// How each of the ten bodies drives, as deltas from the fastback.
    ///
    /// <para><b>Why these cannot be field initialisers on <see cref="VehicleConfig"/>.</b> Those are the
    /// fastback's numbers, and <see cref="VehicleConfigReset"/> restores a stale asset by copying a
    /// freshly constructed instance over it. If the van's mass lived anywhere near the class it would be
    /// the mass of every car, and the first reset would turn the whole garage back into fastbacks.
    /// A table applied <i>after</i> construction is the only shape that survives that mechanism.</para>
    ///
    /// <para><b>The running gear is not written here.</b> <c>WheelRadius</c> and
    /// <c>SuspensionRestLength</c> are copied out of <c>CarMeshBuilder.ProfileByName</c> at the top of
    /// <see cref="Apply"/>, before the switch, and no case below may touch either. They belong to the
    /// profile because the mesh is lofted around them — the arch top is arithmetic off exactly those two
    /// numbers, and so is the ground plane every station table is quoted against. A car whose config
    /// disagreed with its own bodywork would sit with its wheels through its arches, and nothing would
    /// say so until somebody looked at it.</para>
    ///
    /// <para><b>Changing a suspension travel means changing AntiRollStiffness with it.</b> The bar
    /// works on <c>Compression01</c>, which is compression as a <i>fraction</i> of the travel — so the
    /// same lean through the same corner reads as a smaller number on a car with longer springs, and the
    /// bar quietly goes soft. <b>Multiply the bar by the same factor the travel moved by</b> and the roll
    /// stiffness is exactly where it was tuned. Every bar below carries the pre-scale number in its
    /// comment. Spring rate and ride frequency need no such correction: static sag is force over rate and
    /// does not know how long the spring is.</para>
    ///
    /// <para><b>Changing a radius means changing FinalDrive with it.</b> The radius enters the wheel
    /// torque, the wheel-speed-to-rpm conversion and <c>TopSpeed</c> — and <c>TopSpeed</c> is the
    /// divisor for <c>SpeedNormalized</c>, which is in turn the lookup key for <c>SteeringBySpeed</c>.
    /// So a bigger tyre does not just gear the car longer, it quietly moves every steering number the
    /// car was tuned with. (<c>LateralGrip</c> used to hang off that key too and no longer does — it is
    /// keyed on wheel load now — so this trap is half the size it was, and still a trap.) <b>Multiply FinalDrive by the same factor the
    /// radius moved by</b> and all of it stays exactly where it was: only the picture changes. Every
    /// FinalDrive below carries the number it replaced in its comment, so the two can be checked against
    /// each other.</para>
    ///
    /// <para><b>And changing a radius means changing WheelInertia with it, by the square.</b>
    /// <c>SolveTyre</c> turns tyre force into wheel spin through radius² over inertia, so a smaller wheel
    /// on the same inertia behaves at the road like a heavier one — wheelspin and lock-up change and
    /// nothing says so. This one was not written down until every tyre came down to its reference car's
    /// at once; each case below carries its <c>1.2 × (r′ / r)²</c>.</para>
    ///
    /// <para><b>What actually makes them feel different.</b> Three fields do nearly all of it.
    /// <c>DrivenAxle</c> is, by its own tooltip, the single largest number in the config for how a car
    /// feels — front drive spends the throttle's share of the friction circle at the tyres that are also
    /// steering, so the van and the hatchback push wide instead of stepping out.
    /// <c>CenterOfMass</c> height is what makes the van a van: at −0.10 against everyone else's −0.30 it
    /// leans and transfers weight, and it needs the 22 kN anti-roll bar not to fall over doing it. And
    /// <c>LateralGrip</c> separates the loose-tailed pickup from the hatchback, which has plenty of grip
    /// and almost no power to spend against it.</para>
    ///
    /// <para><b>And what they sound like, which is the same problem again.</b> Every case below ends
    /// with a <see cref="Voice"/> call and, on the four turbocharged cars, a <see cref="Turbo"/> one.
    /// Ten cars that drove differently and made one noise was a real state this file was in: three of
    /// them are straight sixes and were bit-for-bit the same engine. The notes on those two helpers say
    /// which numbers carry the difference. Keep the turbo's <c>spoolRevs</c> in step with the same
    /// case's <c>TorqueByRpm</c> — the ear and the seat should agree about when the boost arrives.</para>
    ///
    /// <para><b>The cylinder count and layout are not decoration.</b> They set where the firing pulses
    /// land, and the rumble falls out of that rather than being asked for — so an eight declared as an
    /// inline is not a slightly wrong label, it is a different engine. Match them to the car.</para>
    /// </summary>
    internal static class VehicleConfigPresets
    {
        internal const string SettingsFolder = "Assets/_Project/Settings";

        /// <summary>
        /// Which asset holds which body's handling.
        ///
        /// <para>The fastback keeps <c>VehicleConfig_Prototype.asset</c> under its original name. Renaming
        /// it to match the others would orphan the GUID the prefab and the scene point at, and throw away
        /// whatever Play-mode tuning has accumulated in it — a real cost for a tidier file listing.</para>
        ///
        /// <para>Order matters: it is the order the bodies appear in <c>CarMeshBuilder.PlayerProfiles</c>,
        /// and therefore the order of the garage menu and of the saved car index.</para>
        /// </summary>
        internal static readonly (string Profile, string AssetPath)[] All =
        {
            ("Fastback", SettingsFolder + "/VehicleConfig_Prototype.asset"),
            ("Estate", SettingsFolder + "/VehicleConfig_Estate.asset"),
            ("Van", SettingsFolder + "/VehicleConfig_Van.asset"),
            ("Pickup", SettingsFolder + "/VehicleConfig_Pickup.asset"),
            ("Hatchback", SettingsFolder + "/VehicleConfig_Hatchback.asset"),
            ("Coupe", SettingsFolder + "/VehicleConfig_Coupe.asset"),
            ("Liftback", SettingsFolder + "/VehicleConfig_Liftback.asset"),
            ("Saloon", SettingsFolder + "/VehicleConfig_Saloon.asset"),
            ("Notchback", SettingsFolder + "/VehicleConfig_Notchback.asset"),
            ("Offroader", SettingsFolder + "/VehicleConfig_Offroader.asset"),
            ("Camper", SettingsFolder + "/VehicleConfig_Camper.asset"),
            ("Rally", SettingsFolder + "/VehicleConfig_Rally.asset"),
            ("Roadster", SettingsFolder + "/VehicleConfig_Roadster.asset"),
            ("Compact", SettingsFolder + "/VehicleConfig_Compact.asset"),
            ("Rotary", SettingsFolder + "/VehicleConfig_Rotary.asset"),
            ("Boxer", SettingsFolder + "/VehicleConfig_Boxer.asset"),
            ("Supersport", SettingsFolder + "/VehicleConfig_Supersport.asset"),

            // The fastback has had this one's own name since there was one car.
            ("Prototype", SettingsFolder + "/VehicleConfig_Champion.asset"),
        };

        /// <summary>The asset path for a profile name, or null if it is not one of the ten.</summary>
        internal static string PathFor(string profile)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Profile == profile)
                {
                    return All[i].AssetPath;
                }
            }

            return null;
        }

        /// <summary>
        /// Applies one body's character to a config that already holds the code defaults.
        ///
        /// <para><b>Three steps, and the order is load-bearing.</b> The running gear comes off the shape
        /// first, then the car's own character, then the compensation for the two scale gates in
        /// <see cref="CarMeshBuilder"/>. It reads as a wrapper round a switch and it is one, for a
        /// reason worth stating: <see cref="ApplyCharacter"/>'s every case ends in <c>return</c>, so a
        /// block appended after it would never run for any car — which is a compensation that silently
        /// does nothing on all ten.</para>
        /// </summary>
        internal static void Apply(VehicleConfig config, string profile)
        {
            if (config == null)
            {
                return;
            }

            // The running gear, from the shape rather than from here. Before the character, so a case
            // that reached for either of these would be overwritten rather than quietly winning — and
            // outside the fastback's early return, so the identity case gets them too.
            CarMeshBuilder.CarProfile shape = CarMeshBuilder.ProfileByName(profile);
            config.WheelRadius = shape.WheelRadius;
            config.SuspensionRestLength = shape.SuspensionRestLength;
            config.TrackFront = shape.TrackHalfFront * 2f;
            config.TrackRear = shape.TrackHalfRear * 2f;
            config.Wheelbase = shape.WheelBaseHalf * 2f;

            ApplyCharacter(config, profile);
            CompensateForStance(config);
        }

        /// <summary>
        /// Puts back what <see cref="CarMeshBuilder.TrackScale"/> and
        /// <see cref="CarMeshBuilder.WheelScale"/> would otherwise have changed about how a car drives.
        ///
        /// <para><b>It exists because three numbers in the table above are derivations off the reference
        /// car's track and its radius, not measurements of anything.</b> Each carries its own arithmetic
        /// in a comment — "4.95 on the 0.44 m tyre, × 0.315 / 0.44 for a 245's own", "1.2 × (0.315 /
        /// 0.44)²", "was 30290: roll stiffness goes as track²". Multiplying those in place would destroy
        /// the only thing that makes them checkable, which is the argument
        /// <see cref="CarMeshBuilder.PlanScale"/> already makes about the station tables. So they are
        /// scaled once, here, at the gate they belong to.</para>
        ///
        /// <para><b>The gearing is not optional.</b> <c>VehicleConfig</c> reads top speed as
        /// <c>RedlineRpm / 60 × 2π × WheelRadius / driveRatio</c>, so a fifth more wheel is a fifth
        /// longer gearing: every car in the garage would gain 20 km/h it was never tuned for and lose
        /// the acceleration to pay for it. Wheel inertia goes as the radius squared, which the ten
        /// comments already say.</para>
        ///
        /// <para><b>The bar is the one with a formula rather than a factor.</b> It works on compression
        /// as a fraction of the travel, so it is not a torque and the exponent is not obvious. The
        /// expression is the one this file's own numbers were derived with when the tracks came *down*
        /// to their reference cars' — reproduced against the estate, whose committed 47910 it returns to
        /// three newtons — run with the ratio the other way. Read off <c>config</c> rather than off the
        /// defaults, because the off-roader carries its own spring rate.</para>
        ///
        /// <para><b>What is deliberately not compensated is <c>CenterOfMass.y</c>, and the effect of
        /// leaving it is the opposite of what was expected.</b> The argument for touching it would have
        /// been that a car tips at <c>track / (2 × CoM height)</c>, so a fifth more track raises the
        /// tipping point by a fifth. It does not: <see cref="VehicleConfig.TippingPoint"/> measures that
        /// height <i>from the road</i>, as
        /// <c>WheelRadius + SuspensionRestLength − sag + CenterOfMass.y</c>, so the wheel is inside it
        /// and growing it lifted every centre of mass by 7.6 to 9.7 cm. The fastback went from 27.0 cm
        /// over the road on a 1.837 m track, tipping at 3.40 g, to 34.6 cm on 2.205 m tipping at 3.19 —
        /// <b>down</b> six per cent, with load transfer up seven. <c>Measure Handling</c> is what
        /// reported that and this paragraph is what it corrected.</para>
        ///
        /// <para>It stands, because it is what the car is: a body on bigger wheels sits higher and its
        /// centre of mass goes with it. Nothing lifts a wheel and nothing rolls in any bench manoeuvre,
        /// and what changes is left to be driven rather than tuned away.</para>
        /// </summary>
        private static void CompensateForStance(VehicleConfig config)
        {
            config.FinalDrive *= CarMeshBuilder.WheelScale;
            config.WheelInertia *= CarMeshBuilder.WheelScale * CarMeshBuilder.WheelScale;

            float travel = config.SuspensionRestLength;
            float half = config.SuspensionStiffness * 0.5f;

            if (travel > 0.001f)
            {
                config.AntiRollStiffness = travel
                    * ((half + config.AntiRollStiffness / travel) / CarMeshBuilder.TrackScale - half);
            }
        }

        /// <summary>
        /// One body's character: mass, engine, gearing, grip and voice.
        ///
        /// <para>The fastback is the identity case and writes nothing — the defaults <i>are</i> the
        /// fastback, and a preset that restated them would be a second copy to keep in step.</para>
        /// </summary>
        private static void ApplyCharacter(VehicleConfig config, string profile)
        {
            switch (profile)
            {
                case "Fastback":
                    return;

                case "Estate":
                    // The same car carrying a family and a roof. Heavier, softer, geared a little shorter
                    // to make up for it, and enough grip left that it still corners like the coupé it is
                    // underneath.
                    config.Mass = 1420f;
                    // A wagon carries its tank under a longer floor, so it gets more of one.
                    config.FuelCapacityLitres = 62f;
                    // Height × 0.702, the track's own ratio (1.39 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.537f, 0.02f);
                    config.RollDamping = 2.7f;
                    config.PitchDamping = 1.1f;
                    config.AntiRollStiffness = 47910f; // was 30290: roll stiffness goes as track²
                    config.MaxTorqueNm = 470f;
                    config.RedlineRpm = 5400f;
                    config.UpshiftRpm = 5000f;
                    // 4.95 on the 0.44 m tyre, × 0.315 / 0.44 for a 245's own.
                    config.FinalDrive = 3.544f;
                    config.WheelInertia = 0.615f; // 1.2 × (0.315 / 0.44)²
                    config.LateralGrip = Grip(3.27f, 2.84f, 2.36f);
                    // The fastback's tyre a size narrower and a load in the back.
                    config.PeakSlipAngle = 7.0f;
                    config.RearGripBias = 1.08f;
                    // Same tail as the fastback, carrying a roof and a family.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 38f;
                    config.Downforce = 0.7f;
                    config.BrakeForce = 17000f;

                    // The fastback's engine in a heavier car with more bodywork around it: the same
                    // rumble, gone duller, and finished 400 rpm earlier.
                    Voice(config, 48f, 8, FiringLayout.CrossPlaneV8, pitchHz: 88f, clatterHz: 540f,
                        ring: 0.68f, rasp: 0.27f, noise: 0.46f, drive: 3.07f, boom: 0.85f,
                        exhaustLevel: 0.52f, idlePitch: 0.46f, redlinePitch: 3.12f,
                        intakeHz: 210f, intake: 0.35f, crackle: 0.55f, lope: 0.50f);
                    return;

                case "Van":
                    // Tall, heavy, front-driven and slow. The centre of mass is the whole character: at
                    // -0.10 it is 20 cm higher than every other car here, which is what makes it lean into
                    // a corner and lift on the way out. The anti-roll bar is not a tuning choice, it is
                    // what stops that ending on its roof.
                    config.Mass = 1950f;
                    // A van's range is the point of a van.
                    config.FuelCapacityLitres = 75f;
                    // Height × 0.859, the track's own ratio (1.70 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.404f, 0.10f);
                    config.RollDamping = 3.4f;
                    config.PitchDamping = 1.5f;
                    config.AntiRollStiffness = 41580f; // was 34200: roll stiffness goes as track²
                    config.DrivenAxle = DrivenAxle.Front;
                    config.MaxTorqueNm = 420f;
                    config.IdleRpm = 700f;
                    config.RedlineRpm = 4200f;
                    config.UpshiftRpm = 3900f;
                    config.DownshiftRpm = 1500f;

                    // A diesel van's torque arrives early and is gone by the top of the range.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.70f),
                        new Keyframe(0.28f, 1f),
                        new Keyframe(0.60f, 0.88f),
                        new Keyframe(1f, 0.55f));

                    config.GearRatios = new[] { 4.35f, 3.05f, 2.20f, 1.62f, 1.18f, 0.86f };
                    config.PartThrottleUpshiftRpm = 2100f;
                    config.PartThrottleDownshiftRpm = 1050f;
                    // 5.89 on the 0.46 m tyre, × 0.35 / 0.46 for a panel van's own. Same top speed, same
                    // shift points, smaller tyre.
                    config.FinalDrive = 4.482f;
                    config.WheelInertia = 0.695f; // 1.2 × (0.35 / 0.46)²
                    config.LateralGrip = Grip(2.88f, 2.50f, 2.07f);
                    // Nothing about this is sporting and the tyre says so first.
                    config.PeakSlipAngle = 9.0f;
                    config.RearGripBias = 1.04f;
                    // Front-driven: the throttle entry does not exist for it, and this says so out loud.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 34f;
                    config.SteerRate = 240f;
                    config.BrakeForce = 19000f;
                    config.AeroDrag = 0.78f;
                    config.Downforce = 0.35f;

                    // Below the 3 the others run, but only just: the assist is what makes a car feel
                    // direct under a thumb, and taking it away entirely reads as broken steering rather
                    // than as a heavy vehicle.
                    config.TurnInAssist = 2.6f;
                    config.DriftYawDamping = 3.2f;
                    config.CountersteerAuthority = 0.5f;

                    // A diesel four: low, boomy, a hard throb at idle and no top end to speak of. Almost
                    // no half-order — a four is not a cross-plane V8 — but plenty of lope, which is the
                    // clatter.
                    Voice(config, 30f, 4, FiringLayout.Inline, pitchHz: 84f, clatterHz: 880f,
                        ring: 0.72f, rasp: 0.34f, noise: 0.80f, drive: 3.49f, boom: 1.05f,
                        exhaustLevel: 0.50f, idlePitch: 0.42f, redlinePitch: 2.50f,
                        intakeHz: 190f, intake: 0.25f, crackle: 0.00f, lope: 0.35f);

                    // A small turbo that is on before you have finished pulling away, and no dump valve,
                    // because there is no throttle plate to shut. The whistle is barely there: it is a
                    // van, and the point of the layer here is that the van has one at all.
                    Turbo(config, whistle: 0.22f, spoolRevs: 0.14f, spoolRate: 1.5f,
                        notePitch: 0.70f, blowOff: 0f);
                    return;

                case "Pickup":
                    // Rear drive, a leaf-sprung back axle with nothing over it, and the least grip of the
                    // five. Willing to step out and slow to come back — the handbrake figures are low so
                    // it swings rather than stops.
                    config.Mass = 1750f;
                    // Under the bed, and sized for the distances a pickup is bought for.
                    config.FuelCapacityLitres = 78f;
                    // Height × 0.874, the track's own ratio (1.73 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.485f, -0.05f);
                    config.RollDamping = 3.0f;
                    config.PitchDamping = 1.3f;
                    config.AntiRollStiffness = 30780f; // was 25610: roll stiffness goes as track²
                    config.MaxTorqueNm = 520f;
                    config.RedlineRpm = 4600f;
                    config.UpshiftRpm = 4300f;
                    config.DownshiftRpm = 1700f;
                    config.PartThrottleUpshiftRpm = 2300f;
                    config.PartThrottleDownshiftRpm = 1200f;

                    // Flat and low, the way a large lazy engine in a working vehicle is.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.72f),
                        new Keyframe(0.30f, 0.98f),
                        new Keyframe(0.65f, 1f),
                        new Keyframe(1f, 0.70f));

                    // 5.77 on the 0.48 m tyre, × 0.42 / 0.48 for the F-150's own.
                    config.FinalDrive = 5.049f;
                    config.WheelInertia = 0.919f; // 1.2 × (0.42 / 0.48)²
                    config.LateralGrip = Grip(3.12f, 2.71f, 2.25f);
                    // Under 1 on purpose: the loose tail is the whole character, and it is the only car here that gets it.
                    config.PeakSlipAngle = 8.5f;
                    config.RearGripBias = 1.02f;
                    // Almost anything provokes it. The loose tail is the point.
                    config.PowerOversteer = 0.00f;
                    config.DriftRearGrip = 0.35f;
                    config.MaxSteerAngle = 36f;
                    config.SteerRate = 260f;
                    config.BrakeForce = 17500f;
                    config.AeroDrag = 0.62f;
                    config.Downforce = 0.45f;
                    config.DriftYawDamping = 2.2f;

                    // A large lazy V8 in a working vehicle. Nearly the fastback's rumble, duller still,
                    // and done early.
                    Voice(config, 40f, 8, FiringLayout.CrossPlaneV8, pitchHz: 82f, clatterHz: 520f,
                        ring: 0.74f, rasp: 0.24f, noise: 0.52f, drive: 3.34f, boom: 0.95f,
                        exhaustLevel: 0.58f, idlePitch: 0.44f, redlinePitch: 3.12f,
                        intakeHz: 180f, intake: 0.45f, crackle: 0.70f, lope: 0.80f);
                    return;

                case "Hatchback":
                    // The lightest and the least powerful. 260 Nm in 980 kg is momentum driving: you keep
                    // what speed you have, because getting it back takes a while. Plenty of grip and a lot
                    // of lock to spend it with.
                    config.Mass = 980f;
                    // Small car, small tank — and the least thirsty engine here to drink from it.
                    config.FuelCapacityLitres = 45f;
                    // Height × 0.758, the track's own ratio (1.50 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.493f, 0.04f);
                    config.RollDamping = 2.2f;
                    config.PitchDamping = 0.9f;
                    config.AntiRollStiffness = 39200f; // was 27240: roll stiffness goes as track²
                    config.DrivenAxle = DrivenAxle.Front;
                    config.MaxTorqueNm = 260f;
                    config.IdleRpm = 850f;
                    config.RedlineRpm = 6600f;
                    config.UpshiftRpm = 6300f;
                    config.DownshiftRpm = 2600f;

                    // A small engine that does its work at the top, which is what makes it worth revving.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.42f),
                        new Keyframe(0.35f, 0.72f),
                        new Keyframe(0.65f, 1f),
                        new Keyframe(0.88f, 0.94f),
                        new Keyframe(1f, 0.80f));

                    // Close ratios, because there is no torque to cover a gap with.
                    config.GearRatios = new[] { 3.75f, 2.62f, 1.92f, 1.45f, 1.14f, 0.94f };

                    // Scaled off the 6600 redline rather than left at the default: a threshold that is
                    // half of the fastback's redline is two thirds of a van's, and the point of the
                    // part-throttle figure is where it sits in the engine's own band.
                    config.PartThrottleUpshiftRpm = 3300f;
                    config.PartThrottleDownshiftRpm = 1700f;

                    // This was 6.40 once, and looked absurd until you remembered every car here wore the
                    // fastback's 0.44 m wheels. A real hatchback rolls on about 0.30 m, and FinalDrive is
                    // coupled to the radius exactly — scale both and nothing changes — so a car wearing wheels
                    // 1.47× too big needs a final drive 1.47× taller to gear the same. 4.35 × 1.47 is
                    // this number.
                    //
                    // It is not cosmetic. At 4.20 the redline in top worked out at 283 km/h, higher than
                    // the muscle car's, which the hatchback could never have reached on 260 Nm — but
                    // VehicleConfig.TopSpeed is what SpeedNormalized divides by, and SteeringBySpeed is
                    // looked up on it. The car would have spent its whole life below 0.3 of its own
                    // scale, permanently at the most steerable end of that curve, feeling nothing like
                    // the thing it is meant to be.
                    // 6.69 on the 0.40 m tyre, × 0.31 / 0.40 now it rolls on a supermini's own.
                    config.FinalDrive = 5.185f;
                    config.WheelInertia = 0.721f; // 1.2 × (0.31 / 0.40)²
                    config.LateralGrip = Grip(3.46f, 3.00f, 2.49f);
                    // Sharp for its class, but front-driven — a big rear bias on a car whose fronts do everything would only add understeer it does not need.
                    config.PeakSlipAngle = 6.5f;
                    config.RearGripBias = 1.04f;
                    // Front-driven, same as the van.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 42f;
                    config.SteerRate = 320f;
                    config.BrakeForce = 13500f;
                    config.RollingResistanceN = 38f;
                    config.AeroDrag = 0.36f;
                    config.Downforce = 0.7f;

                    // A small four that is let out to 135 Hz, and that is not decoration: this engine makes its power at the top and the car has to be revved to
                    // get anywhere, so the top of the band is where the player spends their time and it
                    // had better sound like somewhere worth being.
                    Voice(config, 40f, 4, FiringLayout.Inline, pitchHz: 150f, clatterHz: 1100f,
                        ring: 0.42f, rasp: 0.78f, noise: 0.40f, drive: 2.79f, boom: 0.55f,
                        exhaustLevel: 0.45f, idlePitch: 0.52f, redlinePitch: 3.38f,
                        intakeHz: 420f, intake: 0.70f, crackle: 0.45f, lope: 0.20f);
                    return;

                case "Coupe":
                    // Four-wheel drive and the most grip here. It does not punish anything, and that is
                    // its character rather than a failure to give it one — after the pickup and the
                    // liftback there should be one car the player can lean on.
                    //
                    // The turbo lag is what stops that being boring. Flat until a third of the way up
                    // the band, then everything at once: a car that rewards being kept on the boil is a
                    // car where the gearbox matters, which nothing else in the garage can say.
                    config.Mass = 1560f;
                    // Enough for the coupe's appetite, which at 8000 rpm is considerable.
                    config.FuelCapacityLitres = 60f;
                    // Height × 0.742, the track's own ratio (1.47 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.508f, 0.02f);
                    config.RollDamping = 2.4f;
                    config.PitchDamping = 1.0f;
                    config.AntiRollStiffness = 53690f; // was 37280: roll stiffness goes as track²
                    config.DrivenAxle = DrivenAxle.All;
                    config.MaxTorqueNm = 520f;
                    config.IdleRpm = 800f;
                    config.RedlineRpm = 8000f;
                    config.UpshiftRpm = 7600f;
                    config.DownshiftRpm = 3200f;

                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.34f),
                        new Keyframe(0.32f, 0.52f),
                        new Keyframe(0.50f, 0.96f),
                        new Keyframe(0.78f, 1f),
                        new Keyframe(1f, 0.86f));

                    config.GearRatios = new[] { 3.83f, 2.36f, 1.69f, 1.31f, 1.13f, 1.00f };
                    config.PartThrottleUpshiftRpm = 4000f;
                    config.PartThrottleDownshiftRpm = 2000f;

                    // 5.81 on the 0.44 m tyre, × 0.325 / 0.44 for an R34's own — and that 5.81 was 5.05
                    // rather than the 4.87 the real 3.545 scaled to on 0.44 m wheels. Deliberately
                    // short: this is the car that gets out of a corner, and the liftback below is the
                    // one that arrives at the end of the straight first. Two cars with the same power
                    // and the same top speed are one car.
                    config.FinalDrive = 4.291f;
                    config.WheelInertia = 0.655f; // 1.2 × (0.325 / 0.44)²
                    config.LateralGrip = Grip(3.76f, 3.26f, 2.70f);
                    // The track tyre and the widest rear axle in the fleet. This is the car the whole change is aimed at.
                    config.PeakSlipAngle = 5.0f;
                    config.RearGripBias = 1.10f;
                    // All-wheel drive, so it takes real commitment to unstick.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 38f;
                    config.SteerRate = 310f;
                    config.BrakeForce = 19000f;
                    config.AeroDrag = 0.42f;
                    config.Downforce = 1.3f;
                    config.DriftYawDamping = 3.0f;

                    // A twin-turbo straight six that goes to 8000. No half-order whatsoever — an evenly
                    // firing six has none, and this is the single number that stops it sounding like the
                    // fastback played high. The hardest, rawest voice here, and at 195 Hz its redline is
                    // the highest note any engine in the game reaches.
                    Voice(config, 45f, 6, FiringLayout.Inline, pitchHz: 132f, clatterHz: 920f,
                        ring: 0.36f, rasp: 0.88f, noise: 0.34f, drive: 3.30f, boom: 0.60f,
                        exhaustLevel: 0.52f, idlePitch: 0.42f, redlinePitch: 4.33f,
                        intakeHz: 340f, intake: 0.55f, crackle: 0.85f, lope: 0.25f);

                    // Two small turbos: they come in late but arrive fast, and they sing high. spoolRevs
                    // 0.34 is deliberately the same place TorqueByRpm above stops being flat, so the
                    // whistle and the shove land together.
                    Turbo(config, whistle: 0.80f, spoolRevs: 0.34f, spoolRate: 3.4f,
                        notePitch: 1.20f, blowOff: 0.70f);
                    return;

                case "Liftback":
                    // The coupé's power through two wheels instead of four, and 10 kg heavier. The only
                    // car in the garage that cannot put down what it has.
                    //
                    // Its numbers are barely different from the coupé's — that is the point. Same era,
                    // same output, one drives out of a slide and the other has to be driven through it,
                    // and DrivenAxle is nearly the whole of the difference.
                    config.Mass = 1570f;
                    config.FuelCapacityLitres = 58f;
                    // Height × 0.768, the track's own ratio (1.52 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.502f, 0f);
                    config.RollDamping = 2.3f;
                    config.PitchDamping = 1.0f;
                    config.AntiRollStiffness = 53100f; // was 38350: roll stiffness goes as track²
                    config.MaxTorqueNm = 560f;
                    config.IdleRpm = 780f;
                    config.RedlineRpm = 6800f;
                    config.UpshiftRpm = 6400f;
                    config.DownshiftRpm = 2700f;

                    // A big turbocharged six: on boost from a quarter of the way up and still pulling at
                    // the limiter. Less peaky than the coupé's, and far stronger low down.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.48f),
                        new Keyframe(0.26f, 0.88f),
                        new Keyframe(0.55f, 1f),
                        new Keyframe(1f, 0.90f));

                    config.GearRatios = new[] { 3.30f, 2.05f, 1.50f, 1.22f, 1.09f, 1.00f };
                    config.PartThrottleUpshiftRpm = 3200f;
                    config.PartThrottleDownshiftRpm = 1600f;
                    // 4.83 on the 0.44 m tyre, × 0.32 / 0.44 for a Supra's own.
                    config.FinalDrive = 3.513f;
                    config.WheelInertia = 0.635f; // 1.2 × (0.32 / 0.44)²
                    config.LateralGrip = Grip(3.64f, 3.16f, 2.62f);
                    // The most rear bias of any of them, because it has the coupé's power through two wheels and is the one car that cannot put down what it has.
                    config.PeakSlipAngle = 5.5f;
                    config.RearGripBias = 1.12f;
                    // The most provokable car here — the coupé's power through two wheels.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 37f;
                    config.SteerRate = 300f;
                    config.BrakeForce = 18500f;
                    config.AeroDrag = 0.38f;
                    config.Downforce = 1.2f;

                    // Wide slip angle, low yaw damping and a lot of countersteer authority: it lets go
                    // early, holds the angle, and gives it back if the player asks properly.
                    config.DriftSlipAngle = 14f;
                    config.DriftYawDamping = 2.2f;
                    config.CountersteerAuthority = 0.80f;

                    // The same firing order as the coupé and a completely different engine. Bigger,
                    // longer-stroke, 1200 rpm less: full and round where that one is hard and raspy, and
                    // 170 Hz at the redline against 195. The notchback, the third of the straight sixes, is
                    // the thin bright one between them.
                    Voice(config, 36f, 6, FiringLayout.Inline, pitchHz: 108f, clatterHz: 740f,
                        ring: 0.66f, rasp: 0.46f, noise: 0.30f, drive: 3.14f, boom: 0.80f,
                        exhaustLevel: 0.60f, idlePitch: 0.44f, redlinePitch: 4.72f,
                        intakeHz: 300f, intake: 0.60f, crackle: 1.00f, lope: 0.30f);

                    // One large compressor against the coupé's two small ones, and every number says so:
                    // it starts earlier, takes half again as long to spool, whistles a fifth lower and
                    // louder, and has the biggest dump valve in the game. That valve is the single most
                    // recognisable noise this car makes and it is why blowOff is nearly at the ceiling.
                    Turbo(config, whistle: 1.00f, spoolRevs: 0.22f, spoolRate: 1.6f,
                        notePitch: 0.84f, blowOff: 0.95f);
                    return;

                case "Saloon":
                    // Light, modest and completely honest. Nothing in here is exaggerated, which is the
                    // whole brief: a garage of ten cars needs one that simply does what it is asked, or
                    // there is no baseline for the other nine to be interesting against.
                    config.Mass = 1120f;
                    config.FuelCapacityLitres = 52f;
                    // Height × 0.727, the track's own ratio (1.44 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.512f, 0.03f);
                    config.RollDamping = 2.6f;
                    config.PitchDamping = 1.1f;
                    config.AntiRollStiffness = 44500f; // was 29500: roll stiffness goes as track²
                    config.MaxTorqueNm = 300f;
                    config.IdleRpm = 820f;
                    config.RedlineRpm = 6000f;
                    config.UpshiftRpm = 5600f;
                    config.DownshiftRpm = 2200f;

                    // A big naturally aspirated four: broad, unspectacular, nothing waiting at the top.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.62f),
                        new Keyframe(0.32f, 0.92f),
                        new Keyframe(0.60f, 1f),
                        new Keyframe(1f, 0.76f));

                    config.GearRatios = new[] { 3.91f, 2.32f, 1.60f, 1.25f, 1.00f };
                    config.PartThrottleUpshiftRpm = 2900f;
                    config.PartThrottleDownshiftRpm = 1450f;
                    // 5.09 on the 0.42 m tyre, × 0.305 / 0.42 for a 190E's own.
                    config.FinalDrive = 3.696f;
                    config.WheelInertia = 0.633f; // 1.2 × (0.305 / 0.42)²
                    config.LateralGrip = Grip(3.49f, 3.03f, 2.51f);
                    // The honest baseline, one step softer than the fastback.
                    config.PeakSlipAngle = 6.5f;
                    config.RearGripBias = 1.07f;
                    // Honest and willing.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 39f;
                    config.BrakeForce = 14500f;
                    config.RollingResistanceN = 42f;
                    config.AeroDrag = 0.48f;
                    config.Downforce = 0.75f;

                    // A big naturally aspirated four. A little half-order, because a four is not
                    // perfectly balanced the way a six is, and a middling rolloff: this is the plainest
                    // voice in the garage and that is the same brief the rest of its numbers have.
                    Voice(config, 36f, 4, FiringLayout.Inline, pitchHz: 120f, clatterHz: 900f,
                        ring: 0.55f, rasp: 0.50f, noise: 0.42f, drive: 2.79f, boom: 0.70f,
                        exhaustLevel: 0.48f, idlePitch: 0.48f, redlinePitch: 3.19f,
                        intakeHz: 310f, intake: 0.35f, crackle: 0.15f, lope: 0.20f);
                    return;

                case "Notchback":
                    // The saloon 40 kg lighter, geared shorter, revving higher and with less grip to
                    // spend — a small six in a small car with a rear axle that gives up before the front
                    // does. Where the saloon understeers politely, this one rotates.
                    config.Mass = 1080f;
                    config.FuelCapacityLitres = 50f;
                    // Height × 0.717, the track's own ratio (1.42 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.517f, -0.02f);
                    config.RollDamping = 2.3f;
                    config.PitchDamping = 1.0f;
                    config.AntiRollStiffness = 45080f; // was 29360: roll stiffness goes as track²
                    config.MaxTorqueNm = 330f;
                    config.IdleRpm = 800f;
                    config.RedlineRpm = 6500f;
                    config.UpshiftRpm = 6100f;
                    config.DownshiftRpm = 2500f;

                    // A smooth six that keeps pulling to the top, unlike the saloon's four.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.52f),
                        new Keyframe(0.35f, 0.86f),
                        new Keyframe(0.70f, 1f),
                        new Keyframe(1f, 0.88f));

                    config.GearRatios = new[] { 3.83f, 2.35f, 1.65f, 1.28f, 1.00f };
                    config.PartThrottleUpshiftRpm = 3100f;
                    config.PartThrottleDownshiftRpm = 1550f;
                    // 6.00 on the 0.42 m tyre, × 0.305 / 0.42 for an E30's own.
                    config.FinalDrive = 4.357f;
                    config.WheelInertia = 0.633f; // 1.2 × (0.305 / 0.42)²
                    config.LateralGrip = Grip(3.48f, 3.02f, 2.50f);
                    // Sharp and deliberately less planted than the saloon — where that one understeers politely, this one rotates.
                    config.PeakSlipAngle = 6.0f;
                    config.RearGripBias = 1.06f;
                    // Light and short-geared; it rotates where the saloon pushes.
                    config.PowerOversteer = 0.00f;

                    // Low, like the pickup's: the handbrake swings this car rather than stopping it,
                    // which on something this light is the point of having one.
                    config.DriftRearGrip = 0.40f;
                    config.MaxSteerAngle = 41f;
                    config.SteerRate = 320f;
                    config.BrakeForce = 14000f;
                    config.RollingResistanceN = 40f;
                    config.AeroDrag = 0.46f;
                    config.Downforce = 0.8f;
                    config.DriftYawDamping = 2.0f;
                    config.CountersteerAuthority = 0.80f;

                    // The third straight six, and the only one without a turbocharger — which is most of
                    // what keeps it distinct from the other two. Smooth like them and brighter than
                    // either: a small naturally aspirated six is a thinner noise than a big boosted one,
                    // and with nothing whistling over it the engine is all there is to hear. Its
                    // redline note is 160 Hz.
                    Voice(config, 42f, 6, FiringLayout.Inline, pitchHz: 140f, clatterHz: 980f,
                        ring: 0.44f, rasp: 0.72f, noise: 0.32f, drive: 2.79f, boom: 0.62f,
                        exhaustLevel: 0.46f, idlePitch: 0.46f, redlinePitch: 3.81f,
                        intakeHz: 380f, intake: 0.65f, crackle: 0.50f, lope: 0.20f);
                    return;

                case "Camper":
                    // The van with a bed in it: heavier, slower, and with nowhere to be.
                    ApplyCharacter(config, "Van");
                    config.Mass = 2150f;
                    config.CenterOfMass = new Vector3(0f, -0.414f, 0.04f);
                    config.MaxTorqueNm = 390f;
                    config.TurboWhistle = 0f;
                    Voice(config, 36f, 4, FiringLayout.Inline, pitchHz: 92f, clatterHz: 760f,
                        ring: 0.62f, rasp: 0.42f, noise: 0.66f, drive: 3.10f, boom: 0.95f,
                        exhaustLevel: 0.54f, idlePitch: 0.44f, redlinePitch: 2.22f,
                        intakeHz: 200f, intake: 0.25f, crackle: 0.00f, lope: 0.45f);
                    return;

                case "Rally":
                    // The hatchback after a winter in a shed: a turbo, four driven wheels and a tail that comes
                    // round when it is asked to.
                    ApplyCharacter(config, "Hatchback");
                    config.Mass = 1140f;
                    config.DrivenAxle = DrivenAxle.All;
                    config.MaxTorqueNm = 400f;
                    config.RedlineRpm = 7200f;
                    config.UpshiftRpm = 6800f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.40f),
                        new Keyframe(0.32f, 0.66f),
                        new Keyframe(0.52f, 1f),
                        new Keyframe(0.80f, 0.96f),
                        new Keyframe(1f, 0.80f));
                    config.LateralGrip = Grip(3.52f, 3.06f, 2.54f);
                    config.PeakSlipAngle = 7.5f;
                    config.RearGripBias = 1.02f;
                    config.BrakeForce = 16500f;
                    config.Downforce = 1.0f;
                    config.CountersteerAuthority = 0.80f;
                    Voice(config, 42f, 4, FiringLayout.Inline, pitchHz: 140f, clatterHz: 1000f,
                        ring: 0.46f, rasp: 0.86f, noise: 0.44f, drive: 3.30f, boom: 0.66f,
                        exhaustLevel: 0.60f, idlePitch: 0.50f, redlinePitch: 3.33f,
                        intakeHz: 400f, intake: 0.75f, crackle: 1.00f, lope: 0.45f);
                    Turbo(config, whistle: 0.70f, spoolRevs: 0.32f, spoolRate: 3.0f,
                        notePitch: 1.10f, blowOff: 0.90f);
                    return;

                case "Roadster":
                    config.Mass = 960f;
                    config.FuelCapacityLitres = 45f;
                    config.CenterOfMass = new Vector3(0f, -0.510f, -0.02f);
                    config.RollDamping = 2.2f;
                    config.PitchDamping = 0.9f;
                    config.AntiRollStiffness = 40500f;
                    config.MaxTorqueNm = 230f;
                    config.IdleRpm = 850f;
                    config.RedlineRpm = 7000f;
                    config.UpshiftRpm = 6600f;
                    config.DownshiftRpm = 2600f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.52f),
                        new Keyframe(0.35f, 0.84f),
                        new Keyframe(0.68f, 1f),
                        new Keyframe(1f, 0.82f));
                    config.GearRatios = new[] { 3.60f, 2.25f, 1.60f, 1.24f, 1.00f };
                    config.PartThrottleUpshiftRpm = 3200f;
                    config.PartThrottleDownshiftRpm = 1600f;
                    config.FinalDrive = 4.35f;
                    config.WheelInertia = 0.60f;
                    config.LateralGrip = Grip(3.42f, 2.97f, 2.46f);
                    config.PeakSlipAngle = 7.0f;
                    config.RearGripBias = 1.05f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 40f;
                    config.SteerRate = 310f;
                    config.BrakeForce = 13000f;
                    config.RollingResistanceN = 36f;
                    config.AeroDrag = 0.42f;
                    config.Downforce = 0.6f;
                    Voice(config, 40f, 4, FiringLayout.Inline, pitchHz: 128f, clatterHz: 860f,
                        ring: 0.52f, rasp: 0.66f, noise: 0.30f, drive: 2.90f, boom: 0.72f,
                        exhaustLevel: 0.58f, idlePitch: 0.48f, redlinePitch: 3.50f,
                        intakeHz: 360f, intake: 0.80f, crackle: 0.60f, lope: 0.30f);
                    return;

                case "Compact":
                    // The least weight and the most revs for the money. It has nothing at the bottom, so it is a car to keep
                    // above six thousand, and it pulls itself out of a corner by its front wheels.
                    config.Mass = 900f;
                    config.FuelCapacityLitres = 42f;
                    config.CenterOfMass = new Vector3(0f, -0.505f, 0.05f);
                    config.RollDamping = 2.2f;
                    config.PitchDamping = 0.9f;
                    config.AntiRollStiffness = 39800f;
                    config.DrivenAxle = DrivenAxle.Front;
                    config.MaxTorqueNm = 212f;
                    config.IdleRpm = 900f;
                    config.RedlineRpm = 8400f;
                    config.UpshiftRpm = 8000f;
                    config.DownshiftRpm = 3600f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.50f),
                        new Keyframe(0.3f, 0.72f),
                        new Keyframe(0.6f, 0.92f),
                        new Keyframe(0.84f, 1.00f),
                        new Keyframe(1f, 0.92f));
                    config.GearRatios = new[] { 3.60f, 2.40f, 1.75f, 1.36f, 1.10f, 0.92f };
                    config.PartThrottleUpshiftRpm = 3800f;
                    config.PartThrottleDownshiftRpm = 1900f;
                    config.FinalDrive = 5.0f;
                    config.WheelInertia = 0.54f;
                    config.LateralGrip = Grip(3.51f, 3.04f, 2.52f);
                    config.PeakSlipAngle = 6.5f;
                    config.RearGripBias = 1.03f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 42f;
                    config.SteerRate = 330f;
                    config.BrakeForce = 13000f;
                    config.RollingResistanceN = 36f;
                    config.AeroDrag = 0.35f;
                    config.Downforce = 0.8f;
                    Voice(config, 42f, 4, FiringLayout.Inline, pitchHz: 162f, clatterHz: 1240f,
                        ring: 0.40f, rasp: 0.90f, noise: 0.32f, drive: 3.05f, boom: 0.42f,
                        exhaustLevel: 0.52f, idlePitch: 0.48f, redlinePitch: 4.10f,
                        intakeHz: 520f, intake: 0.90f, crackle: 0.40f, lope: 0.15f);
                    return;

                case "Rotary":
                    // No pistons and no patience: it sings to nine thousand, the turbo comes in halfway, and a tail this light
                    // goes round as soon as it is asked. The easiest car here to hold sideways.
                    config.Mass = 1240f;
                    config.FuelCapacityLitres = 56f;
                    config.CenterOfMass = new Vector3(0f, -0.510f, 0.00f);
                    config.RollDamping = 2.2f;
                    config.PitchDamping = 0.95f;
                    config.AntiRollStiffness = 47600f;
                    config.MaxTorqueNm = 352f;
                    config.IdleRpm = 950f;
                    config.RedlineRpm = 9000f;
                    config.UpshiftRpm = 8600f;
                    config.DownshiftRpm = 3800f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.36f),
                        new Keyframe(0.28f, 0.58f),
                        new Keyframe(0.5f, 0.95f),
                        new Keyframe(0.8f, 1.00f),
                        new Keyframe(1f, 0.90f));
                    config.GearRatios = new[] { 3.48f, 2.20f, 1.62f, 1.26f, 1.04f, 0.88f };
                    config.PartThrottleUpshiftRpm = 4000f;
                    config.PartThrottleDownshiftRpm = 2000f;
                    config.FinalDrive = 4.9f;
                    config.WheelInertia = 0.615f;
                    config.LateralGrip = Grip(3.56f, 3.09f, 2.56f);
                    config.PeakSlipAngle = 7.5f;
                    config.RearGripBias = 1.06f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 42f;
                    config.SteerRate = 330f;
                    config.BrakeForce = 16000f;
                    config.AeroDrag = 0.36f;
                    config.Downforce = 1.1f;
                    config.DriftSlipAngle = 18f;
                    config.DriftYawDamping = 2.0f;
                    config.CountersteerAuthority = 0.88f;
                    Voice(config, 52f, 6, FiringLayout.Inline, pitchHz: 176f, clatterHz: 1360f,
                        ring: 0.26f, rasp: 1.00f, noise: 0.24f, drive: 3.60f, boom: 0.34f,
                        exhaustLevel: 0.62f, idlePitch: 0.40f, redlinePitch: 4.60f,
                        intakeHz: 460f, intake: 0.65f, crackle: 1.00f, lope: 0.95f);
                    Turbo(config, whistle: 0.85f, spoolRevs: 0.32f, spoolRate: 2.6f,
                        notePitch: 1.32f, blowOff: 0.85f);
                    return;

                case "Boxer":
                    // The weight sits over the wheels that drive, so it leaves a corner like nothing else with two of them. Lift
                    // in the middle of one and the same weight comes round.
                    config.Mass = 1380f;
                    config.FuelCapacityLitres = 64f;
                    config.CenterOfMass = new Vector3(0f, -0.520f, -0.16f);
                    config.RollDamping = 2.4f;
                    config.PitchDamping = 1.0f;
                    config.AntiRollStiffness = 54600f;
                    config.MaxTorqueNm = 500f;
                    config.IdleRpm = 850f;
                    config.RedlineRpm = 7800f;
                    config.UpshiftRpm = 7400f;
                    config.DownshiftRpm = 3200f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.50f),
                        new Keyframe(0.3f, 0.74f),
                        new Keyframe(0.55f, 1.00f),
                        new Keyframe(0.82f, 1.00f),
                        new Keyframe(1f, 0.88f));
                    config.GearRatios = new[] { 3.60f, 2.25f, 1.65f, 1.28f, 1.05f, 0.88f };
                    config.PartThrottleUpshiftRpm = 3600f;
                    config.PartThrottleDownshiftRpm = 1800f;
                    config.FinalDrive = 3.95f;
                    config.WheelInertia = 0.655f;
                    config.LateralGrip = Grip(3.71f, 3.22f, 2.67f);
                    config.PeakSlipAngle = 5.5f;
                    config.RearGripBias = 1.13f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 38f;
                    config.SteerRate = 310f;
                    config.BrakeForce = 19500f;
                    config.AeroDrag = 0.36f;
                    config.Downforce = 1.8f;
                    config.DriftSlipAngle = 11f;
                    config.DriftYawDamping = 2.3f;
                    config.TurnInAssist = 3.4f;
                    Voice(config, 40f, 6, FiringLayout.Inline, pitchHz: 118f, clatterHz: 1080f,
                        ring: 0.50f, rasp: 0.72f, noise: 0.42f, drive: 3.25f, boom: 0.58f,
                        exhaustLevel: 0.58f, idlePitch: 0.46f, redlinePitch: 4.40f,
                        intakeHz: 300f, intake: 0.80f, crackle: 0.55f, lope: 0.35f);
                    return;

                case "Supersport":
                    // Ten cylinders behind the seats and four driven wheels. It is the car for the end of a long straight, and
                    // the only one in the shop that asks where the next long one is.
                    config.Mass = 1420f;
                    config.FuelCapacityLitres = 80f;
                    config.CenterOfMass = new Vector3(0f, -0.490f, -0.06f);
                    config.RollDamping = 2.5f;
                    config.PitchDamping = 1.1f;
                    config.AntiRollStiffness = 57500f;
                    config.SuspensionStiffness = 48000f;
                    config.SuspensionDamping = 4300f;
                    config.DrivenAxle = DrivenAxle.All;
                    config.MaxTorqueNm = 690f;
                    config.IdleRpm = 950f;
                    config.RedlineRpm = 8800f;
                    config.UpshiftRpm = 8400f;
                    config.DownshiftRpm = 3600f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.48f),
                        new Keyframe(0.3f, 0.72f),
                        new Keyframe(0.6f, 0.96f),
                        new Keyframe(0.8f, 1.00f),
                        new Keyframe(1f, 0.92f));
                    config.GearRatios = new[] { 3.30f, 2.20f, 1.66f, 1.31f, 1.07f, 0.90f };
                    config.PartThrottleUpshiftRpm = 4000f;
                    config.PartThrottleDownshiftRpm = 2000f;
                    config.FinalDrive = 3.75f;
                    config.ShiftTime = 0.2f;
                    config.WheelInertia = 0.7f;
                    config.LateralGrip = Grip(3.92f, 3.40f, 2.82f);
                    config.PeakSlipAngle = 5.0f;
                    config.RearGripBias = 1.10f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 36f;
                    config.SteerRate = 300f;
                    config.BrakeForce = 22000f;
                    config.AeroDrag = 0.34f;
                    config.Downforce = 2.4f;
                    config.DriftYawDamping = 3.0f;
                    Voice(config, 46f, 10, FiringLayout.Inline, pitchHz: 138f, clatterHz: 1180f,
                        ring: 0.34f, rasp: 0.94f, noise: 0.24f, drive: 3.45f, boom: 0.50f,
                        exhaustLevel: 0.64f, idlePitch: 0.42f, redlinePitch: 5.00f,
                        intakeHz: 380f, intake: 0.75f, crackle: 0.90f, lope: 0.20f);
                    return;

                case "Prototype":
                    // What the champion drives. It weighs what the compact does with the supersport's engine in it, and above
                    // 150 km/h the air holds it down harder than its own weight does.
                    config.Mass = 980f;
                    config.FuelCapacityLitres = 75f;
                    config.CenterOfMass = new Vector3(0f, -0.500f, -0.04f);
                    config.RollDamping = 2.6f;
                    config.PitchDamping = 1.2f;
                    config.AntiRollStiffness = 58500f;
                    config.SuspensionStiffness = 50000f;
                    config.SuspensionDamping = 4400f;
                    config.MaxTorqueNm = 560f;
                    config.IdleRpm = 1100f;
                    config.RedlineRpm = 9200f;
                    config.UpshiftRpm = 8800f;
                    config.DownshiftRpm = 4200f;
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.50f),
                        new Keyframe(0.3f, 0.74f),
                        new Keyframe(0.6f, 0.97f),
                        new Keyframe(0.8f, 1.00f),
                        new Keyframe(1f, 0.92f));
                    config.GearRatios = new[] { 3.20f, 2.25f, 1.74f, 1.40f, 1.15f, 0.97f };
                    config.PartThrottleUpshiftRpm = 4400f;
                    config.PartThrottleDownshiftRpm = 2200f;
                    config.FinalDrive = 4.1f;
                    config.ShiftTime = 0.15f;
                    config.WheelInertia = 0.68f;
                    config.LateralGrip = Grip(4.08f, 3.54f, 2.93f);
                    config.PeakSlipAngle = 4.8f;
                    config.RearGripBias = 1.12f;
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 35f;
                    config.SteerRate = 310f;
                    config.BrakeForce = 21000f;
                    config.RollingResistanceN = 38f;
                    config.AeroDrag = 0.44f;
                    config.Downforce = 4.2f;
                    config.DriftYawDamping = 3.2f;
                    Voice(config, 50f, 8, FiringLayout.FlatPlaneV8, pitchHz: 146f, clatterHz: 1300f,
                        ring: 0.30f, rasp: 1.00f, noise: 0.36f, drive: 3.60f, boom: 0.44f,
                        exhaustLevel: 0.68f, idlePitch: 0.44f, redlinePitch: 4.70f,
                        intakeHz: 420f, intake: 0.85f, crackle: 1.00f, lope: 0.45f);
                    return;

                case "Offroader":
                    // 2400 kg with its mass 1.9 m in the air, which makes it the one car here that can
                    // genuinely fall over. Everything below is arranged around not letting it.
                    //
                    // The centre of mass at -0.08 is two centimetres above the van's, and the van already
                    // needed a 22 kN bar. 26 kN is what this one needs, and it is not a tuning choice:
                    // CLAUDE.md says anti-roll bars are not optional because the car flips on the first
                    // hairpin without them, and that warning was written about lighter, lower vehicles
                    // than this. Do not raise the bar further if it still leans — a stiffer bar lifts the
                    // inside wheel and takes grip away. Lower the centre of mass instead.
                    config.Mass = 2400f;
                    // The biggest tank in the fleet, under the biggest vehicle, feeding the heaviest right foot.
                    config.FuelCapacityLitres = 80f;
                    // Height × 0.828, the track's own ratio (1.64 / 1.98): the tipping
                    // point and the lateral load transfer stay where they were. See VehicleConfig.CenterOfMass.
                    config.CenterOfMass = new Vector3(0f, -0.451f, 0.04f);
                    config.RollDamping = 3.8f;
                    config.PitchDamping = 1.7f;
                    config.AntiRollStiffness = 45330f; // was 35140: roll stiffness goes as track²
                    config.SuspensionStiffness = 58000f;
                    config.SuspensionDamping = 5200f;
                    config.DrivenAxle = DrivenAxle.All;
                    config.MaxTorqueNm = 620f;
                    config.IdleRpm = 650f;
                    config.RedlineRpm = 4800f;
                    config.UpshiftRpm = 4400f;
                    config.DownshiftRpm = 1600f;

                    // A large diesel: everything at the bottom and finished well before the limiter.
                    config.TorqueByRpm = new AnimationCurve(
                        new Keyframe(0f, 0.78f),
                        new Keyframe(0.24f, 1f),
                        new Keyframe(0.55f, 0.86f),
                        new Keyframe(1f, 0.48f));

                    // A crawler first gear, then ordinary spacing. It pulls away from anything at walking
                    // pace and runs out of enthusiasm by the third.
                    config.GearRatios = new[] { 4.75f, 3.10f, 2.10f, 1.55f, 1.20f, 1.00f };
                    config.PartThrottleUpshiftRpm = 2000f;
                    config.PartThrottleDownshiftRpm = 1000f;
                    // 6.13 on the 0.48 m tyre, × 0.40 / 0.48 for the W463A's own. That 6.13 was the
                    // biggest correction in the file when the wheels grew, and the one that mattered
                    // most: 2400 kg geared 9% too long is a car that will not pull away from a junction.
                    config.FinalDrive = 5.108f;
                    config.WheelInertia = 0.833f; // 1.2 × (0.40 / 0.48)²
                    config.LateralGrip = Grip(2.84f, 2.46f, 2.04f);
                    // Tall, heavy and on tyres meant for mud.
                    config.PeakSlipAngle = 9.5f;
                    config.RearGripBias = 1.04f;
                    // Heavy and tall. It slides, but it takes a while to decide to.
                    config.PowerOversteer = 0.00f;
                    config.MaxSteerAngle = 32f;
                    config.SteerRate = 220f;
                    config.BrakeForce = 22000f;
                    config.RollingResistanceN = 62f;

                    // A brick, and the drag is most of why it will not reach its own gearing.
                    config.AeroDrag = 1.05f;
                    config.Downforce = 0.25f;
                    config.TurnInAssist = 2.4f;
                    config.DriftYawDamping = 3.6f;
                    config.CountersteerAuthority = 0.45f;

                    // The boomiest thing in the game, and done at 4800. At idle it fires eleven times a
                    // second, which is the throb — a diesel V8 at rest is the one engine here you are meant to
                    // hear as separate beats rather than as a note.
                    Voice(config, 28f, 8, FiringLayout.CrossPlaneV8, pitchHz: 72f, clatterHz: 940f,
                        ring: 0.80f, rasp: 0.30f, noise: 0.76f, drive: 3.69f, boom: 1.15f,
                        exhaustLevel: 0.62f, idlePitch: 0.40f, redlinePitch: 4.11f,
                        intakeHz: 150f, intake: 0.35f, crackle: 0.00f, lope: 0.50f);

                    // Turbocharged and, like the van, with no valve to dump through. Spools almost off
                    // idle, whistles lower than anything else, and stays well under the engine — this is
                    // a lorry's turbo, not a toy's.
                    Turbo(config, whistle: 0.32f, spoolRevs: 0.12f, spoolRate: 1.2f,
                        notePitch: 0.58f, blowOff: 0f);
                    return;
            }
        }

        /// <summary>
        /// One engine's voice: how it is put together, and what its pipe does with that.
        ///
        /// <para><b>What tells two engines apart now, in order.</b> The <i>layout</i> first, and it is no
        /// longer a number anyone chooses: a cross-plane V8's banks fire unevenly and beat, an inline six
        /// cannot, and the measured gap between them is a factor of five with nothing dialled in. Then
        /// the pipe — <c>pitchHz</c> is where it booms and <c>clatterHz</c> is where it rattles, and the
        /// distance between those two is most of what separates a diesel from a petrol engine. Then
        /// <c>ring</c>, which decides whether you hear a note or individual firings. The pitch span comes
        /// last and is what "revs" sounds like.</para>
        ///
        /// <para><b><paramref name="boom"/> is the one to reach for when a car sounds thin.</b> It weighs
        /// the resonance sitting on the firing order, which is the engine's fundamental and therefore
        /// most of what anybody means by an engine note. <paramref name="pitchHz"/> only colours what
        /// that produces.</para>
        ///
        /// <para><paramref name="idlePitch"/> and <paramref name="redlinePitch"/> are multiples of
        /// <paramref name="firingHz"/>, and the products are what is heard. <paramref name="crackle"/> is nought
        /// on a diesel.</para>
        /// </summary>
        private static void Voice(
            VehicleConfig config,
            float firingHz,
            int cylinders,
            FiringLayout layout,
            float pitchHz,
            float clatterHz,
            float ring,
            float rasp,
            float noise,
            float drive,
            float boom,
            float exhaustLevel,
            float idlePitch,
            float redlinePitch,
            float intakeHz,
            float intake,
            float crackle,
            float lope)
        {
            config.EngineFundamentalHz = firingHz;
            config.Cylinders = cylinders;
            config.Layout = layout;
            config.ExhaustPitchHz = pitchHz;
            config.ExhaustClatterHz = clatterHz;
            config.ExhaustRing = ring;
            config.ExhaustRasp = rasp;
            config.CombustionNoise = noise;
            config.ExhaustDrive = drive;
            config.ExhaustBoom = boom;
            config.ExhaustLevel = exhaustLevel;
            config.IdlePitch = idlePitch;
            config.RedlinePitch = redlinePitch;
            config.IntakeHz = intakeHz;
            config.IntakeLevel = intake;
            config.ExhaustCrackle = crackle;
            config.IdleLope = lope;
        }

        /// <summary>
        /// One turbocharger. Left uncalled for a naturally aspirated car, which is what the zero default
        /// on <c>VehicleConfig.TurboWhistle</c> is for.
        ///
        /// <para><b>Keep <paramref name="spoolRevs"/> in step with the car's <c>TorqueByRpm</c>.</b> The
        /// curve is where the turbo lag actually lives — it is what the player feels — and this is only
        /// what they hear. A whistle arriving at a third of the band on an engine whose torque arrives
        /// at a quarter is a car that sounds like it is doing something other than what it is doing,
        /// and that reads as a bug in the physics rather than in the audio.</para>
        /// </summary>
        private static void Turbo(
            VehicleConfig config,
            float whistle,
            float spoolRevs,
            float spoolRate,
            float notePitch,
            float blowOff)
        {
            config.TurboWhistle = whistle;
            config.TurboSpoolRevs = spoolRevs;
            config.TurboSpoolRate = spoolRate;
            config.TurboNotePitch = notePitch;
            config.BlowOffLevel = blowOff;
        }

        /// <summary>
        /// A grip curve in the shape the config documents: a coefficient falling with <i>wheel load</i>,
        /// keyed at no load, at the static quarter-weight, and at twice that.
        ///
        /// <para>The axis used to be road speed, and every car's three numbers were a coefficient at
        /// rest, at half speed and at the top. They have been carried over by keeping each car's
        /// at-rest figure as its static-load figure — that is the one the car's character was chosen
        /// against — and spreading the other two around it at a common load sensitivity. The fall with
        /// speed the old shape carried has not been re-created here on purpose: what made a car calm at
        /// speed is <c>SteeringBySpeed</c>, which is untouched, and what a tyre actually does with
        /// speed is get pressed harder by <c>Downforce</c> and charged for it by this curve.</para>
        /// </summary>
        private static AnimationCurve Grip(float atNoLoad, float atStaticLoad, float atDoubleLoad)
        {
            return new AnimationCurve(
                new Keyframe(0f, atNoLoad),
                new Keyframe(1f, atStaticLoad),
                new Keyframe(2f, atDoubleLoad));
        }
    }
}
