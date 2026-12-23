using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// A panel that is solid on the left and gone on the right, so a menu can stand on the world without a box
    /// round it. The colour holds for <c>solid</c> of the width and falls to nothing after it.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GradientGraphic : MaskableGraphic
    {
        private const int Steps = 10;

        [SerializeField, Range(0f, 1f)] private float solid = 0.5f;
        [Tooltip("Runs from the bottom edge up instead of from the left edge across.")]
        [SerializeField] private bool upward;

        public void Set(float share, bool fromBottom)
        {
            solid = share;
            upward = fromBottom;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;

            for (int i = 0; i <= Steps + 1; i++)
            {
                // Eased in steps, because one straight ramp shows its two ends as edges.
                float along = Mathf.Max(0, i - 1) / (float)Steps;
                float at = i == 0 ? 0f : Mathf.Lerp(solid, 1f, along);
                float left = 1f - along;
                Color32 tint = color;
                tint.a = (byte)(tint.a * left * left * (3f - 2f * left) * Mathf.Lerp(0.55f, 1f, left));

                Vector2 a = upward
                    ? new Vector2(rect.xMin, Mathf.Lerp(rect.yMin, rect.yMax, at))
                    : new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, at), rect.yMin);
                Vector2 b = upward ? new Vector2(rect.xMax, a.y) : new Vector2(a.x, rect.yMax);
                vh.AddVert(a, tint, Vector2.zero);
                vh.AddVert(b, tint, Vector2.zero);

                if (i > 0)
                {
                    int v = i * 2;
                    vh.AddTriangle(v - 2, v - 1, v + 1);
                    vh.AddTriangle(v - 2, v + 1, v);
                }
            }
        }
    }
}
