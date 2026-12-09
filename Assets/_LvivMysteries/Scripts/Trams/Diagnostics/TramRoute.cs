#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    /// <summary>World-space rail centreline. Import real railway=tram geometry from OSM; do not infer it from roads.</summary>
    public sealed class TramRoute : MonoBehaviour
    {
        [Tooltip("Ordered track centreline points, including 20+ metres offscreen at each end.")]
        public Transform[] waypoints = Array.Empty<Transform>();
        [Tooltip("OFF for OSM geometry; curvature smoothing can cause rails to leave the mapped alignment.")]
        public bool smoothCorners = false;
        [Range(2, 32)] public int samplesPerSegment = 8;
        public TramStopMarker[] stops = Array.Empty<TramStopMarker>();

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<float> _distances = new List<float>();
        public float LengthMeters { get; private set; }
        public bool Valid => _points.Count >= 2 && LengthMeters > 0.1f;

        private void Awake() => Rebuild();
        private void OnEnable() { if (!Valid) Rebuild(); }

        public void Rebuild()
        {
            _points.Clear(); _distances.Clear(); LengthMeters = 0f;
            if (waypoints == null || waypoints.Length < 2) return;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] == null || waypoints[i + 1] == null) continue;
                Vector3 a = waypoints[i].position, b = waypoints[i + 1].position;
                if (_points.Count == 0) Add(a);
                if (!smoothCorners) { Add(b); continue; }
                Vector3 before = waypoints[Mathf.Max(0, i - 1)].position;
                Vector3 after = waypoints[Mathf.Min(waypoints.Length - 1, i + 2)].position;
                for (int j = 1; j <= samplesPerSegment; j++)
                    Add(Catmull(before, a, b, after, (float)j / samplesPerSegment));
            }
        }

        private void Add(Vector3 point)
        {
            if (_points.Count > 0)
            {
                float delta = Vector3.Distance(_points[_points.Count - 1], point);
                if (delta < 0.0001f) return;
                LengthMeters += delta;
            }
            _points.Add(point);
            _distances.Add(LengthMeters);
        }

        private static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public Vector3 PositionAt(float metres)
        {
            if (_points.Count < 2) return transform.position;
            // Extend beyond both ends so the whole articulated train can spawn/despawn off-screen.
            if (metres < 0f)
                return _points[0] + (_points[1] - _points[0]).normalized * metres;
            if (metres > LengthMeters)
                return _points[_points.Count - 1] +
                    (_points[_points.Count - 1] - _points[_points.Count - 2]).normalized *
                    (metres - LengthMeters);
            int index = _distances.BinarySearch(metres);
            if (index >= 0) return _points[index];
            index = ~index;
            if (index <= 0) return _points[0];
            if (index >= _points.Count) return _points[_points.Count - 1];
            float d0 = _distances[index - 1], d1 = _distances[index];
            return Vector3.Lerp(_points[index - 1], _points[index],
                Mathf.InverseLerp(d0, d1, metres));
        }

        public Vector3 TangentAt(float metres)
        {
            Vector3 tangent = PositionAt(metres + 0.35f) - PositionAt(metres - 0.35f);
            tangent.y = 0f;
            return tangent.sqrMagnitude > 0.0001f ? tangent.normalized : Vector3.forward;
        }

        public float NearestDistance(Vector3 worldPosition)
        {
            if (!Valid) return 0f;
            float nearest = float.MaxValue, result = 0f;
            for (int i = 1; i < _points.Count; i++)
            {
                Vector3 from = _points[i - 1], delta = _points[i] - from;
                float t = Mathf.Clamp01(Vector3.Dot(worldPosition - from, delta) /
                    Mathf.Max(0.0001f, delta.sqrMagnitude));
                float distanceSq = (worldPosition - (from + t * delta)).sqrMagnitude;
                if (distanceSq < nearest)
                {
                    nearest = distanceSq;
                    result = Mathf.Lerp(_distances[i - 1], _distances[i], t);
                }
            }
            return result;
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null) return;
            Gizmos.color = new Color(0.9f, 0.5f, 0.15f);
            for (int i = 1; i < waypoints.Length; i++)
                if (waypoints[i - 1] != null && waypoints[i] != null)
                    Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
        }
    }
}

#endif
