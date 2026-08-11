using UnityEngine;
using System;

namespace HexaSort
{
    /// <summary>
    /// Moves a GameObject along a SmoothPath with a smooth velocity curve.
    /// Modes: fast (cinematic intro), normal (post-tap), fastToEnd (all rush to exit).
    /// When reaching dropWaypointIndex, fires OnReachedDropPoint and destroys self.
    /// </summary>
    public class PathMover : MonoBehaviour
    {
        [Header("Path Reference")]
        public SmoothPath pathScript;

        [Header("Speed Settings")]
        public float normalMoveSpeed = 1.35f;
        public float fastMoveSpeed = 30f;
        public float slowdownSmoothness = 5f;

        [Header("Waypoint Events")]
        public int dropWaypointIndex = 34;
        public int dangerWaypointIndex = 31;

        [Header("State")]
        public bool isMoving = false;
        public bool useFastSpeed = false;
        public float absoluteDistance;

        [System.NonSerialized] public float introStopDistance = -1f;
        /// <summary>Fires when this tile reaches the drop point (waypoint 34).</summary>
        public event Action<PathMover> OnReachedDropPoint;

        private float _currentSpeed;
        private bool _reachedDropPoint;
        private float _spawnTime;

        public float CurrentSpeed => _currentSpeed;
        public bool ReachedDropPoint => _reachedDropPoint;
        public float Progress => pathScript != null && pathScript.TotalDistance > 0
            ? absoluteDistance / pathScript.TotalDistance : 0f;

        private void OnEnable()
        {
            _currentSpeed = 0f;
            _reachedDropPoint = false;
            isMoving = false;
            useFastSpeed = false;
            _spawnTime = 0f;
        }

        private void Update()
        {
            if (pathScript == null || !isMoving || _reachedDropPoint)
                return;

            float dt = Time.deltaTime;
            float totalDist = pathScript.TotalDistance;
            _spawnTime += dt;

            float dropPointDist = GetWaypointDistance(dropWaypointIndex);

            if (useFastSpeed)
            {
                float targetSpeed = fastMoveSpeed;

                // Ease-in during intro
                if (introStopDistance > 0f)
                {
                    float easeInDur = 0.3f;
                    if (_spawnTime < easeInDur)
                        targetSpeed = Mathf.Lerp(0f, fastMoveSpeed, _spawnTime / easeInDur);

                    // Ease-out near per-tile intro stop
                    float remaining = introStopDistance - absoluteDistance;
                    float slowRange = 4f;
                    if (remaining < slowRange)
                    {
                        float t = Mathf.Clamp01(remaining / slowRange);
                        targetSpeed = Mathf.Lerp(0.5f, targetSpeed, Mathf.SmoothStep(0f, 1f, t));
                    }
                    if (remaining < 0.1f)
                    {
                        absoluteDistance = introStopDistance;
                        _currentSpeed = 0f;
                        isMoving = false;
                        return;
                    }
                }

                // Rush to end: keep constant fast speed the whole way (no easing near the
                // drop point) so tiles maintain equal spacing and each vanishes in sequence.
                // Easing would make the front tile slow down while rear tiles catch up — causing overlap.
                _currentSpeed = targetSpeed;
            }
            else
            {
                // Normal mode: pure constant speed — no slowdown, maintain equal spacing
                _currentSpeed = normalMoveSpeed;
            }

            absoluteDistance += _currentSpeed * dt;
            absoluteDistance = Mathf.Clamp(absoluteDistance, 0f, totalDist);

            Vector3 pos = pathScript.GetPositionAtDistance(absoluteDistance);
            transform.position = pos + Vector3.up * 0.3f;

            // Reached the drop point — fire callback and destroy
            if (absoluteDistance >= dropPointDist - 0.05f)
            {
                _reachedDropPoint = true;
                isMoving = false;
                _currentSpeed = 0f;
                OnReachedDropPoint?.Invoke(this);
                return;
            }
        }

        public void PlaceAtPathDistance(float distance)
        {
            if (pathScript == null) return;
            absoluteDistance = distance;
            Vector3 pos = pathScript.GetPositionAtDistance(distance);
            transform.position = pos + Vector3.up * 0.3f;
        }

        public void StartMoving(bool fast = false)
        {
            if (_reachedDropPoint) return;
            isMoving = true;
            useFastSpeed = fast;
            _currentSpeed = 0f;
            _spawnTime = 0f;
        }

        /// <summary>
        /// Clear the intro stop distance so the tile rushes to the drop point.
        /// Called by HexaSpawner when resuming after the intro freeze.
        /// </summary>
        public void ClearIntroStop()
        {
            introStopDistance = -1f;
        }

        private float GetWaypointDistance(int waypointIndex)
        {
            if (pathScript == null || pathScript.WaypointCount == 0) return 0f;
            int wpCount = pathScript.WaypointCount;
            int totalPoints = pathScript.PointCount;
            int sampleIdx = Mathf.RoundToInt((float)waypointIndex / Mathf.Max(wpCount - 1, 1) * (totalPoints - 1));
            sampleIdx = Mathf.Clamp(sampleIdx, 0, totalPoints - 1);
            return pathScript.CumulativeDistances[sampleIdx];
        }
    }
}
