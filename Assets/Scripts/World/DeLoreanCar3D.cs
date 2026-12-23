using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    /// Procedural 3D DeLorean-style synthwave wedge sports car with rear window louvers,
    /// glowing amber taillights, additive glow halos, shield bubble, and crash sparks.
    public class DeLoreanCar3D : MonoBehaviour
    {
        private Material _bodyMat;
        private Material _darkMat;
        private Material _tailOuterMat;
        private Material _tailCoreMat;
        private Material _glowMat;
        private GameObject _shieldBubble;
        private Transform _visualRoot;
        private TrailRenderer _trailL, _trailR;
        private Material _trailMat;
        private int _trailIdx;

        // Crash spark pool
        private struct Spark { public Transform tr; public Vector3 vel; public float life; public float maxLife; }
        private readonly List<Spark> _sparks = new List<Spark>();
        private Material _sparkMat;

        public Color CurrentTaillightColor { get; private set; } = new Color(1f, 0.58f, 0.08f, 1f);

        public void Initialize()
        {
            _visualRoot = new GameObject("CarVisual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localScale = Vector3.one * 0.86f;

            var carShader = Resources.Load<Shader>("Shaders/SynthCarBody") ?? Shader.Find("NeonRush3D/SynthCarBody");
            _bodyMat = new Material(carShader);

            _darkMat = new Material(carShader);
            _darkMat.SetColor("_BodyColor", new Color(0.06f, 0.05f, 0.14f, 1f));
            _darkMat.SetColor("_RimColor", new Color(0.35f, 0.25f, 0.60f, 1f));
            _darkMat.SetColor("_TopSpecColor", new Color(0.20f, 0.50f, 0.80f, 1f));
            _darkMat.SetFloat("_Emissive", 0.05f);

            var unlit = Shader.Find("Unlit/Color");
            _tailOuterMat = new Material(unlit);
            _tailOuterMat.color = new Color(1.0f, 0.52f, 0.06f, 1f);
            _tailCoreMat = new Material(unlit);
            _tailCoreMat.color = new Color(1.0f, 0.94f, 0.45f, 1f);

            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            _glowMat = new Material(glowShader);
            _glowMat.SetColor("_Color", new Color(1.0f, 0.55f, 0.08f, 1f));
            _glowMat.SetFloat("_Intensity", 1.75f);
            _glowMat.SetFloat("_Softness", 2.0f);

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
            _glowMat.SetColor("_Color", skin.taillightColor);
            CurrentTaillightColor = skin.taillightColor;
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
            Color tail = def.autoCarColor ? new Color(CurrentTaillightColor.r, CurrentTaillightColor.g * 0.4f, CurrentTaillightColor.b, 0f) : new Color(def.tailColor.r, def.tailColor.g, def.tailColor.b, 0f);
            SetTrailGradient(head, tail);
        }

        private void SetTrailGradient(Color head, Color tail)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            _trailL.colorGradient = g;
            _trailR.colorGradient = g;
        }

        private void BuildNeonTrails()
        {
            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            _trailMat = new Material(glowShader);
            _trailMat.SetColor("_Color", Color.white);
            _trailMat.SetFloat("_Intensity", 1.35f);
            _trailMat.SetFloat("_Softness", 0.9f);
            _trailL = MakeTrail("TrailL", new Vector3(-0.78f, 0.32f, -2.35f));
            _trailR = MakeTrail("TrailR", new Vector3( 0.78f, 0.32f, -2.35f));
        }

        private TrailRenderer MakeTrail(string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_visualRoot, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = 0.26f;
            tr.endWidth = 0.02f;
            tr.minVertexDistance = 0.35f;
            tr.sharedMaterial = _trailMat;
            return tr;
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
                SetTrailGradient(c, new Color(c.r, c.g, c.b, 0f));
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _sparks.Count; i++)
            {
                var sp = _sparks[i];
                if (sp.life <= 0f) continue;
                sp.life -= dt;
                if (sp.life <= 0f)
                {
                    sp.tr.gameObject.SetActive(false);
                }
                else
                {
                    sp.vel.y -= 24f * dt;
                    sp.tr.position += sp.vel * dt;
                    float s = Mathf.Clamp01(sp.life / sp.maxLife) * 0.75f;
                    sp.tr.localScale = Vector3.one * s;
                }
                _sparks[i] = sp;
            }
        }

        private void BuildCarGeometry()
        {
            // Main lower wedge chassis
            MakeBox("LowerChassis", new Vector3(0f, 0.44f, 0f), new Vector3(2.26f, 0.48f, 4.55f), Vector3.zero, _bodyMat);

            // Sloped front nose hood
            MakeBox("FrontHood", new Vector3(0f, 0.56f, 1.38f), new Vector3(2.14f, 0.24f, 1.65f), new Vector3(8f, 0f, 0f), _bodyMat);

            // Wide rear bumper / diffuser
            MakeBox("RearBumper", new Vector3(0f, 0.28f, -2.24f), new Vector3(2.28f, 0.26f, 0.28f), Vector3.zero, _darkMat);

            // Rear dark fascia housing the taillights
            MakeBox("RearFascia", new Vector3(0f, 0.56f, -2.26f), new Vector3(2.16f, 0.30f, 0.14f), Vector3.zero, _darkMat);

            // Tapered fastback cabin roof
            MakeBox("CabinRoof", new Vector3(0f, 1.08f, 0.08f), new Vector3(1.66f, 0.16f, 1.32f), Vector3.zero, _bodyMat);

            // Left & right C-pillars / fastback sail panels framing the louvered rear deck
            MakeBox("SailLeft", new Vector3(-0.88f, 0.86f, -1.05f), new Vector3(0.24f, 0.48f, 1.95f), new Vector3(-18f, 0f, 12f), _bodyMat);
            MakeBox("SailRight", new Vector3(0.88f, 0.86f, -1.05f), new Vector3(0.24f, 0.48f, 1.95f), new Vector3(-18f, 0f, -12f), _bodyMat);

            // Front windshield + side windows
            MakeBox("Windshield", new Vector3(0f, 0.88f, 0.96f), new Vector3(1.64f, 0.12f, 1.05f), new Vector3(30f, 0f, 0f), _darkMat);
            MakeBox("CabinCore", new Vector3(0f, 0.86f, -0.10f), new Vector3(1.62f, 0.36f, 1.65f), Vector3.zero, _darkMat);

            // Iconic DeLorean rear window louvers (6 horizontal slats sloping down the rear deck!)
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float z = Mathf.Lerp(-0.56f, -1.86f, t);
                float y = Mathf.Lerp(1.06f, 0.72f, t);
                float w = Mathf.Lerp(1.48f, 1.72f, t);
                MakeBox("Louver_" + i, new Vector3(0f, y, z), new Vector3(w, 0.055f, 0.18f), new Vector3(-10f, 0f, 0f), _darkMat);
            }

            // Glowing Amber Rectangular Taillights (Left & Right clusters with hot bright yellow core)
            MakeBox("TailLeftOuter", new Vector3(-0.72f, 0.56f, -2.32f), new Vector3(0.62f, 0.20f, 0.08f), Vector3.zero, _tailOuterMat);
            MakeBox("TailLeftCore",  new Vector3(-0.72f, 0.56f, -2.35f), new Vector3(0.50f, 0.11f, 0.05f), Vector3.zero, _tailCoreMat);

            MakeBox("TailRightOuter", new Vector3(0.72f, 0.56f, -2.32f), new Vector3(0.62f, 0.20f, 0.08f), Vector3.zero, _tailOuterMat);
            MakeBox("TailRightCore",  new Vector3(0.72f, 0.56f, -2.35f), new Vector3(0.50f, 0.11f, 0.05f), Vector3.zero, _tailCoreMat);

            // Center rear license plate / accent bar
            MakeBox("RearPlate", new Vector3(0f, 0.54f, -2.33f), new Vector3(0.46f, 0.18f, 0.05f), Vector3.zero, _bodyMat);

            // Additive glow halos around the taillights (visible from chase cam)
            MakeGlowQuad("TailGlowL", new Vector3(-0.72f, 0.56f, -2.42f), new Vector3(1.55f, 0.72f, 1f), _glowMat);
            MakeGlowQuad("TailGlowR", new Vector3(0.72f, 0.56f, -2.42f), new Vector3(1.55f, 0.72f, 1f), _glowMat);

            // 4 Wheels tucked cleanly inside arches
            MakeWheel("WheelFL", new Vector3(-1.08f, 0.34f, 1.38f));
            MakeWheel("WheelFR", new Vector3(1.08f, 0.34f, 1.38f));
            MakeWheel("WheelRL", new Vector3(-1.12f, 0.36f, -1.35f));
            MakeWheel("WheelRR", new Vector3(1.12f, 0.36f, -1.35f));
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
            go.transform.localScale = new Vector3(0.68f, 0.44f, 0.68f);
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
    }
}
