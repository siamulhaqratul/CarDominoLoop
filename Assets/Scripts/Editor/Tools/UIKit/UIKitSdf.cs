using UnityEngine;

namespace CarDominoLoop.Editor
{
    public static class UIKitSdf
    {
        // =========================== CONSTANTS ===========================

        private const float FULL_TURN_DEGREES = 360f;

        // ========================= STATIC METHODS ========================

        public static float Circle(Vector2 point, Vector2 center, float radius)
        {
            return (point - center).magnitude - radius;
        }

        public static float RoundBox(Vector2 point, Vector2 center, Vector2 halfSize, float cornerRadius)
        {
            Vector2 offset = point - center;
            Vector2 q = new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) - halfSize + new Vector2(cornerRadius, cornerRadius);
            Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cornerRadius;
        }

        public static float RotatedRoundBox(Vector2 point, Vector2 center, Vector2 halfSize, float cornerRadius, float angleDegrees)
        {
            Vector2 local = Rotate(point - center, -angleDegrees);
            return RoundBox(local, Vector2.zero, halfSize, cornerRadius);
        }

        public static float Capsule(Vector2 point, Vector2 start, Vector2 end, float thickness)
        {
            Vector2 toPoint = point - start;
            Vector2 segment = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(toPoint, segment) / Mathf.Max(1e-5f, Vector2.Dot(segment, segment)));
            return (toPoint - segment * t).magnitude - thickness * 0.5f;
        }

        public static float Ring(Vector2 point, Vector2 center, float radius, float thickness)
        {
            return Mathf.Abs((point - center).magnitude - radius) - thickness * 0.5f;
        }

        public static float Arc(Vector2 point, Vector2 center, float radius, float thickness, float startDegrees, float sweepDegrees)
        {
            Vector2 offset = point - center;
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            float relative = Mathf.Repeat(angle - startDegrees, FULL_TURN_DEGREES);
            if (relative <= sweepDegrees)
            {
                return Mathf.Abs(offset.magnitude - radius) - thickness * 0.5f;
            }

            Vector2 startPoint = PointOnCircle(center, radius, startDegrees);
            Vector2 endPoint = PointOnCircle(center, radius, startDegrees + sweepDegrees);
            return Mathf.Min((point - startPoint).magnitude, (point - endPoint).magnitude) - thickness * 0.5f;
        }

        public static float Polygon(Vector2 point, Vector2[] vertices)
        {
            float distanceSq = Vector2.Dot(point - vertices[0], point - vertices[0]);
            float sign = 1f;
            for (int i = 0, j = vertices.Length - 1; i < vertices.Length; j = i, i++)
            {
                Vector2 edge = vertices[j] - vertices[i];
                Vector2 toPoint = point - vertices[i];
                Vector2 closest = toPoint - edge * Mathf.Clamp01(Vector2.Dot(toPoint, edge) / Vector2.Dot(edge, edge));
                distanceSq = Mathf.Min(distanceSq, Vector2.Dot(closest, closest));

                bool aboveStart = point.y >= vertices[i].y;
                bool belowEnd = point.y < vertices[j].y;
                bool leftOfEdge = edge.x * toPoint.y > edge.y * toPoint.x;
                bool allTrue = aboveStart && belowEnd && leftOfEdge;
                bool allFalse = !aboveStart && !belowEnd && !leftOfEdge;
                if (allTrue || allFalse)
                {
                    sign = -sign;
                }
            }

            return sign * Mathf.Sqrt(distanceSq);
        }

        public static float Union(float first, float second)
        {
            return Mathf.Min(first, second);
        }

        public static float Subtract(float shape, float cutter)
        {
            return Mathf.Max(shape, -cutter);
        }

        public static Vector2 PointOnCircle(Vector2 center, float radius, float angleDegrees)
        {
            float radians = angleDegrees * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        public static Vector2 Rotate(Vector2 vector, float angleDegrees)
        {
            float radians = angleDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }
    }
}
