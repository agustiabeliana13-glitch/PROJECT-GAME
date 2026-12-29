using UnityEngine;

namespace BubbleShooter3D
{
    /// <summary>
    /// Efek suara & musik latar. Semua suara dibuat otomatis lewat kode (prosedural),
    /// jadi tidak perlu file audio. Jika ingin suara sendiri, isi slot AudioClip di Inspector.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Opsional: kosongkan untuk memakai suara otomatis")]
        public AudioClip shootClip;
        public AudioClip popClip;
        public AudioClip dropClip;
        public AudioClip stickClip;
        public AudioClip bounceClip;
        public AudioClip swapClip;
        public AudioClip clickClip;
        public AudioClip winClip;
        public AudioClip loseClip;
        public AudioClip musicClip;

        [Header("Volume")]
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        const string MuteKey = "BS3D_Muted";
        const int SampleRate = 22050;
        const int VoiceCount = 10;

        AudioSource[] voices;
        AudioSource musicSource;
        int nextVoice;
        bool muted;
        float lastPopTime = -1f;
        float lastDropTime = -1f;

        public bool IsMuted { get { return muted; } }

        void Awake()
        {
            muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;

            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                voices[i] = s;
            }

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = musicVolume;
            musicSource.mute = muted;

            if (shootClip == null) shootClip = Sweep("shoot", 260f, 720f, 0.14f, 0.55f, 1, 4f);
            if (popClip == null) popClip = Sweep("pop", 880f, 330f, 0.14f, 0.6f, 0, 7f);
            if (dropClip == null) dropClip = Sweep("drop", 500f, 90f, 0.45f, 0.5f, 0, 4f);
            if (stickClip == null) stickClip = Sweep("stick", 180f, 110f, 0.1f, 0.7f, 0, 6f);
            if (bounceClip == null) bounceClip = Sweep("bounce", 520f, 420f, 0.07f, 0.35f, 1, 5f);
            if (swapClip == null) swapClip = Sweep("swap", 700f, 980f, 0.09f, 0.45f, 1, 5f);
            if (clickClip == null) clickClip = Sweep("click", 900f, 900f, 0.04f, 0.25f, 2, 8f);
            if (winClip == null) winClip = Arpeggio("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.13f, 0.4f, 0.30f, 1);
            if (loseClip == null) loseClip = Arpeggio("lose", new[] { 392f, 329.6f, 261.6f, 220f }, 0.22f, 0.55f, 0.30f, 1);
            if (musicClip == null) musicClip = MakeMusic();
            musicSource.clip = musicClip;
        }

        // ------------------------------------------------------------ Pemutaran

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (muted || clip == null) return;
            AudioSource s = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            s.pitch = pitch;
            s.volume = volume * sfxVolume;
            s.clip = clip;
            s.Play();
        }

        public void PlayShoot() { Play(shootClip, 0.9f, Random.Range(0.97f, 1.05f)); }

        public void PlayPop(int index)
        {
            if (Time.unscaledTime - lastPopTime < 0.02f) return;
            lastPopTime = Time.unscaledTime;
            Play(popClip, 0.8f, 1f + Mathf.Min(index, 14) * 0.045f);
        }

        public void PlayDrop()
        {
            if (Time.unscaledTime - lastDropTime < 0.08f) return;
            lastDropTime = Time.unscaledTime;
            Play(dropClip, 0.6f, Random.Range(0.9f, 1.1f));
        }

        public void PlayStick() { Play(stickClip, 0.8f, Random.Range(0.95f, 1.05f)); }
        public void PlayBounce() { Play(bounceClip, 0.5f, Random.Range(0.95f, 1.1f)); }
        public void PlaySwap() { Play(swapClip, 0.7f, 1f); }
        public void PlayClick() { Play(clickClip, 0.7f, 1f); }
        public void PlayWin() { Play(winClip, 1f, 1f); }
        public void PlayLose() { Play(loseClip, 1f, 1f); }

        public void PlayMusic()
        {
            if (musicSource != null && !musicSource.isPlaying) musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
        }

        public void SetMuted(bool value)
        {
            muted = value;
            PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
            if (musicSource != null) musicSource.mute = value;
        }

        public void ToggleMute() { SetMuted(!muted); }

        // ------------------------------------------------------------ Generator suara prosedural

        static float Osc(int wave, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case 0: return Mathf.Sin(p * 2f * Mathf.PI);          // sinus
                case 1: return 4f * Mathf.Abs(p - 0.5f) - 1f;          // segitiga
                case 2: return p < 0.5f ? 1f : -1f;                    // kotak
                default: return Random.value * 2f - 1f;                // noise
            }
        }

        static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Sweep(string name, float f0, float f1, float dur, float vol, int wave, float decay)
        {
            int n = Mathf.Max(1, (int)(SampleRate * dur));
            float[] d = new float[n];
            float phase = 0f;
            float attack = SampleRate * 0.004f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += Mathf.Lerp(f0, f1, t) / SampleRate;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, i / attack);
                d[i] = Osc(wave, phase) * env * vol;
            }
            return Make(name, d);
        }

        static AudioClip Arpeggio(string name, float[] freqs, float spacing, float length, float vol, int wave)
        {
            int total = (int)(SampleRate * (spacing * (freqs.Length - 1) + length));
            float[] d = new float[total];
            for (int k = 0; k < freqs.Length; k++)
                AddNote(d, spacing * k, length, freqs[k], vol, wave, 6f);
            return Make(name, d);
        }

        static void AddNote(float[] data, float startSec, float lenSec, float freq, float vol, int wave, float decay)
        {
            int start = (int)(startSec * SampleRate);
            int n = (int)(lenSec * SampleRate);
            float phase = 0f;
            float attack = SampleRate * 0.005f;
            for (int i = 0; i < n; i++)
            {
                int idx = start + i;
                if (idx >= data.Length) break;
                phase += freq / SampleRate;
                float t = i / (float)n;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, i / attack);
                data[idx] += Osc(wave, phase) * env * vol;
            }
        }

        /// <summary>Loop musik ceria 4 birama (progresi Am - F - C - G).</summary>
        static AudioClip MakeMusic()
        {
            float bpm = 104f;
            float beat = 60f / bpm;
            int beats = 16;
            float[] data = new float[(int)(SampleRate * beat * beats)];

            float[][] chords =
            {
                new[] { 220.00f, 261.63f, 329.63f }, // Am
                new[] { 174.61f, 220.00f, 261.63f }, // F
                new[] { 261.63f, 329.63f, 392.00f }, // C
                new[] { 196.00f, 246.94f, 293.66f }, // G
            };
            float[] bass = { 110f, 87.31f, 130.81f, 98f };
            int[] pattern = { 0, 1, 2, 1, 0, 2, 1, 2 };

            for (int ch = 0; ch < 4; ch++)
            {
                for (int step = 0; step < 8; step++)
                {
                    float t0 = (ch * 8 + step) * beat * 0.5f;
                    float f = chords[ch][pattern[step]] * (step == 6 ? 2f : 1f);
                    AddNote(data, t0, beat * 0.9f, f, 0.10f, 1, 5f);
                }
                for (int b = 0; b < 4; b++)
                    AddNote(data, (ch * 4 + b) * beat, beat * 0.9f, bass[ch], 0.16f, 0, 3f);
            }
            return Make("music", data);
        }
    }
}
