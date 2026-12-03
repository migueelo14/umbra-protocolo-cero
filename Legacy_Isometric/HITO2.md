# UMBRA: Protocolo Cero · Hito 2 (combate básico)

Fase 2 del roadmap de la biblia: **pistola, salud, enemigo básico, impacto y muerte**. Criterio de salida: *el disparo se siente bien y no hay errores críticos*. Formato de entrega del prompt maestro (A-F).

## A. Objetivo
Probar el núcleo del combate con una sola pistola y un solo tipo de infectado:
- Disparo hitscan semiautomático con cadencia, cargador, recarga y *feel* (fogonazo, trazadora, impactos diferenciados, sonido y sacudida).
- Salud reutilizable para el jugador y los enemigos.
- Infectado que persigue con NavMesh, telegrafía el golpe y muere.
- Muerte del jugador.

Sin oleadas, economía, mejoras, HUD de producto, esquiva ni menús.

## B. Plan y decisiones
- **Datos aparte de la lógica** (regla de la biblia): `WeaponDefinition` (pistola) y `EnemyDefinition` (infectado) son ScriptableObjects. La lógica del arma es un C# puro (`WeaponRuntime`), testeable sin escena.
- **Pistola hitscan**: rayo horizontal a la altura del pecho, hacia el punto del cursor. Sale del centro del jugador para no empezar dentro de un enemigo pegado; la trazadora sale del `WeaponSocket`. Capas: Ground, Environment y Enemy (nunca Player).
- **Buffer de entrada**: un clic hecho hasta 0,12 s antes de que acabe la cadencia sale en cuanto el arma está lista; si es anterior, se ignora (spamear no da ráfaga).
- **Gatillo sin balas**: clic en vacío y recarga automática. **R** recarga manualmente. Reserva infinita en la pistola: la munición limitada llega con la economía (Hito 3).
- **Infectado**: máquina de estados Perseguir → Atacar (telegrafiado 0,5 s → golpe → recuperación 0,6 s) → Muerto, más un aturdimiento breve al recibir disparos mientras persigue.
  - Un ataque ya telegrafiado no se interrumpe (compromiso), pero el retroceso puede sacarlo de rango.
  - Si te apartas durante el aviso, el golpe falla.
- **NavMesh** (`NavMeshSurface`, horneado en el builder) solo en `Test_Combat`.
  - Destino recalculado cada 0,3 s o si el jugador se aleja más de 0,75 m (la biblia pide 0,2-0,4 s, no cada frame).
  - Avoidance desactivado hasta perfilar (regla 6).
- **Pooling** (`UnityEngine.Pool.ObjectPool`) para enemigos, fogonazos, trazadoras e impactos (regla 7).
- **Eventos de hechos**, sin singletons:
  - `Health.Damaged/Died`, `EnemyBrain.Died` (OnEnemyDied), `EnemyPool.EnemyDied`.
  - `WeaponController.Fired/DryFired/ReloadStarted/ReloadFinished`.
  - La presentación (`WeaponFeedback`, `HitReactionFeedback`) solo escucha. El retroceso viaja en `DamageInfo`, así que el enemigo no depende del arma.
- **Sacudida de cámara** con multiplicador global `ShakeScale` (0 = desactivada), como pide la biblia por accesibilidad.
- **SFX placeholder sintetizados por código** (`ProceduralSfx`): sin licencias ambiguas y registrados en `ASSET_REGISTER.csv`.
- **Overlay de desarrollo con IMGUI** (vida, munición, bajas, FPS y «Enter para reiniciar»). Es temporal y solo de `Test_Combat`: el HUD con TextMeshPro corresponde al Hito 3.
- La build arranca en **Test_Combat**. `Run_Sector01` sigue sin enemigos (llegarán con el WaveDirector), pero ya se puede disparar.

## C. Archivos

**Nuevos (runtime, `Assets/_Project/Scripts/`)**

