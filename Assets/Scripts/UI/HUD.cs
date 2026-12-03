using TMPro;
using UnityEngine;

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
            if (levelText != null && GameController.Instance != null) levelText.text = GameController.Instance.LevelLabel;
            if (bossPanel != null) bossPanel.SetActive(false);
            Refresh();
        }

        private void Update() => Refresh();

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
                    ammoHint.text = weapon.IsReloading ? "RECARGANDO..."
                        : weapon.Magazine == 0 && weapon.Reserve == 0 ? "SIN MUNICIÓN"
                        : weapon.Magazine == 0 ? "RECARGA (R)"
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
