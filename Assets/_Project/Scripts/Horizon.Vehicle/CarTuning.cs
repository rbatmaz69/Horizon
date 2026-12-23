using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Turns a car as it left the works into the car somebody built out of it: a copy of its configuration
    /// with the parts and the settings worked in. The asset itself is never touched.
    ///
    /// <para>More grip brings the centre of mass down by as much, so a car on race tyres is as far from
    /// tipping over as it was on its own.</para>
    /// </summary>
    public static class CarTuning
    {
        // By the order of the parts: engine, turbo, engine control, gearbox, tyres, brakes, suspension, weight, nitro.
        public const int Parts = 9;
        public const int Sliders = 6;

        private static readonly float[] EngineTorque = { 0f, 0.05f, 0.10f, 0.155f, 0.195f };
        private static readonly float[] TurboTorque = { 0f, 0.045f, 0.10f, 0.165f, 0.205f };
        private static readonly float[] EcuTorque = { 0f, 0.02f, 0.04f, 0.07f, 0.09f };
        private static readonly float[] EcuRevs = { 0f, 0.015f, 0.03f, 0.05f, 0.06f };
        private static readonly float[] ShiftShare = { 1f, 0.75f, 0.50f, 0.30f, 0.25f };
        private static readonly float[] TyreGrip = { 0f, 0.020f, 0.042f, 0.063f, 0.080f };
        private static readonly float[] BrakeForce = { 0f, 0.08f, 0.16f, 0.25f, 0.30f };
        private static readonly float[] Stiffness = { 0f, 0.08f, 0.16f, 0.26f, 0.28f };
        private static readonly float[] ChassisGrip = { 0f, 0.006f, 0.012f, 0.020f, 0.026f };
        private static readonly float[] Lightness = { 0f, 0.025f, 0.05f, 0.08f, 0.095f };
        private static readonly float[] NitroSize = { 1f, 1.2f, 1.45f, 1.75f, 2f };
        private static readonly float[] NitroStrength = { 1f, 1.12f, 1.28f, 1.45f, 1.55f };

        /// <summary>
        /// The car with everything fitted. <paramref name="stages"/> has nine entries, 0 to 4, and
        /// <paramref name="settings"/> six from -1 to 1: gearing, stiffness, height, balance, downforce, nitro.
        /// </summary>
        public static VehicleConfig Build(VehicleConfig stock, int[] stages, float[] settings = null)
        {
            VehicleConfig car = Object.Instantiate(stock);
            car.name = stock.name + " (built)";
            car.hideFlags = HideFlags.DontSave;

            float torque = (1f + EngineTorque[Stage(stages, 0)]) * (1f + TurboTorque[Stage(stages, 1)])
                           * (1f + EcuTorque[Stage(stages, 2)]);
            Power(car, torque);
            Revs(car, 1f + EcuRevs[Stage(stages, 2)]);

            int turbo = Stage(stages, 1);
            if (turbo > 0)
            {
                car.TurboWhistle = Mathf.Max(car.TurboWhistle, 0.18f + 0.10f * turbo);
                car.BlowOffLevel = Mathf.Max(car.BlowOffLevel, 0.20f + 0.12f * turbo);
            }

            car.ShiftTime *= ShiftShare[Stage(stages, 3)];
            car.BrakeForce *= 1f + BrakeForce[Stage(stages, 5)];
            Weigh(car, 1f - Lightness[Stage(stages, 7)]);
            Stiffen(car, 1f + Stiffness[Stage(stages, 6)]);
            Grip(car, (1f + TyreGrip[Stage(stages, 4)]) * (1f + ChassisGrip[Stage(stages, 6)]));

            if (settings != null)
            {
                car.FinalDrive *= 1f - 0.12f * Setting(settings, 0);
                Stiffen(car, 1f + 0.18f * Setting(settings, 1));
                float height = 0.035f * Setting(settings, 2);
                car.SuspensionRestLength += height;

                // A car set higher keeps its weight where it was, or it would go over in the first hairpin.
                car.CenterOfMass.y -= Mathf.Max(0f, height);
                car.RearGripBias = Mathf.Clamp(car.RearGripBias - 0.035f * Setting(settings, 3), 0.95f, 1.2f);
                float wing = Setting(settings, 4);
                car.Downforce *= 1f + 0.45f * wing;
                car.AeroDrag *= 1f + 0.14f * wing;
            }

            return car;
        }

        /// <summary>How long the bottle lasts and how hard it pushes, against a stock one.</summary>
        public static void Bottle(int[] stages, float[] settings, out float size, out float strength)
        {
            int stage = Stage(stages, 8);
            float hard = settings != null ? Setting(settings, 5) : 0f;
            size = NitroSize[stage] * (1f - 0.30f * hard);
            strength = NitroStrength[stage] * (1f + 0.30f * hard);
        }

        /// <summary>
        /// Brings a car to an index by turning its power and its grip up or down together. It is how a car that
        /// is too fast for a class is let in, and how a rival is made a match for it. Changes the copy it is given.
        /// </summary>
        public static void BringTo(VehicleConfig car, int index)
        {
            int now = PerformanceIndex.Of(car).Value;
            if (Mathf.Abs(now - index) <= 2)
            {
                return;
            }

            bool up = index > now;
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 8; i++)
            {
                float middle = 0.5f * (low + high);
                VehicleConfig trial = Object.Instantiate(car);
                Turn(trial, up ? middle : -middle);
                int value = PerformanceIndex.Of(trial).Value;
                Object.DestroyImmediate(trial);
                if (up ? value <= index : value > index)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            // From the side that keeps it inside: a car one over the line is not in the class.
            Turn(car, up ? low : -high);
        }

        private static void Turn(VehicleConfig car, float by)
        {
            if (by >= 0f)
            {
                Power(car, 1f + 1.3f * by);
                Grip(car, 1f + 0.28f * by);
                car.BrakeForce *= 1f + 0.35f * by;
                car.ShiftTime *= 1f - 0.5f * by;
            }
            else
            {
                Power(car, 1f + 0.72f * by);
                Grip(car, 1f + 0.30f * by);
            }
        }

        private static int Stage(int[] stages, int part) =>
            stages != null && part < stages.Length ? Mathf.Clamp(stages[part], 0, 4) : 0;

        private static float Setting(float[] settings, int at) =>
            at < settings.Length ? Mathf.Clamp(settings[at], -1f, 1f) : 0f;

        /// <summary>
        /// More torque, and gears long enough to use it: what a car reaches goes with the cube root of its power.
        /// </summary>
        private static void Power(VehicleConfig car, float share)
        {
            car.MaxTorqueNm *= share;
            car.FinalDrive /= Mathf.Pow(share, 0.30f);
        }

        private static void Revs(VehicleConfig car, float share)
        {
            car.RedlineRpm *= share;
            car.UpshiftRpm *= share;
        }

        private static void Weigh(VehicleConfig car, float share)
        {
            car.Mass *= share;
            car.SuspensionStiffness *= share;
            car.SuspensionDamping *= share;
            car.AntiRollStiffness *= share;
            car.BrakeForce *= share;
        }

        private static void Stiffen(VehicleConfig car, float share)
        {
            float standing = car.Mass * 2.4525f / Mathf.Max(1f, car.SuspensionStiffness);
            car.SuspensionStiffness *= share;
            car.SuspensionDamping *= Mathf.Sqrt(share);
            car.AntiRollStiffness *= share;

            // Harder springs give way less; the car keeps the height it was drawn at.
            car.SuspensionRestLength += car.Mass * 2.4525f / Mathf.Max(1f, car.SuspensionStiffness) - standing;
        }

        private static void Grip(VehicleConfig car, float share)
        {
            Keyframe[] keys = car.LateralGrip.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].value *= share;
                keys[i].inTangent *= share;
                keys[i].outTangent *= share;
            }

            car.LateralGrip = new AnimationCurve(keys);
            car.BrakeForce *= Mathf.Max(1f, share);

            float over = VehicleController.RideHeightOf(car) + car.CenterOfMass.y;
            if (share > 1f && over > 0.05f)
            {
                car.CenterOfMass.y -= over - over / share;
            }
        }
    }
}
