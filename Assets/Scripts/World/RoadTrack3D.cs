using UnityEngine;

namespace NeonRush3D
{
    /// Procedural curving 4-lane wet reflective 3D highway with raised glowing cyan curbs
    /// and a level finish arch. Centerline is smooth x(z) so the horizon sun stays framed.
    public class RoadTrack3D : MonoBehaviour
    {
        public const float SegmentLen = 3.0f;
        public const int VisibleSegments = 112; // ~336m visible road
        public const int BehindSegments = 10;   // 30m behind car

        private Mesh _roadMesh;
        private MeshFilter _roadFilter;
        private MeshRenderer _roadRenderer;
        private Material _roadMat;

        private Mesh _curbMesh;
        private MeshFilter _curbFilter;
        private MeshRenderer _curbRenderer;
        private Material _curbMat;

        private GameObject _finishArch;
        private float _finishZ = -1f;

        // Curve generator state (deterministic-friendly smooth spline waves)
        private float _seed;
        private float _baseHalfWidth = 7.2f;
        private float _curveIntensity = 0.85f;
        private bool _endlessMode = true;

        // Preallocated mesh buffers
        private Vector3[] _roadVerts;
        private Vector2[] _roadUvs;
        private int[] _roadTris;

        private Vector3[] _curbVerts;
        private Color[] _curbColors;
        private Vector2[] _curbUvs;
        private int[] _curbTris;

        public Material RoadMaterial => _roadMat;

        public void ApplyTheme(WorldThemeDef theme)
        {
            if (_roadMat != null)
            {
                _roadMat.SetColor("_WetColor", theme.roadWet);
                _roadMat.SetColor("_CurbColor", theme.curbCyan);
                _roadMat.SetColor("_PalmReflectColor", theme.palmWire);
                _roadMat.SetColor("_FogColor", theme.fogColor);
            }
            if (_curbMat != null)
            {
                _curbMat.SetColor("_WireColor", theme.curbCyan * 0.32f);
                _curbMat.SetColor("_FogColor", theme.fogColor);
            }
        }

        public void Initialize()
        {
            var roadShader = Resources.Load<Shader>("Shaders/SynthWetRoad") ?? Shader.Find("NeonRush3D/SynthWetRoad");
            _roadMat = new Material(roadShader);

            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            _curbMat = new Material(wireShader);
            _curbMat.SetColor("_FillColor", new Color(0.025f, 0.04f, 0.11f, 1f));
            _curbMat.SetColor("_WireColor", new Color(0.04f, 0.28f, 0.58f, 1f));
            _curbMat.SetColor("_WireColorBottom", new Color(0.02f, 0.10f, 0.28f, 1f));
            _curbMat.SetFloat("_WireWidth", 0.65f);
            _curbMat.SetFloat("_HaloWidth", 1.8f);
            _curbMat.SetFloat("_HaloIntensity", 0.10f);

            var roadGo = new GameObject("WetHighwayMesh");
            roadGo.transform.SetParent(transform, false);
            _roadFilter = roadGo.AddComponent<MeshFilter>();
            _roadRenderer = roadGo.AddComponent<MeshRenderer>();
            _roadRenderer.sharedMaterial = _roadMat;
            _roadMesh = new Mesh { name = "HighwayMesh" };
            _roadMesh.MarkDynamic();
            _roadFilter.sharedMesh = _roadMesh;

            var curbGo = new GameObject("CyanCurbsMesh");
            curbGo.transform.SetParent(transform, false);
            _curbFilter = curbGo.AddComponent<MeshFilter>();
            _curbRenderer = curbGo.AddComponent<MeshRenderer>();
            _curbRenderer.sharedMaterial = _curbMat;
            _curbMesh = new Mesh { name = "CurbsMesh" };
            _curbMesh.MarkDynamic();
            _curbFilter.sharedMesh = _curbMesh;

            int rowCount = VisibleSegments + 1;
            _roadVerts = new Vector3[rowCount * 2];
            _roadUvs = new Vector2[rowCount * 2];
            _roadTris = new int[VisibleSegments * 6];
            for (int s = 0; s < VisibleSegments; s++)
            {
                int v = s * 2;
                int t = s * 6;
                _roadTris[t + 0] = v;
                _roadTris[t + 1] = v + 2;
                _roadTris[t + 2] = v + 1;
                _roadTris[t + 3] = v + 1;
                _roadTris[t + 4] = v + 2;
                _roadTris[t + 5] = v + 3;
            }

            // 2 raised curb strips (left & right), each has 2 quads per segment (top + inner face) = 4 tris * 2 sides = 8 tris * 3 verts = 24 verts/seg
            int curbVertCount = VisibleSegments * 24;
            _curbVerts = new Vector3[curbVertCount];
            _curbColors = new Color[curbVertCount];
            _curbUvs = new Vector2[curbVertCount];
            _curbTris = new int[curbVertCount];
            for (int i = 0; i < curbVertCount; i++) _curbTris[i] = i;

            BuildFinishArch();
            ConfigureTrack(true, 7.2f, 0.85f, -1f, 1.37f);
        }

