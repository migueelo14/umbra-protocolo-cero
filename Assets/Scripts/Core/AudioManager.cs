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

        /// <summary>Clip de música que suena ahora (útil para pruebas y depuración).</summary>
        public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
        public AudioClip LastSfx { get; private set; }

        private void Awake()
        {
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;
            PlayMusic(screenMusic);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Reproduce un efecto (si hay AudioManager y clip). Se pueden solapar.</summary>
        public static void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || clip == null) return;
            Instance.LastSfx = clip;
            Instance.sfxSource.PlayOneShot(clip, volume);
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource.clip == clip) return;
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }

        public void PlayBossMusic() => PlayMusic(bossMusic);
        public void PlayVictory() => PlayMusic(victoryMusic);
        public void PlayGameOver() => PlayMusic(gameOverMusic);

        /// <summary>En pausa la música baja de volumen.</summary>
        public void SetPaused(bool paused) => musicSource.volume = paused ? musicVolume * 0.35f : musicVolume;
    }
}
