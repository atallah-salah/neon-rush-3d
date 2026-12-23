using UnityEngine;

namespace NeonRush3D
{
    /// Full WebGL-safe procedural AudioClip synthesizer (engine + rumble + sparks + countdown + combo + pickups + crash ducking).
    public class SynthAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        public static SynthAudio Instance { get; private set; }

        private AudioClip _coinClip, _pickupClip, _shieldClip, _warnClip, _crashClip, _winClip, _clickClip;
        private AudioClip _engineClip, _rumbleClip, _sparkClip, _comboClip, _countClip, _goClip;

        private AudioSource _engineSrc, _rumbleSrc;
        private AudioSource[] _sfx;
        private int _nextSfx;
        private float _warnCooldown, _sparkCooldown, _duckTimer;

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

            _engineSrc = MakeLoopSource(_engineClip);
            _rumbleSrc = MakeLoopSource(_rumbleClip);

            _sfx = new AudioSource[8];
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = gameObject.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }
        }

        private AudioSource MakeLoopSource(AudioClip clip)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            return src;
        }

        public void SetEngineState(bool active, float speedNorm, float edgeWarn = 0f)
        {
            if (_duckTimer > 0f) _duckTimer = Mathf.Max(0f, _duckTimer - Time.unscaledDeltaTime);
            float duck = _duckTimer > 0f ? 0.25f : 1f;

            if (SaveData.Muted || !active)
            {
                if (_engineSrc.isPlaying) _engineSrc.volume = Mathf.MoveTowards(_engineSrc.volume, 0f, Time.unscaledDeltaTime * 2.5f);
                if (_rumbleSrc.isPlaying) _rumbleSrc.volume = Mathf.MoveTowards(_rumbleSrc.volume, 0f, Time.unscaledDeltaTime * 2.5f);
                return;
            }
            if (!_engineSrc.isPlaying) _engineSrc.Play();
            if (!_rumbleSrc.isPlaying) _rumbleSrc.Play();

            _engineSrc.volume = Mathf.MoveTowards(_engineSrc.volume, 0.14f * duck, Time.unscaledDeltaTime * 1.8f);
            _engineSrc.pitch = Mathf.Lerp(0.84f, 1.58f, Mathf.Clamp01(speedNorm));

            float targetRumble = (0.04f + edgeWarn * 0.14f) * duck;
            _rumbleSrc.volume = Mathf.MoveTowards(_rumbleSrc.volume, targetRumble, Time.unscaledDeltaTime * 2.5f);
            _rumbleSrc.pitch = Mathf.Lerp(0.8f, 1.3f, speedNorm);
        }

        public void PlayCoin() => PlayOneShot(_coinClip, 0.42f, Random.Range(0.96f, 1.08f));
        public void PlayPickup() => PlayOneShot(_pickupClip, 0.55f, 1f);
        public void PlayShield() => PlayOneShot(_shieldClip, 0.60f, 1f);
        public void PlayCombo(int mult) => PlayOneShot(_comboClip, 0.45f, 0.9f + Mathf.Min(mult, 5) * 0.12f);
        public void PlayCountdown(bool go) => PlayOneShot(go ? _goClip : _countClip, 0.55f, 1f);
        public void PlayCrash() { _duckTimer = 0.85f; PlayOneShot(_crashClip, 0.72f, 1f); }
        public void PlayWin() => PlayOneShot(_winClip, 0.60f, 1f);
        public void PlayClick() => PlayOneShot(_clickClip, 0.35f, 1f);

        public void PlayEdgeWarn()
        {
            if (Time.unscaledTime < _warnCooldown) return;
            _warnCooldown = Time.unscaledTime + 0.32f;
            PlayOneShot(_warnClip, 0.25f, 1f);
        }

        public void PlaySpark()
        {
            if (Time.unscaledTime < _sparkCooldown) return;
            _sparkCooldown = Time.unscaledTime + 0.18f;
            PlayOneShot(_sparkClip, 0.22f, Random.Range(0.85f, 1.25f));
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
                float f = t < 0.055f ? 987.77f : 1318.51f;
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f) * Mathf.Exp(-t * 18f);
            });
            _pickupClip = MakeTone("pickup", 0.34f, (t, d) =>
            {
                float f = t < 0.10f ? 523.25f : (t < 0.20f ? 659.25f : 1046.5f);
                return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(3f * Mathf.PI * f * t)) * Mathf.Clamp01(1f - t / d) * 0.65f;
            });
            _comboClip = MakeTone("combo", 0.22f, (t, d) =>
            {
                float f = Mathf.Lerp(660f, 1320f, t / d);
                return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 12f) * 0.7f;
            });
            _countClip = MakeTone("count", 0.16f, (t, d) => Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 14f) * 0.75f);
            _goClip = MakeTone("go", 0.32f, (t, d) => (Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 784f * t) * 0.3f) * Mathf.Exp(-t * 7f));
            _shieldClip = MakeTone("shield", 0.28f, (t, d) => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(780f, 260f, t / d) * t) * Mathf.Exp(-t * 9f) * 0.8f);
            _warnClip = MakeTone("warn", 0.10f, (t, d) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 620f * t)) * Mathf.Sin(Mathf.PI * t / d) * 0.35f);
            _sparkClip = MakeTone("spark", 0.08f, (t, d) => (Mathf.PerlinNoise(t * 4200f, 1.7f) * 2f - 1f) * Mathf.Exp(-t * 30f) * 0.6f);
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
                return (Mathf.Sin(2f * Mathf.PI * notes[idx] * t) * 0.7f + Mathf.Sin(4f * Mathf.PI * notes[idx] * t) * 0.25f) * Mathf.Clamp01(1f - t / d);
            });
            _clickClip = MakeTone("click", 0.055f, (t, d) => Mathf.Sin(2f * Mathf.PI * 820f * t) * Mathf.Exp(-t * 48f) * 0.6f);
            _engineClip = MakeTone("engine", 1.0f, (t, d) =>
                (Mathf.Sin(2f * Mathf.PI * 55f * t) + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.18f) * 0.35f);
            _rumbleClip = MakeTone("rumble", 1.0f, (t, d) =>
                (Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.5f + (Mathf.PerlinNoise(t * 220f, 0.5f) * 2f - 1f) * 0.35f) * 0.5f);
        }

        private AudioClip MakeTone(string name, float duration, System.Func<float, float, float> fn)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[count];
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(fn((float)i / SampleRate, duration), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
