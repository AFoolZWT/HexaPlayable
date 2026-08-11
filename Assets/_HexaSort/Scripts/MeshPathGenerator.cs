using System.Collections.Generic;
using UnityEngine;

namespace HexaSort
{
    /// <summary>
    /// Generates a 3D conveyor-belt mesh along a SmoothPath.
    /// Colored glossy rails are drawn as glowing strips on the TOP surface
    /// edges (visible from the gameplay camera), with a dark metallic main
    /// surface and dark side walls. Mirrors the original ad look.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [ExecuteInEditMode]
    public class MeshPathGenerator : MonoBehaviour
    {
        [Header("Path Reference")]
        public SmoothPath targetPathScript;

        [Header("Belt Geometry")]
        [Tooltip("Total top-surface width of the belt")]
        public float trackSpacing = 3.5f;

        [Tooltip("Width of each top-surface colored rail strip (0-1 fraction of half-width)")]
        [Range(0.05f, 0.5f)]
        public float railWidth = 0.26f;

        [Tooltip("Depth/thickness of the belt walls")]
        public float beltDepth = 0.5f;

        [Tooltip("Check this to generate/update the path mesh")]
        public bool autoGenerate = true;

        [Header("Belt Colors")]
        public Color surfaceColor = new Color(0.1f, 0.1f, 0.14f, 1f);
        public Color railInnerColor = new Color(0.0f, 0.8f, 1f, 1f);      // cyan
        public Color railOuterColor = new Color(1f, 0.45f, 0.08f, 1f);    // orange
        public Color wallColor = new Color(0.035f, 0.035f, 0.05f, 1f);
        public float railEmission = 2.2f;

        // Mesh data
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _generatedMesh;
        private bool _isDirty = true;

        // Materials (Built-in Standard, guaranteed)
        private Material _surfaceMat, _railInnerMat, _railOuterMat, _wallMat;

        #region Unity Lifecycle

        private void OnEnable()
        {
            EnsureComponents();
            EnsureMaterials();
            // Generate immediately so the belt is visible in both edit mode and play mode
            if (autoGenerate)
                GenerateMesh();
            else
                MarkDirty();
        }

        private void OnValidate() => MarkDirty();

        private void Update()
        {
            // In edit mode, keep regenerating when dirty.
            // In play mode, OnEnable already generated once; only re-gen if explicitly marked dirty.
            if (autoGenerate && _isDirty)
                GenerateMesh();
        }

        #endregion

        #region Public API

        public void MarkDirty() => _isDirty = true;

        public void GenerateMesh()
        {
            if (targetPathScript == null)
            {
                Debug.LogWarning("MeshPathGenerator: No SmoothPath assigned.", this);
                return;
            }

            targetPathScript.CalculatePath();
            var points = targetPathScript.Points;
            if (points.Count < 2)
            {
                Debug.LogWarning("MeshPathGenerator: SmoothPath has fewer than 2 points.", this);
                return;
            }

            BuildBeltMesh(points);
            _isDirty = false;
        }

        #endregion

        #region Mesh Building

