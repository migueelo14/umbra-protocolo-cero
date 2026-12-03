# UMBRA: PROTOCOLO CERO — GDD (entrega 005_PMYDM_Shooter)

Shooter de horror industrial en **vista isométrica** (Unity 6000.6.1f1, URP, C#, PC + Android).
Un operador atraviesa dos sectores contaminados, elimina enemigos, recoge suministros y destruye al **Núcleo Mutado**, un Boss que cambia de fase al perder la mitad de su vida.

> **Decisión de diseño del autor:** el PDF adaptado pide shooter lateral 2.5D (Player solo en X). Por decisión expresa del autor se mantiene la cámara **isométrica tipo survival** con movimiento libre en el suelo, y se cumplen todos los demás requisitos de la rúbrica. Riesgo asumido: el criterio 2 («Player solo en X, cámara lateral») puede puntuar menos.

## 1. Flujo y escenas

`Menu → Nivel1 → puerta de salida → Nivel2 → arena → Boss → Victory`.
Si la vida del Player llega a 0 en cualquier nivel: **Game Over → Reiniciar** (vuelve a Nivel1 con todo restablecido).

| Escena (Build Settings) | Índice | Contenido |
|---|---|---|
| `Assets/Scenes/Menu.unity` | 0 | Nombre del juego, JUGAR, SALIR, controles, música de menú |
| `Assets/Scenes/Nivel1.unity` | 1 | Sector de Contención: paleta fría (azul/cian), 3 salas con tabiques, cajas, tanques, carteles de cuarentena, spawns, pickups y puerta de SALIDA |
| `Assets/Scenes/Nivel2.unity` | 2 | Laboratorio del Núcleo: paleta roja, reactor central que late, máquinas, tuberías; más difícil; compuerta y arena del Boss |

Victory, Game Over y Pausa son **paneles** dentro de cada nivel (lo permite el PDF).

Hierarchy de cada nivel: `Player`, `MainCamera`, `GameController`, `AudioManager`, `EnemySpawner` (con `SpawnPoint_A`, `SpawnPoint_B`…), `Boss` (Nivel2), `HUD`, `Environment`, `Pickups`, `EventSystem`.

## 2. Controles

| Acción | PC | Android |
|---|---|---|
| Mover | WASD o flechas (relativo a pantalla) | Joystick virtual (abajo izquierda) |
| Apuntar | Ratón (marcador naranja en el suelo) | Hacia donde se mueve + apuntado asistido al enemigo más cercano delante |
| Disparar | **J** o clic izquierdo (mantener = cadencia) | Botón **DISPARAR** (mantener permitido) |
| Recargar | **R** | Botón **RECARGAR** |
| Pausa | **Esc** | Botón **II** (arriba derecha) |

Dirección inicial del Player: +X (hacia el avance del nivel).

## 3. Mecánicas y valores

**Player** (`PlayerController`, `PlayerHealth`, `PlayerWeapon`)
- Rigidbody con **Freeze Position Y + Freeze Rotation**: se mueve solo por el plano del suelo, no cae ni vuelca; las paredes lo frenan.
- VidaMax 100. Tras un golpe, 0,6 s invulnerable y un pequeño empujón. Al llegar a 0 llama a `GameController.GameOver()` **una sola vez**.
- Pistola: daño 10, cadencia 0,2 s, cargador 12, reserva inicial 36, **MunicionMax (reserva) 60**, recarga 1,1 s.
- **Regla de recarga:** R rellena el cargador **desde la reserva**. Sin balas en el cargador no dispara (suena «clic»). No hay recarga automática.
- **Entre niveles se conservan vida y munición** (`PlayerSession`). Reiniciar o ir al menú lo borra todo.

**Pickups** (`PickupHealth`, `PickupAmmo`; collider IsTrigger)
- Vida +25 sin pasar de VidaMax. Munición +18 a la reserva sin pasar de MunicionMax.
- Desaparecen al recogerlos y suenan. Si ya estás al máximo no se recogen (se quedan).
- Los enemigos sueltan a veces un pickup (Tirador 40 %, Corredor 30 %; 1/3 vida, 2/3 munición).
- En la arena del Boss hay 2 cajas de munición que reaparecen a los 10 s (nunca te quedas sin balas).

**Enemigos** (`EnemyHealth` común + IA propia; NavMesh)
| | Enemy1 · Tirador (`EnemyShooter`) | Enemy2 · Corredor (`EnemyChaser`) |
|---|---|---|
| HP Nivel1 / Nivel2 | 30 / 45 | 20 / 30 |
| Comportamiento | Mantiene ~7 m (se acerca o se aleja), siempre mira al Player | Persigue al Player por el NavMesh (3,6 m/s; ×1,15 en Nivel2) |
| Ataque | Bala verde (10 de daño, 10 m/s) cada 2 s (1,43 s en Nivel2), con aviso amarillo de 0,4 s | Contacto |
| Daño por contacto | 8 | 12 |

- Ambos reciben daño de **BalaPlayer**. Las balas enemigas **no dañan a enemigos** (capas EnemyBullet/Enemy ignoradas + comprobación de bando en `Projectile`).
- Balas recicladas con `ProjectilePool` (se desactivan al chocar o a los 1,6–4 s).

**Respawn** (`EnemySpawner`)
- Cada intervalo elige un **SpawnPoint aleatorio** (a 7–22 m del Player) y un **prefab aleatorio**; respeta **MaxEnemiesAlive**.
- Se detiene en Game Over, Victory y al entrar en la arena del Boss.
- Nivel1: máx. 3 vivos, cada 3,5 s, 2/3 Corredores. Nivel2: máx. 5, cada 2,4 s, 2/3 Tiradores, HP ×1,5, cadencia ×1,4, velocidad ×1,15.

**Boss · Núcleo Mutado** (`BossController` + `EnemyHealth`)
- 4,8 m de alto (2,7 veces el Player). BossHP 400 con barra grande en el HUD (solo cuando aparece).
- Despierta al cruzar la entrada de la arena: se cierra la compuerta, se paran los spawns, cambia la música y la cámara se limita a la arena.
- **Fase 1 (>50 %)**: abanico de 5 balas cada 2,6 s; embestida telegrafiada (brilla naranja 1 s y suena una sirena) cada 7 s; tras embestir, 1,2 s quieto (ventana para disparar).
- **Fase 2 (≤50 %)**: cambia a material rojo incandescente, partículas y rugido; abanico de 7 balas cada 1,5 s; embestida cada 4,5 s; **ataque nuevo**: anillo de 12 balas cada 5 s.
- Daño: balas 12, contacto 15, embestida 25.
- Muerte: SFX, para el spawner, se hunde y aparece **Victory**.

**GameController**: estados Menu, Playing, Paused, GameOver y Victory. Fuera de Playing se bloquean daño, disparo, IA y respawn. Esc o el botón táctil pausan (Time.timeScale = 0).

**Cámara** (`CameraFollow`): ortográfica isométrica (40° de inclinación, 45° de giro), seguimiento suave en LateUpdate, límites por nivel y por arena, y salto inmediato si el Player se acercara al borde de la pantalla: nunca lo pierde. Las paredes cercanas a la cámara son bajas para no tapar al Player.

## 4. HUD

- Arriba a la izquierda: barra de vida + «actual / máximo»; munición «cargador / reserva»; avisos RECARGANDO, RECARGA (R) y SIN MUNICIÓN.
- Arriba en el centro: etiqueta del nivel (NIVEL 1 · SECTOR DE CONTENCIÓN / NIVEL 2 · LABORATORIO DEL NÚCLEO) y la barra grande del Boss («NÚCLEO MUTADO», que pasa a «· FASE 2»).
- Android: joystick abajo a la izquierda, DISPARAR y RECARGAR abajo a la derecha, pausa arriba a la derecha. Ninguno tapa el HUD ni el centro de la pantalla, donde está el Player.

## 5. Sonido (tabla completa)

Música en todas las pantallas y un SFX por cada acción. Todo el audio está **generado por código** (`ProceduralSfx.cs`, `ProceduralMusic.cs`): sin licencias de terceros. Está registrado en `ASSET_REGISTER.csv`.

| Pantalla / acción | Clip | Quién lo reproduce |
|---|---|---|
| Menú: música | `music_menu` | AudioManager (Menu) |
| Menú: JUGAR | `sfx_ui_start` | UIButtonSound |
| Botones (Salir, Continuar, Menú) | `sfx_ui_click` | UIButtonSound |
| Nivel1: música | `music_level1` | AudioManager |
| Nivel2: música | `music_level2` | AudioManager |
| Disparo Player | `sfx_pistol_shot` | PlayerWeapon |
| Disparo sin munición | `sfx_dry_fire` | PlayerWeapon |
| Recarga (inicio / fin) | `sfx_reload_start` / `sfx_reload_end` | PlayerWeapon |
| Impacto de bala en pared | `sfx_impact_environment` | Projectile |
| Daño a enemigo | `sfx_impact_flesh` | EnemyHealth |
| Muerte de enemigo | `sfx_infected_death` | EnemyHealth |
| Aviso de disparo del Tirador | `sfx_infected_windup` | EnemyShooter |
| Disparo enemigo | `sfx_enemy_shot` | EnemyShooter |
| Aparición de enemigo | `sfx_infected_attack` | EnemySpawner |
| Player recibe daño / muere | `sfx_player_hurt` / `sfx_player_death` | PlayerHealth |
| Pickup de vida / munición | `sfx_pickup_health` / `sfx_pickup_ammo` | PickupHealth / PickupAmmo |
| Pausa / reanudar | `sfx_ui_pause` / `sfx_ui_resume` | GameController |
| Puerta de salida | `sfx_door_exit` | LevelExit |
| Compuerta de la arena | `sfx_gate_slam` | BossArenaTrigger |
| Boss: música / capa | `music_boss` | AudioManager.PlayBossMusic |
| Boss: aparición | `sfx_boss_roar` | BossController |
| Boss: ataque abanico / anillo | `sfx_boss_fan` / `sfx_boss_ring` | BossController |
| Boss: aviso y embestida | `sfx_boss_charge_warn` / `sfx_boss_charge` | BossController |
| Boss: impacto | `sfx_boss_hurt` | EnemyHealth del Boss |
| Boss: cambio de fase | `sfx_boss_phase` | BossController |
| Boss: muerte | `sfx_boss_death` | EnemyHealth del Boss |
| Victory: música | `music_victory` | AudioManager.PlayVictory |
| Game Over: música | `music_gameover` | AudioManager.PlayGameOver |
| Reiniciar / Volver a jugar | `sfx_ui_start` | UIButtonSound |

## 6. Assets y licencias

| Tipo | Origen | Licencia |
|---|---|---|
| Modelos (Player, enemigos, Boss, props) | Primitivas de Unity combinadas por código + malla propia `Mesh_NucleoOctaedro` | Propio |
| Texturas, icono y sprites de UI | Generados por código (`UmbraAssets.cs`) | Propio |
| SFX (28) y música (6) | Sintetizados por código | Propio |
| Fuente | Liberation Sans (TextMesh Pro Essential Resources) | SIL OFL 1.1 |

Detalle por archivo (ruta, autor, licencia y fecha): `ASSET_REGISTER.csv`. No se usan logos, personajes ni música de franquicias.

## 7. Arquitectura (scripts en `Assets/Scripts`)

| Script | Responsabilidad |
|---|---|
| PlayerController | Movimiento en el suelo, dirección, apuntado (ratón / asistido), teclado + joystick |
| PlayerHealth | Vida, daño, invulnerabilidad breve, muerte → GameOver una vez |
| PlayerWeapon | J / clic / botón, cargador + reserva, recarga, disparo |
| Projectile + ProjectilePool | Velocidad, colisión, daño por bando, reciclaje |
| ContactDamage | Daño por contacto (enemigos y Boss) |
| EnemyHealth | HP compartida, muerte, drops |
| EnemyShooter | Enemy1: distancia, apuntar y disparar con aviso |
| EnemyChaser | Enemy2: perseguir por NavMesh |
| EnemySpawner | Spawn aleatorio (puntos + prefabs), límite de vivos, dificultad |
| PickupHealth / PickupAmmo (+ Pickup) | Suma limitada, desaparecer, SFX |
| BossController + BossArenaTrigger | Ataques, embestida, fase al 50 %, arena, victoria |
| GameController | Estados, pausa, paneles, escenas, reinicio |
| CameraFollow | Cámara isométrica, seguimiento y límites |
| AudioManager | Música por pantalla y SFX |
| HUD, TouchButton, TouchJoystick, TouchControls, MobileInput | Interfaz y controles táctiles |
| LevelExit, LightPulse, HitFlash, PlayerSession, DevLaunchOptions | Utilidades pequeñas |

Todo el contenido se regenera con **UMBRA > Reconstruir todo** (`Assets/Scripts/Editor`).

## 8. Optimización Android

Pocos materiales (instancing activado), colliders primitivos, balas recicladas, máximo de 5 enemigos vivos, luces puntuales sin sombras (solo la direccional las proyecta), música Vorbis comprimida y texturas pequeñas.
