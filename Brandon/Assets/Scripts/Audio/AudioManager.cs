using UnityEngine;
using Brandon.Core;

namespace Brandon.Audio
{
    /// <summary>
    /// Centralized audio management with horror-specific features like proximity fear sounds.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource heartbeatSource;
        
        [Header("Audio Clips")]
        [SerializeField] private AudioClip mainMenuMusic;
        [SerializeField] private AudioClip forestAmbience;
        [SerializeField] private AudioClip chaseMusic;
        [SerializeField] private AudioClip heartbeatLoop;
        [SerializeField] private AudioClip gameOverStinger;
        
        [Header("Volume")]
        [SerializeField] private float masterVolume = 1f;
        [SerializeField] private float musicVolume = 0.7f;
        [SerializeField] private float sfxVolume = 1f;
        [SerializeField] private float ambienceVolume = 0.8f;

        private bool isChaseActive;
        private float targetHeartbeatVolume;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            ApplySettings();
            PlayAmbience();
            SubscribeToBrandonEvents();
        }
        
        void SubscribeToBrandonEvents()
        {
            var brandon = FindFirstObjectByType<Enemy.BrandonAI>();
            if (!brandon) return;
            
            brandon.OnChaseStarted += StartChaseMusic;
            brandon.OnChaseLost += StopChaseMusic;
            brandon.OnPlayerCaught += PlayGameOver;
        }

        void Update()
        {
            // Smooth heartbeat volume transition
            if (heartbeatSource)
            {
                heartbeatSource.volume = Mathf.Lerp(
                    heartbeatSource.volume, 
                    targetHeartbeatVolume * masterVolume, 
                    Time.deltaTime * 2f
                );
            }
        }

        void ApplySettings()
        {
            if (GameManager.Instance?.Settings is { } settings)
            {
                masterVolume = settings.masterVolume;
                musicVolume = settings.musicVolume;
                sfxVolume = settings.sfxVolume;
                ambienceVolume = settings.ambienceVolume;
            }

            UpdateVolumes();
        }

        void UpdateVolumes()
        {
            if (musicSource) musicSource.volume = musicVolume * masterVolume;
            if (ambienceSource) ambienceSource.volume = ambienceVolume * masterVolume;
            if (sfxSource) sfxSource.volume = sfxVolume * masterVolume;
        }

        public void PlayAmbience()
        {
            if (!ambienceSource || !forestAmbience) return;
            
            ambienceSource.clip = forestAmbience;
            ambienceSource.loop = true;
            ambienceSource.Play();
        }

        public void StartChaseMusic()
        {
            if (isChaseActive || !musicSource) return;
            
            isChaseActive = true;
            CrossfadeMusic(chaseMusic, 1f);
            SetHeartbeatIntensity(0.8f);
        }

        public void StopChaseMusic()
        {
            if (!isChaseActive || !musicSource) return;
            
            isChaseActive = false;
            FadeOutMusic(2f);
            SetHeartbeatIntensity(0f);
        }

        public void SetHeartbeatIntensity(float intensity)
        {
            targetHeartbeatVolume = Mathf.Clamp01(intensity);
            
            if (!heartbeatSource) return;
            
            if (intensity > 0f && !heartbeatSource.isPlaying)
            {
                heartbeatSource.clip = heartbeatLoop;
                heartbeatSource.loop = true;
                heartbeatSource.Play();
            }
            else if (intensity <= 0f && heartbeatSource.isPlaying)
            {
                heartbeatSource.Stop();
            }
        }

        public void UpdateProximityFear(float distanceToEnemy, float maxRange)
        {
            if (!GameManager.Instance?.Settings?.enableHeartbeatSound == true) return;
            
            float proximity = 1f - Mathf.Clamp01(distanceToEnemy / maxRange);
            SetHeartbeatIntensity(proximity * proximity); // Exponential for more tension
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (!sfxSource || !clip) return;
            sfxSource.PlayOneShot(clip, volumeScale * sfxVolume * masterVolume);
        }

        public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volumeScale = 1f)
        {
            if (!clip) return;
            AudioSource.PlayClipAtPoint(clip, position, volumeScale * sfxVolume * masterVolume);
        }

        public void PlayGameOver()
        {
            StopAllMusic();
            if (gameOverStinger) PlaySFX(gameOverStinger);
        }

        void CrossfadeMusic(AudioClip newClip, float duration)
        {
            if (!musicSource || !newClip) return;
            
            // Simple crossfade - in production use coroutine
            musicSource.clip = newClip;
            musicSource.loop = true;
            musicSource.Play();
        }

        void FadeOutMusic(float duration)
        {
            // In production, use coroutine for smooth fade
            if (musicSource) musicSource.Stop();
        }

        void StopAllMusic()
        {
            if (musicSource) musicSource.Stop();
            SetHeartbeatIntensity(0f);
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
