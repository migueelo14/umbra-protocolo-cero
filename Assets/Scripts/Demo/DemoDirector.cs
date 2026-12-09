using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Umbra.Demo
{
    /// <summary>
    /// Modo demo para grabar el vídeo de la entrega. Solo se activa al arrancar con
    ///   -umbraDemo pmdm|ddi  [-umbraFfmpeg ruta\ffmpeg.exe -umbraOut ruta\prefijo]
    /// La partida normal no lo usa. Un bot (DemoBot) juega con los mismos controles que el
    /// jugador y DemoOverlay pone rótulos que explican cada requisito.
    ///  - pmdm: 4:00 exactos (parte de PMDM, tarea 005_PMYDM_Shooter).
    ///  - ddi:  2:00 exactos (parte de DDI del vídeo de la 005).
    ///  - ui007: vídeo de la tarea 007_DDI_UI_Shooter (menú, HUD, pausa con Esc, Game Over y Salir).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class DemoDirector : MonoBehaviour
    {
        public const int Fps = 30;
        public const int PmdmFrames = 240 * Fps;
        public const int DdiFrames = 120 * Fps;

        public static DemoDirector Instance { get; private set; }

        public string Mode { get; private set; }
        public bool Finished { get; private set; }
        public int RecordedFrames => frame - startFrame + 1;
        public string Log => log.ToString();

        private string ffmpegPath;
        private string outPrefix;
        private bool quitAtEnd;
        private DemoOverlay overlay;
        private DemoRecorder recorder;
        private int frame = -1;
        private int startFrame;
        private readonly StringBuilder log = new StringBuilder();

        // ------------------------------------------------------------ arranque

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void FromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string mode = Arg(args, "-umbraDemo");
            if (string.IsNullOrEmpty(mode)) return;
            Launch(mode, Arg(args, "-umbraFfmpeg"), Arg(args, "-umbraOut"), quit: true);
        }

        /// <summary>Arranca el modo demo (también lo usan las pruebas PlayMode, sin grabar).</summary>
        public static DemoDirector Launch(string mode, string ffmpeg = null, string output = null, bool quit = false)
        {
            if (Instance != null) Destroy(Instance.gameObject);
            var go = new GameObject("DemoDirector");
            DontDestroyOnLoad(go);
            var d = go.AddComponent<DemoDirector>();
            d.Mode = mode.ToLowerInvariant();
            d.ffmpegPath = ffmpeg;
            d.outPrefix = output;
            d.quitAtEnd = quit;
            return d;
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private void Awake()
        {
            Instance = this;
            UnityEngine.Random.InitState(5); // misma partida en el ensayo y en la grabación
            Time.captureFramerate = Fps; // cada frame = 1/30 s de partida, vaya rápido o lento el PC
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            overlay = DemoOverlay.Create(transform);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.captureFramerate = 0;
        }

        private void Start() => StartCoroutine(Mode == "ddi" ? Ddi() : Mode == "ui007" ? Ui007() : Pmdm());

        private void Update() => frame++;

        // ------------------------------------------------------------ guion PMDM (4:00)

        private IEnumerator Pmdm()
        {
            yield return WaitForLevel(GameController.MenuScene, null);
            StartRecording();
            overlay.Chip("PMDM · 005_PMYDM_Shooter");
            overlay.Card("UMBRA: Protocolo Cero",
                "<size=46><b>Shooter con vista isométrica</b></size>\n\n" +
                "Programación Multimedia y Dispositivos Móviles · tarea 005_PMYDM_Shooter\n" +
                "Unity 6000.6 · URP · C# · PC (Windows) y Android (APK)\n\n" +
                "<color=#bbbbbb>Partida grabada en la build de PC. Los rótulos explican cada requisito de la rúbrica.</color>");
            yield return Hold(7f);
            overlay.Card("Estructura del proyecto", StructureText());
            yield return Hold(11f);
            overlay.Card("Scripts principales", ScriptsText());
            yield return Hold(10f);
            overlay.HideCard();

            overlay.Caption("<b>Menu</b> (escena 0): nombre del juego y botón JUGAR. Cada pantalla tiene su propia música.");
            yield return Hold(4.5f);
            var menu = GameController.Instance;
            yield return Click("BotonJugar");
            yield return WaitForLevel(GameController.Level1Scene, menu);
            overlay.Caption(null);

            Freeze(true);
            overlay.Card("Hierarchy de Nivel1", HierarchyText());
            yield return Hold(8f);
            overlay.HideCard();
            Freeze(false);

            // 1) Derrota: muestra la vida, el daño y el Game Over.
            var bot = AttachBot();
            bot.Passive = true;
            bot.SetGoal(30f, 12f);
            overlay.Caption("Primero, una <b>derrota</b>: me dejo alcanzar a propósito. Los disparos y el contacto de los enemigos bajan la vida (barra roja).");
            yield return Until(() => StateIs(GameState.GameOver), 45f);
            Note(StateIs(GameState.GameOver) ? "game over" : "aviso: el Player no murió a tiempo");
            overlay.Caption("Vida a 0: <b>GAME OVER</b>. Se activa una sola vez y suena su música de derrota.");
            yield return Hold(4.5f);
            var dead = GameController.Instance;
            yield return Click("Boton_Reiniciar");
            yield return WaitForLevel(GameController.Level1Scene, dead);

            // 2) Partida completa.
            bot = AttachBot();
            overlay.Caption("<b>Reiniciar</b> vuelve a Nivel1 con la vida y la munición iniciales. Ahora, la partida completa.");
            yield return Hold(3.5f);
            Note("nivel1 empieza");
            yield return Level1(bot);
            var level1 = GameController.Instance;
            yield return WaitForLevel(GameController.Level2Scene, level1, 15f);
            if (SceneManager.GetActiveScene().name == GameController.Level2Scene)
            {
                Note("nivel2 empieza");
                bot = AttachBot();
                yield return Level2(bot);
            }
            else Note("aviso: no se llegó a Nivel2");

            overlay.Caption(null);
            if (RecordedFrames < PmdmFrames - 30 * Fps)
            {
                overlay.Card("Pruebas y builds", BuildsText());
                yield return Hold(Mathf.Min(14f, (PmdmFrames - RecordedFrames) / (float)Fps - 16f));
            }
            overlay.Card("Resumen · PMDM", SummaryPmdm(), new Color(0.4f, 1f, 0.5f));
            yield return HoldUntilRecorded(PmdmFrames);
            Finish();
        }

        private IEnumerator Level1(DemoBot bot)
        {
            var weapon = bot.GetComponent<PlayerWeapon>();
            var gc = GameController.Instance;

            overlay.Caption("<b>Movimiento</b> con WASD por el suelo (vista isométrica, decisión de diseño). Rigidbody con Y y rotación congeladas: no cae ni vuelca. La cámara lo sigue.");
            bot.SetGoal(9f, 4f);
            yield return Until(() => bot.AtGoal, 9f);
            overlay.Caption("<b>Pickup de munición</b>: suma 18 balas a la reserva sin pasar del máximo (60). Suena y desaparece.");
            bot.SetGoal(30f, 12f);
            yield return Until(() => bot.HasTarget, 9f);
            overlay.Caption("<b>Enemigos</b>: el Tirador dispara tras un aviso y el Corredor daña por contacto. Tienen vida y mueren. Aparecen en puntos aleatorios, máximo 3 a la vez.");
            yield return Hold(6.5f);
            overlay.Caption("<b>Disparo con J</b> o clic, apuntando con el ratón. Las balas salen de un pool. HUD: cargador / reserva. Las balas enemigas no dañan a otros enemigos.");
            yield return Until(() => bot.AtGoal, 10f);

            // Controles táctiles del APK, con el pomo y el botón moviéndose.
            var touch = FindAnyObjectByType<TouchControls>();
            if (touch != null)
            {
                touch.SetShowOnDesktop(true);
                yield return null;
                ShowTouch(bot, true);
                overlay.Caption("<b>Android</b>: el APK (horizontal) usa estos controles táctiles: joystick, DISPARAR, RECARGAR y II para pausar. Al disparar hay apuntado asistido.");
                bot.SetGoal(44f, 7f);
                yield return Hold(9f);
                ShowTouch(bot, false);
                touch.SetShowOnDesktop(false);
            }
            else bot.SetGoal(44f, 7f);

            // Respawn: se queda combatiendo un rato en la sala central.
            bot.SetGoal(34f, 13f);
            overlay.Caption("<b>Respawn aleatorio</b>: el EnemySpawner saca enemigos en sus 8 SpawnPoint al azar, nunca más de 3 a la vez. Se para al salir del nivel o al terminar la partida.");
            yield return Hold(9f);
            overlay.Caption("Los enemigos tienen <b>vida</b>: parpadean al recibir cada disparo y, al llegar a 0, suenan y desaparecen. El Corredor aguanta menos que el Tirador.");
            yield return Hold(8f);
            bot.SetGoal(44f, 7f);

            // Munición limitada y recarga.
            yield return Until(() => !bot.HasTarget, 7f);
            overlay.Caption("<b>Munición limitada</b>: vacío el cargador...");
            bot.Fight = false;
            bot.AutoReload = false;
            bot.FireOverride = true;
            yield return Until(() => weapon.Magazine == 0, 4f);
            bot.FireOverride = false;
            yield return Hold(0.3f);
            overlay.Caption("Sin balas <b>no dispara</b>: suena un clic y el HUD avisa «Recarga con R».");
            for (int i = 0; i < 3; i++)
            {
                bot.FireOverride = true;
                yield return Hold(0.25f);
                bot.FireOverride = false;
                yield return Hold(0.45f);
            }
            overlay.Caption("<b>R</b> recarga desde la reserva (1,1 s): pasan al cargador las balas que caben.");
            bot.PressReload();
            yield return Until(() => !weapon.IsReloading && weapon.Magazine > 0, 3f);
            yield return Hold(1.2f);
            bot.FireOverride = null;
            bot.Fight = true;
            bot.AutoReload = true;

            // Pausa.
            if (StateIs(GameState.Playing))
            {
                overlay.Caption("<b>Esc</b>: pausa. El tiempo se para, la música baja y aparece el panel con Continuar, Reiniciar y Menú.");
                gc.Pause();
                yield return Hold(3.5f);
                yield return Click("Boton_Continuar");
            }

            overlay.Caption("<b>Pickup de vida</b>: +25 sin pasar de 100 (con la vida llena no se recoge). Los enemigos siguen apareciendo mientras se avanza.");
            bot.Advance = true;
            bot.SetGoal(54f, 14f);
            yield return Until(() => bot.AtGoal, 14f);
            overlay.Caption("<b>Salida</b> (puerta verde): guarda la vida y la munición y carga Nivel2.");
            bot.ArriveDistance = 0.3f;
            bot.SetGoal(59.2f, 20f);
            yield return Until(() => gc == null || gc.IsLoading || gc.State != GameState.Playing, 20f);
        }

        private IEnumerator Level2(DemoBot bot)
        {
            var boss = FindAnyObjectByType<BossController>();
            overlay.Caption("<b>Nivel2</b>: paleta roja y reactor central. Más difícil: hasta 5 enemigos a la vez, ×1,5 de vida, ×1,4 de cadencia de disparo y ×1,15 de velocidad.");
            // Combate en el laboratorio hasta la hora límite (o si baja mucho la vida).
            var weapon = bot.GetComponent<PlayerWeapon>();
            var playerHealth = bot.GetComponent<PlayerHealth>();
            const float arenaBy = 168f;
            bool leaveLab() => RecordedFrames > arenaBy * Fps || playerHealth.Current < 60 || boss == null || boss.IsActive || StateIs(GameState.GameOver);
            bot.Advance = false;
            bot.HealthPickupBelow = 75;
            bot.SetGoal(26f, 6f);
            yield return Until(() => bot.AtGoal || leaveLab(), 12f);
            overlay.Caption("Los Tiradores de Nivel2 disparan más a menudo y aguantan más balas. El respawn sigue hasta entrar en la arena del Boss.");
            bot.SetGoal(28f, 19f);
            yield return Until(leaveLab, 18f);
            overlay.Caption("La vida y la munición se conservan entre niveles (PlayerSession). Dentro de la arena hay cajas de munición que reaparecen cada 10 s.");
            bot.SetGoal(30f, 11f);
            yield return Until(leaveLab, 18f);

            // Va directo a la arena: solo dispara a lo que se le acerca (la compuerta deja fuera al resto).
            bot.Advance = true;
            bot.TargetRange = 7f;
            bot.HealthPickupBelow = 70;
            if (weapon.Magazine + weapon.Reserve < 40)
            {
                bot.SetGoal(40f, 21f); // caja de munición junto a la compuerta
                yield return Until(() => bot.AtGoal || StateIs(GameState.GameOver), 20f);
            }
            overlay.Caption("La compuerta lleva a la <b>arena del Boss</b>.");
            bot.SetGoal(49f, 13f);
            int traceAt = 0;
            yield return Until(() =>
            {
                if (++traceAt % (3 * Fps) == 0) Note("traza " + bot.Debug);
                return boss == null || boss.IsActive || StateIs(GameState.GameOver);
            }, 25f);
            if (boss == null) yield break;
            Note(boss.IsActive ? "boss activo" : "aviso: el Boss no se activó");
            if (!boss.IsActive) yield break;

            bot.Advance = false;
            bot.HealthPickupBelow = 50;
            bot.TargetRange = 30f;
            bot.SetGoal(null);
            overlay.Caption("<b>Boss · Núcleo Mutado</b> (2,7 veces más alto que el Player): se cierra la compuerta, cambia la música y aparece su barra de vida. Ataca con abanicos de balas y una embestida con aviso.");
            yield return Until(() => boss.IsPhase2 || !boss.Health.IsAlive || StateIs(GameState.GameOver), 70f);
            if (boss.IsPhase2 && boss.Health.IsAlive)
            {
                Note("fase 2");
                overlay.Caption("<b>Fase 2</b> al 50 % de vida: cambia de color, dispara más rápido, embiste más a menudo y añade un anillo de 12 balas.");
                yield return Until(() => !boss.Health.IsAlive || StateIs(GameState.GameOver), 75f);
            }
            if (StateIs(GameState.Victory) || !boss.Health.IsAlive)
            {
                yield return Until(() => StateIs(GameState.Victory), 3f);
                Note("victoria");
                overlay.Caption("Boss derrotado: <b>VICTORIA</b> (una sola vez), con su música. Panel con Volver a jugar y Menú.");
                yield return Hold(5f);
                var won = GameController.Instance;
                yield return Click("Boton_Menú");
                yield return WaitForLevel(GameController.MenuScene, won, 8f);
                overlay.Caption("<b>Menú</b> vuelve a la pantalla de inicio y borra la partida guardada. SALIR cierra el juego.");
                yield return Hold(4.5f);
            }
            else Note(StateIs(GameState.GameOver) ? "aviso: el Player murió contra el Boss" : "aviso: el Boss no murió a tiempo");
        }

        // ------------------------------------------------------------ guion DDI (2:00)

        private IEnumerator Ddi()
        {
            yield return WaitForLevel(GameController.MenuScene, null);
            StartRecording();
            overlay.Chip("DDI · 007_DDI_UI_Shooter");
            overlay.Card("Diseño de la interfaz",
                "<size=44><b>UMBRA: Protocolo Cero</b></size>\n\nDesarrollo de Interfaces · tarea 007_DDI_UI_Shooter\n\n" +
                "Menú · estilo visual · HUD · paneles de pausa, derrota y victoria · controles táctiles\n\n" +
                "<color=#bbbbbb>Toda la UI está hecha con uGUI y TextMesh Pro sobre un Canvas que escala con la pantalla.</color>",
                new Color(0.3f, 0.85f, 1f));
            yield return Hold(6f);
            overlay.HideCard();

            yield return Show("Titulo", "<b>Jerarquía visual</b>: el título UMBRA es lo más grande (190 pt) y usa el rojo de la marca. Es lo primero que se lee.", 5f);
            yield return Show("Subtitulo", "Subtítulo en blanco y lema en gris: tres niveles de importancia con tamaño y color, no con muchas fuentes.", 4.5f);
            var play = FindRect("BotonJugar");
            overlay.Highlight(play);
            overlay.Caption("<b>Acción principal</b>: JUGAR es el botón más grande y el único rojo. Tiene estados normal, resaltado y pulsado, y suena al pulsarlo.");
            yield return HoverAndPress(play);
            yield return Hold(2.5f);
            yield return Show("BotonSalir", "<b>Acción secundaria</b>: SALIR en gris oscuro y más bajo, para que no compita con JUGAR.", 4f);
            yield return Show("Controles", "Los <b>controles</b> de PC y Android están siempre visibles en el menú: no hace falta una pantalla de ayuda.", 4.5f);
            yield return Show("Sombra", "Una franja oscura semitransparente detrás del texto: se lee bien encima del escenario 3D animado.", 4.5f);
            overlay.ClearHighlight();
            overlay.Caption(null);

            overlay.Card("Estilo visual", StyleText(), new Color(0.3f, 0.85f, 1f));
            yield return Hold(11f);
            overlay.HideCard();

            var menu = GameController.Instance;
            yield return Click("BotonJugar");
            yield return WaitForLevel(GameController.Level1Scene, menu);
            var bot = AttachBot();
            bot.SetGoal(30f, 12f);
            yield return Hold(1f);
            yield return Show("PanelJugador", "<b>HUD</b>: vida y munición arriba a la izquierda, donde se mira primero. Barra roja con número; munición en ámbar (cargador / reserva).", 6.5f);
            yield return Show("TextoNivel", "Nombre del nivel arriba en el centro, con el color del sector (cian en Nivel1, rojo en Nivel2).", 5f);

            var weapon = bot.GetComponent<PlayerWeapon>();
            bot.Fight = false;
            bot.AutoReload = false;
            bot.FireOverride = true;
            overlay.Highlight(FindRect("PanelJugador"));
            overlay.Caption("<b>Feedback</b>: al vaciar el cargador aparece el aviso «Recarga con R» en ámbar junto a la munición.");
            yield return Until(() => weapon.Magazine == 0, 4f);
            bot.FireOverride = false;
            yield return Hold(2.5f);
            bot.PressReload();
            overlay.Caption("Mientras recarga, el aviso cambia a «Recargando...». Cada acción tiene sonido y los golpes hacen parpadear al personaje.");
            yield return Hold(3.5f);
            bot.FireOverride = null;
            bot.Fight = true;
            bot.AutoReload = true;
            overlay.ClearHighlight();

            GameController.Instance.Pause();
            yield return Hold(0.5f);
            yield return Show("PanelPausa", "<b>Pausa</b>: fondo oscuro al 82 % que deja ver el juego, título grande, controles y tres botones iguales apilados.", 6f, 0f);
            yield return Click("Boton_Continuar");

            var touch = FindAnyObjectByType<TouchControls>();
            if (touch != null)
            {
                touch.SetShowOnDesktop(true);
                yield return null;
                ShowTouch(bot, true);
                yield return Show("Joystick", "<b>Android</b>: joystick en la zona del pulgar izquierdo, grande (330 px) y semitransparente para no tapar el juego.", 5f);
                yield return Show("BotonDisparar", "DISPARAR es el botón más grande, bajo el pulgar derecho. RECARGAR, al lado y más pequeño.", 5f);
                yield return Show("BotonPausa", "II (pausa) en la esquina superior, lejos de los botones de acción para no pulsarlo sin querer.", 4.5f);
                ShowTouch(bot, false);
                touch.SetShowOnDesktop(false);
            }
            overlay.ClearHighlight();

            // Paneles de final (atajos: solo para enseñar la interfaz).
            var health = bot.GetComponent<PlayerHealth>();
            yield return Until(() =>
            {
                if (health.IsAlive) health.TakeDamage(health.Current, health.transform.position + Vector3.forward);
                return StateIs(GameState.GameOver);
            }, 3f);
            yield return Hold(0.6f);
            yield return Show("PanelGameOver", "<b>Game Over</b>: título rojo, una frase y dos opciones claras. (Para ir rápido, uso un atajo de pruebas que lleva directo a la derrota.)", 5f, 0f);

            overlay.Caption(null);
            overlay.ClearHighlight();
            var level1 = GameController.Instance;
            SceneManager.LoadScene(GameController.Level2Scene);
            yield return WaitForLevel(GameController.Level2Scene, level1);
            var player = FindAnyObjectByType<PlayerHealth>();
            var trigger = FindAnyObjectByType<BossArenaTrigger>();
            var boss = FindAnyObjectByType<BossController>();
            if (player != null && trigger != null)
            {
                Vector3 p = trigger.transform.position;
                player.transform.position = new Vector3(p.x, 0f, p.z);
                player.GetComponent<Rigidbody>().position = player.transform.position;
            }
            bot = AttachBot();
            bot.TargetRange = 30f;
            bot.SetGoal(55f, 13f);
            yield return Until(() => boss == null || boss.IsActive, 3f);
            yield return Hold(1.5f);
            yield return Show("PanelBoss", "<b>Barra del Boss</b> arriba en el centro, ancha y con su nombre. Solo aparece durante el combate.", 6f);
            if (boss != null && boss.Health.IsAlive) boss.Health.TakeDamage(boss.Health.Current, boss.transform.position);
            yield return Until(() => StateIs(GameState.Victory), 6f);
            yield return Hold(0.6f);
            yield return Show("PanelVictory", "<b>Victoria</b> en verde con el mismo diseño que Game Over: paneles coherentes. (Atajo de pruebas: el combate ya se vio entero en la parte de PMDM.)", 5f, 0f);
            overlay.ClearHighlight();
            overlay.Caption(null);

            overlay.Card("Resumen · DDI", SummaryDdi(), new Color(0.3f, 0.85f, 1f));
            yield return HoldUntilRecorded(DdiFrames);
            Finish();
        }

        // ------------------------------------------------------------ guion 007 (vídeo de la interfaz)

        /// <summary>
        /// Orden de la tarea 007: 1) menú y Jugar; 2) HUD; 3) Esc abre y cierra la pausa, Continuar;
        /// 4) Game Over y Reiniciar. Al final, Menú › Salir al menú › SALIR. El paso 5 (el prefab en
        /// el editor) se graba aparte y se intercala con Tools/make_video_007.sh.
        /// </summary>
        private IEnumerator Ui007()
        {
            yield return WaitForLevel(GameController.MenuScene, null);
            StartRecording();
            overlay.Card("La interfaz de UMBRA",
                "<size=44><b>UMBRA: Protocolo Cero</b></size>\n\n007_DDI_UI_Shooter · Miguel Redondo Orillan\n\n" +
                "1 Menú y Jugar · 2 HUD · 3 Pausa con Esc · 4 Game Over y Reiniciar · 5 Prefab de botón en Unity",
                new Color(0.35f, 0.9f, 1f));
            yield return Hold(3f);
            overlay.HideCard();

            // 1) Menú de inicio y pulsar Jugar (20 s).
            Note("segmento 1");
            overlay.Chip("1 · Menú de inicio");
            yield return Show("Titulo", "<b>Menú de inicio</b>: el título UMBRA en rojo es lo más grande; debajo, el subtítulo y el lema.", 4f);
            var play = FindRect("BotonJugar");
            overlay.Highlight(play);
            overlay.Caption("<b>JUGAR</b> es el botón principal: rojo y el más grande. Los demás son la variante gris grafito del mismo prefab.");
            yield return Hover(play, 4f);
            yield return Show("BotonOpciones", "Al pasar el ratón, cada botón se aclara un 33 % (estado <b>Highlighted</b>) y al pulsarlo se oscurece (<b>Pressed</b>).", 0.5f);
            yield return Hover(FindRect("BotonOpciones"), 2.5f);
            yield return Hover(FindRect("BotonRecords"), 2.5f);
            overlay.Highlight(play);
            overlay.Caption("Pulso <b>JUGAR</b>: empieza la partida en el Nivel 1.");
            var menu = GameController.Instance;
            yield return Click("BotonJugar");
            overlay.ClearHighlight();
            yield return WaitForLevel(GameController.Level1Scene, menu);

            // 2) HUD durante la partida (20 s).
            Note("segmento 2");
            overlay.Chip("2 · HUD durante la partida");
            var bot = AttachBot();
            bot.SetGoal(30f, 12f);
            yield return Show("PanelJugador", "<b>HUD</b> arriba a la izquierda: vida (barra roja con número) y munición en ámbar, cargador / reserva.", 6f);
            yield return Show("TextoNivel", "Arriba en el centro, el nivel y el sector en cian, el color del Nivel 1.", 4.5f);
            yield return Show("BotonPausa", "Arriba a la derecha, el botón de pausa (120 × 120 px).", 4f);
            overlay.ClearHighlight();
            overlay.Caption("El HUD ocupa las esquinas: el <b>centro queda libre</b> para ver al personaje y a los enemigos.");
            yield return Hold(5.5f);

            // 3) Escape abre y cierra la pausa; Continuar y el juego sigue (20 s).
            Note("segmento 3");
            overlay.Chip("3 · Pausa con Escape");
            overlay.Caption("Pulso <b>[Esc]</b>: se abre la pausa y el juego se congela.");
            yield return PressEscape();
            yield return Hold(4f);
            overlay.Caption("<b>[Esc]</b> otra vez la cierra y el juego sigue donde estaba.");
            yield return PressEscape();
            yield return Hold(4.5f);
            overlay.Caption("Vuelvo a abrirla con <b>[Esc]</b> y ahora pulso <b>Continuar</b> con el ratón.");
            yield return PressEscape();
            yield return Hold(2.5f);
            yield return Click("Boton_Continuar");
            overlay.Caption("<b>Continuar</b>: la pausa se cierra y la partida sigue.");
            yield return Hold(5.5f);

            // 4) Game Over y Reiniciar (20 s).
            Note("segmento 4");
            overlay.Chip("4 · Game Over y Reiniciar");
            var health = bot.GetComponent<PlayerHealth>();
            bot.Fight = false;
            overlay.Highlight(FindRect("PanelJugador"));
            overlay.Caption("La vida baja (para ir rápido aplico el daño directamente). Por debajo del 25 % avisa «¡Vida baja!».");
            for (int i = 0; i < 6 && health.IsAlive; i++)
            {
                health.TakeDamage(Mathf.Min(20, health.Current), health.transform.position + Vector3.forward);
                yield return Hold(0.9f);
            }
            if (health.IsAlive) health.TakeDamage(health.Current, health.transform.position + Vector3.forward);
            yield return Until(() => StateIs(GameState.GameOver), 3f);
            overlay.ClearHighlight();
            overlay.Caption("<b>GAME OVER</b>: título rojo, una frase corta y dos opciones. Los botones esperan 1 s para no pulsarlos sin querer.");
            yield return Hold(4f);
            var level1 = GameController.Instance;
            yield return Click("Boton_Reiniciar");
            overlay.Caption("<b>Reiniciar</b> vuelve al Nivel 1 con la vida y la munición iniciales.");
            yield return WaitForLevel(GameController.Level1Scene, level1);
            yield return Show("PanelJugador", "<b>Reiniciar</b> vuelve al Nivel 1 con la vida y la munición iniciales.", 4f);
            overlay.ClearHighlight();

            // Salir (para ver los tres botones: Jugar, Reiniciar y Salir).
            Note("segmento salir");
            overlay.Chip("Salir del juego");
            overlay.Caption("<b>[Esc]</b> › <b>Menú</b> › «¿Volver al menú?» › <b>Salir al menú</b>.");
            yield return PressEscape();
            yield return Hold(1.2f);
            yield return Click("Boton_Menú");
            yield return Hold(1.3f);
            var inGame = GameController.Instance;
            yield return Click("Boton_SalirAlMenu");
            yield return WaitForLevel(GameController.MenuScene, inGame);
            var quit = FindButton("BotonSalir");
            overlay.Highlight((RectTransform)quit.transform);
            overlay.Caption("<b>SALIR</b> cierra el juego.");
            yield return overlay.MoveCursor(overlay.LocalPointOf((RectTransform)quit.transform), 16);
            var data = new PointerEventData(EventSystem.current);
            quit.OnPointerEnter(data);
            yield return Hold(0.8f);
            quit.OnPointerDown(data);
            var sound = quit.GetComponent<BotonSonido>();
            if (sound != null && sound.Clic != null) AudioManager.PlaySfx(sound.Clic);
            yield return Hold(0.4f);
            Note("fin del vídeo 007");
            Finish(); // cierra el vídeo antes de que SALIR cierre la aplicación
            quit.onClick.Invoke();
        }

        /// <summary>Pulsa Escape con el teclado del Input System (el juego lo lee igual que una tecla real).</summary>
        private IEnumerator PressEscape()
        {
            var kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        /// <summary>Cursor encima del botón (estado Highlighted) durante unos segundos.</summary>
        private IEnumerator Hover(RectTransform target, float seconds)
        {
            if (target == null) yield break;
            yield return overlay.MoveCursor(overlay.LocalPointOf(target), 14);
            var selectable = target.GetComponent<Selectable>();
            var data = new PointerEventData(EventSystem.current);
            if (selectable != null) selectable.OnPointerEnter(data);
            yield return Hold(seconds);
            if (selectable != null) selectable.OnPointerExit(data);
        }

        // ------------------------------------------------------------ utilidades del guion

        private IEnumerator Show(string objectName, string caption, float seconds, float padding = 14f)
        {
            var rt = FindRect(objectName);
            if (rt != null) overlay.Highlight(rt, padding);
            else
            {
                overlay.ClearHighlight();
                Note("aviso: no se encontró " + objectName);
            }
            overlay.Caption(caption);
            yield return Hold(seconds);
        }

        private IEnumerator HoverAndPress(RectTransform target)
        {
            if (target == null) yield break;
            yield return overlay.MoveCursor(overlay.LocalPointOf(target), 18);
            var selectable = target.GetComponent<Selectable>();
            var data = new PointerEventData(EventSystem.current);
            if (selectable != null) selectable.OnPointerEnter(data);
            yield return Hold(1.2f);
            overlay.CursorDown(true);
            if (selectable != null) selectable.OnPointerDown(data);
            var sound = target.GetComponent<BotonSonido>();
            if (sound != null && sound.Clic != null) AudioManager.PlaySfx(sound.Clic);
            yield return Hold(0.5f);
            overlay.CursorDown(false);
            if (selectable != null)
            {
                selectable.OnPointerUp(data);
                selectable.OnPointerExit(data);
            }
            overlay.HideCursor();
        }

        /// <summary>Lleva el cursor al botón, lo resalta, lo pulsa y lanza su onClick (como un clic real).</summary>
        private IEnumerator Click(string buttonName)
        {
            var button = FindButton(buttonName);
            if (button == null)
            {
                Note("aviso: no se encontró el botón " + buttonName);
                yield break;
            }
            var rt = (RectTransform)button.transform;
            yield return overlay.MoveCursor(overlay.LocalPointOf(rt), 16);
            var data = new PointerEventData(EventSystem.current);
            button.OnPointerEnter(data);
            yield return Hold(0.5f);
            overlay.CursorDown(true);
            button.OnPointerDown(data);
            yield return Hold(0.15f);
            overlay.CursorDown(false);
            button.OnPointerUp(data);
            button.onClick.Invoke();
            yield return Hold(0.2f);
            overlay.HideCursor();
        }

        private static Button FindButton(string name) =>
            FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b => b.name == name);

        private static RectTransform FindRect(string name) =>
            FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(r => r.name == name && !(r.GetComponentInParent<DemoOverlay>() != null));

        private static void ShowTouch(DemoBot bot, bool on)
        {
            if (!on)
            {
                if (bot.FireButton != null) bot.FireButton.SetPressed(false);
                if (bot.Knob != null) bot.Knob.anchoredPosition = Vector2.zero;
                bot.Knob = null;
                bot.FireButton = null;
                return;
            }
            bot.Knob = FindRect("Pomo");
            bot.FireButton = FindObjectsByType<TouchButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.Action == TouchAction.Fire);
        }

        private DemoBot AttachBot()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc == null) return null;
            var bot = pc.GetComponent<DemoBot>();
            return bot != null ? bot : pc.gameObject.AddComponent<DemoBot>();
        }

        private void Freeze(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            var bot = FindAnyObjectByType<DemoBot>();
            if (bot != null) bot.enabled = !on;
        }

        private static bool StateIs(GameState s) => GameController.Instance != null && GameController.Instance.State == s;

        private IEnumerator Hold(float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < n; i++) yield return null;
        }

        private IEnumerator Until(Func<bool> condition, float maxSeconds)
        {
            int n = Mathf.RoundToInt(maxSeconds * Fps);
            for (int i = 0; i < n && !condition(); i++) yield return null;
        }

        /// <summary>Espera a que se cargue la escena (con un GameController distinto al anterior).</summary>
        private IEnumerator WaitForLevel(string scene, GameController previous, float maxSeconds = 20f)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == scene && GameController.Instance != null && GameController.Instance != previous, maxSeconds);
            yield return null;
            overlay.AdoptFont();
        }

        private void StartRecording()
        {
            startFrame = frame;
            if (string.IsNullOrEmpty(ffmpegPath) || string.IsNullOrEmpty(outPrefix)) return;
            AudioListener.volume = 0f; // el audio del vídeo se rehace con el registro: no hace falta oírlo
            recorder = gameObject.AddComponent<DemoRecorder>();
            recorder.FrameSource = () => frame - startFrame;
            recorder.Begin(ffmpegPath, outPrefix);
        }

        private IEnumerator HoldUntilRecorded(int frames)
        {
            if (RecordedFrames > frames) Note($"aviso: el guion dura {RecordedFrames / (float)Fps:F1} s (máximo {frames / Fps} s)");
            while (recorder != null ? recorder.FramesWritten < frames : RecordedFrames < frames) yield return null;
        }

        public int FinalFrames { get; private set; }

        private void Finish()
        {
            FinalFrames = RecordedFrames;
            if (recorder != null) recorder.End();
            Note($"fin: {RecordedFrames} frames ({RecordedFrames / (float)Fps:F2} s)");
            Finished = true;
            if (!string.IsNullOrEmpty(outPrefix)) System.IO.File.WriteAllText(outPrefix + ".log.txt", log.ToString());
            if (quitAtEnd) Application.Quit();
        }

        private void Note(string message)
        {
            var ph = FindAnyObjectByType<PlayerHealth>();
            var pw = ph != null ? ph.GetComponent<PlayerWeapon>() : null;
            var bc = FindAnyObjectByType<BossController>();
            string stats = ph != null ? $" (vida {ph.Current}, munición {pw?.Magazine}/{pw?.Reserve}" + (bc != null && bc.IsActive ? $", boss {bc.Health.Current})" : ")") : "";
            string line = $"[{RecordedFrames / (float)Fps:F1}s] {message}{stats}";
            log.AppendLine(line);
            Debug.Log("[UMBRA demo] " + line);
        }

        // ------------------------------------------------------------ textos de las tarjetas

        private static string StructureText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>Assets/</b>  Scenes · Scripts · Prefabs · Materials · Audio · Fonts · Models · Textures · UI · VFX");
            sb.AppendLine("<size=29><color=#aaaaaa>Scripts: Core, Player, Combat, Enemies, Boss, Pickups, UI, Level, Demo y Editor (genera escenas y prefabs). Tests: EditMode y PlayMode.</color></size>");
            sb.AppendLine();
            sb.AppendLine("<b>Build Settings</b> (orden de las escenas)");
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                sb.AppendLine($"<size=32>   {i}   {UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i)}</size>");
            sb.AppendLine();
            sb.AppendLine("<b>Prefabs</b>");
            sb.Append("<size=30>Player · Enemy1_Tirador · Enemy2_Corredor · Boss_NucleoMutado · BalaPlayer · BalaEnemigo · BalaBoss · Pickup_Vida · Pickup_Municion</size>");
            return sb.ToString();
        }

        private static string ScriptsText() =>
            "<size=30>" +
            "<b>GameController</b>  estados Menu, Playing, Paused, GameOver y Victory; pausa y carga de escenas\n" +
            "<b>PlayerController</b>  movimiento con Rigidbody · <b>PlayerHealth</b> vida e invulnerabilidad · <b>PlayerWeapon</b> disparo, cargador y recarga\n" +
            "<b>Projectile</b> + <b>ProjectilePool</b>  balas reutilizadas, equipo Player o Enemy\n" +
            "<b>EnemyHealth</b> · <b>EnemyShooter</b> (Tirador) · <b>EnemyChaser</b> (Corredor, NavMesh) · <b>EnemySpawner</b>\n" +
            "<b>BossController</b>  máquina de estados y fases · <b>BossArenaTrigger</b>\n" +
            "<b>Pickup</b> (base) · <b>PickupHealth</b> · <b>PickupAmmo</b> · <b>LevelExit</b>\n" +
            "<b>HUD</b> · <b>TouchControls</b> · <b>AudioManager</b> (música y SFX)\n\n" +
            "<color=#aaaaaa>Capas de física: Player, Enemy, PlayerBullet, EnemyBullet, Pickup y Environment (las balas enemigas ignoran a los enemigos).</color></size>";

        private static string HierarchyText()
        {
            var sb = new StringBuilder("<size=30>");
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                sb.Append("• <b>").Append(go.name).Append("</b>");
                bool listChildren = go.GetComponent<EnemySpawner>() != null || go.name.StartsWith("Pickups");
                if (listChildren && go.transform.childCount > 0)
                {
                    var names = Enumerable.Range(0, go.transform.childCount).Select(i => go.transform.GetChild(i).name).Distinct();
                    sb.Append("  <color=#9fb3c8>").Append(string.Join(", ", names)).Append("</color>");
                }
                sb.Append('\n');
            }
            return sb.Append("</size>").ToString();
        }

        private static string StyleText() =>
            "<b>Paleta</b>  <color=#E0332B>• rojo marca / peligro</color>   <color=#3FD8F2>• cian Nivel1</color>   " +
            "<color=#FFB52E>• ámbar munición</color>   <color=#66FF80>• verde salida y victoria</color>   <color=#DDDDDD>• texto claro sobre fondos oscuros</color>\n\n" +
            "<b>Tipografía</b>  Liberation Sans (TextMesh Pro, licencia OFL). Negrita para títulos, botones y cifras; normal para frases.\n\n" +
            "<b>Escalado</b>  CanvasScaler con referencia 1920×1080 y match 0,5: la misma composición en PC y en un móvil en horizontal.\n\n" +
            "<b>Coherencia</b>  Mismos paneles, botones y colores en menú, pausa, Game Over y victoria.";

        private static string BuildsText() =>
            "<size=32>" +
            "• <b>21 pruebas automáticas</b> (Unity Test Framework, EditMode y PlayMode) comprueban la rúbrica: escenas, capas, vida, munición, pickups, respawn, Boss y estados\n" +
            "• Controles de PC: <b>WASD</b> mover, <b>ratón</b> apuntar, <b>J</b> o clic disparar, <b>R</b> recargar, <b>Esc</b> pausa\n" +
            "• <b>Build de PC</b> (Windows x64) y <b>APK Android</b> (IL2CPP, ARM64, horizontal, icono y nombre propios)\n" +
            "• El emulador de Android de este PC no ejecuta juegos ARM64 con su gráfica (Intel HD 4600), así que el APK se prueba en un móvil real</size>";

        private static string SummaryPmdm() =>
            "<size=31>" +
            "• Menu (escena 0) con nombre y JUGAR · Nivel1 y Nivel2 distintos, Nivel2 más difícil\n" +
            "• Player con Rigidbody, movimiento WASD (isométrico), cámara que lo sigue\n" +
            "• Vida en el HUD · Game Over una vez · Reiniciar\n" +
            "• Disparo con J · munición limitada · recarga con R · pickups de vida y munición con máximo\n" +
            "• Enemy1 Tirador y Enemy2 Corredor con vida · respawn aleatorio con límite\n" +
            "• Boss grande con barra, dos fases y Victory\n" +
            "• Música en cada pantalla y SFX de todas las acciones\n" +
            "• APK Android horizontal con icono, nombre y controles táctiles</size>";

        private static string SummaryDdi() =>
            "<size=32>" +
            "• Jerarquía clara: título, acción principal y acciones secundarias\n" +
            "• Paleta reducida con significado (rojo peligro, ámbar munición, verde éxito)\n" +
            "• Una sola familia tipográfica con dos pesos\n" +
            "• HUD en las esquinas: el centro queda libre para jugar\n" +
            "• Feedback visual y sonoro en cada acción\n" +
            "• Paneles coherentes y controles táctiles pensados para los pulgares\n" +
            "• Canvas escalable: PC y Android en horizontal</size>";
    }
}
