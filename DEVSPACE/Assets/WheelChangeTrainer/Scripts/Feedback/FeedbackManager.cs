using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    public enum FeedbackSound
    {
        Click,
        Snap,
        Ratchet,
        TorqueClick,
        Crack,
        Thread,
        Success,
        StepComplete,
        Error,
        Pump
    }

    /// <summary>Pooled spatial audio + controller haptics. Generates placeholder clips
    /// procedurally so the scene sounds right before real SFX are dropped in.</summary>
    public class FeedbackManager : MonoBehaviour
    {
        [Serializable]
        public class SoundEntry
        {
            public FeedbackSound sound;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.8f;
        }

        [SerializeField] List<SoundEntry> sounds = new List<SoundEntry>();
        [SerializeField] int poolSize = 10;
        [SerializeField] bool generateFallbackClips = true;
        [SerializeField, Range(0f, 1f)] float masterVolume = 1f;

        static FeedbackManager s_Instance;

        readonly Dictionary<FeedbackSound, SoundEntry> m_Map = new Dictionary<FeedbackSound, SoundEntry>();
        AudioSource[] m_Pool;
        AudioSource m_Source2D;
        int m_Next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        void Awake()
        {
            s_Instance = this;

            foreach (var s in sounds)
                if (s != null && s.clip != null) m_Map[s.sound] = s;

            if (generateFallbackClips)
            {
                foreach (FeedbackSound fs in Enum.GetValues(typeof(FeedbackSound)))
                    if (!m_Map.ContainsKey(fs)) m_Map[fs] = new SoundEntry { sound = fs, clip = Generate(fs), volume = 0.6f };
            }

            m_Pool = new AudioSource[Mathf.Max(1, poolSize)];
            for (int i = 0; i < m_Pool.Length; i++)
            {
                var go = new GameObject($"SFX_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.minDistance = 0.3f;
                src.maxDistance = 10f;
                src.rolloffMode = AudioRolloffMode.Linear;
                m_Pool[i] = src;
            }

            m_Source2D = gameObject.AddComponent<AudioSource>();
            m_Source2D.playOnAwake = false;
            m_Source2D.spatialBlend = 0f;
        }

        void OnDestroy()
        {
            if (s_Instance == this) s_Instance = null;
        }

        public static void Play(FeedbackSound sound, Vector3 position, float volumeScale = 1f)
        {
            if (s_Instance == null || !s_Instance.m_Map.TryGetValue(sound, out var entry) || entry.clip == null) return;
            var src = s_Instance.m_Pool[s_Instance.m_Next];
            s_Instance.m_Next = (s_Instance.m_Next + 1) % s_Instance.m_Pool.Length;
            src.transform.position = position;
            src.pitch = 1f + UnityEngine.Random.Range(-0.05f, 0.05f);
            src.PlayOneShot(entry.clip, entry.volume * volumeScale * s_Instance.masterVolume);
        }

        public static void Play2D(FeedbackSound sound, float volumeScale = 1f)
        {
            if (s_Instance == null || !s_Instance.m_Map.TryGetValue(sound, out var entry) || entry.clip == null) return;
            s_Instance.m_Source2D.PlayOneShot(entry.clip, entry.volume * volumeScale * s_Instance.masterVolume);
        }

        /// <summary>Controller rumble. Silently does nothing for tracked hands.</summary>
        public static void Haptic(IXRInteractor interactor, float amplitude, float duration)
        {
            if (interactor is XRBaseInputInteractor input)
                input.SendHapticImpulse(Mathf.Clamp01(amplitude), duration);
        }

        public static void Haptic(IXRSelectInteractable interactable, float amplitude, float duration)
        {
            if (interactable == null) return;
            foreach (var i in interactable.interactorsSelecting) Haptic(i, amplitude, duration);
        }

        // ------------------------------------------------------------ placeholder synthesis

        static AudioClip Generate(FeedbackSound s)
        {
            switch (s)
            {
                case FeedbackSound.Click: return Tone("click", 2200f, 0.03f, 60f, 0.1f);
                case FeedbackSound.Snap: return Tone("snap", 520f, 0.09f, 35f, 0.35f);
                case FeedbackSound.Ratchet: return Tone("ratchet", 3200f, 0.02f, 120f, 0.6f);
                case FeedbackSound.TorqueClick: return Tone("torque_click", 1400f, 0.06f, 50f, 0.5f);
                case FeedbackSound.Crack: return Tone("crack", 180f, 0.18f, 18f, 0.8f);
                case FeedbackSound.Thread: return Tone("thread", 900f, 0.05f, 60f, 0.4f);
                case FeedbackSound.Pump: return Tone("pump", 140f, 0.12f, 20f, 0.5f);
                case FeedbackSound.StepComplete: return Chime("step", new[] { 660f, 880f }, 0.12f);
                case FeedbackSound.Success: return Chime("success", new[] { 523f, 659f, 784f, 1047f }, 0.13f);
                case FeedbackSound.Error: return Chime("error", new[] { 330f, 247f }, 0.16f);
                default: return Tone(s.ToString(), 600f, 0.05f, 40f, 0.2f);
            }
        }

        static AudioClip Tone(string name, float freq, float duration, float decay, float noise)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * duration);
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * decay);
                float sine = Mathf.Sin(2f * Mathf.PI * freq * t);
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = env * Mathf.Lerp(sine, nz, noise) * 0.8f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Chime(string name, float[] notes, float noteLength)
        {
            const int rate = 44100;
            int per = Mathf.CeilToInt(rate * noteLength);
            int tail = Mathf.CeilToInt(rate * 0.25f);
            var data = new float[per * notes.Length + tail];
            for (int k = 0; k < notes.Length; k++)
            {
                for (int i = 0; i < per + tail && k * per + i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    data[k * per + i] += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * Mathf.Exp(-t * 9f) * 0.35f;
                }
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
