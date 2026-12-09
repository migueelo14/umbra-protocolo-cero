# ENTREGA 005_PMYDM_Shooter — UMBRA: Protocolo Cero

## A. Objetivo
Cumplir los criterios de la rúbrica 005_PMYDM_Shooter (PDF adaptado) **manteniendo la vista isométrica** que eligió el autor:
- Menú, dos niveles y Boss.
- Vida, disparo y recargas.
- Dos enemigos y respawn.
- Sonido completo.
- Builds de PC y Android.

## B. Qué ha cambiado respecto a los Hitos 1-2
**Sobraba (retirado de `Assets/`, archivado en `Legacy_Isometric/`):**
- Escenas Test_Combat y Run_Sector01.
- CharacterController, apuntado por hitscan y el InputActions de ratón.
- Overlay de depuración.
- Pool de enemigos de prueba.
- Tests antiguos.

**Faltaba (añadido):**
- Escenas Menu, Nivel1 y Nivel2, con Menu en el índice 0.
- Player con Rigidbody, J para disparar, cargador y reserva, R para recargar.
- Pickups.
- Tirador y Corredor con HP y daño por contacto.
- Spawner aleatorio con límite.
- Boss con fases.
- GameController con estados y pausa.
- HUD con TMP.
- Controles táctiles.
- AudioManager con música en cada pantalla y 28 SFX.
- Icono propio y configuración de Android.
- Carpetas pedidas en el PDF.
- GDD y registro de licencias.

## C. Archivos clave
| Ruta | Qué es |
|---|---|
| `Assets/Scenes/Menu.unity`, `Nivel1.unity`, `Nivel2.unity` | Escenas del build (Menu índice 0) |
| `Assets/Scripts/` | Scripts de juego (nombres de la rúbrica; ver GDD §7) |
| `Assets/Scripts/Editor/` | Generador de contenido y builds (menú **UMBRA**) |
| `Assets/Tests/` | Pruebas automáticas EditMode y PlayMode |
| `GDD.md` | Diseño, valores, tabla de sonido y licencias |
| `ASSET_REGISTER.csv` | Registro de cada asset (fuente, autor, licencia) |
| `Builds/Windows/UMBRA.exe` | Build de PC |
| `Builds/Android/UMBRA_ProtocoloCero.apk` | APK de 34 MB, ARM64. Verificado con aapt: `com.umbra.protocolocero`, «UMBRA Protocolo Cero», `sensorLandscape`, icono propio, minSdk 26 |

## D. Cómo probar
**En el Editor**
1. Abre `Assets/Scenes/Menu.unity` y pulsa Play.
2. Si hace falta regenerar el contenido: **UMBRA > Reconstruir todo**.

**Pruebas automáticas** (Window > General > Test Runner)
- EditMode: 8/8 en verde.
- PlayMode: 13/13 en verde.
- Cubren menú, movimiento y cámara, J/R y munición, pickups, muerte y reinicio, enemigos, spawner, cambio de nivel, Boss (fase y victoria), pausa y botones táctiles.

**Partida completa en PC:** ejecuta `Builds/Windows/UMBRA.exe`.
1. JUGAR.
2. Nivel1: mueve, apunta y dispara. Recoge pickups, deja vaciar el cargador y recarga.
3. Sal por la puerta verde **SALIDA** (este del mapa).
4. Nivel2: cruza la compuerta hacia la arena y derrota al Boss. Fíjate en el cambio de fase al 50 %.
5. Victory.
6. Otra partida: muere para ver Game Over y pulsa Reiniciar.

**Android:**
1. Instala el APK en el emulador (arrastrándolo a la ventana o con `adb install`).
2. Ábrelo desde su icono.
3. Juega en horizontal con el joystick y los botones.

