using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public enum WeatherType
    {
        Clear = 0,
        NeonRain = 1,
        StormWind = 2,
        NeonGlitch = 3
    }

    /// 3D synthwave rain streaks, storm wind particles, edge drift sparks, and high-speed lines.
    public class WeatherFX3D : MonoBehaviour
    {
        private struct Streak { public Transform tr; public Vector3 offset; public float speed; }

        private readonly List<Streak> _rain = new List<Streak>();
        private readonly List<Streak> _sparks = new List<Streak>();
        private Material _rainMat;
        private Material _sparkMat;

        public WeatherType CurrentWeather { get; private set; } = WeatherType.Clear;
        public float WindForce { get; private set; }
        public float LightningFlash { get; private set; }
        public float GlitchAmount { get; private set; }

        private float _lightningTimer;

        public void Initialize()
        {
            var glow = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            _rainMat = new Material(glow);
            _rainMat.SetColor("_Color", new Color(0.28f, 0.92f, 1.0f, 0.65f));
            _rainMat.SetFloat("_Intensity", 1.35f);
            _rainMat.SetFloat("_Softness", 1.2f);

            _sparkMat = new Material(glow);
            _sparkMat.SetColor("_Color", new Color(1.0f, 0.72f, 0.16f, 0.95f));
            _sparkMat.SetFloat("_Intensity", 2.2f);
            _sparkMat.SetFloat("_Softness", 1.6f);

            for (int i = 0; i < 42; i++)
            {
                var go = MeshUtil.CreateMeshObj("Rain_" + i, MeshUtil.Quad, _rainMat, transform);
                go.transform.localScale = new Vector3(0.06f, 1.65f, 1f);
                go.SetActive(false);
                _rain.Add(new Streak
                {
                    tr = go.transform,
                    offset = new Vector3(Random.Range(-18f, 18f), Random.Range(1f, 14f), Random.Range(5f, 45f)),
                    speed = Random.Range(24f, 38f)
                });
            }

            for (int i = 0; i < 16; i++)
            {
                var go = MeshUtil.CreateMeshObj("EdgeSpark_" + i, MeshUtil.Quad, _sparkMat, transform);
                go.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
                go.SetActive(false);
                _sparks.Add(new Streak { tr = go.transform, speed = 0f });
            }
        }

        public void SetWeather(WeatherType w)
        {
            CurrentWeather = w;
            WindForce = w == WeatherType.StormWind ? (Random.value > 0.5f ? 1f : -1f) * 6.5f : 0f;
            _lightningTimer = Random.Range(3.5f, 7.0f);

            bool rainVisible = (w == WeatherType.NeonRain || w == WeatherType.StormWind);
            _rainMat.SetColor("_Color", w == WeatherType.StormWind
                ? new Color(1.0f, 0.30f, 0.88f, 0.55f)
                : new Color(0.28f, 0.92f, 1.0f, 0.65f));
            foreach (var r in _rain) r.tr.gameObject.SetActive(rainVisible);
        }

        public void UpdateFX(Vector3 camPos, Vector3 carPos, float edgeWarn, float speedNorm)
        {
            float dt = Time.deltaTime;

            // Rain / wind streaks around camera
            if (CurrentWeather == WeatherType.NeonRain || CurrentWeather == WeatherType.StormWind)
            {
                bool wind = CurrentWeather == WeatherType.StormWind;
                for (int i = 0; i < _rain.Count; i++)
                {
                    var r = _rain[i];
                    r.offset.y -= r.speed * dt;
                    r.offset.x += (wind ? WindForce * 2.4f : -3.5f) * dt;
                    r.offset.z -= (18f + speedNorm * 28f) * dt;
                    if (r.offset.y < 0.2f || r.offset.z < 3f)
                    {
                        r.offset = new Vector3(Random.Range(-18f, 18f), Random.Range(9f, 15f), Random.Range(14f, 46f));
                    }
                    r.tr.position = camPos + r.offset;
                    r.tr.rotation = Quaternion.Euler(0f, 0f, wind ? 48f : 12f);
                    _rain[i] = r;
                }

                // Occasional storm lightning flash
                _lightningTimer -= dt;
                if (_lightningTimer <= 0f)
                {
                    LightningFlash = 0.55f;
                    _lightningTimer = Random.Range(5.5f, 10.5f);
                }
            }

            LightningFlash = Mathf.MoveTowards(LightningFlash, 0f, dt * 2.4f);
            GlitchAmount = CurrentWeather == WeatherType.NeonGlitch
                ? (0.28f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 17f)))
                : Mathf.MoveTowards(GlitchAmount, 0f, dt * 3f);

            // Edge drift sparks shooting off rear tires when close to curb
            bool emitSparks = edgeWarn > 0.25f;
            for (int i = 0; i < _sparks.Count; i++)
            {
                var sp = _sparks[i];
                if (sp.speed > 0f)
                {
                    sp.speed -= dt;
                    sp.tr.position += sp.offset * dt;
                    sp.offset.y -= 18f * dt;
                    if (sp.speed <= 0f) sp.tr.gameObject.SetActive(false);
                }
                else if (emitSparks && Random.value < 0.35f)
                {
                    sp.tr.gameObject.SetActive(true);
                    sp.tr.position = carPos + new Vector3(Random.Range(-1.1f, 1.1f), 0.25f, -1.8f);
                    sp.offset = new Vector3(Random.Range(-5f, 5f), Random.Range(2.5f, 6.5f), Random.Range(-10f, -4f));
                    sp.speed = Random.Range(0.18f, 0.35f);
                }
                _sparks[i] = sp;
            }
        }
    }
}
