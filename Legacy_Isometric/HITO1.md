# UMBRA: Protocolo Cero · Hito 1 (movimiento, cámara y apuntado)

Entrega en el formato de la biblia de producción (prompt maestro, «Criterio de respuesta en cada tarea»).

> **Nota (Hito 2):** `Hito1SceneBuilder` se renombró a `UmbraContentBuilder` (menú **UMBRA > Reconstruir contenido**; `-executeMethod Umbra.EditorTools.UmbraContentBuilder.BuildFromCommandLine`). Ver `HITO2.md`.

## Versión, pipeline y paquetes (confirmados)

| Elemento | Biblia | Proyecto |
|---|---|---|
| Editor | Unity 6.3 LTS (6000.3.x) | **6000.6.1f1**: desviación decidida por el usuario. Es la única versión instalada y no se ha descargado nada. |
| Pipeline | URP | URP 17.6.0 (plantilla `urp-blank`); assets en `Assets/_Project/Settings` |
| Input | Input System, sin el Input Manager antiguo | `com.unity.inputsystem` 1.20.0; `activeInputHandler: 1` (solo Input System) |
| Otros | AI Navigation, TextMeshPro (ugui), Test Framework | ai.navigation 2.0.14, ugui 2.6.0, test-framework 1.8.0 (todavía sin usar en el Hito 1, salvo los tests) |
| ProBuilder / Cinemachine | Opcionales | No instalados. Greybox hecho con primitivas y cámara con script propio (la biblia lo permite). |

> Si más adelante se fija 6.3 LTS: instala 6000.3.x, abre el proyecto (Unity avisará de la bajada de versión) y ejecuta **UMBRA > Hito 1 > Reconstruir Run_Sector01**. La escena, los materiales y el prefab se regeneran desde el código.

## A. Objetivo
Arena greybox jugable con cámara ortográfica isométrica fija y seguimiento suave, movimiento WASD relativo a la cámara (diagonal normalizada) y apuntado con ratón: rayo `Camera.ScreenPointToRay` contra el plano del suelo y giro del personaje en Y. Sin enemigos, disparo, inventario, oleadas ni menús.

## B. Plan y decisiones
- **CharacterController** para el movimiento en XZ: colisión con muros sin física rígida, sin empujes ni rebotes y con control preciso. Gravedad simple para mantenerlo pegado al suelo.
- **Apuntado contra un `Plane` matemático** a la altura de los pies (la biblia permite «plano / layer Ground»). Siempre hay intersección, aunque el cursor quede fuera de la arena. La capa `Ground` ya existe para cuando haga falta un raycast físico.
- **Cámara**: pitch 45°, yaw 45°, ortográfica de tamaño 9, `SmoothDamp` de 0,15 s y foco limitado a ±12 m en XZ. Sin rotación libre.
- **Datos**: velocidades y giro en el ScriptableObject `SO_PlayerMovement`; el código no tiene valores repetidos.
- **InputReader** es el único componente que conoce el Input System. Trabaja sobre una copia en runtime del asset de acciones (sin estado compartido entre escenas ni tests).
- **Escena reproducible**: la genera `Hito1SceneBuilder` (menú y batchmode), así que no depende de edición manual.
- **Muros**: altos al fondo (N/E) y barreras bajas delante (S/O), para que nunca tapen al jugador desde la cámara.

## C. Archivos

| Ruta | Qué es |
|---|---|
| `Assets/_Project/Scripts/Umbra.Runtime.asmdef` | Ensamblado de runtime (referencia Unity.InputSystem) |
| `Assets/_Project/Scripts/Player/InputReader.cs` | Lee `Player/Move` y `Player/Aim` |
| `Assets/_Project/Scripts/Player/PlayerMotor.cs` | Movimiento XZ relativo a la cámara con CharacterController |
| `Assets/_Project/Scripts/Player/AimController.cs` | Rayo cursor → suelo, giro en Y y marcador del cursor |
| `Assets/_Project/Scripts/Player/PlayerMovementConfig.cs` | ScriptableObject de tuning |
| `Assets/_Project/Scripts/Core/IsometricCameraRig.cs` | Cámara ortográfica isométrica con seguimiento y límites |
| `Assets/_Project/Input/UMBRA_InputActions.inputactions` | Mapa `Player`: Move (WASD, 2DVector normalizado) y Aim (`<Mouse>/position`). También son las acciones de proyecto. |
| `Assets/_Project/ScriptableObjects/Balance/SO_PlayerMovement.asset` | Valores: 6 m/s, aceleración 60, frenado 80, giro 1080°/s |
| `Assets/_Project/Prefabs/Player/PF_Player.prefab` | Jugador placeholder: cápsula clara, visor cian (+Z = frente), bloque de arma y `WeaponSocket` |
| `Assets/_Project/Scenes/Run_Sector01.unity` | Arena de 40×40 m, 4 columnas, cajas, luces rojas de emergencia, cámara y jugador. Única escena en Build Settings. |
| `Assets/_Project/Materials/*.mat`, `Art/Environment/T_GreyboxGrid.png` | Materiales URP Lit placeholder y textura de rejilla procedural |
| `Assets/_Project/Editor/Hito1SceneBuilder.cs` | Genera la escena, el prefab, los materiales, las capas (6 Ground, 7 Player, 8 Environment) y los Player Settings |
| `Assets/_Project/Editor/UmbraBuild.cs` | Build de Windows x64 → `Builds/Windows/UMBRA.exe` |
| `Assets/_Project/Tests/PlayMode/Hito1MovementAimTests.cs` | 5 tests de aceptación con teclado y ratón virtuales |
| `Tools/unity_batch.sh` | Batchmode con watchdog (mata Unity tras 300 s sin cambios en el log y reintenta) |
| `Tools/build_smoke.ps1` | Prueba de humo de la build: abre el juego en ventana, envía entrada y hace capturas solo de su ventana |
| `ASSET_REGISTER.csv` | Registro de assets de la biblia (solo un placeholder propio) |
| `.gitignore` | Plantilla Unity: ignora Library, Temp, Obj, Builds, Logs, UserSettings y Tools/out |