| Ruta | Qué es |
|---|---|
| `Combat/DamageInfo.cs` | `DamageInfo` (cantidad, punto, normal, dirección XZ, origen, retroceso) e `IDamageable` |
| `Combat/Health.cs` | Salud reutilizable con eventos `Damaged` / `Died` y `ResetHealth` para pooling |
| `Combat/RendererTint.cs` | Destello de daño y tinte de telegrafiado por MaterialPropertyBlock |
| `Combat/HitReactionFeedback.cs` | Destello, sonido y sacudida al recibir daño |
| `Combat/Weapons/WeaponDefinition.cs` | ScriptableObject del arma |
| `Combat/Weapons/WeaponRuntime.cs` | Cadencia, cargador y recarga (C# puro) |
| `Combat/Weapons/WeaponController.cs` | Intención de disparo, buffer y hitscan; emite `ShotResult` |
| `Combat/Weapons/WeaponFeedback.cs` | Fogonazo, trazadora, impactos (entorno ≠ carne), SFX, sacudida y cursor que se encoge durante la recarga |
| `Enemies/EnemyDefinition.cs` | ScriptableObject del enemigo |
| `Enemies/EnemyBrain.cs` | Estados, NavMeshAgent, aturdimiento, retroceso y muerte |
| `Enemies/EnemyMeleeAttack.cs` | Telegrafiado (tinte rojo y se hincha), golpe con margen y recuperación |
| `Enemies/EnemyPool.cs` | Pool de enemigos con spawn sobre el NavMesh |
| `Core/Pooling/EffectPool.cs`, `PooledEffect.cs`, `TracerEffect.cs` | Pool de VFX y efectos que se devuelven solos |
| `Player/PlayerDeathHandler.cs` | Desactiva el control y tumba el placeholder al morir |
| `Core/Dev/EnemyTestSpawner.cs` | **Solo Test_Combat**: mantiene 5 infectados vivos (no es el WaveDirector) |
| `Core/Dev/CombatDebugOverlay.cs` | **Solo Test_Combat**: texto de depuración y reinicio |

**Nuevos (editor y tests)**
- `Editor/UmbraContentBuilder.cs`: sustituye a `Hito1SceneBuilder`. Genera los datos (sin pisar el tuning existente), los SFX, los materiales, los VFX, los prefabs, las dos escenas y el NavMesh.
- `Editor/ProceduralSfx.cs`: 10 WAV placeholder.
- `Tests/EditMode/` (asmdef y `WeaponRuntimeTests.cs`): 4 tests.
- `Tests/PlayMode/Hito2CombatTests.cs`: 7 tests.
- `Tools/build_watch.ps1`: prueba de humo pasiva de la build (solo capturas, sin enviar entrada).

**Modificados**
- `Input/UMBRA_InputActions.inputactions`: acciones `Fire` (clic izquierdo) y `Reload` (R).
- `Player/InputReader.cs`: eventos `FirePressed` y `ReloadPressed`, y la propiedad `FireHeld`.
- `Core/IsometricCameraRig.cs`: sacudida por trauma (`AddShake`, `ShakeScale`).
- `Editor/Umbra.Editor.asmdef`: añade la referencia a `Unity.AI.Navigation`.
- `ASSET_REGISTER.csv`: filas PH-0002 a PH-0011 (SFX propios).

**Assets generados**
- `ScriptableObjects/Weapons/WD_Pistol.asset`: 25 de daño, 300 rpm, 12 balas, recarga de 1,1 s, alcance de 40 m, dispersión de 0,6°, retroceso de 0,35 m.
- `ScriptableObjects/Enemies/ED_Infected.asset`: 75 de vida (3 balas), 2,2 m/s, rango de 1,4 m, 15 de daño, telegrafiado de 0,5 s.
- `Prefabs/Player/PF_Player.prefab`: 100 de vida y arma.
- `Prefabs/Enemies/PF_Infected.prefab`: silueta encorvada verde frente al jugador claro y erguido.
- `VFX/VFX_MuzzleFlash`, `VFX_Tracer`, `VFX_ImpactEnvironment` (chispas ámbar) y `VFX_ImpactFlesh` (salpicadura oscura).
- `Scenes/Test_Combat.unity` y `Test_Combat_NavMesh.asset`.
- `Audio/SFX/Placeholder/*.wav`.

## D. Configuración relevante (ya aplicada por el builder)
- Capas: 6 Ground, 7 Player, 8 Environment, **9 Enemy** (nueva).
- Infectado: `CapsuleCollider` y `Rigidbody` cinemático (para que el hitscan lo detecte), `NavMeshAgent` (radio 0,42 m, sin avoidance), `Health`, `RendererTint`, `EnemyMeleeAttack`, `EnemyBrain`, `HitReactionFeedback` y `AudioSource`.
- `Test_Combat`:
  - `Environment` lleva un `NavMeshSurface` (hijos, colliders físicos, capas Ground y Environment).
  - Objetos `Pools` (4 pools de VFX) y `Pool_Infected`.
  - `SpawnPoints` en las 4 esquinas, a más de 9 m del jugador y bajo las luces rojas.
  - `Dev_CombatTest` con el spawner y el overlay.
- Build Settings: `Test_Combat` (0) y `Run_Sector01` (1).

## E. Cómo probar
**Editor**: abre `Assets/_Project/Scenes/Test_Combat.unity` y pulsa Play. Si hace falta regenerar, usa **UMBRA > Reconstruir contenido**.
1. **Clic izquierdo**: un disparo por clic con fogonazo, trazadora, sonido y una leve sacudida. Si lo mantienes pulsado, no dispara en ráfaga.
2. **Disparar a un muro o a una caja**: chispas ámbar y un «tic» metálico.
3. **Disparar a un infectado**: salpicadura oscura y destello blanco; da un pequeño paso atrás y se para un instante. Muere con 3 balas: cae, se hunde y vuelve al pool. El overlay cuenta la baja.
4. **Gastar las 12 balas y volver a disparar**: clic en vacío y recarga automática; el disco del cursor se encoge y vuelve a crecer. **R** recarga en cualquier momento.
5. **Dejar que un infectado se acerque**: se pone rojo, se hincha y gruñe (0,5 s). Si te apartas, falla; si no, te quita 15 de vida con un destello rojo y una sacudida.
6. **Morir**: el jugador cae, se pierde el control, los infectados se paran y aparece «HAS MUERTO · Enter para reiniciar». Enter recarga la escena.
7. Test Runner: EditMode 4/4 y PlayMode 12/12 (incluye los 5 del Hito 1).

**Línea de comandos (Git Bash)**
```bash
cd /d/umbra
bash Tools/unity_batch.sh Tools/out/content.log 3 -- -projectPath D:/umbra -executeMethod Umbra.EditorTools.UmbraContentBuilder.BuildFromCommandLine
bash Tools/unity_batch.sh Tools/out/edit.log 2 -- -projectPath D:/umbra -runTests -testPlatform EditMode -assemblyNames Umbra.Tests.EditMode -testResults D:/umbra/Tools/out/results_EditMode.xml
bash Tools/unity_batch.sh Tools/out/play.log 2 -- -projectPath D:/umbra -runTests -testPlatform PlayMode -assemblyNames Umbra.Tests.PlayMode -testResults D:/umbra/Tools/out/results_PlayMode.xml
bash Tools/unity_batch.sh Tools/out/build.log 2 -- -projectPath D:/umbra -buildTarget Win64 -executeMethod Umbra.EditorTools.UmbraBuild.BuildFromCommandLine
```

**Resultados del 03/12/2026**
- Compilación: 0 errores y 0 avisos de C#.
- EditMode 4/4: cadencia, cargador vacío y recarga, recarga ignorada si está lleno o ya en curso, y `DamageInfo`.
- PlayMode 12/12:
  - Hito 1: 5.
  - Hito 2: semiautomática, buffer, vacío + recarga automática + R, matar infectado y vuelta al pool, persecución + telegrafiado + golpe, esquivar el aviso evita el daño, y muerte del jugador.
- Build de Windows x64: correcta (0 errores; los 2 avisos de build son del motor o la plantilla y ya estaban en el Hito 1).
- Prueba pasiva de la build: los infectados aparecen, persiguen y matan al jugador; aparece el aviso de muerte; Player.log limpio; unos 57 FPS en ventana de 1280×720 con 5 enemigos.

## F. Limitaciones conocidas
- **Falta tu prueba de sensaciones** (5 minutos): los números de `WD_Pistol` y `ED_Infected` son un primer balance y se ajustan en el Inspector sin tocar código.
- Sin avoidance, los infectados se solapan al rodearte (se ve en la build). La biblia pide separación sencilla solo si las pruebas la exigen; se decidirá al subir a 20 enemigos.
- No hay HUD de producto (el overlay IMGUI es solo de desarrollo), ni AudioMixer ni opción de sacudida en un menú (`ShakeScale` existe, pero aún no hay menú).
- Placeholders: sonidos sintéticos, partículas cuadradas opacas y animación de muerte por rotación del modelo.
- Las cajas y columnas tienen un trozo de NavMesh aislado encima (inalcanzable, sin efecto en el juego).
- El overlay lee `Keyboard.current` para el Enter de reinicio (herramienta de desarrollo; el reinicio real será de RunFlow).
- Git sigue sin ningún commit.

## Siguiente tarea sugerida (solo tras validar el Hito 2)
**Hito 3 · Oleadas y economía**:
- `WaveDefinition` y `WaveDirector`/`SpawnDirector` en `Run_Sector01` (NavMesh y spawns anunciados).
- Descansos entre oleadas.
- `Wallet` con créditos por baja (infectado = 5).
- HUD con TextMeshPro (vida, munición, oleada y créditos).
- Criterio de salida: 5 oleadas jugables con curva de presión.
