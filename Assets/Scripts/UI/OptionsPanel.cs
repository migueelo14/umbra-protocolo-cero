using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Pantalla Opciones (desde el menú o desde la pausa). Cuatro ajustes:
    /// volumen de música y de efectos (Slider, valor continuo), mostrar botones táctiles y
    /// pantalla completa (Toggle, sí/no). Todo se aplica al momento y se guarda con PlayerPrefs.
    /// Volver (o Escape / Atrás) regresa a la pantalla desde la que se abrió; si se abrió en la
    /// pausa, la partida sigue congelada.
    /// </summary>
    public sealed class OptionsPanel : UIModal
    {
        [SerializeField] private Slider music;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private Slider sfx;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private Toggle touch;
        [SerializeField] private TMP_Text touchState;
        [SerializeField] private Toggle fullscreen;
        [SerializeField] private TMP_Text fullscreenState;
        [SerializeField] private AudioClip previewSfx;

        private float nextPreview;

        private void Awake()
        {
            if (music != null) music.onValueChanged.AddListener(v => { GameSettings.MusicVolume = v; Refresh(); });
            if (sfx != null) sfx.onValueChanged.AddListener(v => { GameSettings.SfxVolume = v; Refresh(); Preview(); });
            if (touch != null) touch.onValueChanged.AddListener(v => { GameSettings.ShowTouchControls = v; Refresh(); });
            if (fullscreen != null) fullscreen.onValueChanged.AddListener(v => { GameSettings.Fullscreen = v; Refresh(); });
        }

        protected override void OnOpened()
        {
            if (music != null) music.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (sfx != null) sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (touch != null) touch.SetIsOnWithoutNotify(GameSettings.ShowTouchControls);
            if (fullscreen != null)
            {
                fullscreen.SetIsOnWithoutNotify(GameSettings.FullscreenAvailable ? GameSettings.Fullscreen : true);
                fullscreen.interactable = GameSettings.FullscreenAvailable;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (musicValue != null && music != null) musicValue.text = $"{Mathf.RoundToInt(music.value * 100f)} %";
            if (sfxValue != null && sfx != null) sfxValue.text = $"{Mathf.RoundToInt(sfx.value * 100f)} %";
            if (touchState != null && touch != null) touchState.text = touch.isOn ? "SÍ" : "NO";
            if (fullscreenState != null && fullscreen != null)
                fullscreenState.text = !GameSettings.FullscreenAvailable ? "SIEMPRE (MÓVIL)" : fullscreen.isOn ? "SÍ" : "NO";
        }

        /// <summary>Al mover el volumen de efectos suena un clic con el volumen nuevo.</summary>
        private void Preview()
        {
            if (previewSfx == null || Time.unscaledTime < nextPreview) return;
            nextPreview = Time.unscaledTime + 0.12f;
            AudioManager.PlaySfx(previewSfx);
        }
    }
}