## D. Configuración relevante (ya aplicada por el builder)
- `Player`: `CharacterController` (altura 1,8, radio 0,4, centro y = 0,9), `InputReader` (asset `UMBRA_InputActions`), `PlayerMotor` y `AimController`. En la escena, `cameraTransform`, `aimCamera` y `aimCursor` están asignados.
- `Main Camera` (tag MainCamera): ortográfica, fondo sólido casi negro, `IsometricCameraRig` con target = Player.
- Player Settings: producto «UMBRA Protocolo Cero», 1920×1080 en ventana sin bordes a pantalla completa, ventana redimensionable.
- Se eliminó el contenido de ejemplo de la plantilla (Readme, TutorialInfo, SampleScene, InputSystem_Actions).

## E. Cómo probar
**En el Editor**
1. Unity Hub > Add > `D:\umbra` (Editor 6000.6.1f1).
2. Abre `Assets/_Project/Scenes/Run_Sector01.unity` y pulsa Play.
3. W aleja al jugador de la cámara (arriba en pantalla), S lo acerca, A/D van a izquierda/derecha de la pantalla, y la diagonal va a la misma velocidad.
4. Al mover el ratón, el disco ámbar marca el punto del suelo y el jugador (visor cian) gira para mirarlo.
5. Choca con muros, columnas y cajas: no los atraviesa ni se cae. La cámara lo sigue con suavidad y no rota.
6. Tests: Window > General > Test Runner > PlayMode > Run All (5/5 en verde).

**Línea de comandos (Git Bash)**
```bash
cd /d/umbra
bash Tools/unity_batch.sh Tools/out/scene.log 3 -- -projectPath D:/umbra -executeMethod Umbra.EditorTools.Hito1SceneBuilder.BuildFromCommandLine
bash Tools/unity_batch.sh Tools/out/tests.log 2 -- -projectPath D:/umbra -runTests -testPlatform PlayMode -assemblyNames Umbra.Tests.PlayMode -testResults D:/umbra/Tools/out/playmode_results.xml
bash Tools/unity_batch.sh Tools/out/build.log 2 -- -projectPath D:/umbra -buildTarget Win64 -executeMethod Umbra.EditorTools.UmbraBuild.BuildFromCommandLine
```
Después, ejecuta `Builds\Windows\UMBRA.exe` (en ventana: `UMBRA.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720`).

**Resultados del 03/12/2026**
- Compilación: 0 errores y 0 avisos de C#.
- PlayMode: 5/5 (cámara ortográfica a 40-50° y fija; W/D relativos a la cámara; diagonal normalizada; giro hacia el punto del ratón en 4 direcciones con error < 3°; muros que bloquean).
- Build de Windows x64: generada (101 MB) y arranca sin errores en `Player.log`. La prueba de humo confirmó el render de la arena, que W y D mueven en la dirección correcta y que el marcador y el giro siguen al cursor. Algunas capturas salieron con movimiento que no se envió, probablemente porque el PC estaba en uso durante la prueba. Falta tu prueba manual de 5 minutos (criterio de salida de la fase 1).

## F. Limitaciones conocidas
- Editor 6000.6.1f1 en lugar de 6.3 LTS (ver arriba).
- Las columnas altas pueden tapar al jugador un instante cuando pasa justo detrás (lado NE de cada columna). No hay transparencia ni recorte de oclusión.
- El apuntado usa un plano a la altura de los pies: al apuntar a la cara de una caja, el punto cae en el suelo detrás de ella. Es lo esperado en el Hito 1.
- No hay sacudida de cámara, esquiva, pausa ni opciones de accesibilidad (fases siguientes).
- Un worker de importación por GPU (D3D12) se cayó una vez durante la build en batchmode. Unity lo relanzó y la build terminó correctamente: es del entorno, no del proyecto.
- Git inicializado sin ningún commit: hazlo tú cuando valides.

## Siguiente tarea sugerida (solo tras validar el Hito 1)
**Hito 2 · Combate básico**: `WeaponDefinition` (ScriptableObject) para la pistola semiautomática, disparo hitscan desde `WeaponSocket` hacia el `AimPoint` con capas de colisión, `Health` en un objetivo de prueba, muzzle flash e impacto placeholder con pooling, y un infectado básico (sin oleadas todavía) en `Test_Combat`.
