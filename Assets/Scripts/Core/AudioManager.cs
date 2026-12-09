using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Música de la pantalla actual y efectos de sonido. Hay uno por escena:
    /// cada escena le asigna su música (menú, nivel, capa de Boss, victoria, derrota).
    /// Los scripts piden un SFX con AudioManager.PlaySfx(clip).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Música")]
        [SerializeField] private AudioClip screenMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip victoryMusic;
        [SerializeField] private AudioClip gameOverMusic;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.9f;

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private bool paused;

        /// <summary>Volumen real: el base de la escena × el ajuste de Opciones (y × 0,35 en pausa).</summary>
        private float MusicTarget => musicVolume * GameSettings.MusicVolume * (paused ? 0.35f : 1f);
        private float SfxTarget => sfxVolume * GameSettings.SfxVolume;

        /// <summary>Clip de música que suena ahora (útil para pruebas y depuración).</summary>
        public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
        public float CurrentMusicVolume => musicSource != null ? musicSource.volume : 0f;
        public bool MusicLoops => musicSource != null && musicSource.loop;
        public AudioClip LastSfx { get; private set; }

        // Avisos para el grabador del modo demo (reconstruye la pista de audio del vídeo).
        public static event System.Action<AudioClip, float> SfxPlayed;
        public static event System.Action<AudioClip, bool, float> MusicStarted;
        public static event System.Action<float> MusicVolumeChanged;
        public static event System.Action MusicStopped;

        private void Awake()
        {
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = MusicTarget;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = SfxTarget;
            GameSettings.Changed += ApplySettings;
            PlayMusic(screenMusic);
        }

        /// <summary>Opciones cambió un volumen: se aplica al momento.</summary>
        private void ApplySettings()
        {
            if (musicSource == null) return;
            musicSource.volume = MusicTarget;
            sfxSource.volume = SfxTarget;
            MusicVolumeChanged?.Invoke(musicSource.volume);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameSettings.Changed -= ApplySettings;
            MusicStopped?.Invoke();
        }

        /// <summary>Reproduce un efecto (si hay AudioManager y clip). Se pueden solapar.</summary>
        /// <summary>Los botones UMBRA (prefab del paquete UmbraUI) suenan con el volumen de efectos del juego.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookButtons() => BotonSonido.Reproductor = clip => PlaySfx(clip);

        public static void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || clip == null) return;
            Instance.LastSfx = clip;
            Instance.sfxSource.PlayOneShot(clip, volume);
            SfxPlayed?.Invoke(clip, volume * Instance.sfxSource.volume);
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource.clip == clip) return;
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
            MusicStarted?.Invoke(clip, loop, musicSource.volume);
        }

        public void PlayBossMusic() => PlayMusic(bossMusic);
        public void PlayVictory() => PlayMusic(victoryMusic);
        public void PlayGameOver() => PlayMusic(gameOverMusic);

        /// <summary>En pausa la música baja de volumen.</summary>
        public void SetPaused(bool paused)
        {
            this.paused = paused;
            musicSource.volume = MusicTarget;
            MusicVolumeChanged?.Invoke(musicSource.volume);
        }
    }
}