        private void BuildBeltMesh(IReadOnlyList<Vector3> pathPoints)
        {
            int count = pathPoints.Count;

            // Cross-section has 8 vertices:
            // v0 outer-left       (left rail outer)
            // v1 inner-left       (left rail inner / main edge)
            // v2 main-left        (main surface left)
            // v3 main-right       (main surface right)
            // v4 inner-right      (right rail inner / main edge)
            // v5 outer-right      (right rail outer)
            // v6 left wall bottom
            // v7 right wall bottom
            var verts = new List<Vector3>(count * 8);
            var uvs = new List<Vector2>(count * 8);
            var trisLeftRail = new List<int>();
            var trisRightRail = new List<int>();
            var trisMain = new List<int>();
            var trisLeftWall = new List<int>();
            var trisRightWall = new List<int>();

            float halfW = trackSpacing * 0.5f;
            float rail = halfW * Mathf.Clamp01(railWidth);
            var cumm = targetPathScript.CumulativeDistances;
            float totalDist = targetPathScript.TotalDistance;
            float vScale = 2f / Mathf.Max(totalDist, 0.001f);

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = pathPoints[i];
                Vector3 fwd = targetPathScript.GetTangentAtDistance(cumm[i]);
                Vector3 n = Vector3.Cross(Vector3.up, fwd).normalized;

                // Top surface vertices
                verts.Add(pos - n * halfW);                 // v0
                verts.Add(pos - n * (halfW - rail));        // v1
                verts.Add(pos - n * rail);                  // v2
                verts.Add(pos + n * rail);                  // v3
                verts.Add(pos + n * (halfW - rail));        // v4
                verts.Add(pos + n * halfW);                 // v5
                // Wall vertices
                verts.Add(pos - n * halfW - Vector3.up * beltDepth);   // v6
                verts.Add(pos + n * halfW - Vector3.up * beltDepth);   // v7

                float v = i * vScale;
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(0.18f, v));
                uvs.Add(new Vector2(0.5f, v));
                uvs.Add(new Vector2(0.5f, v));
                uvs.Add(new Vector2(0.82f, v));
                uvs.Add(new Vector2(1f, v));
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));

                if (i < count - 1)
                {
                    int b = i * 8;
                    int nb = b + 8;

                    // Left rail top strip (v0,v1)
                    trisLeftRail.Add(b + 0); trisLeftRail.Add(nb + 0); trisLeftRail.Add(b + 1);
                    trisLeftRail.Add(b + 1); trisLeftRail.Add(nb + 0); trisLeftRail.Add(nb + 1);

                    // Right rail top strip (v4,v5)
                    trisRightRail.Add(b + 4); trisRightRail.Add(nb + 4); trisRightRail.Add(b + 5);
                    trisRightRail.Add(b + 5); trisRightRail.Add(nb + 4); trisRightRail.Add(nb + 5);

                    // Main surface (v1..v4)
                    trisMain.Add(b + 1); trisMain.Add(nb + 1); trisMain.Add(b + 2);
                    trisMain.Add(b + 2); trisMain.Add(nb + 1); trisMain.Add(nb + 2);
                    trisMain.Add(b + 2); trisMain.Add(nb + 2); trisMain.Add(b + 3);
                    trisMain.Add(b + 3); trisMain.Add(nb + 2); trisMain.Add(nb + 3);
                    trisMain.Add(b + 3); trisMain.Add(nb + 3); trisMain.Add(b + 4);
                    trisMain.Add(b + 4); trisMain.Add(nb + 3); trisMain.Add(nb + 4);

                    // Left wall (v0,v6)
                    trisLeftWall.Add(b + 0); trisLeftWall.Add(b + 6); trisLeftWall.Add(nb + 0);
                    trisLeftWall.Add(nb + 0); trisLeftWall.Add(b + 6); trisLeftWall.Add(nb + 6);

                    // Right wall (v5,v7)
                    trisRightWall.Add(b + 5); trisRightWall.Add(nb + 5); trisRightWall.Add(b + 7);
                    trisRightWall.Add(b + 7); trisRightWall.Add(nb + 5); trisRightWall.Add(nb + 7);
                }
            }

            if (_generatedMesh == null)
            {
                _generatedMesh = new Mesh { name = "ConveyorBelt", hideFlags = HideFlags.HideAndDontSave };
            }
            else
            {
                _generatedMesh.Clear();
            }

            _generatedMesh.SetVertices(verts);
            _generatedMesh.SetUVs(0, uvs);
            _generatedMesh.RecalculateNormals();
            _generatedMesh.RecalculateBounds();

            _generatedMesh.subMeshCount = 5;
            _generatedMesh.SetTriangles(trisLeftRail, 0);
            _generatedMesh.SetTriangles(trisMain, 1);
            _generatedMesh.SetTriangles(trisRightRail, 2);
            _generatedMesh.SetTriangles(trisLeftWall, 3);
            _generatedMesh.SetTriangles(trisRightWall, 4);

            _meshFilter.sharedMesh = _generatedMesh;
            _meshRenderer.sharedMaterials = new[] { _railInnerMat, _surfaceMat, _railOuterMat, _wallMat, _wallMat };
        }

        #endregion

        #region Material

        private void EnsureMaterials()
        {
            if (_surfaceMat == null)
            {
                _surfaceMat = CreateStandardMat("MAt_Belt_Surface", surfaceColor, 0.55f, 0.35f, 0.3f);
            }
            if (_railInnerMat == null)
            {
                _railInnerMat = CreateStandardMat("MAt_Belt_InnerRail", railInnerColor, 0.3f, 0.6f, railEmission);
            }
            if (_railOuterMat == null)
            {
                _railOuterMat = CreateStandardMat("MAt_Belt_OuterRail", railOuterColor, 0.3f, 0.6f, railEmission);
            }
            if (_wallMat == null)
            {
                _wallMat = CreateStandardMat("MAt_Belt_Wall", wallColor, 0.5f, 0.3f, 0.0f);
            }
        }

        private static Material CreateStandardMat(string name, Color color,
            float metallic, float smooth, float emission)
        {
            // Use Unlit/Color for guaranteed visibility in both edit & play mode
            var shader = Shader.Find("Unlit/Color");
            var m = new Material(shader != null ? shader : Shader.Find("Standard"))
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave
            };
            m.SetColor("_Color", color);
            return m;
        }

        #endregion

        #region Helpers

        private void EnsureComponents()
        {
            _meshFilter = GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }

        #endregion
    }
}