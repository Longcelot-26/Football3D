using UnityEngine;

namespace Football3D.Audio
{
    public class FootballAudio : MonoBehaviour
    {
        public static FootballAudio Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioClip _whistleClip;
        private AudioClip _kickClip;
        private AudioClip _postClip;
        private AudioClip _cheerClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _whistleClip = CreateWhistleClip();
            _kickClip = CreateKickClip();
            _postClip = CreatePostClip();
            _cheerClip = CreateCheerClip();
        }

        public void PlayWhistle(float volume = 0.45f) => _sfxSource.PlayOneShot(_whistleClip, volume);
        public void PlayKick(float volume = 0.65f) => _sfxSource.PlayOneShot(_kickClip, volume);
        public void PlayPost(float volume = 0.6f) => _sfxSource.PlayOneShot(_postClip, volume);
        public void PlayCheer(float volume = 0.55f) => _sfxSource.PlayOneShot(_cheerClip, volume);

        private static AudioClip CreateWhistleClip()
        {
            int sr = 44100;
            float dur = 0.45f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((dur - t) / 0.08f);
                float trill = 1f + 0.035f * Mathf.Sin(2f * Mathf.PI * 38f * t);
                float s = Mathf.Sin(2f * Mathf.PI * 2750f * trill * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * 2910f * trill * t) * 0.4f;
                data[i] = s * env * 0.5f;
            }
            var clip = AudioClip.Create("Whistle", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateKickClip()
        {
            int sr = 44100;
            float dur = 0.14f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 32f);
                float freq = Mathf.Lerp(170f, 48f, Mathf.Clamp01(t / 0.07f));
                float thump = Mathf.Sin(2f * Mathf.PI * freq * t);
                float snap = (Random.value * 2f - 1f) * Mathf.Exp(-t * 80f) * 0.35f;
                data[i] = (thump + snap) * env * 0.8f;
            }
            var clip = AudioClip.Create("Kick", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePostClip()
        {
            int sr = 44100;
            float dur = 0.4f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 10f);
                float clang = Mathf.Sin(2f * Mathf.PI * 420f * t) * 0.6f
                            + Mathf.Sin(2f * Mathf.PI * 760f * t) * 0.4f;
                data[i] = clang * env * 0.6f;
            }
            var clip = AudioClip.Create("PostHit", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCheerClip()
        {
            int sr = 44100;
            float dur = 1.6f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((dur - t) / 0.6f);
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, 0.08f);
                float swell = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 3.5f * t);
                data[i] = lp * env * swell * 0.7f;
            }
            var clip = AudioClip.Create("Cheer", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
