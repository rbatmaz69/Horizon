using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The paints the player can choose between.
    ///
    /// <para><b>One table, read twice.</b> The material asset and the swatch the player taps are both
    /// built from these rows. Two tables would be two tables that drift, and the failure is a menu that
    /// lies about what the car will look like — which nobody would notice until they had already
    /// driven away in the wrong colour.</para>
    ///
    /// <para><b>Index 0 is the existing <c>M_CarBody.mat</c>.</b> Not a new "Ember" asset alongside it:
    /// keeping the original path means the default car is byte-for-byte the car it was, the prefab's
    /// existing material reference still resolves, and nothing is orphaned for
    /// <c>HorizonAssetUtility.ReportOrphanedAssets</c> to complain about. Its colour is repeated here
    /// because the swatch needs it, and it is the one row where the value is a copy of something rather
    /// than the source of it — <c>LoadOrCreateMaterial</c> leaves an existing asset alone, so retinting
    /// the .mat by hand would leave this swatch behind. Worth knowing before wondering why.</para>
    ///
    /// <para><b>That paragraph had the danger the wrong way round, and the real one is worse.</b>
    /// <c>LoadOrCreateMaterial</c> returning an existing asset untouched does not merely mean a
    /// hand-retint survives — it means <b>this table stopped being read</b> the moment all eight .mat
    /// files existed on disk. Every number in it below was the seed of an asset, once, and has been
    /// decoration ever since: editing a smoothness here changed nothing, on any build, and nothing said
    /// so. <see cref="Apply"/> is what makes the table the source of truth it claims to be, and it is
    /// <see cref="VehicleConfigReset"/>'s shape exactly — a button nobody presses is not a guard.</para>
    ///
    /// <para><b>Deleting and recreating would have been the wrong fix</b>: new GUIDs, a broken material
    /// reference in the vehicle prefab, and eight assets for
    /// <c>HorizonAssetUtility.ReportOrphanedAssets</c> to name.</para>
    ///
    /// <para>Twelve in one colour and eight with a roof in another, in rows of four. Few enough that
    /// every one could be given a smoothness and a metallic of its own — which is the entire reason
    /// these are materials and not a hue slider. Deliberately warmer and more saturated than the six
    /// ambient traffic colours in <c>PrototypeSetup.PrototypeMaterials</c>: those are muted on purpose so
    /// traffic does not pull the eye, and the player's car is the one thing on screen that should.</para>
    ///
    /// <para><b>Append, never insert.</b> A paint is saved, and sent to other players, as its place in this
    /// table.</para>
    /// </summary>
    internal static class CarPaintPalette
    {
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";

        internal readonly struct Paint
        {
            /// <summary>Shown under the swatch.</summary>
            public readonly string Name;

            public readonly string AssetPath;

            public readonly Color Colour;

            public readonly float Smoothness;

            public readonly float Metallic;

            /// <summary>The roof's colour, with an alpha of nought on a car painted in one.</summary>
            public readonly Color Roof;

            public bool TwoTone => Roof.a > 0f;

            public Paint(string name, string assetPath, Color colour, float smoothness, float metallic,
                Color roof = default)
            {
                Roof = roof;
                Name = name;
                AssetPath = assetPath;
                Colour = colour;
                Smoothness = smoothness;
                Metallic = metallic;
            }
        }

        /// <summary>
        /// The paints. <b>The first eight colours are exactly what they were; every smoothness and every
        /// metallic came down, and the relative order between them is kept.</b>
        ///
        /// <para><b>There are no reflection probes in this project</b>, by budget, so
        /// <c>unity_SpecCube0</c> is the skybox — which is what <i>The sky</i> already turns on its head
        /// when it explains that greying the dome was half the fix for a wet road reflecting blue in a
        /// rainstorm. Every one of these was above half. Above about half smoothness a surface stops
        /// being its own colour and becomes whatever hangs over it, which is the trap already recorded
        /// against <c>WetSurfaces</c> at 0.80 turning the Kehrtunnel's bore into a blue river. On a car
        /// it showed as the broad specular smear washing the fastback's deck from dark red to pale pink
        /// across one panel in <c>DriverPreview_1_AsShipped.png</c>.</para>
        ///
        /// <para><b>Metallic fell furthest and that is the less obvious half.</b> A metal has no diffuse
        /// term at all — it is nothing but its reflection — so Graphite at 0.60 with no probe in the
        /// world was a dark mirror of a gradient rather than a colour. Smoothness makes the reflection
        /// sharp; metallic makes it the only thing there is.</para>
        ///
        /// <para><b>The colours are deliberately not touched.</b> This is one curve applied to the whole
        /// palette, so the answer to it is the two numbers it is expressed in — the argument <i>The
        /// frame</i> makes about the tone map, where fifty recoloured tints, each of which looks right
        /// alone and none of which can be attributed, is the failure to avoid.</para>
        /// </summary>
        internal static readonly Paint[] All =
        {
            // The car as it has always been. See the class note for why this row is the odd one.
            new Paint("Ember", MaterialsFolder + "/M_CarBody.mat",
                new Color(0.86f, 0.36f, 0.17f), 0.26f, 0.03f),

            // A deep near-metallic, and still the glossiest thing in the row. Its comment used to say
            // that high smoothness "is what makes the fastback's shoulder line catch the sun" — which
            // was aspirational, because until the ring creases went in that car had no shoulder line to
            // catch anything. It has one now, and it is geometry, so it does not need a mirror finish to
            // be visible.
            new Paint("Midnight", MaterialsFolder + "/M_CarPaint_Midnight.mat",
                new Color(0.10f, 0.13f, 0.24f), 0.32f, 0.10f),

            new Paint("Racing Green", MaterialsFolder + "/M_CarPaint_Racing.mat",
                new Color(0.09f, 0.24f, 0.16f), 0.29f, 0.07f),

            // The flattest of the eight, as it always was: a works-team white. It used to be the only
            // paint here that read as matte and it is now the far end of a range rather than an
            // exception, which is why it came down least in absolute terms.
            new Paint("Chalk", MaterialsFolder + "/M_CarPaint_Chalk.mat",
                new Color(0.88f, 0.87f, 0.83f), 0.18f, 0.00f),

            new Paint("Sunflower", MaterialsFolder + "/M_CarPaint_Sunflower.mat",
                new Color(0.92f, 0.72f, 0.16f), 0.27f, 0.04f),

            new Paint("Signal Red", MaterialsFolder + "/M_CarPaint_Signal.mat",
                new Color(0.68f, 0.10f, 0.09f), 0.28f, 0.05f),

            // Cold and bright, so the palette is not eight warm colours. It is also the one that looks
            // most different at dusk, when the fog goes amber and everything else warms with it.
            new Paint("Ice Blue", MaterialsFolder + "/M_CarPaint_Ice.mat",
                new Color(0.52f, 0.70f, 0.80f), 0.30f, 0.06f),

            // Nearly black, low colour, and the closest thing here to bare metal — which is now a
            // matter of it being the darkest and the most reflective of eight, rather than of it being
            // an actual mirror. It still reads as a silhouette at distance, which is the point of it.
            new Paint("Graphite", MaterialsFolder + "/M_CarPaint_Graphite.mat",
                new Color(0.20f, 0.21f, 0.23f), 0.34f, 0.12f),

            // Four for the gaps the first eight leave: a blue that is a colour rather than a night, a
            // pastel, a purple and a pale metallic.
            new Paint("Cobalt", MaterialsFolder + "/M_CarPaint_Cobalt.mat",
                new Color(0.12f, 0.33f, 0.68f), 0.30f, 0.06f),

            new Paint("Sage", MaterialsFolder + "/M_CarPaint_Sage.mat",
                new Color(0.55f, 0.66f, 0.52f), 0.24f, 0.02f),

            new Paint("Plum", MaterialsFolder + "/M_CarPaint_Plum.mat",
                new Color(0.36f, 0.13f, 0.27f), 0.32f, 0.10f),

            new Paint("Champagne", MaterialsFolder + "/M_CarPaint_Champagne.mat",
                new Color(0.76f, 0.66f, 0.50f), 0.31f, 0.12f),

            TwoTone("Ember & Chalk", "EmberChalk", new Color(0.86f, 0.36f, 0.17f), Chalk),
            TwoTone("Ice & Chalk", "IceChalk", new Color(0.52f, 0.70f, 0.80f), Chalk),
            TwoTone("Sage & Chalk", "SageChalk", new Color(0.55f, 0.66f, 0.52f), Chalk),
            TwoTone("Cobalt & Chalk", "CobaltChalk", new Color(0.12f, 0.33f, 0.68f), Chalk),
            TwoTone("Sunflower & Black", "SunflowerBlack", new Color(0.92f, 0.72f, 0.16f), Black),
            TwoTone("Red & Black", "RedBlack", new Color(0.68f, 0.10f, 0.09f), Black),
            TwoTone("Green & Sand", "GreenSand", new Color(0.09f, 0.24f, 0.16f), new Color(0.76f, 0.66f, 0.50f)),
            TwoTone("Plum & Sand", "PlumSand", new Color(0.36f, 0.13f, 0.27f), new Color(0.76f, 0.66f, 0.50f)),

            // Gifts from here on. Rewards says what each one costs, by its place in this list.
            new Paint("Glacier", MaterialsFolder + "/M_CarPaint_Glacier.mat",
                new Color(0.30f, 0.66f, 0.68f), 0.31f, 0.08f),
            new Paint("Terracotta", MaterialsFolder + "/M_CarPaint_Terracotta.mat",
                new Color(0.62f, 0.27f, 0.17f), 0.22f, 0.02f),
            new Paint("Blossom", MaterialsFolder + "/M_CarPaint_Blossom.mat",
                new Color(0.88f, 0.56f, 0.64f), 0.27f, 0.03f),
            TwoTone("Sea & Sand", "SeaSand", new Color(0.12f, 0.42f, 0.48f), new Color(0.84f, 0.75f, 0.58f)),
            TwoTone("Night & Gold", "NightGold", new Color(0.05f, 0.06f, 0.10f), new Color(0.78f, 0.57f, 0.22f)),
            TwoTone("Sunset", "Sunset", new Color(0.90f, 0.46f, 0.20f), new Color(0.44f, 0.15f, 0.30f)),
            new Paint("Olive Grove", MaterialsFolder + "/M_CarPaint_OliveGrove.mat",
                new Color(0.36f, 0.38f, 0.17f), 0.26f, 0.05f),
            new Paint("Harbour Fog", MaterialsFolder + "/M_CarPaint_HarbourFog.mat",
                new Color(0.48f, 0.55f, 0.60f), 0.30f, 0.10f),
            TwoTone("Winter Light", "WinterLight", new Color(0.90f, 0.91f, 0.90f), new Color(0.32f, 0.52f, 0.68f)),
        };

        private static Color Chalk => new Color(0.88f, 0.87f, 0.83f);

        private static Color Black => new Color(0.09f, 0.09f, 0.10f);

        private static Paint TwoTone(string name, string asset, Color body, Color roof) =>
            new Paint(name, $"{MaterialsFolder}/M_CarPaint_{asset}.mat", body, 0.28f, 0.04f, roof);

        /// <summary>The names in order, for the menu, which is not editor-only and cannot read this table.</summary>
        internal static string[] Names => System.Array.ConvertAll(All, paint => paint.Name);

        /// <summary>
        /// Creates any paint asset that is missing, writes the table onto all of them, and returns them in
        /// table order.
        ///
        /// <para>The write is the point. See the class note: without it this table is a set of numbers
        /// that seeded some assets once and have not been read since.</para>
        /// </summary>
        internal static Material[] LoadOrCreate()
        {
            var materials = new Material[All.Length];
            var report = new System.Text.StringBuilder();
            int moved = 0;

            for (int i = 0; i < All.Length; i++)
            {
                Paint paint = All[i];
                Material material = HorizonAssetUtility.LoadOrCreateMaterial(
                    paint.AssetPath, System.IO.Path.GetFileNameWithoutExtension(paint.AssetPath),
                    paint.Colour, paint.Smoothness, paint.Metallic);

                float wasSmoothness = material.HasProperty(SmoothnessId)
                    ? material.GetFloat(SmoothnessId) : paint.Smoothness;
                float wasMetallic = material.HasProperty(MetallicId)
                    ? material.GetFloat(MetallicId) : paint.Metallic;

                Apply(material, paint);
                materials[i] = material;

                if (Mathf.Abs(wasSmoothness - paint.Smoothness) > 0.001f
                    || Mathf.Abs(wasMetallic - paint.Metallic) > 0.001f)
                {
                    moved++;
                    report.Append($"\n  {paint.Name,-13} smoothness {wasSmoothness:0.00} -> "
                                  + $"{paint.Smoothness:0.00}, metallic {wasMetallic:0.00} -> "
                                  + $"{paint.Metallic:0.00}");
                }
            }

            // Only the rows that moved, and a count either way. A material edit that silently did
            // nothing is exactly the failure this method exists to fix, so the number has to be printed
            // every build — but this runs twice per rebuild, once per PrototypeMaterials, and a table of
            // arrows pointing at themselves on the second pass is a log line that means nothing.
            UnityEngine.Debug.Log(moved == 0
                ? $"[Horizon] {All.Length} car paints, all already at the table's values."
                : $"[Horizon] {All.Length} car paints written, {moved} moved:{report}");

            return materials;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        /// <summary>
        /// Writes one row of the table onto its material, and marks the asset dirty so the write lands.
        /// </summary>
        private static void Apply(Material material, in Paint paint)
        {
            if (material == null)
            {
                return;
            }

            // Existing assets were made on URP/Lit; moving the shader rather than the asset keeps their GUID,
            // which is what every body in both scenes points at.
            Shader paintShader = CarModels.PaintShader;
            if (paintShader != null && material.shader != paintShader)
            {
                material.shader = paintShader;
            }

            material.SetFloat("_Coat", 0.45f + 1.4f * paint.Smoothness);
            material.SetColor(BaseColorId, paint.Colour);
            material.SetColor("_RoofColor", paint.Roof);
            material.SetFloat(SmoothnessId, paint.Smoothness);
            material.SetFloat(MetallicId, paint.Metallic);

            UnityEditor.EditorUtility.SetDirty(material);
        }
    }
}
