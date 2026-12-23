using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    /// Synthwave sky dome, striped glowing cyan horizon sun, continuously scrolling
    /// magenta wireframe palm trees lining the curving road, and cyan wireframe mountains.
    public class SynthEnvironment : MonoBehaviour
    {
        private RoadTrack3D _road;
        private Transform _skyDome;
        private Transform _sunQuad;
        private Material _skyMat;
        private Material _sunMat;

        // Palms
        private const int PalmPairs = 22;
        private const float PalmSpacing = 14.5f;
        private struct PalmSlot { public Transform tr; public float z; public int side; }
        private readonly List<PalmSlot> _palms = new List<PalmSlot>();
        private float _nextPalmZ;
        private Mesh _palmMesh;
        private Material _palmMat;

        // Mountains
        private const int MountainChunks = 10;
        private const float MountainChunkLen = 36f;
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
                _mountainMat.SetColor("_WireColor", theme.mountainWire);
                _mountainMat.SetColor("_FogColor", theme.fogColor);
            }
            if (_palmMat != null)
            {
                _palmMat.SetColor("_WireColor", theme.palmWire);
                _palmMat.SetColor("_FogColor", theme.fogColor);
            }
            if (_road != null) _road.ApplyTheme(theme);
        }

        public void ResetAround(float carZ)
        {
            // Clear existing pools if re-resetting
            foreach (var p in _palms) if (p.tr != null) Destroy(p.tr.gameObject);
            _palms.Clear();
            foreach (var m in _mountains)
            {
                if (m.leftTr != null) Destroy(m.leftTr.gameObject);
                if (m.rightTr != null) Destroy(m.rightTr.gameObject);
            }
            _mountains.Clear();

            _nextPalmZ = Mathf.Floor(carZ / PalmSpacing) * PalmSpacing - 14f;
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
            if (_skyDome != null)
                _skyDome.position = camPos;

            if (_sunQuad != null)
            {
                // Anchor giant striped cyan sun on the horizon centered ahead of the highway
                float horizonX = _road != null ? Mathf.Lerp(camPos.x, _road.GetCenterX(carZ + 180f), 0.35f) : camPos.x;
                _sunQuad.position = new Vector3(horizonX, 28f, camPos.z + 255f);
                _sunQuad.LookAt(camPos);
                _sunQuad.Rotate(0f, 180f, 0f);
            }

            // Recycle palms behind camera
            for (int i = 0; i < _palms.Count; i++)
            {
                var p = _palms[i];
                if (p.z < carZ - 22f)
                {
                    if (p.side < 0)
                    {
                        p.z = _nextPalmZ;
                        PlacePalm(p.tr, p.z, -1);
                        // Also recycle its right partner if it's next in list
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
            }

            // Recycle mountains behind camera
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
            _skyMat = new Material(skyShader); var skyMat = _skyMat;
            var skyGo = MeshUtil.CreateMeshObj("SynthSkyDome", MeshUtil.Sphere, skyMat, transform);
            skyGo.transform.localScale = Vector3.one * 720f;
            _skyDome = skyGo.transform;

            var sunShader = Resources.Load<Shader>("Shaders/SynthSun") ?? Shader.Find("NeonRush3D/SynthSun");
            _sunMat = new Material(sunShader); var sunMat = _sunMat;
            var sunGo = MeshUtil.CreateMeshObj("SynthHorizonSun", MeshUtil.Quad, sunMat, transform);
            sunGo.transform.localScale = new Vector3(118f, 118f, 1f);
            _sunQuad = sunGo.transform;
        }

        private void BuildPalmAssets()
        {
            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            _palmMat = new Material(wireShader);
            _palmMat.SetColor("_FillColor", new Color(0.11f, 0.02f, 0.20f, 1f));
            _palmMat.SetColor("_WireColor", new Color(1.0f, 0.12f, 0.88f, 1f));
            _palmMat.SetFloat("_WireWidth", 1.55f);
            _palmMat.SetFloat("_HaloWidth", 4.6f);
            _palmMat.SetFloat("_HaloIntensity", 0.58f);
            _palmMat.SetFloat("_FogStart", 85f);
            _palmMat.SetFloat("_FogEnd", 250f);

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

            Vector3 pos = new Vector3(cx, -0.15f, z) + right * (side * (hw + 2.35f));
            tr.position = pos;

            // Lean palm gracefully slightly inward over the road edge like the reference image
            float roadYaw = Mathf.Atan(slope) * Mathf.Rad2Deg;
            float facing = side < 0 ? 0f : 180f;
            float jitter = Mathf.Sin(z * 0.73f + side) * 14f;
            tr.rotation = Quaternion.Euler(0f, roadYaw + facing + jitter, 0f);
            float sc = 1.02f + 0.14f * Mathf.Sin(z * 0.37f + side * 2f);
            tr.localScale = Vector3.one * sc;
        }

        private void BuildMountainAssets()
        {
            var wireShader = Resources.Load<Shader>("Shaders/SynthWireframe") ?? Shader.Find("NeonRush3D/SynthWireframe");
            _mountainMat = new Material(wireShader);
            _mountainMat.SetColor("_FillColor", new Color(0.015f, 0.035f, 0.13f, 1f));
            _mountainMat.SetColor("_WireColor", new Color(0.08f, 0.78f, 1.0f, 1f));
            _mountainMat.SetFloat("_WireWidth", 1.35f);
            _mountainMat.SetFloat("_HaloWidth", 3.8f);
            _mountainMat.SetFloat("_HaloIntensity", 0.48f);
            _mountainMat.SetFloat("_FogStart", 95f);
            _mountainMat.SetFloat("_FogEnd", 285f);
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
            leftTr.position = new Vector3(cx - (hw + 3.2f), -0.45f, z);
            rightTr.position = new Vector3(cx + (hw + 3.2f), -0.45f, z);
        }

        /// Builds a triangulated low-poly wireframe palm tree (curved trunk + 7 arched fronds).
        /// Local +X leans slightly inward toward the road.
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

            // Curved segmented trunk (7 rings, 6 sides)
            const int rings = 7;
            const int sides = 6;
            Vector3[,] ringPts = new Vector3[rings + 1, sides];
            float height = 10.6f;

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float y = t * height;
                // Gentle graceful inward arch
                float archX = Mathf.Sin(t * Mathf.PI * 0.65f) * 1.65f;
                float radius = Mathf.Lerp(0.42f, 0.16f, t);
                Vector3 center = new Vector3(archX, y, 0f);
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    ringPts[r, s] = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                float h0 = (float)r / rings;
                float h1 = (float)(r + 1) / rings;
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    AddTri(ringPts[r, s], ringPts[r + 1, s], ringPts[r + 1, sn], h0, h1, h1);
                    AddTri(ringPts[r, s], ringPts[r + 1, sn], ringPts[r, sn], h0, h1, h0);
                }
            }

            // 7 arching wireframe palm fronds from crown
            Vector3 crown = new Vector3(Mathf.Sin(0.65f * Mathf.PI) * 1.65f, height, 0f);
            const int frondCount = 7;
            const int frondSegs = 5;
            for (int f = 0; f < frondCount; f++)
            {
                float yaw = (f / (float)frondCount) * Mathf.PI * 2f + 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float frondLen = 4.6f + (f % 2) * 0.7f;

                Vector3 prevL = crown;
                Vector3 prevR = crown;
                Vector3 prevM = crown;

                for (int seg = 1; seg <= frondSegs; seg++)
                {
                    float t = (float)seg / frondSegs;
                    float dist = t * frondLen;
                    // Arch up then droop down gracefully
                    float yOff = Mathf.Sin(t * Mathf.PI * 0.85f) * 1.65f - t * t * 2.55f;
                    float halfW = Mathf.Sin(t * Mathf.PI) * 0.72f + 0.06f;

                    Vector3 mid = crown + dir * dist + Vector3.up * yOff;
                    Vector3 left = mid - side * halfW - Vector3.up * (halfW * 0.32f);
                    Vector3 right = mid + side * halfW - Vector3.up * (halfW * 0.32f);

                    if (seg == 1)
                    {
                        AddTri(crown, mid, left, 0.9f, 1.0f, 0.95f);
                        AddTri(crown, right, mid, 0.9f, 0.95f, 1.0f);
                    }
                    else if (seg == frondSegs)
                    {
                        AddTri(prevM, mid, prevL, 1.0f, 0.85f, 0.95f);
                        AddTri(prevM, prevR, mid, 1.0f, 0.95f, 0.85f);
                    }
                    else
                    {
                        AddTri(prevM, mid, prevL, 1.0f, 1.0f, 0.95f);
                        AddTri(prevL, mid, left, 0.95f, 1.0f, 0.95f);
                        AddTri(prevM, prevR, mid, 1.0f, 0.95f, 1.0f);
                        AddTri(prevR, right, mid, 0.95f, 0.95f, 1.0f);
                    }

                    prevL = left;
                    prevR = right;
                    prevM = mid;
                }
            }

            var mesh = new Mesh { name = "WireframePalm" };
            int[] tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Builds a jagged triangulated low-poly wireframe mountain ridge chunk.
        /// side = -1 (extends toward -X) or +1 (extends toward +X).
        private static Mesh CreateWireframeMountainChunk(int side, float seed)
        {
            const int colsX = 7;
            const int rowsZ = 6;
            const float widthX = 92f;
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
                    if (ix == 0) x = side * (-14f);
                    else if (ix == 1) x = side * 3.5f;
                    else x = side * (3.5f + (ix - 1) * dx);

                    float h = 0f;
                    if (ix >= 2)
                    {
                        // Seamless Z tiling using periodic sin waves
                        float zAng = (iz / (float)rowsZ) * Mathf.PI * 2f;
                        float n1 = Mathf.Abs(Mathf.Sin(zAng + ix * 1.37f + seed));
                        float n2 = Mathf.Abs(Mathf.Cos(zAng * 2f + ix * 2.11f - seed * 0.6f));
                        float ridge = Mathf.Pow(tx, 1.05f) * (18f + 34f * (n1 * 0.65f + n2 * 0.35f));
                        float env = Mathf.Sin(tx * Mathf.PI * 0.88f);
                        h = ridge * (0.48f + 0.92f * env);
                    }

                    grid[ix, iz] = new Vector3(x, h, z);
                    normH[ix, iz] = Mathf.Clamp01(h / 36f);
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
                    Vector3 p00 = grid[ix, iz];
                    Vector3 p10 = grid[ix + 1, iz];
                    Vector3 p01 = grid[ix, iz + 1];
                    Vector3 p11 = grid[ix + 1, iz + 1];

                    float h00 = normH[ix, iz];
                    float h10 = normH[ix + 1, iz];
                    float h01 = normH[ix, iz + 1];
                    float h11 = normH[ix + 1, iz + 1];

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
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