        public void ConfigureTrack(bool endless, float baseHalfWidth, float curveIntensity, float finishZ, float seed)
        {
            _endlessMode = endless;
            _baseHalfWidth = baseHalfWidth;
            _curveIntensity = curveIntensity;
            _finishZ = finishZ;
            _seed = seed;

            if (_finishArch != null)
            {
                if (_finishZ > 0f)
                {
                    _finishArch.SetActive(true);
                    float cx = GetCenterX(_finishZ);
                    float yaw = Mathf.Atan(GetSlopeX(_finishZ)) * Mathf.Rad2Deg;
                    _finishArch.transform.position = new Vector3(cx, 0f, _finishZ);
                    _finishArch.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    float scaleX = GetHalfWidth(_finishZ) / 7.0f;
                    _finishArch.transform.localScale = new Vector3(scaleX, 1f, 1f);
                }
                else
                {
                    _finishArch.SetActive(false);
                }
            }
        }

        /// Smooth procedural highway centerline X at longitudinal distance z (meters).
        /// Starts straight for the first 55m so menu/launch always looks clean & iconic.
        public float GetCenterX(float z)
        {
            if (z <= 35f) return 0f;
            float effZ = z - 35f;
            float ramp = Mathf.Clamp01(effZ / 85f);
            ramp = ramp * ramp * (3f - 2f * ramp);

            float prog = _endlessMode ? (1f + Mathf.Clamp(z / 1800f, 0f, 0.85f)) : 1f;
            float amp = _curveIntensity * prog * ramp;

            // Layered sweeping synthwave highway bends + occasional slalom waves
            float w1 = Mathf.Sin(effZ * 0.0115f + _seed) * 18.0f;
            float w2 = Mathf.Sin(effZ * 0.0260f + _seed * 2.13f) * 7.2f;
            float slalomEnv = Mathf.Max(0f, Mathf.Sin(effZ * 0.0048f + _seed * 0.7f));
            float w3 = Mathf.Sin(effZ * 0.0520f + _seed * 3.7f) * 3.2f * slalomEnv;

            return (w1 + w2 + w3) * amp;
        }

        public float GetSlopeX(float z)
        {
            const float eps = 0.5f;
            return (GetCenterX(z + eps) - GetCenterX(z - eps)) / (2f * eps);
        }

        public float GetHalfWidth(float z)
        {
            if (z < 120f) return _baseHalfWidth;
            // Gentle narrowing sections as distance increases
            float narrowWave = 0.5f + 0.5f * Mathf.Sin(z * 0.014f + _seed * 1.9f);
            float endlessTighten = _endlessMode ? Mathf.Clamp(z / 3200f, 0f, 1.3f) : 0f;
            float hw = _baseHalfWidth - narrowWave * 0.85f - endlessTighten;
            return Mathf.Clamp(hw, 4.9f, 8.0f);
        }

