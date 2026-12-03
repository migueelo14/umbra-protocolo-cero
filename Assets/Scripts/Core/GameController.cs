using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Umbra
{
    /// <summary>
    /// Cerebro de la partida: estados (Menu, Playing, Paused, GameOver, Victory), paneles de fin,
    /// pausa con Esc o botón táctil y carga de escenas (Menu → Nivel1 → Nivel2).
    /// Hay uno por escena. Mientras no se juega, el resto de scripts consultan IsPlaying y se paran.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameController : MonoBehaviour
    {
        public const string MenuScene = "Menu";
        public const string Level1Scene = "Nivel1";
        public const string Level2Scene = "Nivel2";

        public static GameController Instance { get; private set; }

        /// <summary>True si se está jugando (o si no hay GameController, p. ej. en pruebas aisladas).</summary>
        public static bool IsPlaying => Instance == null || Instance.State == GameState.Playing;

        [SerializeField] private GameState initialState = GameState.Playing;
        [Tooltip("Texto del HUD: NIVEL 1 / NIVEL 2.")]
        [SerializeField] private string levelLabel = "NIVEL 1";
        [Tooltip("Escena que carga la salida del nivel (vacío = no hay siguiente).")]
        [SerializeField] private string nextScene = "";

        [Header("Referencias")]
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerWeapon playerWeapon;

        [Header("Paneles")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;

        [Header("Sonido")]
        [SerializeField] private AudioClip pauseSfx;
        [SerializeField] private AudioClip resumeSfx;

        [Tooltip("Espera (tiempo real) antes de cambiar de escena para que se oiga el clic.")]
        [SerializeField] private float sceneLoadDelay = 0.2f;

        public GameState State { get; private set; }
        public string LevelLabel => levelLabel;
        public string NextScene => nextScene;
        public bool IsLoading { get; private set; }

        public event Action<GameState> StateChanged;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            MobileInput.Clear();
            State = initialState;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) TogglePause();
        }

        private void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(next);
        }

        // ------------------------------------------------------------ pausa

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
            AudioManager.PlaySfx(pauseSfx);
            if (AudioManager.Instance != null) AudioManager.Instance.SetPaused(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            AudioManager.PlaySfx(resumeSfx);
            if (AudioManager.Instance != null) AudioManager.Instance.SetPaused(false);
        }

        // ------------------------------------------------------------ fin de partida

        /// <summary>Lo llama PlayerHealth al llegar a 0. Solo tiene efecto la primera vez.</summary>
        public void GameOver()
        {
            if (State == GameState.GameOver || State == GameState.Victory) return;
            Time.timeScale = 1f;
            SetState(GameState.GameOver);
            if (spawner != null) spawner.StopSpawning();
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayGameOver();
        }

        /// <summary>Lo llama BossController al morir el Boss. Solo tiene efecto la primera vez.</summary>
        public void Victory()
        {
            if (State == GameState.GameOver || State == GameState.Victory) return;
            Time.timeScale = 1f;
            SetState(GameState.Victory);
            if (spawner != null) spawner.StopSpawning();
            if (pausePanel != null) pausePanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayVictory();
        }

        // ------------------------------------------------------------ escenas

        /// <summary>Botón JUGAR del menú: partida nueva desde Nivel1.</summary>
        public void StartGame()
        {
            PlayerSession.Reset();
            LoadScene(Level1Scene);
        }

        /// <summary>Botón Reiniciar / Volver a jugar: borra vida y munición guardadas y carga Nivel1.</summary>
        public void Restart()
        {
            PlayerSession.Reset();
            LoadScene(Level1Scene);
        }

        public void GoToMenu()
        {
            PlayerSession.Reset();
            LoadScene(MenuScene);
        }

        /// <summary>Puerta de salida: guarda vida y munición y carga el siguiente nivel.</summary>
        public void LoadNextLevel()
        {
            if (State != GameState.Playing || string.IsNullOrEmpty(nextScene)) return;
            if (player != null && playerWeapon != null)
                PlayerSession.Save(player.Current, playerWeapon.Magazine, playerWeapon.Reserve);
            if (spawner != null) spawner.StopSpawning();
            SetState(GameState.Menu); // bloquea daño y disparo durante la transición
            LoadScene(nextScene);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LoadScene(string sceneName)
        {
            if (IsLoading) return;
            IsLoading = true;
            StartCoroutine(LoadAfterDelay(sceneName));
        }

        private IEnumerator LoadAfterDelay(string sceneName)
        {
            if (sceneLoadDelay > 0f) yield return new WaitForSecondsRealtime(sceneLoadDelay);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
