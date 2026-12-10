using UnityEngine;

namespace GridPuzzle
{
    public enum Sound { Step, Back, Blocked, Teleport, Gem, Goal, Pop, Clear, Coins, Gadget, Click, Popup }

    /// <summary>
    /// Plays sound effects and the background music. Volumes come from GameSettings (a plain gain layer, no mixer).
    /// Lives on the scene's Audio object; call the static Play from anywhere.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        [System.Serializable]
        public struct Entry
        {
            public Sound id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] Entry[] sounds;
        [SerializeField] AudioClip music;
        [Tooltip("Music level at full slider (the music sits under the effects).")]
        [SerializeField, Range(0f, 1f)] float musicLevel = 0.45f;
        [Tooltip("Simultaneous effects before the oldest is cut.")]
        [SerializeField, Range(2, 16)] int voices = 8;

        static AudioService instance;
        AudioSource[] pool;
        AudioSource musicSource;
        int next;
        Entry[] byId;

        void Awake()
        {
            instance = this;
            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            byId = new Entry[System.Enum.GetValues(typeof(Sound)).Length];
            if (sounds != null) foreach (var e in sounds) byId[(int)e.id] = e;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            ApplyMusicVolume();
            if (music != null) musicSource.Play();
            GameSettings.Changed += ApplyMusicVolume;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= ApplyMusicVolume;
            if (instance == this) instance = null;
        }

        void ApplyMusicVolume()
        {
            if (musicSource != null) musicSource.volume = musicLevel * GameSettings.Music;
        }

        public static void Play(Sound s, float pitch = 1f, float volume = 1f)
        {
            if (instance != null) instance.PlayLocal(s, pitch, volume);
        }

        void PlayLocal(Sound s, float pitch, float volume)
        {
            var e = byId[(int)s];
            float v = e.volume * volume * GameSettings.Sfx;
            if (e.clip == null || v <= 0.001f) return;
            var src = pool[next];
            next = (next + 1) % pool.Length;
            src.Stop();
            src.clip = e.clip;
            src.pitch = pitch;
            src.volume = v;
            src.Play();
        }
    }
}
