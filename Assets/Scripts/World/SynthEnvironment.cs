using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public class SynthEnvironment : MonoBehaviour
    {
        private RoadTrack3D _road;
        private Transform _skyDome;
        private Transform _sunQuad;
        private Transform _groundPlane;
        private Material _skyMat;
        private Material _sunMat;

        // Dense graceful palm avenues lining both highway edges
        private const int PalmPairs = 30;
        private const float PalmSpacing = 9.5f;
        private struct PalmSlot { public Transform tr; public float z; public int side; }
        private readonly List<PalmSlot> _palms = new List<PalmSlot>();
        private float _nextPalmZ;
        private Mesh _palmMesh;
        private Material _palmMat;

        // Wide, bold low-poly mountain ridges flanking both sides of the valley
        private const int MountainChunks = 8;
        private const float MountainChunkLen = 52f;
        private struct MountainSlot { public Transform leftTr; public Transform rightTr; public float z; }
        private readonly List<MountainSlot> _mountains = new List<MountainSlot>();
        private float _nextMountainZ;
        private Material _mountainMat;

        public void Initialize(RoadTrack3D road)
        {
            _road = road;
            BuildSkyAndSun();
            BuildPalmAssets();
            BuildMountainAssets();
            ApplyTheme(ShopData.GetTheme(SaveData.SelectedTheme));
            ResetAround(0f);
        }

        public void ApplyTheme(WorldThemeDef theme)
        {
            if (_skyMat != null)
            {
                _skyMat.SetColor("_ZenithColor", theme.skyZenith);
                _skyMat.SetColor("_HorizonColor", theme.skyHorizon);
            }
            if (_sunMat != null)
            {
                _sunMat.SetColor("_TopColor", theme.sunTop);
                _sunMat.SetColor("_BottomColor", theme.sunBottom);
                _sunMat.SetColor("_HaloColor", theme.sunTop);
            }
            if (_mountainMat != null)
            {
                _mountainMat.SetColor("_WireColor", Color.Lerp(theme.mountainWire, Color.white, 0.25f));
                _mountainMat.SetColor("_WireColorBottom", theme.mountainWire * 0.65f);
                _mountainMat.SetColor("_FogColor", theme.fogColor);
            }
            if (_palmMat != null)
            {
                _palmMat.SetColor("_WireColor", theme.palmWire);
                _palmMat.SetColor("_WireColorBottom", new Color(theme.palmWire.r * 0.56f, theme.palmWire.g * 0.45f, Mathf.Min(1f, theme.palmWire.b * 0.98f), 1f));
                _palmMat.SetColor("_FogColor", theme.fogColor);
            }
            if (_road != null) _road.ApplyTheme(theme);
        }

        public void ResetAround(float carZ)
        {
            foreach (var p in _palms) if (p.tr != null) Destroy(p.tr.gameObject);
            _palms.Clear();
            foreach (var m in _mountains)
            {
                if (m.leftTr != null) Destroy(m.leftTr.gameObject);
                if (m.rightTr != null) Destroy(m.rightTr.gameObject);
            }
            _mountains.Clear();

            _nextPalmZ = Mathf.Floor(carZ / PalmSpacing) * PalmSpacing - 10f;
            for (int i = 0; i < PalmPairs; i++)
            {
                SpawnPalmPair(_nextPalmZ);
                _nextPalmZ += PalmSpacing;
            }

            _nextMountainZ = Mathf.Floor(carZ / MountainChunkLen) * MountainChunkLen - MountainChunkLen;
            for (int i = 0; i < MountainChunks; i++)
            {
                SpawnMountainPair(_nextMountainZ, i);
                _nextMountainZ += MountainChunkLen;
            }
        }

        public void UpdateEnvironment(Vector3 camPos, float carZ)
        {
            if (_skyDome != null) _skyDome.position = camPos;
            if (_groundPlane != null) _groundPlane.position = new Vector3(camPos.x, -0.52f, camPos.z + 120f);

            if (_sunQuad != null)
            {
                float horizonX = _road != null ? Mathf.Lerp(camPos.x, _road.GetCenterX(carZ + 190f), 0.32f) : camPos.x;
                _sunQuad.position = new Vector3(horizonX, 42f, camPos.z + 275f);
                _sunQuad.LookAt(camPos);
                _sunQuad.Rotate(0f, 180f, 0f);
            }

            for (int i = 0; i < _palms.Count; i++)
            {
                var p = _palms[i];
                if (p.z < carZ - 18f && p.side < 0)
                {
                    p.z = _nextPalmZ;
                    PlacePalm(p.tr, p.z, -1);
                    if (i + 1 < _palms.Count && _palms[i + 1].side > 0)
                    {
                        var pr = _palms[i + 1];
                        pr.z = _nextPalmZ;
                        PlacePalm(pr.tr, pr.z, 1);
                        _palms[i + 1] = pr;
                    }
                    _nextPalmZ += PalmSpacing;
                    _palms[i] = p;
                }
            }

            for (int i = 0; i < _mountains.Count; i++)
            {
                var m = _mountains[i];
                if (m.z < carZ - MountainChunkLen * 1.4f)
                {
                    m.z = _nextMountainZ;
                    PlaceMountainChunk(m.leftTr, m.rightTr, m.z);
                    _nextMountainZ += MountainChunkLen;
                    _mountains[i] = m;
                }
            }
        }

        private void BuildSkyAndSun()
        {
            var skyShader = Resources.Load<Shader>("Shaders/SynthSky") ?? Shader.Find("NeonRush3D/SynthSky");
            _skyMat = new Material(skyShader);
            var skyGo = MeshUtil.CreateMeshObj("SynthSkyDome", MeshUtil.Sphere, _skyMat, transform);
            skyGo.transform.localScale = Vector3.one * 760f;
            _skyDome = skyGo.transform;

            var sunShader = Resources.Load<Shader>("Shaders/SynthSun") ?? Shader.Find("NeonRush3D/SynthSun");
            _sunMat = new Material(sunShader);
            var sunGo = MeshUtil.CreateMeshObj("SynthHorizonSun", MeshUtil.Quad, _sunMat, transform);
            sunGo.transform.localScale = new Vector3(148f, 148f, 1f);
            _sunQuad = sunGo.transform;

            // Seamless dark midnight-navy ground plane below palms & mountains (prevents sky bleed under roadside shoulder)
            var gndMat = new Material(Shader.Find("Unlit/Color"));
            gndMat.color = new Color(0.012f, 0.028f, 0.11f, 1f);
            var gndGo = MeshUtil.CreateMeshObj("SynthGroundPlane", MeshUtil.Quad, gndMat, transform);
            gndGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            gndGo.transform.localScale = new Vector3(720f, 720f, 1f);
            _groundPlane = gndGo.transform;
        }

        private void BuildPalmAssets()
        {
            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            _palmMat = new Material(wireShader);
            _palmMat.SetColor("_FillColor", new Color(0.07f, 0.015f, 0.14f, 1f));
            _palmMat.SetColor("_WireColor", new Color(1.0f, 0.10f, 0.86f, 1f));
            _palmMat.SetColor("_WireColorBottom", new Color(0.56f, 0.06f, 0.86f, 1f));
            _palmMat.SetFloat("_WireWidth", 1.35f);
            _palmMat.SetFloat("_HaloWidth", 3.6f);
            _palmMat.SetFloat("_HaloIntensity", 0.50f);
            _palmMat.SetFloat("_FogStart", 95f);
            _palmMat.SetFloat("_FogEnd", 265f);

            _palmMesh = CreateWireframePalmMesh();
        }

        private void SpawnPalmPair(float z)
        {
            var leftGo = new GameObject("PalmL");
            leftGo.transform.SetParent(transform, false);
            leftGo.AddComponent<MeshFilter>().sharedMesh = _palmMesh;
            leftGo.AddComponent<MeshRenderer>().sharedMaterial = _palmMat;
            PlacePalm(leftGo.transform, z, -1);
            _palms.Add(new PalmSlot { tr = leftGo.transform, z = z, side = -1 });

            var rightGo = new GameObject("PalmR");
            rightGo.transform.SetParent(transform, false);
            rightGo.AddComponent<MeshFilter>().sharedMesh = _palmMesh;
            rightGo.AddComponent<MeshRenderer>().sharedMaterial = _palmMat;
            PlacePalm(rightGo.transform, z, 1);
            _palms.Add(new PalmSlot { tr = rightGo.transform, z = z, side = 1 });
        }

        private void PlacePalm(Transform tr, float z, int side)
        {
            float cx = _road.GetCenterX(z);
            float hw = _road.GetHalfWidth(z);
            float slope = _road.GetSlopeX(z);
            Vector3 right = new Vector3(1f, 0f, -slope).normalized;

            // Closely flank outer road edge so palm avenues frame the highway & sun cleanly!
            Vector3 pos = new Vector3(cx, -0.15f, z) + right * (side * (hw + 2.15f));
            tr.position = pos;

            float roadYaw = Mathf.Atan(slope) * Mathf.Rad2Deg;
            float facing = side < 0 ? 0f : 180f;
            float jitter = Mathf.Sin(z * 0.61f + side) * 10f;
            tr.rotation = Quaternion.Euler(0f, roadYaw + facing + jitter, 0f);
            float sc = 0.88f + 0.10f * Mathf.Sin(z * 0.41f + side * 2f);
            tr.localScale = Vector3.one * sc;
        }

        private void BuildMountainAssets()
        {
            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            _mountainMat = new Material(wireShader);
            _mountainMat.SetColor("_FillColor", new Color(0.01f, 0.025f, 0.10f, 1f));
            _mountainMat.SetColor("_WireColor", new Color(0.55f, 0.95f, 1.0f, 1f));
            _mountainMat.SetColor("_WireColorBottom", new Color(0.04f, 0.30f, 0.82f, 1f));
            _mountainMat.SetFloat("_WireWidth", 1.35f);
            _mountainMat.SetFloat("_HaloWidth", 3.8f);
            _mountainMat.SetFloat("_HaloIntensity", 0.52f);
            _mountainMat.SetFloat("_FogStart", 115f);
            _mountainMat.SetFloat("_FogEnd", 320f);
        }

        private void SpawnMountainPair(float z, int seedIdx)
        {
            var leftGo = new GameObject("MountainL_" + seedIdx);
            leftGo.transform.SetParent(transform, false);
            leftGo.AddComponent<MeshFilter>().sharedMesh = CreateWireframeMountainChunk(-1, seedIdx * 17.3f);
            leftGo.AddComponent<MeshRenderer>().sharedMaterial = _mountainMat;

            var rightGo = new GameObject("MountainR_" + seedIdx);
            rightGo.transform.SetParent(transform, false);
            rightGo.AddComponent<MeshFilter>().sharedMesh = CreateWireframeMountainChunk(1, seedIdx * 23.7f + 5.1f);
            rightGo.AddComponent<MeshRenderer>().sharedMaterial = _mountainMat;

            PlaceMountainChunk(leftGo.transform, rightGo.transform, z);
            _mountains.Add(new MountainSlot { leftTr = leftGo.transform, rightTr = rightGo.transform, z = z });
        }

        private void PlaceMountainChunk(Transform leftTr, Transform rightTr, float z)
        {
            float cx = _road.GetCenterX(z + MountainChunkLen * 0.5f);
            float hw = _road.GetHalfWidth(z + MountainChunkLen * 0.5f);
            leftTr.position = new Vector3(cx - (hw + 6.0f), -0.45f, z);
            rightTr.position = new Vector3(cx + (hw + 6.0f), -0.45f, z);
        }

        /// Graceful medium-height curved wireframe palm with 8 full drooping arched fronds.
        private static Mesh CreateWireframePalmMesh()
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var uvs = new List<Vector2>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c, float ha, float hb, float hc)
            {
                verts.Add(a); cols.Add(new Color(1, 0, 0, 1)); uvs.Add(new Vector2(0, ha));
                verts.Add(b); cols.Add(new Color(0, 1, 0, 1)); uvs.Add(new Vector2(0, hb));
                verts.Add(c); cols.Add(new Color(0, 0, 1, 1)); uvs.Add(new Vector2(0, hc));
            }

            const int rings = 6;
            const int sides = 6;
            Vector3[,] ringPts = new Vector3[rings + 1, sides];
            float height = 5.9f;

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float y = t * height;
                float archX = Mathf.Sin(t * Mathf.PI * 0.62f) * 1.45f;
                float radius = Mathf.Lerp(0.36f, 0.14f, t);
                Vector3 center = new Vector3(archX, y, 0f);
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    ringPts[r, s] = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                float h0 = (float)r / rings * 0.65f;
                float h1 = (float)(r + 1) / rings * 0.65f;
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    AddTri(ringPts[r, s], ringPts[r + 1, s], ringPts[r + 1, sn], h0, h1, h1);
                    AddTri(ringPts[r, s], ringPts[r + 1, sn], ringPts[r, sn], h0, h1, h0);
                }
            }

            Vector3 crown = new Vector3(Mathf.Sin(0.62f * Mathf.PI) * 1.45f, height, 0f);
            const int frondCount = 8;
            const int frondSegs = 5;
            for (int f = 0; f < frondCount; f++)
            {
                float yaw = (f / (float)frondCount) * Mathf.PI * 2f + 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float frondLen = 3.25f + (f % 2) * 0.55f;

                Vector3 prevL = crown, prevR = crown, prevM = crown;
                for (int seg = 1; seg <= frondSegs; seg++)
                {
                    float t = (float)seg / frondSegs;
                    float dist = t * frondLen;
                    float yOff = Mathf.Sin(t * Mathf.PI * 0.82f) * 1.35f - t * t * 2.45f;
                    float halfW = Mathf.Sin(t * Mathf.PI) * 0.68f + 0.05f;

                    Vector3 mid = crown + dir * dist + Vector3.up * yOff;
                    Vector3 left = mid - side * halfW - Vector3.up * (halfW * 0.30f);
                    Vector3 right = mid + side * halfW - Vector3.up * (halfW * 0.30f);

                    if (seg == 1)
                    {
                        AddTri(crown, mid, left, 0.78f, 1.0f, 0.92f);
                        AddTri(crown, right, mid, 0.78f, 0.92f, 1.0f);
                    }
                    else if (seg == frondSegs)
                    {
                        AddTri(prevM, mid, prevL, 0.95f, 1.0f, 0.95f);
                        AddTri(prevM, prevR, mid, 0.95f, 0.95f, 1.0f);
                    }
                    else
                    {
                        AddTri(prevM, mid, prevL, 0.92f, 1.0f, 0.95f);
                        AddTri(prevL, mid, left, 0.95f, 1.0f, 0.95f);
                        AddTri(prevM, prevR, mid, 0.92f, 0.95f, 1.0f);
                        AddTri(prevR, right, mid, 0.95f, 0.95f, 1.0f);
                    }
                    prevL = left; prevR = right; prevM = mid;
                }
            }

            var mesh = new Mesh { name = "WireframePalm" };
            int[] tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Large, bold, wide low-poly wireframe mountain ridge (clean geometric facets matching reference).
        private static Mesh CreateWireframeMountainChunk(int side, float seed)
        {
            const int colsX = 5;
            const int rowsZ = 4;
            const float widthX = 132f;
            float dx = widthX / colsX;
            float dz = MountainChunkLen / rowsZ;

            Vector3[,] grid = new Vector3[colsX + 1, rowsZ + 1];
            float[,] normH = new float[colsX + 1, rowsZ + 1];

            for (int ix = 0; ix <= colsX; ix++)
            {
                float tx = Mathf.Clamp01((float)(ix - 1) / (colsX - 1));
                for (int iz = 0; iz <= rowsZ; iz++)
                {
                    float z = iz * dz;
                    float x;
                    if (ix == 0) x = side * 6.0f; // start cleanly behind palms — no flat cyan grid floor on road shoulder!
                    else x = side * (6.0f + ix * dx);

                    float h = 0f;
                    if (ix >= 1)
                    {
                        float zAng = (iz / (float)rowsZ) * Mathf.PI * 2f;
                        float n1 = Mathf.Abs(Mathf.Sin(zAng + ix * 1.41f + seed));
                        float n2 = Mathf.Abs(Mathf.Cos(zAng * 2f + ix * 2.17f - seed * 0.5f));
                        float ridge = Mathf.Pow(Mathf.Max(0.18f, tx), 0.95f) * (26f + 50f * (n1 * 0.62f + n2 * 0.38f));
                        float env = Mathf.Sin(Mathf.Clamp01(tx) * Mathf.PI * 0.82f);
                        h = ridge * (0.48f + 0.92f * env);
                    }
                    grid[ix, iz] = new Vector3(x, h, z);
                    normH[ix, iz] = Mathf.Clamp01(h / 44f);
                }
            }

            var verts = new List<Vector3>(colsX * rowsZ * 6);
            var cols = new List<Color>(colsX * rowsZ * 6);
            var uvs = new List<Vector2>(colsX * rowsZ * 6);

            void AddTri(Vector3 a, Vector3 b, Vector3 c, float ha, float hb, float hc)
            {
                verts.Add(a); cols.Add(new Color(1, 0, 0, 1)); uvs.Add(new Vector2(0, ha));
                verts.Add(b); cols.Add(new Color(0, 1, 0, 1)); uvs.Add(new Vector2(0, hb));
                verts.Add(c); cols.Add(new Color(0, 0, 1, 1)); uvs.Add(new Vector2(0, hc));
            }

            for (int ix = 0; ix < colsX; ix++)
            {
                for (int iz = 0; iz < rowsZ; iz++)
                {
                    Vector3 p00 = grid[ix, iz], p10 = grid[ix + 1, iz], p01 = grid[ix, iz + 1], p11 = grid[ix + 1, iz + 1];
                    float h00 = normH[ix, iz], h10 = normH[ix + 1, iz], h01 = normH[ix, iz + 1], h11 = normH[ix + 1, iz + 1];

                    if ((ix + iz) % 2 == 0)
                    {
                        AddTri(p00, p01, p11, h00, h01, h11);
                        AddTri(p00, p11, p10, h00, h11, h10);
                    }
                    else
                    {
                        AddTri(p00, p01, p10, h00, h01, h10);
                        AddTri(p10, p01, p11, h10, h01, h11);
                    }
                }
            }

            var mesh = new Mesh { name = "WireframeMountain" };
            int[] tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
