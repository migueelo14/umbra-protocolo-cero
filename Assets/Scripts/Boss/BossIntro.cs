using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Umbra
{
    /// <summary>
    /// Cinemática «Presentación del Boss» en tiempo real (4,5 s). La lanza BossArenaTrigger al entrar en la arena:
    /// franjas negras, la cámara viaja hasta el Núcleo Mutado, aparece su nombre y «¡Prepárate!», y la cámara vuelve al Player.
    /// Mientras dura, el estado es Cinematic: nadie se mueve ni recibe daño. Se salta con Esc / Atrás, Intro o un toque.
    /// </summary>
    public sealed class BossIntro : MonoBehaviour
    {
        /// <summary>Cinemática en curso (null si no hay ninguna).</summary>
        public static BossIntro Current { get; private set; }

        [Header("Interfaz")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform barTop;
        [SerializeField] private RectTransform barBottom;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI readyText;
        [SerializeField] private float barHeight = 140f;

        [Header("Escena")]
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private AudioClip introSfx;

        [Header("Tiempos (s)")]
        [SerializeField] private float duration = 4.5f;
        [SerializeField] private float nameAt = 1.2f;
        [SerializeField] private float readyAt = 2.8f;
        [SerializeField] private float returnAt = 3.2f;
        [Tooltip("Al principio no se puede saltar: evita saltarla sin querer con el mismo toque que movía al Player.")]
        [SerializeField] private float skipLock = 0.4f;

        private BossController boss;
        private bool skipRequested;

        public bool IsRunning { get; private set; }
        public float Elapsed { get; private set; }
        public bool WasSkipped { get; private set; }

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void Play(BossController target)
        {
            if (IsRunning) return;
            boss = target;
            StartCoroutine(Run());
        }

        /// <summary>Salta la cinemática (Esc / Atrás llega aquí desde GameController.Back).</summary>
        public void Skip()
        {
            if (IsRunning && Elapsed >= skipLock) skipRequested = true;
        }

        private IEnumerator Run()
        {
            IsRunning = true;
            Current = this;
            Elapsed = 0f;
            skipRequested = false;
            WasSkipped = false;

            if (GameController.Instance != null) GameController.Instance.BeginCinematic();
            if (panel != null) panel.SetActive(true);
            Show(nameText, false);
            Show(readyText, false);
            SetBars(0f);
            AudioManager.PlaySfx(introSfx);
            if (cameraFollow != null && boss != null) cameraFollow.FocusOverride = boss.transform.position;

            while (Elapsed < duration && !skipRequested)
            {
                yield return null;
                Elapsed += Time.deltaTime;
                if (SkipPressed()) Skip();

                Show(nameText, Elapsed >= nameAt);
                Show(readyText, Elapsed >= readyAt);
                if (cameraFollow != null && Elapsed >= returnAt) cameraFollow.FocusOverride = cameraFollow.TargetFocus;
                SetBars(Mathf.Clamp01(Elapsed / 0.35f) * Mathf.Clamp01((duration - Elapsed) / 0.35f));
            }

            WasSkipped = skipRequested;
            Finish();
        }

        private void Finish()
        {
            if (panel != null) panel.SetActive(false);
            if (cameraFollow != null) cameraFollow.FocusOverride = null;
            IsRunning = false;
            if (Current == this) Current = null;
            if (GameController.Instance != null) GameController.Instance.EndCinematic();
            if (boss != null) boss.Activate();
        }

        private void SetBars(float k)
        {
            float h = barHeight * k;
            if (barTop != null) barTop.sizeDelta = new Vector2(barTop.sizeDelta.x, h);
            if (barBottom != null) barBottom.sizeDelta = new Vector2(barBottom.sizeDelta.x, h);
        }

        private static void Show(TMP_Text t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }

        /// <summary>Intro, clic o toque en cualquier sitio. (Esc / Atrás lo gestiona GameController.)</summary>
        private static bool SkipPressed()
        {
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) return true;
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var t = Touchscreen.current;
            return t != null && t.primaryTouch.press.wasPressedThisFrame;
        }
    }
}
