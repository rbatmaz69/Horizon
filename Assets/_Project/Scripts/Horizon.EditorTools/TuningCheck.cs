using System.Text;
using Horizon.Career;
using Horizon.Core;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Builds every car at every stage and with every setting at both ends, and asks what a driver would find
    /// out the hard way: does it tip before it slides, does it sit on its floor, is each stage faster than the
    /// one before, and does it stay within two classes of where it started.
    /// </summary>
    public static class TuningCheck
    {
        [MenuItem("Tools/Horizon/Validate Tuning", priority = 46)]
        public static void Run()
        {
            int faults = 0;
            var table = new StringBuilder("[Horizon] Tuning, index by stage (stock, street, sport, race, unique):\n");
            for (int body = 0; body < VehicleConfigPresets.All.Length; body++)
            {
                (string name, string path) = VehicleConfigPresets.All[body];
                var stock = AssetDatabase.LoadAssetAtPath<VehicleConfig>(path);
                if (stock == null)
                {
                    Fault($"{name} has no configuration at {path}");
                    continue;
                }

                float stockMargin = Margin(stock);
                PerformanceIndex first = PerformanceIndex.Of(stock);
                int before = 0;
                table.Append($"  {name,-12}");
                for (int stage = 0; stage <= PartCatalog.Unique; stage++)
                {
                    var stages = new int[PartCatalog.Kinds];
                    System.Array.Fill(stages, stage);
                    VehicleConfig built = CarTuning.Build(stock, stages);
                    PerformanceIndex index = PerformanceIndex.Of(built);
                    table.Append($" {index.Value,4}{CarClasses.Of(index.Value)}");
                    if (stage > 0 && index.Value <= before)
                    {
                        Fault($"{name} is no faster at stage {stage}: {before} to {index.Value}");
                    }

                    if (CarClasses.Of(index.Value) - CarClasses.Of(first.Value) > 2 && stage <= PartCatalog.Stages)
                    {
                        Fault($"{name} climbs more than two classes at stage {stage}");
                    }

                    before = index.Value;
                    Stand(built, $"{name} at stage {stage}");
                    for (int slider = 0; slider < CarTuning.Sliders; slider++)
                    {
                        for (int end = -1; end <= 1; end += 2)
                        {
                            var settings = new float[CarTuning.Sliders];
                            settings[slider] = end;
                            VehicleConfig set = CarTuning.Build(stock, stages, settings);
                            Stand(set, $"{name} at stage {stage} with setting {slider} at {end}");
                            Object.DestroyImmediate(set);
                        }
                    }

                    Object.DestroyImmediate(built);
                }

                // One part at a time may cost nothing: a part that makes a car slower is a trap.
                for (int part = 0; part < PartCatalog.Kinds; part++)
                {
                    var one = new int[PartCatalog.Kinds];
                    one[part] = PartCatalog.Stages;
                    VehicleConfig built = CarTuning.Build(stock, one);
                    int index = PerformanceIndex.Of(built).Value;
                    if (index < first.Value)
                    {
                        Fault($"{name} loses {first.Value - index} with race {PartCatalog.Names[part].ToLowerInvariant()}");
                    }

                    Object.DestroyImmediate(built);
                }

                table.Append($"   margin {stockMargin:0.00}\n");

                void Stand(VehicleConfig car, string what)
                {
                    // Sag under the car's own weight has to leave travel in both directions.
                    float sag = car.Mass * 9.81f / 4f / car.SuspensionStiffness;
                    if (sag < 0.02f || sag > car.SuspensionRestLength * 0.75f)
                    {
                        Fault($"{what} sags {sag * 100f:0.0} cm of {car.SuspensionRestLength * 100f:0.0}");
                    }

                    if (Margin(car) < stockMargin * 0.94f)
                    {
                        Fault($"{what} tips sooner: grip against tipping {Margin(car):0.00}, stock {stockMargin:0.00}");
                    }

                    if (VehicleController.RideHeightOf(car) + car.CenterOfMass.y < 0.12f)
                    {
                        Fault($"{what} has its weight {VehicleController.RideHeightOf(car) + car.CenterOfMass.y:0.00} m over the road");
                    }
                }
            }

            Debug.Log(table.ToString());
            if (faults == 0)
            {
                Debug.Log("[Horizon] Tuning: every car at every stage stands, slides before it tips and gets faster.");
            }

            static float Margin(VehicleConfig car) =>
                car.StaticTippingPointG() / (car.LateralGrip.Evaluate(1f) * Mathf.Max(1f, car.RearGripBias));

            void Fault(string what)
            {
                faults++;
                if (faults <= 40)
                {
                    Debug.LogError("[Horizon] Tuning: " + what + ".");
                }
            }
        }
    }
}
