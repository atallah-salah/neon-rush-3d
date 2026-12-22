using UnityEngine;

namespace NeonRush3D
{
    /// WebGL-safe procedural AudioClip synthesizer (no OnAudioFilterRead).
    public class SynthAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        public static SynthAudio Instance { get; private set; }

        private AudioClip _coinClip;
        private AudioClip _pickupClip;
        private AudioClip _shieldClip;
        private AudioClip _warnClip;
        private AudioClip _crashClip;
        private AudioClip _winClip;
        private AudioClip _clickClip;
        private AudioClip _engineClip;

        private AudioSource _engineSrc;
        private AudioSource[] _sfx;
        private int _nextSfx;
        private float _warnCooldown;

        public static SynthAudio Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("SynthAudio");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SynthAudio>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildClips();

            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.clip = _engineClip;
            _engineSrc.loop = true;
            _engineSrc.playOnAwake = false;
            _engineSrc.volume = 0f;

            _sfx = new AudioSource[6];
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = gameObject.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }
        }

        public void SetEngineState(bool active, float speedNorm)
        {
            if (SaveData.Muted || !active)
            {
                if (_engineSrc.isPlaying) _engineSrc.volume = Mathf.MoveTowards(_engineSrc.volume, 0f, Time.unscaledDeltaTime * 2f);
                return;
            }
            if (!_engineSrc.isPlaying) _engineSrc.Play();
            _engineSrc.volume = Mathf.MoveTowards(_engineSrc.volume, 0.14f, Time.unscaledDeltaTime * 1.5f);
            _engineSrc.pitch = Mathf.Lerp(0.85f, 1.55f, Mathf.Clamp01(speedNorm));
        }

        public void PlayCoin() => PlayOneShot(_coinClip, 0.42f, Random.Range(0.96f, 1.06f));
        public void PlayPickup() => PlayOneShot(_pickupClip, 0.55f, 1f);
        public void PlayShield() => PlayOneShot(_shieldClip, 0.60f, 1f);
        public void PlayCrash() => PlayOneShot(_crashClip, 0.72f, 1f);
        public void PlayWin() => PlayOneShot(_winClip, 0.60f, 1f);
        public void PlayClick() => PlayOneShot(_clickClip, 0.35f, 1f);

        public void PlayEdgeWarn()
        {
            if (Time.unscaledTime < _warnCooldown) return;
            _warnCooldown = Time.unscaledTime + 0.32f;
            PlayOneShot(_warnClip, 0.28f, 1f);
        }

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (SaveData.Muted || clip == null) return;
            var src = _sfx[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfx.Length;
            src.pitch = pitch;
            src.volume = volume;
            src.PlayOneShot(clip);
        }

        private void BuildClips()
        {
            _coinClip = MakeTone("coin", 0.14f, (t, d) =>
            {
                float f = t < 0.055f ? 987.77f : 1318.51f; // B5 -> E6
                float env = Mathf.Exp(-t * 18f);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f) * env;
            });

            _pickupClip = MakeTone("pickup", 0.34f, (t, d) =>
            {
                float f = t < 0.10f ? 523.25f : (t < 0.20f ? 659.25f : 1046.5f);
                float env = Mathf.Clamp01(1f - t / d);
                return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(3f * Mathf.PI * f * t)) * env * 0.65f;
            });

            _shieldClip = MakeTone("shield", 0.28f, (t, d) =>
            {
                float f = Mathf.Lerp(780f, 260f, t / d);
                float env = Mathf.Exp(-t * 9f);
                return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.8f;
            });

            _warnClip = MakeTone("warn", 0.10f, (t, d) =>
            {
                float env = Mathf.Sin(Mathf.PI * t / d);
                return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 620f * t)) * env * 0.35f;
            });

            _crashClip = MakeTone("crash", 0.55f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 6.5f);
                float noise = (Mathf.PerlinNoise(t * 2800f, 0.3f) * 2f - 1f);
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 38f, t / d) * t);
                return (noise * 0.65f + boom * 0.55f) * env;
            });

            _winClip = MakeTone("win", 0.55f, (t, d) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                int idx = Mathf.Min(notes.Length - 1, (int)(t / (d / notes.Length)));
                float f = notes[idx];
                float env = Mathf.Clamp01(1f - t / d);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f) * env;
            });

            _clickClip = MakeTone("click", 0.055f, (t, d) =>
            {
                float env = Mathf.Exp(-t * 48f);
                return Mathf.Sin(2f * Mathf.PI * 820f * t) * env * 0.6f;
            });

            _engineClip = MakeTone("engine", 1.0f, (t, d) =>
            {
                // Seamless looping warm synth hum (fundamental 55Hz)
                float s1 = Mathf.Sin(2f * Mathf.PI * 55f * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.45f;
                float s3 = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.18f;
                return (s1 + s2 + s3) * 0.35f;
            });
        }

        private AudioClip MakeTone(string name, float duration, System.Func<float, float, float> fn)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Mathf.Clamp(fn(t, duration), -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
