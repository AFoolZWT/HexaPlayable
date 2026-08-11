using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HexaSort
{
    /// <summary>
    /// Spawns hexagonal tiles one-by-one at PathPoint_0 with a stagger delay.
    /// Uses the HexagonItem prefab from the scene asset instead of procedural meshes.
    /// </summary>
    public class HexaSpawner : MonoBehaviour
    {
        [Header("Path Reference")]
        public SmoothPath pathScript;

        [Header("Prefab")]
        [Tooltip("Drag the HexagonItem prefab here")]
        public GameObject hexaPrefab;

        [Header("Spawn Settings")]
        public int initialBurstCount = 18;
        [Tooltip("Delay between each tile spawn at PathPoint_0")]
        public float staggerDelay = 0.15f;
        [Tooltip("Equal spacing maintained between tiles when frozen at the intro bend")]
        public float tileSpacing = 2.8f;
        public float tileSize = 1.8f;
        public float centerTileScale = 1.1f;
        public float startDelay = 0.0f;

        [Header("Stack Settings")]
        [Tooltip("Number of hexagon items stacked per tile")]
        public int stackCount = 5;
        [Tooltip("Vertical offset between stacked hexagons")]
        public float stackHeight = 0.221f;

        [Header("Target Tile")]
        public int targetRequiredCount = 3;
        public float transferDuration = 0.4f;
        public float transferDelay = 0.08f;
        public Vector3 targetPosition = new Vector3(0.2f, 0f, -6.08f);
        public float shiftDuration = 0.5f;
        public Text progressText;

        [Header("Cinematic Intro")]
        public bool useCinematicIntro = true;
        [Tooltip("The front tile stops here and waits for a tap")]
        public int introTargetWaypoint = 30;
        public System.Action OnIntroReached;

        [Header("Materials (Blue, Red, White cycle)")]
        public Material[] hexaMaterials = new Material[3];
        public bool useFixedSequence = true;

        // Runtime
        private readonly List<GameObject> _activeTiles = new List<GameObject>();
        private readonly List<PathMover> _activeMovers = new List<PathMover>();
        private int _colorIndex;
        private int _spawnedCount;

        private float _spawnTimer;
        private bool _spawning;
        private bool _continuousSpawning;
        private bool _introFrozen;
        private bool _introPending;
        private float _introStopDistance;
        private bool _rushToEnd;

        private GameObject _targetTile;
        private HexTile _targetHexTile;
        private Material _targetMaterial;
        private int _targetCurrentCount;
        private int _targetTilesCollected;
        private int _targetColorIndex;
        private bool _isTransferring;

        public List<PathMover> ActiveMovers => _activeMovers;
        public int SpawnedCount => _activeTiles.Count;
        public bool IntroFrozen => _introFrozen;
        public bool RushToEnd => _rushToEnd;

        private void Start()
        {
            if (startDelay > 0f)
                Invoke(nameof(BeginSpawning), startDelay);
            else
                BeginSpawning();
        }

        private void BeginSpawning()
        {
            if (pathScript == null) return;
            pathScript.CalculatePath();

            if (useCinematicIntro)
            {
                _introStopDistance = GetWaypointDistance(introTargetWaypoint);
                _introPending = true;
            }

            _spawnTimer = 0f;
            _spawning = true;

            CreateTargetTile();
            StartCoroutine(PopInTarget(_targetTile));
            CreateProgressUI();
        }

        private void Update()
        {
            UpdateProgressPosition();

            // --- Sequential spawning at PathPoint_0 ---
            if (_spawning && _spawnedCount < initialBurstCount)
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    SpawnTileAt(0f);
                    _spawnTimer = staggerDelay;
                }
            }
            else if (_spawning && _spawnedCount >= initialBurstCount)
            {
                _spawning = false;
            }

            // --- Continuous spawning: distance-based for consistent spacing ---
            if (_continuousSpawning && _activeMovers.Count > 0)
            {
                float minDist = float.MaxValue;
                foreach (var m in _activeMovers)
                {
                    if (m.absoluteDistance < minDist) minDist = m.absoluteDistance;
                }
                if (minDist >= tileSpacing)
                {
                    SpawnTileContinuous();
                }
            }

            // --- Freeze: wait until all tiles have stopped at their per-tile stop distance ---
            if (_introPending && !_introFrozen && _spawnedCount >= initialBurstCount && _activeMovers.Count > 0)
            {
                bool allStopped = true;
                foreach (var m in _activeMovers)
                {
                    if (m.isMoving) { allStopped = false; break; }
                }
                if (allStopped)
                {
                    _introFrozen = true;
                    _introPending = false;
                    OnIntroReached?.Invoke();
                    Debug.Log($"[HexaSpawner] Intro freeze: all {_activeMovers.Count} tiles stopped at evenly spaced positions (front at {_introStopDistance:F1})");
                }
            }

            // --- Click handling ---
            if (Input.GetMouseButtonDown(0) && !_isTransferring && _activeMovers.Count > 0)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    var hexTile = hit.collider.GetComponentInParent<HexTile>();

                    // During intro freeze: only HexTile_0 can be clicked — starts track AND transfers if matching
                    if (_introFrozen && hexTile != null && hexTile.gameObject.name == "HexTile_0")
                    {
                        _continuousSpawning = true;
                        foreach (var m in _activeMovers)
                            m.ClearIntroStop();
                        StartAllMoving(fast: false);
                        _introFrozen = false;
                        Debug.Log("[HexaSpawner] Intro resumed — track started by clicking HexTile_0");

                        if (hexTile.tileMaterial == _targetMaterial)
                        {
                            StartCoroutine(TransferHexagons(hexTile));
                        }
                        return;
                    }

                    // During continuous movement: click matching tile to transfer hexagons
                    if (!_introFrozen && hexTile != null && hexTile != _targetHexTile)
                    {
                        if (hexTile.tileMaterial == _targetMaterial)
                        {
                            StartCoroutine(TransferHexagons(hexTile));
                            return;
                        }
                    }
                }
            }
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

        private void SpawnTileAt(float distance)
        {
            Material mat = GetNextMaterial();
            GameObject tile = CreateHexTile(mat);
            tile.transform.SetParent(transform, false);

            var mover = tile.AddComponent<PathMover>();
            mover.pathScript = pathScript;
            mover.normalMoveSpeed = 1.35f;
            mover.fastMoveSpeed = 30f;
            mover.slowdownSmoothness = 5f;
            mover.dropWaypointIndex = 34;
            mover.dangerWaypointIndex = 31;

            int tileIndex = _spawnedCount;
            float perTileStop = useCinematicIntro ? (_introStopDistance - tileIndex * tileSpacing) : -1f;
            if (perTileStop < 0f) perTileStop = -1f;
            mover.introStopDistance = perTileStop;
            mover.PlaceAtPathDistance(distance);
            mover.OnReachedDropPoint += HandleTileReachedDrop;
            mover.StartMoving(fast: useCinematicIntro);

            _activeTiles.Add(tile);
            _activeMovers.Add(mover);
            _spawnedCount++;
        }

        private void SpawnTileContinuous()
        {
            // All tiles move at the same speed (1.35) and the spawn interval is
            // tileSpacing / speed, so spawning at distance 0 keeps even spacing.
            Material mat = GetNextMaterial();
            GameObject tile = CreateHexTile(mat);
            tile.transform.SetParent(transform, false);

            var mover = tile.AddComponent<PathMover>();
            mover.pathScript = pathScript;
            mover.normalMoveSpeed = 1.35f;
            mover.fastMoveSpeed = 30f;
            mover.slowdownSmoothness = 5f;
            mover.dropWaypointIndex = 34;
            mover.dangerWaypointIndex = 31;
            mover.introStopDistance = -1f;
            mover.PlaceAtPathDistance(0f);
            mover.OnReachedDropPoint += HandleTileReachedDrop;
            mover.StartMoving(fast: false);

            _activeTiles.Add(tile);
            _activeMovers.Add(mover);
        }

        private void HandleTileReachedDrop(PathMover mover)
        {
            int idx = _activeMovers.IndexOf(mover);
            if (idx >= 0)
            {
                var tile = _activeTiles[idx];
                if (tile != null)
                {
                    tile.SetActive(false);
                    Destroy(tile);
                }
                _activeTiles.RemoveAt(idx);
                _activeMovers.RemoveAt(idx);
            }

            // Stop spawning new tiles once any tile reaches the end
            _continuousSpawning = false;

            if (_activeMovers.Count == 0)
            {
                // All tiles gone — game over
                Debug.Log("[HexaSpawner] All tiles reached end — Game Over!");
            }
            else if (!_rushToEnd)
            {
                _rushToEnd = true;
                StartAllMoving(fast: true);
                Debug.Log("[HexaSpawner] First tile reached end — all remaining rush to end!");
            }
        }

        public void StartAllMoving(bool fast = false)
        {
            foreach (var m in _activeMovers)
                m.StartMoving(fast);
        }

        public void StopAllMoving()
        {
            foreach (var m in _activeMovers)
                m.isMoving = false;
        }

        private Material GetNextMaterial()
        {
            if (hexaMaterials == null || hexaMaterials.Length == 0) return null;
            if (useFixedSequence)
            {
                Material m = hexaMaterials[_colorIndex % hexaMaterials.Length];
                _colorIndex++;
                return m;
            }
            return hexaMaterials[Random.Range(0, hexaMaterials.Length)];
        }

        /// <summary>
        /// Instantiate stackCount HexagonItem prefabs stacked vertically, all using the same material.
        /// </summary>
        private GameObject CreateHexTile(Material mat)
        {
            if (hexaPrefab == null)
            {
                Debug.LogError("[HexaSpawner] hexaPrefab is not assigned!");
                return new GameObject($"HexTile_{_activeTiles.Count}_ERROR");
            }

            GameObject tile = new GameObject($"HexTile_{_activeTiles.Count}");
            tile.transform.localScale = Vector3.one;

            var hexTile = tile.AddComponent<HexTile>();
            hexTile.tileMaterial = mat;

            for (int i = 0; i < stackCount; i++)
            {
                GameObject item = Instantiate(hexaPrefab, tile.transform, false);
                item.transform.localPosition = new Vector3(0, i * stackHeight, 0);
                item.transform.localRotation = Quaternion.Euler(90, 0, 0);
                item.transform.localScale = Vector3.one;

                if (mat != null)
                {
                    var renderers = item.GetComponentsInChildren<MeshRenderer>();
                    foreach (var mr in renderers)
                        mr.sharedMaterial = mat;
                }

                hexTile.AddHexagon(item);
            }

            float stackTotalHeight = stackCount * stackHeight;
            var collider = tile.AddComponent<BoxCollider>();
            collider.size = new Vector3(2.5f, stackTotalHeight + 0.3f, 2.5f);
            collider.center = new Vector3(0, stackTotalHeight / 2f, 0);

            return tile;
        }

        #region Target Tile & Hexagon Transfer

        private void CreateProgressUI()
        {
            if (progressText != null) return;

            // Screen Space Overlay canvas — always renders regardless of camera
            var canvasObj = new GameObject("ProgressCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            var textObj = new GameObject("ProgressText");
            textObj.transform.SetParent(canvasObj.transform, false);
            var text = textObj.AddComponent<Text>();
            text.text = $"0/{targetRequiredCount}";
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 56;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var rt = textObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 100f);
            rt.anchoredPosition = Vector2.zero;

            // Add outline for readability
            var outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(2, -2);

            progressText = text;
        }

        private void UpdateProgressPosition()
        {
            if (progressText == null || _targetTile == null || Camera.main == null) return;
            // Project target tile position to screen, offset downward
            Vector3 worldPos = _targetTile.transform.position + Vector3.down * 1.5f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            var rt = progressText.rectTransform;
            rt.position = screenPos;
            rt.anchoredPosition += new Vector2(0, -60f);
        }

        private void UpdateProgressText()
        {
            if (progressText != null)
                progressText.text = $"{_targetTilesCollected}/{targetRequiredCount}";
        }

        private void CreateTargetTile()
        {
            if (hexaMaterials == null || hexaMaterials.Length == 0) return;

            _targetMaterial = hexaMaterials[_targetColorIndex % hexaMaterials.Length];
            _targetColorIndex++;
            _targetCurrentCount = 0;
            _targetTilesCollected = 0;
            UpdateProgressText();

            _targetTile = new GameObject("TargetTile");
            _targetTile.transform.position = targetPosition;

            _targetHexTile = _targetTile.AddComponent<HexTile>();
            _targetHexTile.tileMaterial = _targetMaterial;

            // Ghost indicator hexagon showing the target color
            GameObject ghost = Instantiate(hexaPrefab, _targetTile.transform, false);
            ghost.transform.localPosition = Vector3.zero;
            ghost.transform.localRotation = Quaternion.Euler(90, 0, 0);
            ghost.transform.localScale = Vector3.one;
            var ghostRenderers = ghost.GetComponentsInChildren<MeshRenderer>();
            foreach (var mr in ghostRenderers)
            {
                mr.sharedMaterial = _targetMaterial;
                // Make semi-transparent to indicate it's a target
                mr.material.color = new Color(mr.material.color.r, mr.material.color.g, mr.material.color.b, 0.4f);
            }

            Debug.Log($"[HexaSpawner] Target tile created at {targetPosition} with material {_targetMaterial.name}, required {targetRequiredCount}");
        }

        private IEnumerator TransferHexagons(HexTile sourceTile)
        {
            _isTransferring = true;

            var mover = sourceTile.GetComponent<PathMover>();
            float removedDistance = mover != null ? mover.absoluteDistance : 0f;
            bool wasFrozen = _introFrozen;

            // Stop only during intro freeze; during continuous play, track keeps moving
            if (wasFrozen)
            {
                StopAllMoving();
                _continuousSpawning = false;
            }
            else
            {
                // Just stop the source tile so it stays put while hexagons fly off
                if (mover != null) mover.isMoving = false;
            }

            // Pop all hexagons from the source tile
            var hexes = new List<GameObject>();
            while (sourceTile.HexagonCount > 0)
            {
                var hex = sourceTile.RemoveTopHexagon();
                if (hex != null) hexes.Add(hex);
            }

            // Launch flip animations AND shift simultaneously
            var anims = new List<Coroutine>();
            for (int i = 0; i < hexes.Count; i++)
            {
                int idx = i;
                anims.Add(StartCoroutine(AnimateHexTransfer(
                    hexes[i], _targetTile, _targetCurrentCount + idx, idx * transferDelay)));
            }

            // Start the smooth backward shift at the same time as the flip
            var shiftRoutine = StartCoroutine(ShiftTilesBackwardContinuous(removedDistance));

            // Wait for all flip animations to complete
            foreach (var c in anims)
                yield return c;
            // Wait for the shift to finish too
            yield return shiftRoutine;

            // Snap all to final consistent transform on the target
            for (int i = 0; i < hexes.Count; i++)
            {
                var hex = hexes[i];
                hex.transform.SetParent(_targetTile.transform, false);
                hex.transform.localPosition = new Vector3(0, (_targetCurrentCount + i + 1) * stackHeight, 0);
                hex.transform.localRotation = Quaternion.Euler(90, 0, 0);
                hex.transform.localScale = Vector3.one;
            }
            _targetCurrentCount += hexes.Count;
            _targetTilesCollected++;
            UpdateProgressText();

            // Remove the empty source tile
            int idx2 = _activeTiles.IndexOf(sourceTile.gameObject);
            if (idx2 >= 0)
            {
                Destroy(sourceTile.gameObject);
                _activeTiles.RemoveAt(idx2);
                _activeMovers.RemoveAt(idx2);
            }

            if (wasFrozen)
            {
                // Resume movement & continuous spawning after intro freeze
                _continuousSpawning = true;
                foreach (var m in _activeMovers)
                    m.ClearIntroStop();
                StartAllMoving(fast: false);
                _introFrozen = false;
            }
            else
            {
                // Track never stopped — just re-enable continuous spawning
                _continuousSpawning = true;
            }

            Debug.Log($"[HexaSpawner] Transfer complete. Tiles collected: {_targetTilesCollected}/{targetRequiredCount}, hexagons on target: {_targetCurrentCount}");

            // Create new target if current is complete
            if (_targetTilesCollected >= targetRequiredCount)
            {
                yield return StartCoroutine(AnimateTargetCompleteAndNewTarget());
            }

            _isTransferring = false;
        }

        private IEnumerator AnimateHexTransfer(GameObject hex, GameObject target, int stackIndex, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            hex.transform.SetParent(null);

            Vector3 startPos = hex.transform.position;
            Quaternion startRot = hex.transform.rotation;
            Vector3 endPos = target.transform.position + Vector3.up * ((stackIndex + 1) * stackHeight);
            Quaternion endRot = target.transform.rotation * Quaternion.Euler(90, 0, 0);

            // Axis of symmetry: perpendicular bisector of the start→end segment.
            // Horizontal, perpendicular to the travel direction, passing through the midpoint.
            Vector3 travelDir = endPos - startPos;
            travelDir.y = 0f;
            if (travelDir.sqrMagnitude < 0.0001f) travelDir = Vector3.forward;
            travelDir.Normalize();
            Vector3 flipAxis = Vector3.Cross(Vector3.up, travelDir).normalized;
            if (flipAxis.sqrMagnitude < 0.0001f) flipAxis = Vector3.right;

            Vector3 midpoint = (startPos + endPos) * 0.5f;
            Vector3 toStart = startPos - midpoint;

            const float flipAngle = 180f;
            float elapsed = 0f;
            while (elapsed < transferDuration)
            {
                float t = elapsed / transferDuration;
                float a = flipAngle * t;
                // Position: mirror flip around the midpoint axis
                hex.transform.position = midpoint + Quaternion.AngleAxis(a, flipAxis) * toStart;
                // Rotation: same 180° flip about the same axis -
                // the hexagon's 180° rotational symmetry makes this visually identical to the target,
                // and we hard-snap to endRot below for near-exact alignment.
                hex.transform.rotation = Quaternion.AngleAxis(a, flipAxis) * startRot;
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Exact landing alignment
            hex.transform.position = endPos;
            hex.transform.rotation = endRot;
        }

        private IEnumerator ShiftTilesBackwardContinuous(float removedDistance)
        {
            // Collect tiles ahead of the gap that need to shift back by tileSpacing
            var shiftMovers = new List<PathMover>();
            foreach (var m in _activeMovers)
            {
                if (m.absoluteDistance > removedDistance)
                    shiftMovers.Add(m);
            }
            if (shiftMovers.Count == 0) yield break;

            // Each frame, subtract a small delta from absoluteDistance.
            // PathMover.Update() simultaneously adds speed*dt, so the net effect is:
            //   - Moving tiles: forward slower (appears to shift back relative to track)
            //   - Frozen tiles: shift backward in place (PlaceAtPathDistance updates visual)
            float elapsed = 0f;
            float prevT = 0f;
            while (elapsed < shiftDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / shiftDuration));
                float frameShift = (t - prevT) * tileSpacing;

                foreach (var m in shiftMovers)
                {
                    m.absoluteDistance -= frameShift;
                    // For frozen movers (isMoving == false), Update() won't reposition, so do it here
                    if (!m.isMoving)
                        m.PlaceAtPathDistance(m.absoluteDistance);
                }
                prevT = t;
                yield return null;
            }

            // Ensure exact final shift
            float remainingShift = tileSpacing - prevT * tileSpacing;
            if (remainingShift > 0.0001f)
            {
                foreach (var m in shiftMovers)
                {
                    m.absoluteDistance -= remainingShift;
                    if (!m.isMoving)
                        m.PlaceAtPathDistance(m.absoluteDistance);
                }
            }
        }

        private void CreateNewTarget()
        {
            if (_targetTile != null)
                Destroy(_targetTile);

            _targetCurrentCount = 0;
            _targetTilesCollected = 0;
            CreateTargetTile();
        }

        private IEnumerator AnimateTargetCompleteAndNewTarget()
        {
            // 1. Launch shrink/fade for all hexagons concurrently with a small stagger
            var children = new List<GameObject>();
            for (int i = _targetTile.transform.childCount - 1; i >= 0; i--)
                children.Add(_targetTile.transform.GetChild(i).gameObject);

            float shrinkDuration = 0.25f;
            float stagger = 0.06f;
            var anims = new List<Coroutine>();
            for (int i = 0; i < children.Count; i++)
                anims.Add(StartCoroutine(ShrinkAndFadeHex(children[i], shrinkDuration, i * stagger)));

            foreach (var c in anims)
                yield return c;

            // 2. Destroy old target and create new one
            if (_targetTile != null)
                Destroy(_targetTile);
            _targetCurrentCount = 0;
            _targetTilesCollected = 0;
            CreateTargetTile();

            // 3. Pop-in animation: scale from 0 to 1.2 then settle to 1
            yield return StartCoroutine(PopInTarget(_targetTile));
        }

        private IEnumerator ShrinkAndFadeHex(GameObject hex, float duration, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            Vector3 startScale = hex.transform.localScale;
            var renderers = hex.GetComponentsInChildren<MeshRenderer>();
            var startColors = new List<Color>();
            foreach (var mr in renderers)
                startColors.Add(mr.material.color);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                hex.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var c = startColors[i];
                    renderers[i].material.color = new Color(c.r, c.g, c.b, 1f - t);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(hex);
        }

        private IEnumerator PopInTarget(GameObject target)
        {
            // Scale from 0 → overshoot 1.2 → settle to 1
            float popDuration = 0.4f;
            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                float t = elapsed / popDuration;
                float scale;
                if (t < 0.6f)
                {
                    // 0 → 1.2 in first 60%
                    scale = Mathf.Lerp(0f, 1.2f, t / 0.6f);
                }
                else
                {
                    // 1.2 → 1.0 in remaining 40%
                    scale = Mathf.Lerp(1.2f, 1f, (t - 0.6f) / 0.4f);
                }
                target.transform.localScale = Vector3.one * scale;
                elapsed += Time.deltaTime;
                yield return null;
            }
            target.transform.localScale = Vector3.one;
        }

        #endregion

        public void ClearAll()
        {
            foreach (var t in _activeTiles)
            {
                if (t != null) Destroy(t);
            }
            _activeTiles.Clear();
            _activeMovers.Clear();
            _colorIndex = 0;
            _spawnedCount = 0;
            _spawning = false;
            _continuousSpawning = false;
            _introFrozen = false;
            _introPending = false;
            _isTransferring = false;
            _targetCurrentCount = 0;
            _targetTilesCollected = 0;

            if (_targetTile != null)
                Destroy(_targetTile);
        }
    }
}
