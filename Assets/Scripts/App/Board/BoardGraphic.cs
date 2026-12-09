using UnityEngine;
using UnityEngine.UI;

namespace Nyangjari.App
{
    /// <summary>Draws the board's thin grid lines and thick region borders (between cells of different regions, and the outer frame).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BoardGraphic : MaskableGraphic
    {
        [SerializeField] float thin = 2f, thick = 7f;
        [SerializeField, Range(0f, 1f)] float thinAlpha = 0.3f;

        int n;
        int[] region;

        public void SetGrid(Nyangjari.Core.Grid grid)
        {
            n = grid.N;
            region = grid.Region;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (region == null) return;
            var r = rectTransform.rect;
            var s = r.width / n;
            Color32 strong = color, faint = new Color(color.r, color.g, color.b, color.a * thinAlpha);
            for (var i = 1; i < n; i++)
            {
                Quad(vh, r, r.xMin + i * s - thin / 2, r.yMin, r.xMin + i * s + thin / 2, r.yMax, faint);
                Quad(vh, r, r.xMin, r.yMax - i * s - thin / 2, r.xMax, r.yMax - i * s + thin / 2, faint);
            }
            for (var row = 0; row < n; row++)
            for (var col = 0; col < n; col++)
            {
                int cell = row * n + col;
                float x = r.xMin + (col + 1) * s, y = r.yMax - (row + 1) * s; // the cell's right edge and bottom edge
                if (col + 1 < n && region[cell] != region[cell + 1]) Quad(vh, r, x - thick / 2, y - thick / 2, x + thick / 2, y + s + thick / 2, strong);
                if (row + 1 < n && region[cell] != region[cell + n]) Quad(vh, r, x - s - thick / 2, y - thick / 2, x + thick / 2, y + thick / 2, strong);
            }
            Quad(vh, r, r.xMin, r.yMin, r.xMin + thick, r.yMax, strong);
            Quad(vh, r, r.xMax - thick, r.yMin, r.xMax, r.yMax, strong);
            Quad(vh, r, r.xMin, r.yMin, r.xMax, r.yMin + thick, strong);
            Quad(vh, r, r.xMin, r.yMax - thick, r.xMax, r.yMax, strong);
        }

        /// <summary>Adds an axis-aligned quad, clipped to the board rect <paramref name="r"/>.</summary>
        static void Quad(VertexHelper vh, Rect r, float x0, float y0, float x1, float y1, Color32 c)
        {
            x0 = Mathf.Max(x0, r.xMin);
            y0 = Mathf.Max(y0, r.yMin);
            x1 = Mathf.Min(x1, r.xMax);
            y1 = Mathf.Min(y1, r.yMax);
            var i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), c, Vector4.zero);
            vh.AddVert(new Vector3(x0, y1), c, Vector4.zero);
            vh.AddVert(new Vector3(x1, y1), c, Vector4.zero);
            vh.AddVert(new Vector3(x1, y0), c, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
