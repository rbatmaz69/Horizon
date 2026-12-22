using System.Collections.Generic;
using Horizon.World;
using UnityEngine;

namespace Horizon.EditorTools
{
    public static partial class PrototypeSetup
    {
        /// <summary>
        /// Everything a region is known by, and the stretch of road it belongs to. The place itself is found:
        /// see <see cref="TryPlaceProp"/>.
        /// </summary>
        private static List<PropWish> RegionWishes(
            PrototypeMaterials materials, RoadShape road, RoadShape motorway, RoadShape circuit,
            IRoadPath pass, RoadCourse passCourse, IRoadPath ebental, RoadCourse ebentalCourse,
            IRoadPath stadtfeld, RoadCourse stadtfeldCourse,
            IRoadPath kalkgrat, RoadCourse kalkgratCourse, IRoadPath meerenge, RoadCourse meerengeCourse,
            IRoadPath yalikoy, RoadCourse yalikoyCourse, IRoadPath weissjoch, RoadCourse weissjochCourse,
            IRoadPath ring, RoadCourse ringCourse, IRoadPath bahce, RoadCourse bahceCourse)
        {
            Mesh rotor = HorizonAssetUtility.ReplaceAsset(
                RegionPropMeshes.TurbineRotor("TurbineRotorMesh"), GeneratedFolder + "/TurbineRotorMesh.asset");
            Material falling = FallMaterial();
            // Every turbine into the same wind, which is the one that shows their discs to the road.
            Vector3 whole = stadtfeld.GetPositionAtDistance(0f) - stadtfeld.GetPositionAtDistance(stadtfeld.Length);
            float windward = Mathf.Atan2(whole.x, whole.z) + 0.35f;

            float shore = MeerengeCourse.CrossingStart + MeerengeCourse.StructureLength;

            PlantPlacement Turned(PlantPlacement p) => new PlantPlacement(p.Position, Vector3.up, windward, 1f, p.Seed);

            return new List<PropWish>
            {
                // The rare and particular ones first: they take the ground the common ones would.
                new PropWish
                {
                    Name = "Waterfall", Path = pass, Course = passCourse, Shape = road,
                    From = MountainPassCourse.TownEndDistance + 150f, To = pass.Length - 200f,
                    Reach = new Vector3(15f, 12f, 5f), Near = 3f, Far = 45f, Uneven = 3.4f, Above = 9f, AgainstBank = true,
                    Draw = (s, p, r) => RegionPropMeshes.FallRocks(s, p, ref r),
                    After = (made, p, i) =>
                    {
                        Mesh water = HorizonAssetUtility.ReplaceAsset(
                            RegionPropMeshes.FallWater(p, "WaterfallMesh"), GeneratedFolder + "/WaterfallMesh.asset");
                        CreateMeshObject(made, "Water", water, new[] { falling }, addCollider: false, markStatic: false);
                    },
                },
                new PropWish
                {
                    Name = "Chapel", Path = pass, Course = passCourse, Shape = road,
                    From = pass.Length * 0.45f, To = pass.Length - 250f,
                    Reach = new Vector3(8f, 6f, 10.5f), Uneven = 3f,
                    Draw = (s, p, r) => RegionPropMeshes.Chapel(s, p, ref r),
                },
                new PropWish
                {
                    Name = "Alm", Path = pass, Course = passCourse, Shape = road,
                    From = MountainPassCourse.TownEndDistance + 200f, To = pass.Length - 200f, Count = 4,
                    Reach = new Vector3(14f, 12f, 11f), Near = 4f, Far = 80f, Uneven = 4.5f,
                    Draw = (s, p, r) => RegionPropMeshes.Alm(s, p, ref r),
                },

                new PropWish
                {
                    Name = "Farm", Path = ebental, Course = ebentalCourse, Shape = road,
                    From = 300f, To = ebental.Length - 300f, Count = 3,
                    Reach = new Vector3(20f, 8f, 15f), Near = 8f, Far = 60f, Uneven = 3f,
                    Draw = (s, p, r) => RegionPropMeshes.Farm(s, p, ref r),
                },
                new PropWish
                {
                    Name = "Vineyard", Path = ebental, Course = ebentalCourse, Shape = road,
                    From = 200f, To = ebental.Length - 200f, Count = 7,
                    Reach = new Vector3(23f, 1f, 37f), Near = 3f, Far = 28f, Uneven = 13f, Above = 25f,
                    Draw = (s, p, r) => RegionPropMeshes.Vineyard(s, p, 18f, 36f, ref r),
                },

                new PropWish
                {
                    Name = "Turbine", Path = stadtfeld, Course = stadtfeldCourse, Shape = road,
                    From = 700f, To = stadtfeld.Length - 500f, Count = 6,
                    Reach = new Vector3(5f, 5f, 5f), Near = 45f, Far = 130f, Uneven = 3f, Above = 30f, Below = 12f,
                    Draw = (s, p, r) => RegionPropMeshes.Turbine(s, Turned(p)),
                    After = (made, p, i) => AddRotor(made, Turned(p), rotor, materials, i % 3),
                },
                new PropWish
                {
                    Name = "Stadtfeldhof", Path = stadtfeld, Course = stadtfeldCourse, Shape = road,
                    From = 900f, To = stadtfeld.Length - 400f, Count = 2,
                    Reach = new Vector3(20f, 8f, 15f), Near = 10f, Far = 60f, Uneven = 3f,
                    Draw = (s, p, r) => RegionPropMeshes.Farm(s, p, ref r),
                },

                new PropWish
                {
                    Name = "YalikoyBoats", Path = yalikoy, Course = yalikoyCourse, Shape = road,
                    From = YalikoyCourse.CityStart - 700f, To = YalikoyCourse.CityEnd + 500f, Count = 2,
                    Reach = new Vector3(12f, 5f, 6f), Near = 2f, Far = 120f, Uneven = 3f, Below = 14f, Water = 45f,
                    Draw = (s, p, r) => RegionPropMeshes.BoatShed(s, p, ref r),
                },

                new PropWish
                {
                    Name = "Watchtower", Path = meerenge, Course = meerengeCourse, Shape = road,
                    From = 200f, To = MeerengeCourse.CrossingStart - 300f,
                    Reach = new Vector3(16f, 8f, 5f), Near = 5f, Far = 60f, Uneven = 4f, Above = 20f,
                    Draw = (s, p, r) => RegionPropMeshes.Watchtower(s, p, ref r),
                },
                new PropWish
                {
                    Name = "KalkNeedles", Path = kalkgrat, Course = kalkgratCourse, Shape = road,
                    From = KalkgratCourse.RevealDistance - 250f, To = kalkgrat.Length - 60f, Count = 7,
                    Reach = new Vector3(12f, 5f, 5f), Near = 3f, Far = 32f, Uneven = 7f, Above = 20f, Below = 7f,
                    Draw = (s, p, r) => RegionPropMeshes.Needles(s, p, 5, 11f, ref r),
                },
                new PropWish
                {
                    Name = "CoastNeedles", Path = meerenge, Course = meerengeCourse, Shape = road,
                    From = 60f, To = MeerengeCourse.CrossingStart - 150f, Count = 5,
                    Reach = new Vector3(12f, 5f, 5f), Near = 3f, Far = 32f, Uneven = 7f, Above = 20f, Below = 7f,
                    Draw = (s, p, r) => RegionPropMeshes.Needles(s, p, 5, 9f, ref r),
                },

                new PropWish
                {
                    Name = "Temple", Path = yalikoy, Course = yalikoyCourse, Shape = road,
                    From = YalikoyCourse.CityEnd + 500f, To = yalikoy.Length - 300f,
                    Reach = new Vector3(12f, 12f, 8f), Near = 6f, Far = 80f, Uneven = 4f, Above = 22f,
                    Draw = (s, p, r) => RegionPropMeshes.Temple(s, p, ref r),
                },
                new PropWish
                {
                    Name = "WhiteFarm", Path = yalikoy, Course = yalikoyCourse, Shape = road,
                    From = YalikoyCourse.CityEnd + 300f, To = yalikoy.Length - 200f, Count = 3,
                    Reach = new Vector3(16f, 6f, 10f), Near = 5f, Far = 70f, Uneven = 4f, Above = 20f,
                    Draw = (s, p, r) => RegionPropMeshes.WhiteFarm(s, p, ref r),
                },
                new PropWish
                {
                    Name = "ShoreFarm", Path = meerenge, Course = meerengeCourse, Shape = road,
                    From = shore + 250f, To = meerenge.Length - 100f,
                    Reach = new Vector3(16f, 6f, 10f), Near = 5f, Far = 70f, Uneven = 4f, Above = 20f,
                    Draw = (s, p, r) => RegionPropMeshes.WhiteFarm(s, p, ref r),
                },
                new PropWish
                {
                    Name = "Olives", Path = yalikoy, Course = yalikoyCourse, Shape = road,
                    From = 150f, To = yalikoy.Length - 150f, Count = 7,
                    Reach = new Vector3(23f, 4f, 30f), Near = 2f, Far = 45f, Uneven = 14f, Above = 25f, Below = 9f,
                    Draw = (s, p, r) => RegionPropMeshes.OliveGrove(s, p, 6, 5, ref r),
                },
                new PropWish
                {
                    Name = "ShoreOlives", Path = meerenge, Course = meerengeCourse, Shape = road,
                    From = shore + 150f, To = meerenge.Length - 60f, Count = 2,
                    Reach = new Vector3(23f, 4f, 30f), Near = 2f, Far = 45f, Uneven = 14f, Above = 25f, Below = 9f,
                    Draw = (s, p, r) => RegionPropMeshes.OliveGrove(s, p, 6, 5, ref r),
                },

                new PropWish
                {
                    Name = "MountainHut", Path = weissjoch, Course = weissjochCourse, Shape = road,
                    From = weissjoch.Length * 0.68f, To = weissjoch.Length - 60f, Count = 3,
                    Reach = new Vector3(9f, 9f, 6f), Near = 4f, Far = 60f, Uneven = 4.5f, Above = 16f, Below = 6f,
                    Draw = (s, p, r) => RegionPropMeshes.MountainHut(s, p, ref r),
                },

                new PropWish
                {
                    Name = "RingStand", Path = ring, Course = ringCourse, Shape = circuit,
                    From = WeissjochringCourse.LineDistance - 60f, To = WeissjochringCourse.LineDistance + 90f,
                    Side = -Mathf.RoundToInt(WeissjochringCourse.PaddockSide),
                    Reach = new Vector3(20f, 1.5f, 8f), Near = 6f, Far = 30f, Uneven = 3.5f,
                    Draw = (s, p, r) => RegionPropMeshes.Grandstand(s, p, 20f, PropSketch.Red, PropSketch.Sky, ref r),
                },
                new PropWish
                {
                    Name = "RingCornerStand", Path = ring, Course = ringCourse, Shape = circuit,
                    From = 1200f, To = ring.Length - 700f, Count = 5,
                    Reach = new Vector3(14f, 1.5f, 8f), Near = 7f, Far = 45f, Uneven = 3f,
                    Draw = (s, p, r) => RegionPropMeshes.Grandstand(s, p, 14f, PropSketch.Red, PropSketch.Sky, ref r),
                },
                new PropWish
                {
                    Name = "BahceStand", Path = bahce, Course = bahceCourse, Shape = circuit,
                    From = BahceRingCourse.LineDistance - 60f, To = BahceRingCourse.LineDistance + 90f,
                    Side = -Mathf.RoundToInt(BahceRingCourse.PaddockSide),
                    Reach = new Vector3(20f, 1.5f, 8f), Near = 6f, Far = 30f, Uneven = 3.5f,
                    Draw = (s, p, r) => RegionPropMeshes.Grandstand(s, p, 20f, PropSketch.Pink, PropSketch.Teal, ref r),
                },
                new PropWish
                {
                    Name = "BahceCornerStand", Path = bahce, Course = bahceCourse, Shape = circuit,
                    From = 800f, To = bahce.Length - 400f, Count = 4,
                    Reach = new Vector3(14f, 1.5f, 8f), Near = 7f, Far = 45f, Uneven = 3f,
                    Draw = (s, p, r) => RegionPropMeshes.Grandstand(s, p, 14f, PropSketch.Pink, PropSketch.Teal, ref r),
                },
            };
        }

