using Umbra.Combat;
using Umbra.Combat.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Umbra.Dev
{
    /// <summary>
    /// SOLO DESARROLLO (Test_Combat): texto IMGUI con vida, munición, bajas y FPS, y reinicio con Enter al morir.
    /// Se sustituirá por el HUD con TextMeshPro del Hito 3; no es UI de producto.
    /// </summary>
    public sealed class CombatDebugOverlay : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private EnemyTestSpawner spawner;

        private GUIStyle style;
        private GUIStyle bigStyle;
        private float fps;

        private void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            if (playerHealth != null && !playerHealth.IsAlive && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                style.normal.textColor = new Color(0.95f, 0.95f, 0.9f);
                bigStyle = new GUIStyle(style) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
                bigStyle.normal.textColor = new Color(1f, 0.3f, 0.25f);
            }

            string hp = playerHealth != null ? $"VIDA {Mathf.CeilToInt(playerHealth.Current)}/{Mathf.CeilToInt(playerHealth.Max)}" : "";
            string ammo = "";
            if (weapon != null && weapon.Runtime != null)
            {
                var r = weapon.Runtime;
                ammo = r.IsReloading ? $"RECARGANDO {Mathf.RoundToInt(r.ReloadProgress * 100f)}%" : $"{weapon.Definition.displayName.ToUpper()} {r.AmmoInMagazine}/{r.MagazineSize}";
            }
            string kills = spawner != null ? $"BAJAS {spawner.Kills}   VIVOS {spawner.Alive}" : "";

            GUI.Label(new Rect(16, 12, 900, 28), $"{hp}     {ammo}", style);
            GUI.Label(new Rect(16, 40, 900, 28), $"{kills}     {fps:0} FPS   [dev]", style);

            if (playerHealth != null && !playerHealth.IsAlive)
                GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 60), "HAS MUERTO · Enter para reiniciar", bigStyle);
        }
    }
}
