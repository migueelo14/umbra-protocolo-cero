using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// HUD: barra y texto de vida (actual/máximo), munición (cargador/reserva), nivel
    /// y la barra grande del Boss solo cuando aparece. Las barras son imágenes cuyo ancho
    /// se ajusta con anchorMax.x (0..1).
    /// </summary>
    public sealed class HUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerWeapon weapon;
        [SerializeField] private BossController boss;

        [Header("Vida")]
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private TMP_Text healthText;
        [Tooltip("«¡Busca un botiquín!» por debajo del 25 % de vida (parpadea, no solo cambia de color).")]
        [SerializeField] private TMP_Text lowHealthText;
        [SerializeField] [Range(0f, 1f)] private float lowHealthThreshold = 0.25f;
        [Tooltip("Todo el HUD de juego: se oculta en pausa, Opciones, Victoria y Game Over para no chocar con sus títulos.")]
        [SerializeField] private GameObject gameplayGroup;
        [Tooltip("Caja de avisos bajo el panel del jugador: solo se ve si hay algún aviso.")]
        [SerializeField] private GameObject alertsPanel;

        [Header("Munición")]
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text ammoHint;

        [Header("Nivel")]
        [SerializeField] private TMP_Text levelText;

        [Header("Boss")]
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private RectTransform bossFill;
        [SerializeField] private TMP_Text bossText;

        private int lastHealth = -1, lastMag = -1, lastReserve = -1, lastBoss = -1;
        private bool lastReloading, lastPhase2;

        private void Start()
        {
            if (levelText != null && GameController.Instance != null) levelText.text = FormatLevel(GameController.Instance.LevelLabel);
            if (bossPanel != null) bossPanel.SetActive(false);
            Refresh();
        }

        private void Update()
        {
            bool playing = GameController.IsPlaying;
            if (gameplayGroup != null && gameplayGroup.activeSelf != playing) gameplayGroup.SetActive(playing);
            Refresh();
            UpdateLowHealth();
        }

        /// <summary>«NIVEL 1 · SECTOR DE CONTENCIÓN» → «NIVEL 1» y debajo el sector a 32 px.</summary>
        public static string FormatLevel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            int dot = label.IndexOf(" · ", System.StringComparison.Ordinal);
            return dot < 0 ? label : label.Substring(0, dot) + "\n<size=32>" + label.Substring(dot + 3) + "</size>";
        }

        public bool LowHealthShown => lowHealthText != null && lowHealthText.gameObject.activeSelf;

        private void UpdateLowHealth()
        {
            if (playerHealth == null) return;
            bool low = playerHealth.IsAlive && playerHealth.Normalized < lowHealthThreshold && GameController.IsPlaying;
            if (lowHealthText != null && lowHealthText.gameObject.activeSelf != low) lowHealthText.gameObject.SetActive(low);
            // Parpadeo de la barra y del aviso (2 veces por segundo).
            float blink = low ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f)) : 1f;
            if (healthFillImage == null && healthFill != null) healthFillImage = healthFill.GetComponent<Image>();
            if (healthFillImage != null)
            {
                var c = healthFillImage.color;
                c.a = blink;
                healthFillImage.color = c;
            }
            if (low && lowHealthText != null) lowHealthText.alpha = blink;

            bool ammoMsg = ammoHint != null && !string.IsNullOrEmpty(ammoHint.text);
            if (ammoHint != null && ammoHint.gameObject.activeSelf != ammoMsg) ammoHint.gameObject.SetActive(ammoMsg);
            bool any = low || ammoMsg;
            if (alertsPanel != null && alertsPanel.activeSelf != any) alertsPanel.SetActive(any);
        }

        private Image healthFillImage;

        /// <summary>El aviso de munición habla del control que se está usando.</summary>
        private static string ReloadHint => GameSettings.ShowTouchControls ? "Toca RECARGAR" : "Recarga con R";

        private void Refresh()
        {
            if (playerHealth != null && playerHealth.Current != lastHealth)
            {
                lastHealth = playerHealth.Current;
                SetFill(healthFill, playerHealth.Normalized);
                if (healthText != null) healthText.text = $"{playerHealth.Current} / {playerHealth.Max}";
            }

            if (weapon != null && (weapon.Magazine != lastMag || weapon.Reserve != lastReserve || weapon.IsReloading != lastReloading))
            {
                lastMag = weapon.Magazine;
                lastReserve = weapon.Reserve;
                lastReloading = weapon.IsReloading;
                if (ammoText != null) ammoText.text = $"{weapon.Magazine} / {weapon.Reserve}";
                if (ammoHint != null)
                {
                    ammoHint.text = weapon.IsReloading ? "Recargando..."
                        : weapon.Magazine == 0 && weapon.Reserve == 0 ? "Sin balas: busca munición"
                        : weapon.Magazine == 0 ? ReloadHint
                        : "";
                }
            }

            if (boss != null && bossPanel != null)
            {
                bool show = boss.IsActive && boss.State != BossController.BossState.Dead;
                if (bossPanel.activeSelf != show) bossPanel.SetActive(show);
                if (show && (boss.Health.Current != lastBoss || boss.IsPhase2 != lastPhase2))
                {
                    lastBoss = boss.Health.Current;
                    lastPhase2 = boss.IsPhase2;
                    SetFill(bossFill, boss.Health.Normalized);
                    if (bossText != null) bossText.text = boss.IsPhase2 ? $"{boss.DisplayName} · FASE 2" : boss.DisplayName;
                }
            }
        }

        private static void SetFill(RectTransform fill, float value)
        {
            if (fill == null) return;
            var max = fill.anchorMax;
            max.x = Mathf.Clamp01(value);
            fill.anchorMax = max;
        }
    }
}
