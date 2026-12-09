using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Ajustes de la pantalla Opciones. Se guardan con PlayerPrefs (siguen al cerrar el juego)
    /// y se aplican en el momento: el AudioManager y los controles táctiles escuchan Changed.
    /// </summary>
    public static class GameSettings
    {
        private const string MusicKey = "umbra.musica";
        private const string SfxKey = "umbra.efectos";
        private const string TouchKey = "umbra.tactiles";
        private const string FullscreenKey = "umbra.pantallaCompleta";

        public const float DefaultMusic = 0.8f;
        public const float DefaultSfx = 1f;

        public static event Action Changed;

        /// <summary>Volumen de la música, 0..1 (por defecto 80 %).</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
            set => SetFloat(MusicKey, Mathf.Clamp01(value));
        }

        /// <summary>Volumen de los efectos, 0..1 (por defecto 100 %).</summary>
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
            set => SetFloat(SfxKey, Mathf.Clamp01(value));
        }

        /// <summary>Por defecto: sí en móvil o con pantalla táctil, no en PC.</summary>
        public static bool DefaultShowTouch => Application.isMobilePlatform || Touchscreen.current != null;

        public static bool ShowTouchControls
        {
            get => PlayerPrefs.GetInt(TouchKey, DefaultShowTouch ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(TouchKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Solo tiene sentido en PC: en Android el juego siempre ocupa la pantalla.</summary>
        public static bool FullscreenAvailable => !Application.isMobilePlatform;

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (FullscreenAvailable) Screen.fullScreen = value;
                Changed?.Invoke();
            }
        }

        private static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Vuelve a los valores por defecto (lo usan las pruebas).</summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(SfxKey);
            PlayerPrefs.DeleteKey(TouchKey);
            PlayerPrefs.DeleteKey(FullscreenKey);
            Changed?.Invoke();
        }
    }
}
