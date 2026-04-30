using UnityEngine;

namespace MyProject.Audio
{
    [DefaultExecutionOrder(-120)]
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        private const string ConfigResourcePath = "GameAudioConfig";

        private static GameAudio instance;

        [SerializeField] private GameAudioConfig config;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private float lastSelectionTime = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance().PlayMusicLoop();
        }

        public static void PlaySelection()
        {
            EnsureInstance().PlaySelectionInternal();
        }

        public static void PlayItemPickup()
        {
            EnsureInstance().PlayItemPickupInternal();
        }

        private static GameAudio EnsureInstance()
        {
            if (instance != null)
                return instance;

            instance = FindFirstObjectByType<GameAudio>();
            if (instance == null)
            {
                GameObject audioObject = new("Game Audio");
                instance = audioObject.AddComponent<GameAudio>();
            }

            instance.EnsureReady();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureReady();
            PlayMusicLoop();
        }

        private void EnsureReady()
        {
            if (config == null)
                config = Resources.Load<GameAudioConfig>(ConfigResourcePath);

            EnsureAudioSources();
        }

        private void EnsureAudioSources()
        {
            if (musicSource == null)
                musicSource = CreateAudioSource("Music Source");

            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;

            if (sfxSource == null)
                sfxSource = CreateAudioSource("SFX Source");

            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }

        private AudioSource CreateAudioSource(string sourceName)
        {
            GameObject sourceObject = new(sourceName);
            sourceObject.transform.SetParent(transform, false);
            return sourceObject.AddComponent<AudioSource>();
        }

        private void PlayMusicLoop()
        {
            EnsureReady();

            if (config == null || config.BackgroundMusic == null || musicSource == null)
                return;

            musicSource.volume = config.MusicVolume;

            if (musicSource.clip != config.BackgroundMusic)
                musicSource.clip = config.BackgroundMusic;

            if (!musicSource.isPlaying)
                musicSource.Play();
        }

        private void PlaySelectionInternal()
        {
            EnsureReady();

            if (config == null || config.SelectionClip == null || sfxSource == null)
                return;

            float now = Time.unscaledTime;
            if (now - lastSelectionTime < config.SelectionMinimumInterval)
                return;

            lastSelectionTime = now;
            sfxSource.PlayOneShot(config.SelectionClip, config.SelectionVolume);
        }

        private void PlayItemPickupInternal()
        {
            EnsureReady();

            if (config == null || config.ItemPickupClip == null || sfxSource == null)
                return;

            sfxSource.PlayOneShot(config.ItemPickupClip, config.ItemPickupVolume);
        }
    }
}