## E. Checklist de aceptación (PDF §10)
- [x] Menu muestra el nombre del juego y el botón JUGAR (test `Menu_ShowsNameAndPlay…`).
- [~] Movimiento: **isométrico por decisión del autor**. El Player se mueve por el plano del suelo, su Y no cambia y no rota (test `Player_MovesOnTheFloorPlane…`). La rúbrica literal pide solo X y cámara lateral.
- [x] La cámara sigue al Player y nunca lo pierde: límites más salto si sale del margen (comprobado en el test frame a frame).
- [x] Vida visible; a 0 aparece Game Over, una sola vez.
- [x] Disparo con J en PC y botón en Android.
- [x] Munición limitada; sin munición no dispara; la recarga funciona desde la reserva.
- [x] Los pickups de vida y munición no superan los máximos y desaparecen con sonido.
- [x] Enemy1 y Enemy2 tienen vida y se pueden matar.
- [x] Enemy1 dispara; ambos dañan por contacto; las balas enemigas no dañan a enemigos.
- [x] Respawn aleatorio en varios puntos, con límite, que se para al terminar.
- [x] Nivel1 y Nivel2 son distintos (paleta fría frente a roja, salas frente a reactor) y Nivel2 es más difícil.
- [x] Boss grande (2,7 veces el Player) con barra, abanico, embestida telegrafiada y fase al 50 % (material, cadencia y ataque nuevo).
- [x] Boss derrotado → Victory; muerte → Game Over; el reinicio funciona.
- [x] Música en cada pantalla y todos los SFX del GDD (test: ningún AudioClip de los prefabs sin asignar).
- [x] APK horizontal con icono y nombre propios y controles táctiles.
- [~] **Partida completa desde el icono en Android Emulator.** Se instala y abre desde el icono, pero en el PC de clase se cuelga al iniciar los gráficos (ver F).
- [ ] **Vídeo de 6 minutos como máximo y nombres exactos.** Lo hace el autor (ver F).

## F. Limitaciones y pendientes
- **Vista isométrica frente a la rúbrica:** riesgo en el criterio 2 (10 %), asumido por el autor.
- **Android Emulator (PC de clase, 03/12):** instalado en `D:\AndroidSDK` (emulador 37.3, imagen Android 14 x86_64, AVD `UMBRA_Test`, driver AEHD).
  - **Funciona:** el APK se instala, aparece con su icono y nombre, y arranca en horizontal.
  - **Falla:** se queda colgado al iniciar los gráficos. La GPU de ese PC (Intel HD 4600) no tiene Vulkan y el emulador solo ofrece GLES 3.0.
  - **Siguiente paso:** probarlo en un PC con GPU moderna o en un móvil Android real (ARM64) desde el icono.
  - Si sigue colgándose con GLES 3.0, añadir OpenGLES3 como API gráfica y comprobar `openGLRequireES31`.
- **Solo ARM64:** Unity 6000.6 ya no admite x86-64 en Android. Las imágenes x86-64 del emulador con Android 11 o superior traducen apps ARM64. Si el emulador de clase no lo hace, usa una imagen ARM64.
- **Nombres de entrega:** renombra los archivos a `005_PMYDM_Apellido1_Apellido2_Nombre.apk` y `.mp4` con tus datos reales, sin tildes, sin ñ y sin espacios.
- **Assets:** todo está generado por código (sin licencias de terceros salvo la fuente, con licencia OFL). Se pueden sustituir por modelos de Quaternius o Kenney registrándolos en `ASSET_REGISTER.csv`.
- **Opciones de arranque solo para pruebas:** `-umbraScene Nivel2` y `-umbraBoss` (ver `DevLaunchOptions.cs`). No afectan a la partida normal.

## Archivos que se entregan
1. **Vídeo MP4 de 6:00 como máximo:** `005_PMYDM_Apellido1_Apellido2_Nombre.mp4`.
   - Es el mismo vídeo para las dos asignaturas.
   - Los 4 primeros minutos son de PMDM (005) y los 2 últimos de DDI (tarea 007_DDI_UI_Shooter).
2. **APK, o un enlace para descargarlo:** `005_PMYDM_Apellido1_Apellido2_Nombre.apk`.
   - El repo de GitHub es privado, así que un enlace a él no le sirve al profesor.
   - Sube el APK a Drive o OneDrive con un enlace público, o entrega el archivo directamente.

Para generar los dos con el nombre exacto (quita tildes, ñ y espacios y comprueba la duración del vídeo):
```powershell
powershell -ExecutionPolicy Bypass -File Tools\preparar_entrega.ps1 -Apellido1 TuApellido1 -Apellido2 TuApellido2 -Nombre TuNombre -Video "C:\ruta\grabacion.mp4"
```
El script crea la carpeta `Entrega\` con los dos archivos. Esa carpeta no se sube a git.

## Guion sugerido para el vídeo (≤ 6:00)
| Tiempo | Qué enseñar |
|---|---|
| 0:00–0:30 | Carpetas de `Assets`, Hierarchy de Nivel1 (Player, MainCamera, GameController, EnemySpawner/SpawnPoint_A…, HUD), Build Settings con Menu en el índice 0 |
| 0:30–2:30 | Build de PC: Menu, Nivel1 (mover, cámara, disparar, munición, recargar, pickups, respawn, pausa), salida, Nivel2, Boss, fase 2 y Victory |
| 2:30–3:30 | Otra partida: morir, Game Over, reiniciar; que se oigan los sonidos |
| 3:30–4:00 | Partida en Android desde el icono (horizontal, botones táctiles) y resumen |
| 4:00–6:00 | Parte de DDI (007_DDI_UI_Shooter) |
