using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class RoundedLoopTrack
    {
        // =========================== CONSTANTS ===========================

        private const float EPSILON = 0.0001f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private readonly List<TrackSegment> _segments = new List<TrackSegment>();
        private readonly float _centerX;
        private readonly float _centerZ;
        private readonly float _width;
        private readonly float _height;
        private readonly float _cornerRadius;
        private readonly float _totalLength;
        private readonly float _topStartS;
        private readonly float _topEndS;

        // =========================== PROPERTIES ==========================

        public float CenterX => _centerX;
        public float CenterZ => _centerZ;
        public float Width => _width;
        public float Height => _height;
        public float CornerRadius => _cornerRadius;
        public float TotalLength => _totalLength;
        public float TopStartS => _topStartS;
        public float TopEndS => _topEndS;

        // ========================= PUBLIC METHODS ========================

        public RoundedLoopTrack(float centerX, float centerZ, float width, float height, float cornerRadius)
        {
            _centerX = centerX;
            _centerZ = centerZ;
            _width = width;
            _height = height;
            _cornerRadius = Mathf.Min(cornerRadius, width * 0.45f, height * 0.45f);

            float left = centerX - width * 0.5f;
            float right = centerX + width * 0.5f;
            float top = centerZ + height * 0.5f;
            float bottom = centerZ - height * 0.5f;
            float r = _cornerRadius;
            float arcLen = Mathf.PI * r * 0.5f;

            _segments.Add(TrackSegment.CreateLine(centerX, bottom, right - r, bottom));
            _segments.Add(TrackSegment.CreateArc(right - r, bottom + r, r, -Mathf.PI * 0.5f, 0f, arcLen));
            _segments.Add(TrackSegment.CreateLine(right, bottom + r, right, top - r));
            _segments.Add(TrackSegment.CreateArc(right - r, top - r, r, 0f, Mathf.PI * 0.5f, arcLen));
            _segments.Add(TrackSegment.CreateLine(right - r, top, left + r, top));
            _segments.Add(TrackSegment.CreateArc(left + r, top - r, r, Mathf.PI * 0.5f, Mathf.PI, arcLen));
            _segments.Add(TrackSegment.CreateLine(left, top - r, left, bottom + r));
            _segments.Add(TrackSegment.CreateArc(left + r, bottom + r, r, Mathf.PI, Mathf.PI * 1.5f, arcLen));
            _segments.Add(TrackSegment.CreateLine(left + r, bottom, centerX, bottom));

            float acc = 0f;
            for (int i = 0; i < _segments.Count; i++)
            {
                TrackSegment seg = _segments[i];
                seg.Start = acc;
                acc += seg.Length;
                seg.End = acc;
                _segments[i] = seg;
            }

            _totalLength = acc;
            _topStartS = _segments[4].Start;
            _topEndS = _segments[4].End;
        }

        public void Sample(float s, out Vector3 position, out Vector3 forward)
        {
            float d = ((s % _totalLength) + _totalLength) % _totalLength;
            for (int i = 0; i < _segments.Count; i++)
            {
                TrackSegment seg = _segments[i];
                if (d <= seg.End + EPSILON)
                {
                    float t = seg.Length > EPSILON ? Mathf.Clamp01((d - seg.Start) / seg.Length) : 0f;
                    if (seg.IsLine)
                    {
                        float x = Mathf.Lerp(seg.X0, seg.X1, t);
                        float z = Mathf.Lerp(seg.Z0, seg.Z1, t);
                        position = new Vector3(x, 0f, z);
                        forward = new Vector3(seg.X1 - seg.X0, 0f, seg.Z1 - seg.Z0).normalized;
                        return;
                    }

                    float angle = Mathf.Lerp(seg.Angle0, seg.Angle1, t);
                    float ax = seg.CenterX + Mathf.Cos(angle) * seg.Radius;
                    float az = seg.CenterZ + Mathf.Sin(angle) * seg.Radius;
                    position = new Vector3(ax, 0f, az);
                    forward = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)).normalized;
                    return;
                }
            }

            position = new Vector3(_centerX, 0f, _centerZ - _height * 0.5f);
            forward = Vector3.right;
        }

        public float GetTopSForX(float targetX)
        {
            TrackSegment seg = _segments[4];
            float span = Mathf.Max(EPSILON, seg.X0 - seg.X1);
            float t = Mathf.Clamp01((seg.X0 - targetX) / span);
            return seg.Start + t * seg.Length;
        }

        public float GetBottomSForX(float targetX)
        {
            if (targetX >= _centerX)
            {
                TrackSegment seg = _segments[0];
                float span = Mathf.Max(EPSILON, seg.X1 - seg.X0);
                float t = Mathf.Clamp01((targetX - seg.X0) / span);
                return seg.Start + t * seg.Length;
            }
            else
            {
                TrackSegment seg = _segments[8];
                float span = Mathf.Max(EPSILON, seg.X1 - seg.X0);
                float t = Mathf.Clamp01((targetX - seg.X0) / span);
                return seg.Start + t * seg.Length;
            }
        }

        public List<Vector3> SampleCenterlinePoints(int arcSubdivisions = 12)
        {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; i < _segments.Count; i++)
            {
                TrackSegment seg = _segments[i];
                int steps = seg.IsLine ? 1 : Mathf.Max(4, arcSubdivisions);
                for (int step = 0; step < steps; step++)
                {
                    float t = step / (float)steps;
                    float s = seg.Start + t * seg.Length;
                    Sample(s, out Vector3 pos, out _);
                    points.Add(pos);
                }
            }

            return points;
        }

        private struct TrackSegment
        {
            public bool IsLine;
            public float X0;
            public float Z0;
            public float X1;
            public float Z1;
            public float CenterX;
            public float CenterZ;
            public float Radius;
            public float Angle0;
            public float Angle1;
            public float Length;
            public float Start;
            public float End;

            public static TrackSegment CreateLine(float x0, float z0, float x1, float z1)
            {
                float len = Mathf.Max(0.01f, Vector2.Distance(new Vector2(x0, z0), new Vector2(x1, z1)));
                return new TrackSegment
                {
                    IsLine = true,
                    X0 = x0,
                    Z0 = z0,
                    X1 = x1,
                    Z1 = z1,
                    Length = len
                };
            }

            public static TrackSegment CreateArc(float cx, float cz, float radius, float angle0, float angle1, float len)
            {
                return new TrackSegment
                {
                    IsLine = false,
                    CenterX = cx,
                    CenterZ = cz,
                    Radius = radius,
                    Angle0 = angle0,
                    Angle1 = angle1,
                    Length = Mathf.Max(0.01f, len)
                };
            }
        }
    }
}