        private static void BuildBoats(
            Transform parent, PrototypeMaterials materials, MountainField field, WaterBody[] waters,
            Vector3 westmeerFront, Vector3 westmeerOut, Vector3 crossing, Vector3 channel, Vector3 bayFront, Vector3 bayOut)
        {
            Mesh sail = Baked(RegionPropMeshes.Boat.Sail);
            Mesh ferry = Baked(RegionPropMeshes.Boat.Ferry);
            Mesh fishing = Baked(RegionPropMeshes.Boat.Fishing);
            Vector3 alongFront = Vector3.Cross(Vector3.up, westmeerOut);
            Vector3 alongBay = Vector3.Cross(Vector3.up, bayOut);
            Vector3 acrossChannel = Vector3.Cross(Vector3.up, channel);

            Boat("SailboatWestmeer", sail, westmeerFront + westmeerOut * 300f, alongFront, new Vector2(240f, 60f), 3.2f, 0.1f);
            Boat("FishingBoatWestmeer", fishing, westmeerFront + westmeerOut * 230f, alongFront, new Vector2(170f, 35f), 2.4f, 0.6f);
            Boat("FerryBogaz", ferry, crossing + channel * 260f, channel, new Vector2(520f, 90f), 6.5f, 0.2f);
            Boat("SailboatBogaz", sail, crossing + channel * 700f + acrossChannel * 330f, channel, new Vector2(330f, 60f), 3.4f, 0.7f);
            Boat("FishingBoatYalikoy", fishing, bayFront + bayOut * 210f, alongBay, new Vector2(200f, 40f), 2.4f, 0.4f);
            Boat("SailboatYalikoy", sail, bayFront + bayOut * 330f, alongBay, new Vector2(260f, 60f), 3f, 0.9f);

            void Boat(string name, Mesh mesh, Vector3 at, Vector3 along, Vector2 oval, float speed, float start) =>
                BuildBoat(parent, name, mesh, materials, field, waters, at, along, oval, speed,
                    mesh == ferry ? new Vector2(0.5f, 0.1f) : new Vector2(3.2f, 0.16f), start);

            Mesh Baked(RegionPropMeshes.Boat boat) => HorizonAssetUtility.ReplaceAsset(
                RegionPropMeshes.BoatMesh(boat, $"{boat}BoatMesh"), $"{GeneratedFolder}/{boat}BoatMesh.asset");
        }
    }
}
