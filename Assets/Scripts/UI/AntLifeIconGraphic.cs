using UnityEngine;
using UnityEngine.UI;

namespace GardenRun.UI
{
    /// <summary>Small vector ant silhouette used for readable active/lost life states.</summary>
    public sealed class AntLifeIconGraphic : Graphic
    {
        [SerializeField] private bool activeLife = true;
        private const int CircleSegments = 12;

        public void SetActiveLife(bool active)
        {
            if (activeLife == active) return;
            activeLife = active;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float s = Mathf.Min(r.width, r.height);
            Vector2 center = r.center;
            Color c = activeLife ? color : new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, 0.7f);
            AddLeg(vh, center + new Vector2(-s * .02f, s * .03f), center + new Vector2(-s * .22f, s * .27f), s * .055f, c);
            AddLeg(vh, center + new Vector2(-s * .02f, 0), center + new Vector2(-s * .24f, 0), s * .055f, c);
            AddLeg(vh, center + new Vector2(-s * .02f, -s * .03f), center + new Vector2(-s * .22f, -s * .27f), s * .055f, c);
            AddLeg(vh, center + new Vector2(s * .04f, s * .03f), center + new Vector2(s * .23f, s * .27f), s * .055f, c);
            AddLeg(vh, center + new Vector2(s * .04f, 0), center + new Vector2(s * .24f, 0), s * .055f, c);
            AddLeg(vh, center + new Vector2(s * .04f, -s * .03f), center + new Vector2(s * .23f, -s * .27f), s * .055f, c);
            AddCircle(vh, center + new Vector2(-s * .23f, 0), s * .18f, c, activeLife);
            AddCircle(vh, center + new Vector2(0, 0), s * .12f, c, activeLife);
            AddCircle(vh, center + new Vector2(s * .21f, 0), s * .145f, c, activeLife);
            AddLeg(vh, center + new Vector2(s * .18f, s * .09f), center + new Vector2(s * .29f, s * .25f), s * .035f, c);
            AddLeg(vh, center + new Vector2(s * .18f, s * .09f), center + new Vector2(s * .42f, s * .30f), s * .025f, c);
        }

        private static void AddCircle(VertexHelper vh, Vector2 p, float radius, Color c, bool filled)
        {
            int start = vh.currentVertCount;
            if (filled) vh.AddVert(p, c, Vector2.zero);
            else
            {
                vh.AddVert(p, c, Vector2.zero);
                vh.AddVert(p, new Color(c.r, c.g, c.b, 0f), Vector2.zero);
            }
            for (int i = 0; i <= CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                Vector2 edge = p + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vh.AddVert(edge, c, Vector2.zero);
                if (filled)
                {
                    if (i < CircleSegments) vh.AddTriangle(start, start + i + 1, start + i + 2);
                }
                else
                {
                    Vector2 inner = p + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * .7f;
                    vh.AddVert(inner, new Color(c.r, c.g, c.b, 0f), Vector2.zero);
                    if (i < CircleSegments)
                    {
                        int a = start + 2 + i * 2;
                        vh.AddTriangle(a, a + 2, a + 1);
                        vh.AddTriangle(a + 1, a + 2, a + 3);
                    }
                }
            }
        }

        private static void AddLeg(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 n = (b - a).normalized;
            Vector2 perpendicular = new Vector2(-n.y, n.x) * width * .5f;
            int start = vh.currentVertCount;
            vh.AddVert(a - perpendicular, c, Vector2.zero);
            vh.AddVert(a + perpendicular, c, Vector2.zero);
            vh.AddVert(b + perpendicular, c, Vector2.zero);
            vh.AddVert(b - perpendicular, c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