        public void UpdateRoadMesh(float carZ, float carU, float edgeWarn, Color taillightColor)
        {
            float startZ = Mathf.Floor(carZ / SegmentLen) * SegmentLen - BehindSegments * SegmentLen;

            int rowCount = VisibleSegments + 1;
            for (int r = 0; r < rowCount; r++)
            {
                float z = startZ + r * SegmentLen;
                float cx = GetCenterX(z);
                float hw = GetHalfWidth(z);
                float slope = GetSlopeX(z);

                // Perpendicular normal in XZ plane
                Vector3 right = new Vector3(1f, 0f, -slope).normalized;
                Vector3 center = new Vector3(cx, 0f, z);

                int vi = r * 2;
                _roadVerts[vi] = center - right * hw;
                _roadVerts[vi + 1] = center + right * hw;
                _roadUvs[vi] = new Vector2(0f, z);
                _roadUvs[vi + 1] = new Vector2(1f, z);
            }

            _roadMesh.vertices = _roadVerts;
            _roadMesh.uv = _roadUvs;
            _roadMesh.triangles = _roadTris;
            _roadMesh.RecalculateBounds();

            // Build raised 3D glowing cyan curb rails along both edges
            int ci = 0;
            const float curbW = 0.34f;
            const float curbH = 0.18f;
            for (int s = 0; s < VisibleSegments; s++)
            {
                int r0 = s * 2;
                int r1 = (s + 1) * 2;

                Vector3 l0 = _roadVerts[r0];
                Vector3 r0v = _roadVerts[r0 + 1];
                Vector3 l1 = _roadVerts[r1];
                Vector3 r1v = _roadVerts[r1 + 1];

                Vector3 right0 = (r0v - l0).normalized;
                Vector3 right1 = (r1v - l1).normalized;

                // Left curb (inner face + top face)
                Vector3 li0 = l0;
                Vector3 li1 = l1;
                Vector3 lo0 = l0 - right0 * curbW;
                Vector3 lo1 = l1 - right1 * curbW;
                Vector3 up = Vector3.up * curbH;

                AddQuad(_curbVerts, _curbColors, _curbUvs, ref ci, li0, li1, li1 + up, li0 + up);
                AddQuad(_curbVerts, _curbColors, _curbUvs, ref ci, li0 + up, li1 + up, lo1 + up, lo0 + up);

                // Right curb (inner face + top face)
                Vector3 ri0 = r0v;
                Vector3 ri1 = r1v;
                Vector3 ro0 = r0v + right0 * curbW;
                Vector3 ro1 = r1v + right1 * curbW;

                AddQuad(_curbVerts, _curbColors, _curbUvs, ref ci, ri1, ri0, ri0 + up, ri1 + up);
                AddQuad(_curbVerts, _curbColors, _curbUvs, ref ci, ro0 + up, ro1 + up, ri1 + up, ri0 + up);
            }

            _curbMesh.vertices = _curbVerts;
            _curbMesh.colors = _curbColors;
            _curbMesh.uv = _curbUvs;
            _curbMesh.triangles = _curbTris;
            _curbMesh.RecalculateBounds();

            _roadMat.SetVector("_CarRoadPos", new Vector4(carU, carZ, 1.0f, edgeWarn));
            _roadMat.SetColor("_TaillightColor", taillightColor);
            _roadMat.SetFloat("_TimeScroll", Time.time);
        }

        private static void AddQuad(Vector3[] verts, Color[] cols, Vector2[] uvs, ref int idx,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Tri 1: a, b, c
            verts[idx] = a; cols[idx] = new Color(1, 0, 0, 1); uvs[idx] = new Vector2(0, 1); idx++;
            verts[idx] = b; cols[idx] = new Color(0, 1, 0, 1); uvs[idx] = new Vector2(1, 1); idx++;
            verts[idx] = c; cols[idx] = new Color(0, 0, 1, 1); uvs[idx] = new Vector2(1, 1); idx++;
            // Tri 2: a, c, d
            verts[idx] = a; cols[idx] = new Color(1, 0, 0, 1); uvs[idx] = new Vector2(0, 1); idx++;
            verts[idx] = c; cols[idx] = new Color(0, 0, 1, 1); uvs[idx] = new Vector2(1, 1); idx++;
            verts[idx] = d; cols[idx] = new Color(0, 1, 0, 1); uvs[idx] = new Vector2(0, 1); idx++;
        }

        private void BuildFinishArch()
        {
            _finishArch = new GameObject("FinishArch");
            _finishArch.transform.SetParent(transform, false);

            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            var mat = new Material(wireShader);
            mat.SetColor("_FillColor", new Color(0.18f, 0.04f, 0.32f, 1f));
            mat.SetColor("_WireColor", new Color(0.25f, 1.0f, 0.92f, 1f));
            mat.SetFloat("_WireWidth", 2.0f);

            MakeBoxPart(_finishArch.transform, "LeftPillar", new Vector3(-7.6f, 4.5f, 0f), new Vector3(0.9f, 9f, 0.9f), mat);
            MakeBoxPart(_finishArch.transform, "RightPillar", new Vector3(7.6f, 4.5f, 0f), new Vector3(0.9f, 9f, 0.9f), mat);
            MakeBoxPart(_finishArch.transform, "TopBeam", new Vector3(0f, 9.2f, 0f), new Vector3(16.4f, 1.1f, 1.1f), mat);
            _finishArch.SetActive(false);
        }

        private static void MakeBoxPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = MeshUtil.CreateMeshObj(name, MeshUtil.Cube, mat, parent);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
        }
    }
}
