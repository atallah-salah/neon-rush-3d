using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NeonRush3D
{
    /// Records best Endless run and replays a translucent glowing cyan 3D holographic DeLorean on the highway.
    public class GhostCar3D : MonoBehaviour
    {
        private struct Sample { public float t, z, u, yaw; }

        private readonly List<Sample> _recording = new List<Sample>(400);
        private readonly List<Sample> _playback = new List<Sample>(400);
        private float _recordTimer;
        private float _runTime;
        private GameObject _ghostVisual;
        private RoadTrack3D _road;

        public bool HasGhost => _playback.Count >= 2;

        public void Initialize(RoadTrack3D road)
        {
            _road = road;
            BuildGhostVisual();
            LoadBestGhost();
        }

        public void StartRun(bool showGhost)
        {
            _recording.Clear();
            _recordTimer = 0f;
            _runTime = 0f;
            if (_ghostVisual != null)
                _ghostVisual.SetActive(showGhost && HasGhost);
        }

        public void Hide()
        {
            if (_ghostVisual != null) _ghostVisual.SetActive(false);
        }

        public void Tick(float dt, float carZ, float carU, float carYaw, bool showGhost)
        {
            _runTime += dt;
            _recordTimer += dt;
            if (_recordTimer >= 0.25f && _recording.Count < 480)
            {
                _recordTimer = 0f;
                _recording.Add(new Sample { t = _runTime, z = carZ, u = carU, yaw = carYaw });
            }

            if (!showGhost || !HasGhost || _ghostVisual == null) return;

            if (_runTime > _playback[_playback.Count - 1].t)
            {
                _ghostVisual.SetActive(false);
                return;
            }

            _ghostVisual.SetActive(true);
            // Interpolate playback sample
            int idx = 0;
            while (idx < _playback.Count - 2 && _playback[idx + 1].t < _runTime) idx++;
            var a = _playback[idx];
            var b = _playback[idx + 1];
            float f = Mathf.InverseLerp(a.t, b.t, _runTime);
            float gz = Mathf.Lerp(a.z, b.z, f);
            float gu = Mathf.Lerp(a.u, b.u, f);
            float gyaw = Mathf.Lerp(a.yaw, b.yaw, f);

            float cx = _road.GetCenterX(gz);
            float hw = _road.GetHalfWidth(gz);
            _ghostVisual.transform.position = new Vector3(cx + gu * hw, 0.06f, gz);
            _ghostVisual.transform.rotation = Quaternion.Euler(0f, gyaw, 0f);
        }

        public void FinishRunAndSaveIfBest(float finalDist)
        {
            if (finalDist <= SaveData.GhostBestDistance || _recording.Count < 4) return;
            SaveData.GhostBestDistance = finalDist;

            var sb = new StringBuilder(_recording.Count * 22);
            var inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < _recording.Count; i++)
            {
                var s = _recording[i];
                if (i > 0) sb.Append(';');
                sb.Append(s.t.ToString("0.00", inv)).Append(',')
                  .Append(s.z.ToString("0.0", inv)).Append(',')
                  .Append(s.u.ToString("0.00", inv)).Append(',')
                  .Append(s.yaw.ToString("0.0", inv));
            }
            SaveData.GhostRunData = sb.ToString();
            LoadBestGhost();
        }

        private void LoadBestGhost()
        {
            _playback.Clear();
            string raw = SaveData.GhostRunData;
            if (string.IsNullOrEmpty(raw)) return;
            var inv = CultureInfo.InvariantCulture;
            string[] entries = raw.Split(';');
            foreach (var e in entries)
            {
                string[] p = e.Split(',');
                if (p.Length < 4) continue;
                if (float.TryParse(p[0], NumberStyles.Float, inv, out float t) &&
                    float.TryParse(p[1], NumberStyles.Float, inv, out float z) &&
                    float.TryParse(p[2], NumberStyles.Float, inv, out float u) &&
                    float.TryParse(p[3], NumberStyles.Float, inv, out float yaw))
                {
                    _playback.Add(new Sample { t = t, z = z, u = u, yaw = yaw });
                }
            }
        }

        private void BuildGhostVisual()
        {
            _ghostVisual = new GameObject("GhostDeLorean");
            _ghostVisual.transform.SetParent(transform, false);
            _ghostVisual.transform.localScale = Vector3.one * 0.86f;

            var glowShader = Resources.Load<Shader>("Shaders/SynthGlow") ?? Shader.Find("NeonRush3D/SynthGlow");
            var holoMat = new Material(glowShader);
            holoMat.SetColor("_Color", new Color(0.18f, 0.96f, 1.0f, 0.55f));
            holoMat.SetFloat("_Intensity", 1.35f);
            holoMat.SetFloat("_Softness", 0.65f);

            var body = MeshUtil.CreateMeshObj("GhostBody", MeshUtil.Cube, holoMat, _ghostVisual.transform);
            body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            body.transform.localScale = new Vector3(2.2f, 0.52f, 4.4f);

            var cabin = MeshUtil.CreateMeshObj("GhostCabin", MeshUtil.Cube, holoMat, _ghostVisual.transform);
            cabin.transform.localPosition = new Vector3(0f, 0.98f, -0.1f);
            cabin.transform.localScale = new Vector3(1.6f, 0.42f, 2.2f);

            _ghostVisual.SetActive(false);
        }
    }
}
