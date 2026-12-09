using UnityEngine;

namespace TearableUI
{
    /// <summary>
    /// Quiet, procedurally generated paper sounds: a crackle that follows how fast the tear is moving,
    /// and one soft rip when it completes. No audio files are needed.
    /// </summary>
    [AddComponentMenu("Tearable UI VR/Tear Audio")]
    public class TearAudio : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.3f;

        static AudioClip _crackle, _rip;
        AudioSource _loop, _shot;
        float _level, _target;

        void Awake()
        {
            EnsureClips();
            // a torn piece is a copy of its panel, so reuse the sources that came with the copy
            var sources = GetComponents<AudioSource>();
            _loop = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            _shot = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
            Setup(_loop);
            _loop.clip = _crackle;
            _loop.loop = true;
            _loop.volume = 0f;
            Setup(_shot);
        }

        static void Setup(AudioSource s)
        {
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.minDistance = 0.3f;
            s.maxDistance = 6f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.dopplerLevel = 0f;
        }

        /// <summary>Called every frame while a crack is open. rate = tear progress per second.</summary>
        public void Tearing(float rate)
        {
            _target = Mathf.Clamp01(Mathf.Abs(rate) * 2.2f);
        }

        public void Rip()
        {
            _target = 0f;
            if (_shot && _rip) _shot.PlayOneShot(_rip, volume * 0.9f);
        }

        void Update()
        {
            _level = Mathf.MoveTowards(_level, _target, Time.deltaTime * (_target > _level ? 10f : 4f));
            _target = Mathf.MoveTowards(_target, 0f, Time.deltaTime * 6f);
            if (_loop == null) return;
            float v = _level * volume * 0.8f;
            if (v > 0.001f)
            {
                if (!_loop.isPlaying) { _loop.time = Random.Range(0f, _crackle.length * 0.9f); _loop.Play(); }
                _loop.volume = v;
                _loop.pitch = 0.85f + _level * 0.35f;
            }
            else if (_loop.isPlaying) _loop.Stop();
        }

        // ---------------------------------------------------------------- synthesis
        static void EnsureClips()
        {
            if (_crackle == null) _crackle = Make("TearableUI Crackle", 1.6f, 55f, 0.18f, false, 11);
            if (_rip == null) _rip = Make("TearableUI Rip", 0.42f, 420f, 0.45f, true, 23);
        }

        // Band-limited noise with irregular grain plus short crackle impulses: reads as paper fibres giving way.
        static AudioClip Make(string name, float seconds, float cracklesPerSecond, float body, bool envelope, int seed)
        {
            const int rate = 24000;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f, hp = 0f, grain = 0f, crack = 0f, peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.42f;
                hp += (lp - hp) * 0.035f;
                float band = lp - hp;
                if (rng.NextDouble() < 0.004) grain = (float)rng.NextDouble();
                float g = 0.35f + 0.65f * grain;
                if (rng.NextDouble() < cracklesPerSecond / rate) crack = 0.5f + (float)rng.NextDouble() * 0.5f;
                crack *= 0.9f;
                float s = band * body * g + white * crack * 0.55f;
                if (envelope)
                {
                    float a = Mathf.Clamp01(t / 0.012f);
                    float d = Mathf.Exp(-t * 7.5f);
                    s *= a * d;
                }
                else
                {
                    // fade the loop ends so it loops without clicks
                    float edge = Mathf.Min(t, seconds - t) / 0.03f;
                    s *= Mathf.Clamp01(edge);
                }
                data[i] = s;
                peak = Mathf.Max(peak, Mathf.Abs(s));
            }
            float norm = 0.8f / peak;
            for (int i = 0; i < n; i++) data[i] *= norm;
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
