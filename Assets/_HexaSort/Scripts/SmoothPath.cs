using System.Collections.Generic;
using UnityEngine;

namespace HexaSort
{
    /// <summary>
    /// Generates a smooth Catmull-Rom spline from child waypoints.
    /// Provides distance-based position queries for PathMover and MeshPathGenerator.
    /// Mirrors the original Cocos Creator SmoothPath component.
    /// </summary>
    [ExecuteInEditMode]
    public class SmoothPath : MonoBehaviour
    {
        [Header("Path Settings")]
        [Tooltip("How smooth the line looks. Keep around 10-15.")]
        [Range(3, 30)]
        public int resolution = 12;

        [Tooltip("Check this to generate/update the path")]
        public bool autoUpdateFromChildren = true;

        [Tooltip("Flip the sequence of points (End to Start)")]
        public bool reverse = false;

        [Tooltip("Distance between each generated point along the track")]
        public float minStepDistance = 0.1f;

        [Header("Debug")]
        public bool drawGizmos = true;

        // --- Runtime data ---
        private List<Vector3> _waypoints = new List<Vector3>();
        private List<Vector3> _points = new List<Vector3>();
        private List<float> _cumulativeDistances = new List<float>();
        private float _totalDistance;
        private bool _isDirty = true;

        public int WaypointCount => _waypoints.Count;
        public int PointCount => _points.Count;
        public float TotalDistance => _totalDistance;
        public IReadOnlyList<Vector3> Points => _points;
        public IReadOnlyList<Vector3> Waypoints => _waypoints;
        public IReadOnlyList<float> CumulativeDistances => _cumulativeDistances;

        #region Unity Lifecycle

        private void OnEnable()
        {
            // Calculate immediately so the path is ready in both edit mode and play mode
            CalculatePath();
        }

        private void OnValidate()
        {
            MarkDirty();
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            // Ensure points are fresh
            if (_isDirty) CalculatePath();

            // Draw waypoint markers
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            foreach (var wp in _waypoints)
                Gizmos.DrawWireSphere(wp, 0.15f);

            // Draw smooth path
            Gizmos.color = new Color(0.4f, 0.6f, 1f, 0.5f);
            for (int i = 0; i < _points.Count - 1; i++)
                Gizmos.DrawLine(_points[i], _points[i + 1]);
        }

        #endregion

        #region Public API

        public void MarkDirty()
        {
            _isDirty = true;
        }

        /// <summary>
        /// Recalculate waypoints from child transforms, then generate the smooth path.
        /// </summary>
        public void CalculatePath()
        {
            GatherWaypoints();
            GeneratePoints();
            CalculateDistances();
            _isDirty = false;
        }

        /// <summary>
        /// World-space position at a given absolute distance along the path.
        /// </summary>
        public Vector3 GetPositionAtDistance(float distance)
        {
            if (_isDirty) CalculatePath();
            if (_points.Count == 0) return transform.position;
            if (_points.Count == 1 || distance <= 0f) return _points[0];
            if (distance >= _totalDistance) return _points[_points.Count - 1];

            // Binary search for the segment
            int lo = 0, hi = _cumulativeDistances.Count - 1;
            while (lo < hi - 1)
            {
                int mid = (lo + hi) >> 1;
                if (_cumulativeDistances[mid] <= distance)
                    lo = mid;
                else
                    hi = mid;
            }

            float segLen = _cumulativeDistances[hi] - _cumulativeDistances[lo];
            float t = segLen > Mathf.Epsilon
                ? (distance - _cumulativeDistances[lo]) / segLen
                : 0f;

            return Vector3.Lerp(_points[lo], _points[hi], t);
        }

        /// <summary>
        /// Alias matching the original getSplinePosition API.
        /// </summary>
        public Vector3 GetSplinePosition(float distance) => GetPositionAtDistance(distance);

        /// <summary>
        /// Approximate tangent (forward direction) at a given distance.
        /// </summary>
        public Vector3 GetTangentAtDistance(float distance)
        {
            if (_isDirty) CalculatePath();
            if (_points.Count < 2) return Vector3.forward;

            float eps = 0.01f;
            Vector3 a = GetPositionAtDistance(Mathf.Max(0, distance - eps));
            Vector3 b = GetPositionAtDistance(Mathf.Min(_totalDistance, distance + eps));
            Vector3 dir = (b - a);
            return dir.sqrMagnitude > Mathf.Epsilon ? dir.normalized : Vector3.forward;
        }

        /// <summary>
        /// Normalised progress [0..1] → world position.
        /// </summary>
        public Vector3 GetPositionAtProgress(float t)
        {
            if (_isDirty) CalculatePath();
            return GetPositionAtDistance(Mathf.Clamp01(t) * _totalDistance);
        }

        #endregion

        #region Internal

        private void GatherWaypoints()
        {
            _waypoints.Clear();
            int childCount = transform.childCount;
            for (int i = 0; i < childCount; i++)
                _waypoints.Add(transform.GetChild(i).position);

            if (reverse && _waypoints.Count > 0)
                _waypoints.Reverse();
        }

        private void GeneratePoints()
        {
            _points.Clear();
            if (_waypoints.Count < 2)
            {
                if (_waypoints.Count == 1)
                    _points.Add(_waypoints[0]);
                return;
            }

            // For 2 points, just lerp
            if (_waypoints.Count == 2)
            {
                for (int i = 0; i <= resolution; i++)
                {
                    float t = (float)i / resolution;
                    _points.Add(Vector3.Lerp(_waypoints[0], _waypoints[1], t));
                }
                return;
            }

            // Catmull-Rom through all waypoints
            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                Vector3 p0 = i == 0
                    ? _waypoints[0]
                    : _waypoints[i - 1];
                Vector3 p1 = _waypoints[i];
                Vector3 p2 = _waypoints[i + 1];
                Vector3 p3 = i + 2 < _waypoints.Count
                    ? _waypoints[i + 2]
                    : _waypoints[_waypoints.Count - 1];

                for (int r = 0; r < resolution; r++)
                {
                    float t = (float)r / resolution;
                    _points.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            // Add final point
            _points.Add(_waypoints[_waypoints.Count - 1]);

            // Enforce min step distance
            if (minStepDistance > 0f)
                FilterByMinDistance();

            // Cap at 1000 points (matching original warning)
            if (_points.Count > 1000)
            {
                Debug.LogWarning(
                    $"SmoothPath: Line is too long! Capped at 1000 points. " +
                    "Lower your resolution or use fewer waypoints.");
                _points.RemoveRange(1000, _points.Count - 1000);
            }
        }

        private void FilterByMinDistance()
        {
            if (_points.Count < 3) return;
            var filtered = new List<Vector3> { _points[0] };
            for (int i = 1; i < _points.Count; i++)
            {
                if (Vector3.Distance(filtered[filtered.Count - 1], _points[i]) >= minStepDistance)
                    filtered.Add(_points[i]);
            }
            // Always keep the last point
            if (filtered.Count > 0 &&
                Vector3.Distance(filtered[filtered.Count - 1], _points[_points.Count - 1]) > 0.001f)
                filtered.Add(_points[_points.Count - 1]);
            _points = filtered;
        }

        private void CalculateDistances()
        {
            _cumulativeDistances.Clear();
            _totalDistance = 0f;
            _cumulativeDistances.Add(0f);
            for (int i = 1; i < _points.Count; i++)
            {
                _totalDistance += Vector3.Distance(_points[i - 1], _points[i]);
                _cumulativeDistances.Add(_totalDistance);
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        #endregion
    }
}
