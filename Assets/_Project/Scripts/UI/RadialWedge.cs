using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class RadialWedge : MaskableGraphic, ICanvasRaycastFilter
    {
        public const float Inner = 38f, Outer = 150f;
        private float heading, half;

        public void SetSector(float angle, float size)
        {
            heading = angle;
            half = size * 0.5f;
            SetVerticesDirty();
        }

        public static Vector2 Direction(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        }

        public static int SectorAt(Vector2 point, int count)
        {
            if (count <= 0 || point.sqrMagnitude < Inner * Inner || point.sqrMagnitude > Outer * Outer) return -1;
            float angle = Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg;
            return Mathf.FloorToInt(Mathf.Repeat(angle + 180f / count, 360f) * count / 360f);
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            const int segments = 12;
            for (int i = 0; i <= segments; i++)
            {
                Vector2 direction = Direction(heading + Mathf.Lerp(-half + 1f, half - 1f, i / (float)segments));
                vertices.AddVert(direction * Inner, color, Vector2.zero);
                vertices.AddVert(direction * Outer, color, Vector2.zero);
                if (i == 0) continue;
                int index = i * 2;
                vertices.AddTriangle(index - 2, index, index - 1);
                vertices.AddTriangle(index, index + 1, index - 1);
            }
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 point)
                || point.sqrMagnitude < Inner * Inner || point.sqrMagnitude > Outer * Outer) return false;
            float angle = Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(angle, heading)) <= half;
        }
    }
}
