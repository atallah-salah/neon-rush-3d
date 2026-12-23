using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public class DeLoreanCar3D : MonoBehaviour
    {
        private Material _bodyMat;
        private Material _darkMat;
        private Material _glassMat;
        private Material _tailOuterMat;
        private Material _tailCoreMat;
        private Material _glowMat;
        private GameObject _shieldBubble;
        private Transform _visualRoot;
        private TrailRenderer _trailL, _trailR;
        private Material _trailMat;
        private int _trailIdx;

        private struct Spark { public Transform tr; public Vector3 vel; public float life; public float maxLife; }
        private readonly List<Spark> _sparks = new List<Spark>();
        private Material _sparkMat;

        public Color CurrentTaillightColor { get; private set; } = new Color(1f, 0.58f, 0.06f, 1f);

        public void Initialize()
        {
            _visualRoot = new GameObject("CarVisual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localScale = Vector3.one * 0.84f;

            var carShader = Resources.Load<Shader>("Shaders/SynthCarBody") ?? Shader.Find("NeonRush3D/SynthCarBody");
            _bodyMat = new Material(carShader);

            _darkMat = new Material(carShader);
            _darkMat.SetColor("_BodyColor", new Color(0.05f, 0.04f, 0.10f, 1f));
            _darkMat.SetColor("_RimColor", new Color(0.24f, 0.16f, 0.42f, 1f));
            _darkMat.SetColor("_TopSpecColor", new Color(0.14f, 0.24f, 0.42f, 1f));
            _darkMat.SetFloat("_Emissive", 0.02f);

            _glassMat = new Material(carShader);
            _glassMat.SetColor("_BodyColor", new Color(0.03f, 0.03f, 0.09f, 1f));
            _glassMat.SetColor("_RimColor", new Color(0.32f, 0.18f, 0.52f, 1f));
            _glassMat.SetColor("_TopSpecColor", new Color(0.22f, 0.34f, 0.55f, 1f));
            _glassMat.SetFloat("_Emissive", 0.0f);

            var unlit = Shader.Find("Unlit/Color");
            _tailOuterMat = new Material(unlit);
            _tailOuterMat.color = new Color(1.0f, 0.48f, 0.04f, 1f);
            _tailCoreMat = new Material(unlit);
            _tailCoreMat.color = new Color(1.0f, 0.92f, 0.38f, 1f);

            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            _glowMat = new Material(glowShader);
            _glowMat.SetColor("_Color", new Color(1.0f, 0.50f, 0.06f, 0.85f));
            _glowMat.SetFloat("_Intensity", 1.35f);
            _glowMat.SetFloat("_Softness", 2.4f);

            BuildCarGeometry();
            BuildShieldBubble();
            BuildSparkPool();
            BuildNeonTrails();
            ApplySkin(SaveData.SelectedSkin);
            ApplyTrail(SaveData.SelectedTrail);
        }

        public void ApplySkin(int skinIndex)
        {
            var skin = ShopData.Get(skinIndex);
            _bodyMat.SetColor("_BodyColor", skin.bodyColor);
            _bodyMat.SetColor("_RimColor", skin.rimColor);
            _bodyMat.SetColor("_TopSpecColor", skin.topSpecColor);
            _tailOuterMat.color = skin.taillightColor;
            _glowMat.SetColor("_Color", new Color(skin.taillightColor.r, skin.taillightColor.g, skin.taillightColor.b, 0.85f));
            CurrentTaillightColor = skin.taillightColor;
            ApplyTrail(_trailIdx);
        }

        public void SetShieldActive(bool active)
        {
            if (_shieldBubble != null) _shieldBubble.SetActive(active);
        }

        public void SetTilt(float yawDeg, float rollDeg, float pitchDeg = 0f)
        {
            if (_visualRoot != null)
                _visualRoot.localRotation = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);
        }

        public void SetVisible(bool visible)
        {
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(visible);
        }

        public void ClearTrails()
        {
            if (_trailL != null) _trailL.Clear();
            if (_trailR != null) _trailR.Clear();
        }

        public void ApplyTrail(int trailIndex)
        {
            _trailIdx = trailIndex;
            if (_trailL == null || _trailR == null) return;
            var def = ShopData.GetTrail(trailIndex);
            Color head = def.autoCarColor ? CurrentTaillightColor : def.headColor;
            Color tail = def.autoCarColor ? new Color(CurrentTaillightColor.r, CurrentTaillightColor.g * 0.35f, CurrentTaillightColor.b, 0f) : new Color(def.tailColor.r, def.tailColor.g, def.tailColor.b, 0f);
            SetTrailGradient(head, tail, def.autoCarColor ? 0.32f : 0.78f);
        }

        private void SetTrailGradient(Color head, Color tail, float alpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(0f, 1f) }
            );
            _trailL.colorGradient = g;
            _trailR.colorGradient = g;
        }

        public void TriggerCrashSparks()
        {
            for (int i = 0; i < _sparks.Count; i++)
            {
                var sp = _sparks[i];
                sp.tr.gameObject.SetActive(true);
                sp.tr.position = transform.position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 0.9f), Random.Range(-1.2f, 1.2f));
                sp.vel = new Vector3(Random.Range(-14f, 14f), Random.Range(4f, 15f), Random.Range(-8f, 16f));
                sp.maxLife = Random.Range(0.45f, 1.05f);
                sp.life = sp.maxLife;
                _sparks[i] = sp;
            }
        }

        private void Update()
        {
            if (_shieldBubble != null && _shieldBubble.activeSelf)
                _shieldBubble.transform.Rotate(0f, 65f * Time.deltaTime, 0f);

            if (_trailL != null && ShopData.GetTrail(_trailIdx).rainbow)
            {
                Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.65f, 1f), 0.95f, 1f);
                SetTrailGradient(c, new Color(c.r, c.g, c.b, 0f), 0.78f);
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _sparks.Count; i++)
            {
                var sp = _sparks[i];
                if (sp.life <= 0f) continue;
                sp.life -= dt;
                if (sp.life <= 0f) sp.tr.gameObject.SetActive(false);
                else
                {
                    sp.vel.y -= 24f * dt;
                    sp.tr.position += sp.vel * dt;
                    sp.tr.localScale = Vector3.one * (Mathf.Clamp01(sp.life / sp.maxLife) * 0.72f);
                }
                _sparks[i] = sp;
            }
        }

        private void BuildCarGeometry()
        {
            // Custom tapered trapezoidal fastback wedge body mesh (matches reference DeLorean silhouette!)
            var wedgeGo = MeshUtil.CreateMeshObj("DeLoreanWedge", BuildTaperedWedgeMesh(), _bodyMat, _visualRoot);
            wedgeGo.transform.localPosition = Vector3.zero;

            // Recessed dark fastback rear hatch glass tucked neatly between sloped C-pillars
            MakeBox("RearHatchGlass", new Vector3(0f, 0.84f, -1.18f), new Vector3(1.26f, 0.06f, 1.46f), new Vector3(-15f, 0f, 0f), _glassMat);

            // 7 slim crisp dark horizontal rear louvers set flush inside the sloped rear deck
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                float z = Mathf.Lerp(-0.56f, -1.80f, t);
                float y = Mathf.Lerp(1.02f, 0.71f, t);
                float w = Mathf.Lerp(1.16f, 1.42f, t);
                MakeBox("Louver_" + i, new Vector3(0f, y, z), new Vector3(w, 0.032f, 0.105f), new Vector3(-11f, 0f, 0f), _darkMat);
            }

            // Dark lower rear bumper / diffuser + rear fascia housing
            MakeBox("RearDiffuser", new Vector3(0f, 0.25f, -2.18f), new Vector3(2.22f, 0.24f, 0.26f), Vector3.zero, _darkMat);
            MakeBox("RearFascia",   new Vector3(0f, 0.54f, -2.23f), new Vector3(2.14f, 0.30f, 0.12f), Vector3.zero, _darkMat);
            MakeBox("CenterPlate",  new Vector3(0f, 0.52f, -2.28f), new Vector3(0.46f, 0.18f, 0.05f), Vector3.zero, _darkMat);

            // Sleek side mirrors
            MakeBox("MirrorL", new Vector3(-1.14f, 0.76f, 0.42f), new Vector3(0.24f, 0.10f, 0.16f), Vector3.zero, _bodyMat);
            MakeBox("MirrorR", new Vector3( 1.14f, 0.76f, 0.42f), new Vector3(0.24f, 0.10f, 0.16f), Vector3.zero, _bodyMat);

            // Wide glowing golden-yellow / amber-orange rectangular taillight clusters
            MakeBox("TailLeftOuter",  new Vector3(-0.72f, 0.54f, -2.29f), new Vector3(0.68f, 0.22f, 0.06f), Vector3.zero, _tailOuterMat);
            MakeBox("TailLeftCore",   new Vector3(-0.72f, 0.54f, -2.32f), new Vector3(0.56f, 0.13f, 0.04f), Vector3.zero, _tailCoreMat);

            MakeBox("TailRightOuter", new Vector3( 0.72f, 0.54f, -2.29f), new Vector3(0.68f, 0.22f, 0.06f), Vector3.zero, _tailOuterMat);
            MakeBox("TailRightCore",  new Vector3( 0.72f, 0.54f, -2.32f), new Vector3(0.56f, 0.13f, 0.04f), Vector3.zero, _tailCoreMat);

            // Soft diffused amber taillight halos
            MakeGlowQuad("TailGlowL", new Vector3(-0.72f, 0.54f, -2.38f), new Vector3(1.65f, 0.78f, 1f), _glowMat);
            MakeGlowQuad("TailGlowR", new Vector3( 0.72f, 0.54f, -2.38f), new Vector3(1.65f, 0.78f, 1f), _glowMat);

            // Tucked wheels neatly inside wheel arches (no sticking out!)
            MakeWheel("WheelFL", new Vector3(-0.96f, 0.30f,  1.32f));
            MakeWheel("WheelFR", new Vector3( 0.96f, 0.30f,  1.32f));
            MakeWheel("WheelRL", new Vector3(-0.98f, 0.32f, -1.36f));
            MakeWheel("WheelRR", new Vector3( 0.98f, 0.32f, -1.36f));
        }

        /// Builds a sleek, tapered fastback DeLorean wedge body (wide low fenders, tapered roof, sloped hood & rear deck).
        private static Mesh BuildTaperedWedgeMesh()
        {
            // Cross-section rings along Z (rear -> rear-deck -> roof-back -> roof-front -> hood -> nose)
            // Each ring: (z, bottomY, beltY, topY, halfWidthBottom, halfWidthBelt, halfWidthTop)
            var verts = new List<Vector3>();
            var tris = new List<int>();

            void AddBoxSection(float z0, float z1, float y0b, float y0t, float y1b, float y1t,
                float w0b, float w0t, float w1b, float w1t)
            {
                int b = verts.Count;
                // 0..3 at z0: BL, BR, TR, TL
                verts.Add(new Vector3(-w0b, y0b, z0));
                verts.Add(new Vector3( w0b, y0b, z0));
                verts.Add(new Vector3( w0t, y0t, z0));
                verts.Add(new Vector3(-w0t, y0t, z0));
                // 4..7 at z1: BL, BR, TR, TL
                verts.Add(new Vector3(-w1b, y1b, z1));
                verts.Add(new Vector3( w1b, y1b, z1));
                verts.Add(new Vector3( w1t, y1t, z1));
                verts.Add(new Vector3(-w1t, y1t, z1));

                void Quad(int i0, int i1, int i2, int i3)
                {
                    tris.Add(b + i0); tris.Add(b + i2); tris.Add(b + i1);
                    tris.Add(b + i0); tris.Add(b + i3); tris.Add(b + i2);
                }
                Quad(0, 1, 2, 3); // back
                Quad(5, 4, 7, 6); // front
                Quad(3, 2, 6, 7); // top
                Quad(4, 5, 1, 0); // bottom
                Quad(4, 0, 3, 7); // left
                Quad(1, 5, 6, 2); // right
            }

            // Lower wide sculpted chassis (wide low rear haunches -> sleek nose wedge)
            AddBoxSection(-2.22f,  1.25f, 0.24f, 0.68f, 0.24f, 0.65f, 1.16f, 1.10f, 1.08f, 1.02f);
            AddBoxSection( 1.25f,  2.28f, 0.24f, 0.65f, 0.28f, 0.48f, 1.08f, 1.02f, 0.94f, 0.90f);

            // Sleeker, lower, pinched fastback cabin & roof (iconic DeLorean silhouette!)
            AddBoxSection(-0.48f,  0.55f, 0.66f, 1.07f, 0.66f, 1.05f, 1.02f, 0.63f, 0.98f, 0.61f);
            // Sloped front windshield wedge
            AddBoxSection( 0.55f,  1.32f, 0.66f, 1.05f, 0.64f, 0.65f, 0.98f, 0.61f, 0.96f, 0.90f);

            // Left & right tapered fastback C-pillar / buttress sails framing the louvered rear hatch
            void AddSail(float sign)
            {
                int b = verts.Count;
                float xInTop = sign * 0.58f, xOutTop = sign * 0.66f;
                float xInRear = sign * 0.72f, xOutRear = sign * 1.08f;
                verts.Add(new Vector3(xInRear,  0.68f, -2.02f));
                verts.Add(new Vector3(xOutRear, 0.68f, -2.02f));
                verts.Add(new Vector3(xOutTop,  1.06f, -0.45f));
                verts.Add(new Vector3(xInTop,   1.06f, -0.45f));
                verts.Add(new Vector3(xInRear,  0.64f, -0.45f));
                verts.Add(new Vector3(xOutRear, 0.64f, -0.45f));

                if (sign > 0)
                {
                    tris.Add(b+0); tris.Add(b+2); tris.Add(b+1); tris.Add(b+0); tris.Add(b+3); tris.Add(b+2); // top slope
                    tris.Add(b+1); tris.Add(b+2); tris.Add(b+5); // outer flank
                    tris.Add(b+0); tris.Add(b+4); tris.Add(b+3); // inner flank
                }
                else
                {
                    tris.Add(b+0); tris.Add(b+1); tris.Add(b+2); tris.Add(b+0); tris.Add(b+2); tris.Add(b+3);
                    tris.Add(b+1); tris.Add(b+5); tris.Add(b+2);
                    tris.Add(b+0); tris.Add(b+3); tris.Add(b+4);
                }
            }
            AddSail(-1f);
            AddSail( 1f);

            // Split vertices per triangle for crisp flat-faceted metallic shading
            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++) { flatVerts[i] = verts[tris[i]]; flatTris[i] = i; }

            var m = new Mesh { name = "DeLoreanWedgeMesh" };
            m.vertices = flatVerts;
            m.triangles = flatTris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private void MakeBox(string name, Vector3 pos, Vector3 scale, Vector3 rot, Material mat)
        {
            var go = MeshUtil.CreateMeshObj(name, MeshUtil.Cube, mat, _visualRoot);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
        }

        private void MakeWheel(string name, Vector3 pos)
        {
            var go = MeshUtil.CreateMeshObj(name, MeshUtil.Cylinder, _darkMat, _visualRoot);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(0.62f, 0.36f, 0.62f);
        }

        private void MakeGlowQuad(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = MeshUtil.CreateMeshObj(name, MeshUtil.Quad, mat, _visualRoot);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
        }

        private void BuildShieldBubble()
        {
            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            var mat = new Material(glowShader);
            mat.SetColor("_Color", new Color(0.15f, 0.95f, 1.0f, 0.55f));
            mat.SetFloat("_Intensity", 1.3f);
            mat.SetFloat("_Softness", 1.4f);

            _shieldBubble = MeshUtil.CreateMeshObj("ShieldBubble", MeshUtil.Sphere, mat, _visualRoot);
            _shieldBubble.transform.localPosition = new Vector3(0f, 0.72f, -0.1f);
            _shieldBubble.transform.localScale = new Vector3(3.1f, 1.9f, 5.4f);
            _shieldBubble.SetActive(false);
        }

        private void BuildSparkPool()
        {
            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            _sparkMat = new Material(glowShader);
            _sparkMat.SetColor("_Color", new Color(1.0f, 0.65f, 0.15f, 1f));
            _sparkMat.SetFloat("_Intensity", 2.4f);
            _sparkMat.SetFloat("_Softness", 1.8f);

            for (int i = 0; i < 24; i++)
            {
                var go = MeshUtil.CreateMeshObj("Spark_" + i, MeshUtil.Quad, _sparkMat);
                go.SetActive(false);
                _sparks.Add(new Spark { tr = go.transform, life = 0f });
            }
        }

        private void BuildNeonTrails()
        {
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _trailMat = new Material(shader);
            _trailL = CreateTrail("TrailL", new Vector3(-0.72f, 0.36f, -2.35f));
            _trailR = CreateTrail("TrailR", new Vector3( 0.72f, 0.36f, -2.35f));
        }

        private TrailRenderer CreateTrail(string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_visualRoot, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = _trailMat;
            tr.time = 0.24f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.minVertexDistance = 0.35f;
            tr.numCapVertices = 2;
            return tr;
        }
    }
}
