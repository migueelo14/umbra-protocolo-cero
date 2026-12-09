"""Genera el GDD final de UMBRA: Protocolo Cero (HTML con páginas A4) y lo exporta a PDF con Edge headless.

Uso: python Tools/gdd/make_gdd.py            -> Builds/GDD/GDD_UMBRA.html + .pdf
     python Tools/gdd/make_gdd.py --no-pdf   -> solo HTML

Usa las capturas reales (Builds/Capturas), los wireframes (Builds/Figma) y las notas de los
wireframes (Tools/wireframes/make_wireframes.py). Comprueba que ninguna página se desborda.
"""
import html
import os
import shutil
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Builds' / 'GDD'
IMG = OUT / 'img'
CAPS = ROOT / 'Builds' / 'Capturas'
FIG = ROOT / 'Builds' / 'Figma'
sys.path.insert(0, str(ROOT / 'Tools' / 'wireframes'))
import make_wireframes as wf  # noqa: E402

FIGMA_URL = 'https://www.figma.com/design/eO68vXfZkSW1Sefg4bKvDq/006_Redondo_Orillan_Shooter'
VERSION = '1.3'
FECHA = '09/12/2026'
AUTOR = 'Miguel Redondo Orillan'

# Paleta del juego (apartado 4.3)
NEGRO, GRAFITO, ROJO, CIAN, AMBAR, HUESO = '#0A080A', '#1F242B', '#F23326', '#59E6FF', '#FFBF33', '#F0F0F0'
SUAVE = '#C7CCD1'      # texto secundario del juego (TextSoft)
BOTON = '#8C140F'      # rojo oscuro del botón principal (Rojo al 55 %)
BARRA = '#D91F1A'      # relleno de la barra de vida


def e(s):
    return html.escape(str(s), quote=True)


# ------------------------------------------------------------------ imágenes

def prep(src, name, width=1600, crop=None, fmt='jpg'):
    """Copia una imagen a Builds/GDD/img (JPEG para capturas, PNG para wireframes)."""
    src = Path(src)
    if not src.exists():
        print('FALTA', src)
        return f'img/{name}.{fmt}'
    im = Image.open(src).convert('RGB')
    if crop:
        im = im.crop(crop)
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
    dst = IMG / f'{name}.{fmt}'
    if fmt == 'jpg':
        im.save(dst, quality=88, optimize=True)
    else:
        im.save(dst, optimize=True)
    return f'img/{name}.{fmt}'


def cap(name, **kw):
    tag = '_' + '_'.join(map(str, kw['crop'])) if kw.get('crop') else ''
    return prep(CAPS / f'{name}.png', 'cap_' + name + tag, **kw)


# ------------------------------------------------------------------ contraste (WCAG 2.x)

def lum(hexc):
    h = hexc.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    c = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


def ratio(a, b):
    la, lb = sorted((lum(a), lum(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


# ------------------------------------------------------------------ piezas de maquetación

pages = []


def page(body, cls=''):
    pages.append((body, cls))


def band(num, title, when):
    return (f'<div class="band"><span class="num">{num}</span><span class="bt">{e(title)}</span>'
            f'<span class="when">{e(when)}</span></div>')


def h2(t):
    return f'<h2>{e(t)}</h2>'


def table(head, rows, cls='', widths=None):
    cg = ''
    if widths:
        cg = '<colgroup>' + ''.join(f'<col style="width:{w}">' for w in widths) + '</colgroup>'
    th = ''.join(f'<th>{h}</th>' for h in head)
    tr = ''.join('<tr>' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>' for r in rows)
    return f'<table class="{cls}">{cg}<thead><tr>{th}</tr></thead><tbody>{tr}</tbody></table>'


def fig(src, caption='', cls=''):
    cap_html = f'<figcaption>{caption}</figcaption>' if caption else ''
    return f'<figure class="{cls}"><img src="{src}">{cap_html}</figure>'


def medir(t='a medir en el móvil'):
    return f'<span class="medir">{e(t)}</span>'


OK = '<span class="ok">✓</span>'
NO = '<span class="no">✗</span>'
PEND = '<span class="medir">☐ móvil</span>'


# ------------------------------------------------------------------ contenido

def build():
    IMG.mkdir(parents=True, exist_ok=True)
    icon = prep(ROOT / 'Assets' / 'Textures' / 'Icon_UMBRA.png', 'icono', width=400, fmt='png')

    # ---------------------------------------------------------------- 01 portada
    hero = cap('03_nivel2_boss_16x9')
    page(f'''
<div class="cover">
  <div class="kicker">PMDM y DI · 2.º DAM · Proyecto final del primer trimestre</div>
  <div class="logo"><img src="{icon}"><div><div class="t1">UMBRA</div><div class="t2">PROTOCOLO CERO</div></div></div>
  <div class="lema">«Cruza dos sectores contaminados y apaga el Núcleo Mutado.»</div>
  <div class="gdd">GAME DESIGN DOCUMENT</div>
  <img class="hero" src="{hero}">
  <table class="ficha">
    <tr><th>Estudio</th><td>Estudio Hollín (inventado)</td></tr>
    <tr><th>Autor</th><td>{AUTOR}</td></tr>
    <tr><th>Versión del documento</th><td>{VERSION} (final)</td></tr>
    <tr><th>Fecha</th><td>{FECHA}</td></tr>
    <tr><th>Figma (wireframes y guía de estilo)</th><td><a href="{FIGMA_URL}">{FIGMA_URL}</a><br><span class="small">Archivo «006_Redondo_Orillan_Shooter» · permiso: cualquiera con el enlace puede ver</span></td></tr>
  </table>
  <div class="small cov-foot">Mismo PDF en las dos tareas: 004_PMYDM_GDD_Redondo_Orillan_Miguel.pdf (PMDM) y 006_DDI_GDD_Redondo_Orillan_Miguel.pdf (DI).</div>
</div>''', 'coverpage')

    # ---------------------------------------------------------------- 02 visión general
    page(band('02', 'Visión general', 'Antes de abrir Unity') + h2('2.1 Título') + '''
<p><b>UMBRA: Protocolo Cero.</b> Lema: <i>«Cruza dos sectores contaminados y apaga el Núcleo Mutado.»</i></p>''' + h2('2.2 Objetivos, plataformas y audiencia') + table(
        ['Campo', 'Tu juego'], [
            ['Objetivo del juego', 'Lúdico: partidas cortas de acción y tensión, con un récord que invita a repetir.'],
            ['Plataformas', 'PC (Windows, .exe) y Android (APK ARM64, horizontal).'],
            ['Audiencia objetivo', 'Jugadores de 12 años o más que buscan acción arcade rápida; aficionados a los shooters con vista desde arriba y a la estética de terror industrial.'],
            ['Clasificación PEGI estimada', '<b>PEGI 12</b>: violencia contra criaturas no humanas, sin sangre realista, y ambiente de terror (oscuridad, sonidos inquietantes).'],
            ['Duración de una partida', '5–10 minutos (Nivel 1 ≈ 3 min, Nivel 2 ≈ 3 min, Boss ≈ 2 min).'],
        ], widths=['30%', '70%']) + h2('2.3 Concepto: historia y gameplay') + '''
<p><b>Historia.</b> Una fuga en el complejo UMBRA ha convertido al personal en infectados. El Player es el último operador de contención: con una pistola y un visor cian tiene que cruzar el Sector de Contención y el Laboratorio del Núcleo y destruir el <b>Núcleo Mutado</b>, la masa que alimenta la contaminación.</p>
<p><b>Gameplay.</b> Pulsas JUGAR y apareces en el Nivel 1 con 100 de vida y 12 balas en el cargador. Avanzas por tres salas mientras aparecen Corredores que te persiguen y Tiradores que disparan desde lejos; recoges botiquines y cajas de munición y recargas a tiempo. Al cruzar la puerta de SALIDA llegas al Nivel 2, más rojo y con más enemigos. Al entrar en la arena se cierra la compuerta, una cinemática presenta al Boss y empieza el combate: esquivas sus abanicos de balas saltando y disparas en la ventana que deja tras embestir. Si lo derrotas ves VICTORIA y tus puntos; si tu vida llega a 0, GAME OVER y Reiniciar te devuelve al Nivel 1.</p>''' + h2('2.4 Detalles del juego') + table(
        ['Campo', 'Tu juego'], [
            ['Género', 'Shooter de acción con <b>vista isométrica</b> (cámara 3/4 desde arriba, estilo «survival»). <span class="small">Decisión del autor: se mantiene la vista isométrica en lugar del 2.5D lateral de la plantilla; el resto de requisitos se cumple igual.</span>'],
            ['Secuencia', 'Menú → Nivel 1 → Nivel 2 → cinemática → Boss → Victoria. Game Over desde cualquier nivel.'],
            ['Minijuegos', 'No hay.'],
            ['Características de la plataforma', 'Teclado y ratón en PC; joystick y botones táctiles en Android. <b>PlayerPrefs</b> para opciones, récords y el desbloqueable. Sin acelerómetro ni vibración (ver mejoras futuras).'],
        ], widths=['30%', '70%']))

    # ---------------------------------------------------------------- 03 sistema de juego
    player_img = cap('02_nivel1_16x9', crop=CROPS['player'], width=700, fmt='jpg')
    page(band('03', 'Sistema de juego', 'Antes de abrir Unity') + h2('3.1 Personaje principal (Player)') + f'''
<div class="row">
  <div class="col40">{fig(player_img, 'El operador: cuerpo blanco hueso, visor cian y pistola.')}</div>
  <div class="col60"><p>Operador de contención con traje blanco hueso y visor cian que brilla (Emission). Se mueve libremente por el suelo, apunta con el ratón (o automáticamente en Android), dispara, recarga y <b>salta</b> para esquivar balas: en el aire, las balas enemigas le pasan por debajo.</p>
  {table(['Atributo', 'Valor'], [
            ['Vida inicial', '100 (máximo 100)'],
            ['Munición inicial', '12 en el cargador + 36 en reserva (reserva máx. 60)'],
            ['Velocidad', '5,5 m/s (<code>moveSpeed</code> de PlayerController)'],
            ['Daño de cada disparo', '10 (cadencia 0,2 s; recarga 1,1 s)'],
            ['Salto', '1,3 m de alto, 0,55 s en el aire'],
            ['Tras recibir daño', '0,6 s invulnerable y un empujón'],
        ], widths=['45%', '55%'])}</div>
</div>''' + h2('3.2 Enemigos y jefe') + table(
        ['Enemigo', 'Vida', 'Cómo ataca', 'Daño', 'Cómo se destruye', 'Dónde aparece'], [
            ['<b>Enemy1 · Tirador</b>', '30 (N1) / 45 (N2)', 'Mantiene ~7 m y dispara una bala verde cada 2 s (1,43 s en N2) tras un aviso amarillo de 0,4 s', '10 por bala, 8 por contacto', 'Balas del Player hasta vida 0', 'Niveles 1 y 2'],
            ['<b>Enemy2 · Corredor</b>', '20 (N1) / 30 (N2)', 'Te persigue por el NavMesh (3,6 m/s; ×1,15 en N2)', '12 por contacto', 'Balas del Player', 'Niveles 1 y 2'],
            ['<b>Boss · Núcleo Mutado</b>', '400', 'Fase 1: abanico de 5 balas cada 2,6 s y embestida avisada cada 7 s. Fase 2 (≤ 50 %): se vuelve rojo incandescente, abanico de 7 balas cada 1,5 s, embestida cada 4,5 s y anillo de 12 balas cada 5 s', 'Bala 12, contacto 15, embestida 25', 'Balas del Player; tras embestir se queda 1,2 s quieto (ventana de ataque)', 'Arena final del Nivel 2'],
        ], 'tight', ['14%', '11%', '33%', '13%', '16%', '13%']) + f'''
<div class="row three">{fig(cap('02_nivel1_16x9', crop=CROPS['enemies'], width=700), 'Tirador (verdoso, con arma) frente al Player.')}{fig(cap('03_nivel2_boss_16x9', crop=CROPS['boss'], width=700), 'Núcleo Mutado (fase 1).')}{fig(cap('13_cine_2', crop=CROPS['boss_cine'], width=700), 'El Boss en su presentación.')}</div>
<p class="note"><b>Respawn</b> (<code>EnemySpawner</code>): cada intervalo elige un <i>SpawnPoint</i> al azar a 7–22 m del Player y un prefab al azar, sin pasar del máximo de vivos. Nivel 1: máx. 3 vivos, uno cada 3,5 s (2/3 Corredores). Nivel 2: máx. 5, uno cada 2,4 s (2/3 Tiradores). Se para en Game Over, en Victoria y al entrar en la arena del Boss.</p>''')

    page(h2('3.3 Mundo del juego: niveles y objetos') + table(
        ['', 'Nivel 1', 'Nivel 2'], [
            ['Nombre y ambientación', '<b>Sector de Contención</b>: naves frías azul acero con luz cian, tanques, cajas y carteles de cuarentena.', '<b>Laboratorio del Núcleo</b>: rojo y oscuro, reactor que late, tuberías y máquinas.'],
            ['Enemigos que aparecen', 'Corredores (sobre todo) y Tiradores.', 'Tiradores (sobre todo), Corredores y el Boss.'],
            ['Qué lo hace más difícil', '—', 'Más enemigos a la vez (5), más vida (×1,5), disparan más rápido (×1,4) y corren más (×1,15).'],
            ['Cómo se pasa al siguiente', 'Llegar a la puerta de SALIDA.', 'Derrotar al Boss.'],
        ], widths=['24%', '38%', '38%']) + f'''
<div class="row two">{fig(cap('14_mapa_nivel1', width=1100), 'Mapa del Nivel 1 (vista cenital): inicio a la izquierda, tres salas y SALIDA a la derecha.')}{fig(cap('15_mapa_nivel2', width=1100), 'Mapa del Nivel 2: pasillo con spawns, compuerta y arena del Boss a la derecha.')}</div>''' + table(
        ['Objeto', 'Qué hace', 'Dónde aparece'], [
            ['Recarga de vida (botiquín blanco con cruz roja)', '+25 de vida sin pasar del máximo; si estás al máximo no se recoge', 'Repartidos por las salas; a veces lo suelta un enemigo'],
            ['Recarga de munición (caja ámbar)', '+18 balas a la reserva sin pasar de 60', 'Salas, drops de enemigos y 2 cajas en la arena que reaparecen a los 10 s'],
            ['Decorativos', 'Tanques, cajas, tuberías, carteles y el reactor; solo ambientan (algunos tapan balas)', 'Los dos niveles'],
        ], widths=['30%', '40%', '30%']) + h2('Estilo visual del mundo') + table(
        ['Elemento', 'Cómo es'], [
            ['Materiales del Player', 'Cuerpo blanco hueso mate, visor cian con Emission (brilla en la oscuridad), arma grafito.'],
            ['Enemigos y Boss', 'Carne verdosa y oscura (se distinguen del Player por color y forma); el Boss es un octaedro rojo con núcleo ámbar que pasa a rojo incandescente en la fase 2. Destello blanco al recibir daño.'],
            ['Escenario', 'Suelo con rejilla, paredes bajas cerca de la cámara para no tapar al Player, fondo negro Umbra.'],
            ['Iluminación', 'Nivel 1: luz direccional fría y puntos cian. Nivel 2: oscuro, luces rojas puntuales y el reactor que late. Solo la direccional proyecta sombras.'],
            ['Partículas', 'Fogonazo del disparo, impactos, muerte de enemigos y cambio de fase del Boss (Particle System).'],
        ], 'tight', ['24%', '76%']))

    page(h2('3.4 Progresión y dificultad') + '''
<p>La dificultad sube del Nivel 1 al 2 con más enemigos a la vez (3 → 5), más vida (×1,5), más cadencia (×1,4) y más velocidad (×1,15); el Boss añade un ataque nuevo en su fase 2. La vida y la munición se conservan entre niveles, así que jugar bien el Nivel 1 ayuda en el 2.</p>
<p><b>Puntuación</b> (<code>RunStats</code>): 100 por enemigo, 2.000 por el Boss y, al ganar, un extra de vida restante × 10 más un bonus por tiempo (hasta 2.000 si acabas pronto). Las 5 mejores partidas se guardan en Récords.</p>''' + h2('3.5 Controles') + table(
        ['Acción', 'PC (teclado y ratón)', 'Android (táctil)'], [
            ['<b>Moverse</b>', 'WASD o flechas (8 direcciones)', 'Joystick virtual, abajo a la izquierda'],
            ['Apuntar', 'Ratón (marca naranja en el suelo)', 'Automático: hacia donde te mueves y al enemigo más cercano delante'],
            ['<b>Saltar</b>', 'Espacio', 'Botón SALTAR'],
            ['<b>Disparar</b>', 'J o clic izquierdo (mantener = ráfaga)', 'Botón DISPARAR (mantener)'],
            ['Recargar', 'R', 'Botón RECARGAR'],
            ['<b>Pausar y volver</b>', 'Esc', 'Botón II (arriba a la derecha) o Atrás'],
            ['<b>Elegir en un menú</b>', 'Flechas + Intro (o clic)', 'Toque en el botón'],
            ['<b>Cambiar un ajuste</b>', '← / → sobre el control (deslizador ±10 %, interruptor SÍ/NO)', 'Arrastrar el deslizador o tocar el interruptor'],
            ['Cerrar Opciones, Récords o un aviso', 'Esc o Volver', 'Atrás o Volver'],
            ['<b>Reintentar</b>', 'Intro sobre Reiniciar (bloqueado 1 s al aparecer)', 'Toque en Reiniciar'],
            ['<b>Saltar la cinemática</b>', 'Esc o Intro', 'Toque en la pantalla o Atrás'],
            ['Borrar récords', 'Intro dos veces (pide confirmación)', 'Dos toques'],
        ], 'tight', ['26%', '38%', '36%']) + '''
<p class="q"><b>¿Hay teclas que choquen?</b> Sí: Intro y Espacio también aceptan en los menús, y Esc pausa, cierra ventanas y salta la cinemática. Para no reintentar sin querer al morir, los botones de Game Over y Victoria se bloquean 1 s; durante la partida ningún botón tiene el foco, así que Intro o Espacio no pulsan nada oculto. Esc hace solo una cosa cada vez: primero cierra la ventana abierta, después quita la pausa, y en la cinemática solo la salta.</p>
<p class="q"><b>¿Dónde van los botones táctiles?</b> En las dos esquinas de abajo, donde descansan los pulgares: el joystick a la izquierda y las acciones a la derecha, con DISPARAR (el más usado) más grande y en la esquina, SALTAR a su izquierda y RECARGAR encima. La cámara mantiene al Player en el centro y los enemigos llegan por los lados, así que el centro queda libre. Todo va dentro de la zona segura (100 px a los lados por las esquinas redondeadas y la cámara del móvil) y a 40 px del borde inferior (barra de gestos).</p>''')

    page(fig(cap('10_nivel1_tactil_20x9', width=1600), 'Botones táctiles en pantalla (20:9, 2400×1080): joystick, SALTAR, DISPARAR y RECARGAR.') + h2('3.6 Cámara') + '''
<p><b>Isométrica ortográfica</b> (inclinación 40°, giro 45°, tamaño 8). <code>CameraFollow</code> sigue al Player con suavizado en <code>LateUpdate</code> (0,15 s) dentro de los límites de cada nivel, y si el Player se acercara al borde de la pantalla salta hasta él: nunca lo pierde. Al entrar en la arena del Boss se limita a la arena; en la cinemática viaja hasta el Boss y vuelve. Las paredes cercanas a la cámara son bajas para no tapar al Player, y al recibir daño la cámara tiembla un poco.</p>''' + h2('3.7 Mecánicas y power-ups') + table(
        ['Mecánica', 'Cómo afecta al juego', 'Script'], [
            ['Movimiento por el suelo (Rigidbody con Y y rotación congeladas)', 'El Player no cae ni vuelca; las paredes lo frenan', '<code>PlayerController</code>'],
            ['Salto', 'Esquiva balas enemigas (en el aire pasan por debajo)', '<code>PlayerController</code>, <code>PlayerHealth</code>, <code>Projectile</code>'],
            ['Disparo con munición limitada', 'Cargador de 12 + reserva; sin balas suena «clic» y no dispara', '<code>PlayerWeapon</code>, <code>ProjectilePool</code>'],
            ['Recarga manual (R)', 'Rellena el cargador desde la reserva en 1,1 s', '<code>PlayerWeapon</code>'],
            ['Vida y daño', 'Daño por bala y por contacto; 0,6 s de invulnerabilidad; a 0, Game Over una vez', '<code>PlayerHealth</code>, <code>ContactDamage</code>, <code>EnemyHealth</code>'],
            ['Respawn de enemigos', 'Puntos y prefabs al azar, con límite de vivos', '<code>EnemySpawner</code>'],
            ['IA de enemigos', 'Tirador a distancia con aviso; Corredor persigue por NavMesh', '<code>EnemyShooter</code>, <code>EnemyChaser</code>'],
            ['Recargas de vida y munición', 'Suman sin pasar del máximo', '<code>PickupHealth</code>, <code>PickupAmmo</code>'],
            ['Boss con fases y cinemática', 'Ataques nuevos al 50 %; presentación al entrar en la arena', '<code>BossController</code>, <code>BossArenaTrigger</code>, <code>BossIntro</code>'],
            ['Estados, pausa y pantallas', 'Menú, partida, pausa, cinemática, Victoria y Game Over', '<code>GameController</code>, <code>UIModal</code>, <code>PanelFocus</code>'],
            ['Puntos y récords', 'Top 5 guardado con PlayerPrefs', '<code>RunStats</code>, <code>RecordBook</code>, <code>RecordsPanel</code>'],
            ['Opciones', 'Volumen de música y efectos, táctiles y pantalla completa, guardados', '<code>GameSettings</code>, <code>OptionsPanel</code>, <code>AudioManager</code>'],
            ['Desbloqueable [opcional]', 'Visor de veterano al ganar una vez', '<code>Unlocks</code>, <code>VeteranVisor</code>, <code>UnlockLabel</code>'],
        ], 'tight', ['30%', '42%', '28%']))

    # ---------------------------------------------------------------- 04 interfaz
    page(band('04', 'Interfaz, estilo y sonido', 'Mientras desarrollas') + h2('4.1 Flujo de pantallas') + fig(prep(FIG / 'preview' / '00_Flujo.png', 'flujo', width=2660, fmt='png'), 'Diagrama hecho en Figma (página «Flujo»). En cada flecha: acción en PC / acción en Android.') + '''
<ul class="checks">
<li><b>Ocho pantallas</b> (Inicio, Nivel 1, Nivel 2 y Boss, Pausa, Opciones, Victoria, Game Over y Récords), más la confirmación «¿Volver al menú?» y la cinemática del Boss, que se salta con Esc / Intro / toque.</li>
<li><b>Sin callejones sin salida:</b> desde cualquier pantalla se llega a Inicio y a la partida; Salir cierra el juego.</li>
<li><b>Opciones</b> vuelve a la pantalla desde la que se abrió (Inicio o Pausa) y, desde la pausa, la partida sigue congelada (<code>Time.timeScale = 0</code>). Récords también vuelve a su origen (Inicio o Victoria).</li>
<li><b>Reiniciar</b> desde Game Over carga el Nivel 1 directamente, sin pasar por el menú.</li>
<li><b>Menú desde la pausa</b> pide confirmación («¿Volver al menú? Se perderá esta partida.»), con el foco en Cancelar.</li>
</ul>''')

    sentence = ('<b>16:9 frente a 20:9:</b> en 20:9 la partida gana 480 px de ancho, así que se ve más escenario a los lados y los bloques anclados a las esquinas '
                '(vida, pausa y táctiles) se alejan del centro; lo que no puede cambiar nunca es el tamaño del HUD y de los botones, la zona segura de 100 px '
                'y que el centro, donde está el Player, quede libre.')
    page(h2('4.2 Pantallas y HUD') + '''
<p class="scaler"><b>Canvas Scaler:</b> Scale With Screen Size, Reference Resolution 1920 × 1080, Screen Match Mode <i>Match Width Or Height</i> con <b>Match = 1 (alto)</b>, porque el juego es horizontal y en los móviles 20:9 lo que cambia es el ancho: así el HUD y los botones mantienen su tamaño y el ancho extra solo enseña más escenario.</p>
<p>Cada pantalla tiene su wireframe en gris (Figma, PNG a 1x) y, al lado, la captura del juego construido. Los números magenta del wireframe son los bloques de la tabla de anotaciones; la franja rosa es la <b>zona segura</b> de 100 px (el HUD y los táctiles van dentro; los fondos llegan al borde). Ningún texto mide menos de 32 px a 1920 × 1080.</p>''' + table(
        ['Elemento del HUD', 'Cómo se muestra', 'Dónde (ancla)'], [
            ['Vida', 'Barra roja (Image con relleno) + «100 / 100» en Roboto Mono 38; por debajo del 25 % parpadea y sale «¡Vida baja! Busca un botiquín»', 'Top Left (100, −40)'],
            ['Munición', 'Texto TMP «12 / 36» (cargador / reserva) en Roboto Mono 60, ámbar; avisos «Recarga con R» / «Toca RECARGAR», «Recargando...», «Sin balas: busca munición»', 'Top Left (mismo panel)'],
            ['Nivel', '«NIVEL 1» y el nombre del sector debajo (cian en el Nivel 1, rojo en el 2)', 'Top Center (0, −36)'],
            ['Pausa', 'Botón 120 × 120 con icono «II»', 'Top Right (−100, −40)'],
            ['Vida del Boss', 'Barra ámbar de 660 px con «NÚCLEO MUTADO» (pasa a «· FASE 2»); solo en su arena', 'Bottom Center (0, 40)'],
            ['Botones táctiles', 'Joystick 320, DISPARAR 240, SALTAR y RECARGAR 210; solo en Android o si se activan en Opciones', 'Bottom Left / Bottom Right'],
        ], 'tight', ['18%', '58%', '24%']) + f'<p class="callout">{sentence}</p>')

    pairs = [
        ('01_Inicio_16x9', 'inicio', '01_inicio_16x9', 'Inicio · 16:9',
         'La franja oscura es semitransparente y deja ver el escenario real (con el Boss al fondo), para que el menú ya transmita el juego; se añadió el aviso «Visor de veterano desbloqueado» arriba a la derecha, que solo aparece tras ganar una vez.'),
        ('02_Nivel1_16x9', 'nivel1', '02_nivel1_16x9', 'Nivel 1 · 16:9',
         'En la versión 005 el nivel iba en una línea («NIVEL 1 · SECTOR DE CONTENCIÓN») y no cabía a 32 px: ahora son dos. Los avisos solo aparecen cuando hacen falta (en el wireframe se dibujan para documentarlos) y el sector va en cian, el color del Nivel 1.'),
        ('03_Nivel2_Boss_16x9', 'nivel2', '03_nivel2_boss_16x9', 'Nivel 2 y Boss · 16:9',
         'La barra del Boss se estrechó de 760 a 700 px para no acercarse a los táctiles en móviles pequeños; el nivel va en rojo, el color del sector.'),
        ('04_Pausa_16x9', 'pausa', '04_pausa_16x9', 'Pausa · 16:9',
         'Se añadió Opciones y Menú ahora pide confirmación. Al construirla, el título PAUSA se montaba sobre la vida y la munición: el HUD de la partida se oculta mientras hay una pantalla encima.'),
        ('05_Opciones_16x9', 'opciones', '05_opciones_16x9', 'Opciones (desde Pausa) · 16:9',
         'El valor va escrito a la derecha de cada control («80 %», «SÍ/NO») para no depender del color; «Pantalla completa» sale como «SIEMPRE (MÓVIL)» y bloqueado en Android.'),
        ('06_Victoria_16x9', 'victoria', '06_victoria_16x9', 'Victoria · 16:9',
         'El título pasó del verde de la versión 005 al cian de la paleta, el texto se acortó («Núcleo destruido. ¡Sector limpio!») y se añadieron la línea de resultado en Roboto Mono, «¡Nuevo récord!» y el botón Récords.'),
        ('07_GameOver_16x9', 'gameover', '07_gameover_16x9', 'Game Over · 16:9',
         'Igual que el diseño. El subtítulo se acortó («La contaminación te ha alcanzado.» → «Te alcanzó la contaminación.») y los botones se bloquean 1 s para no reintentar sin querer.'),
        ('08_Records_16x9', 'records', '08_records_16x9', 'Récords · 16:9',
         'La partida recién jugada se marca con «» 1», ámbar y negrita (no solo color); fechas y puntos con separador de miles en Roboto Mono.'),
        ('09_Inicio_20x9', 'inicio', '09_inicio_20x9', 'Inicio · 20:9',
         'Sin cambios de maquetación: todo está anclado a la izquierda y el ancho extra solo muestra más escenario a la derecha.'),
        ('10_Nivel1_Tactil_20x9', 'tactil', '10_nivel1_tactil_20x9', 'Nivel 1 con táctiles · 20:9',
         'SALTAR y RECARGAR crecieron de 180 a 210 px y los botones pasaron de blanco translúcido a grafito con aro claro: sobre el suelo claro no se leían.'),
    ]
    for i in range(0, len(pairs), 2):
        body = '' if i else ''
        blocks = []
        for wfname, kind, capname, title, change in pairs[i:i + 2]:
            wimg = prep(FIG / 'png_1x' / f'{wfname}.png', 'wf_' + wfname, width=1400, fmt='png')
            cimg = cap(capname, width=1400)
            notes = ''.join(f'<tr><td class="mk">{n}</td><td><b>{e(b)}</b> <span class="anc">{e(a)}</span> {e(g)}</td></tr>'
                            for n, (b, a, g) in enumerate(wf.NOTES[kind], 1))
            blocks.append(f'''
<div class="pair">
  <h3>{e(title)}</h3>
  <div class="row two">{fig(wimg, 'Wireframe (Figma)')}{fig(cimg, 'Construido (captura del juego)')}</div>
  <table class="notes">{notes}</table>
  <p class="change"><b>Qué cambió y por qué:</b> {e(change)}</p>
</div>''')
        page(''.join(blocks))

    # ---------------------------------------------------------------- 4.3 paleta
    pal = [(n, h, u, m) for n, h, u, m in wf.PALETTE]
    swatches = ''.join(f'<tr><td><span class="sw" style="background:{h}"></span></td><td><code>{h}</code></td><td><b>{e(n)}</b></td><td>{e(u)}</td><td>{e(m)}</td></tr>' for n, h, u, m in pal)
    pairs_c = [
        ('Texto principal sobre fondo de pantalla', HUESO, NEGRO, 'normal'),
        ('Texto secundario (lemas, ayudas) sobre fondo', SUAVE, NEGRO, 'normal'),
        ('Texto de botón principal', '#FFFFFF', BOTON, 'normal'),
        ('Texto de botón secundario / filas', '#FFFFFF', GRAFITO, 'normal'),
        ('Título UMBRA y GAME OVER (190 / 110 px)', ROJO, NEGRO, 'grande'),
        ('Sector «Laboratorio del Núcleo» (32 px)', ROJO, NEGRO, 'normal'),
        ('VICTORIA y NIVEL 1 (110 / 60 px)', CIAN, NEGRO, 'grande'),
        ('Munición y avisos ámbar (36–60 px)', AMBAR, NEGRO, 'normal'),
        ('Fila de récord destacada (ámbar sobre grafito)', AMBAR, GRAFITO, 'normal'),
        ('Cifras de vida sobre la barra roja (38 px Bold)', '#FFFFFF', BARRA, 'grande'),
        ('Icono de pausa «II» sobre grafito', HUESO, GRAFITO, 'icono'),
        ('Marco de foco sobre botón principal', HUESO, BOTON, 'icono'),
        ('Barra de vida sobre fondo del HUD', BARRA, NEGRO, 'icono'),
    ]
    crow = []
    for desc, fg, bg, kind in pairs_c:
        r = ratio(fg, bg)
        need = 4.5 if kind == 'normal' else 3.0
        ok = r >= need
        crow.append([f'<span class="pv" style="color:{fg};background:{bg}">Aa</span> {e(desc)}', f'<code>{fg}</code> / <code>{bg}</code>',
                     f'{r:.1f} : 1', f'{need:g} : 1 ({kind})', OK if ok else NO])
    page(h2('4.3 Paleta de colores') + '<table class="pal"><thead><tr><th>Muestra</th><th>Hex</th><th>Nombre</th><th>Uso en la interfaz</th><th>Material del juego</th></tr></thead><tbody>' + swatches + '</tbody></table>' + '''
<p>El jugador distingue de un vistazo lo suyo y lo enemigo: <b>lo suyo es frío</b> (blanco hueso y cian: Player, visor, Nivel 1, VICTORIA) y <b>lo enemigo es cálido</b> (rojo y ámbar: contaminación, Boss, alarmas). El botón principal usa el Rojo oscurecido al 55 % (<code>#8C140F</code>) para que el texto blanco tenga contraste.</p>''' + h3('Contraste (WCAG: 4,5 : 1 texto normal; 3 : 1 texto grande e iconos)') + table(
        ['Pareja', 'Colores', 'Ratio', 'Mínimo', '¿Cumple?'], crow, 'tight', ['46%', '22%', '10%', '14%', '8%']) + '''
<p class="small">Ratios calculados con la fórmula de luminancia relativa de WCAG 2.1 (el mismo cálculo que los verificadores online) a partir de los hex de la tabla.</p>
<p><b>No solo color:</b> la vida baja parpadea y muestra un texto; el botón con foco lleva marco blanco y crece un 5 %; el botón desactivado pierde opacidad y no recibe foco; el récord nuevo lleva «»» y negrita; el enemigo herido destella en blanco; las opciones escriben su valor («80 %», «SÍ»).</p>''')

    # ---------------------------------------------------------------- 4.4 y 4.5
    page(h2('4.4 Tipografías') + table(
        ['Uso', 'Fuente', 'Tamaño (px a 1920 × 1080)', 'Licencia'], [
            ['Título y logo', '<span style="font-weight:700">Liberation Sans Bold</span>', 'UMBRA 190 · títulos de pantalla 110 · cinemática 110', 'SIL Open Font License 1.1'],
            ['Textos, menús y botones', 'Liberation Sans', 'Botón principal 44 · secundario 40 · filas 40 · subtítulos 36–64 · ayudas y etiquetas 32 (mínimo)', 'SIL Open Font License 1.1'],
            ['Números del HUD', '<span class="mono">Roboto Mono Bold</span>', 'Munición 60 · vida 38 · récords y resultados 40', 'Apache License 2.0'],
        ], 'tight', ['20%', '24%', '36%', '20%']) + '''
<p>Las dos son libres y tienen <b>ñ, tildes, ¿ y ¡</b> (comprobado en el juego: «MUNICIÓN», «¡Nuevo récord!», «¿Volver al menú?», «Año»). Roboto Mono es monoespaciada: las cifras no se mueven al cambiar. Ningún texto baja de 32 px (lo comprueba una prueba automática, <code>InterfazSetupTests</code>) y los números del HUD son los más grandes del panel.</p>''' + h2('4.5 Componentes de interfaz') + table(
        ['Componente', 'Cómo es', 'Dónde se usa'], [
            ['<b>Botón principal</b>', f'Rectángulo 560 × 104 (menú) o 560 × 96, esquinas de 8 px, rojo <code>{BOTON}</code>, texto blanco Liberation Sans Bold 44, centrado. Suena un clic (o el «start» al empezar).', 'Jugar, Continuar, Reiniciar, Volver a jugar, Volver'],
            ['<b>Botón secundario</b>', f'Mismo ancho, 88–96 px de alto, grafito <code>{GRAFITO}</code> al 96 %, texto blanco Bold 40. Mismo sonido de clic.', 'Opciones, Récords, Salir, Menú, Cancelar, Borrar récords'],
            ['<b>Panel o ventana</b>', 'Pantalla completa: Negro Umbra al 88 % de borde a borde, título de 110 px; el juego se ve congelado detrás. Ventana pequeña (confirmación, HUD): recuadro grafito o negro al 55 % con esquinas de 8 px, sin borde.', 'Pausa, Opciones, Victoria, Game Over, Récords, ¿Volver al menú?, panel del jugador'],
            ['<b>Botones táctiles</b>', 'Círculos: DISPARAR 240, SALTAR y RECARGAR 210, joystick 320 con pomo 140. Relleno grafito al 90 % con aro claro (35 %), palabra en blanco Bold 32–40 en vez de icono para que se entiendan sin aprenderlos; al pulsar se ponen rojos. 24 px entre ellos y 40 px del borde.', 'Partida en Android'],
            ['<b>Fila de récords</b>', 'Cinco columnas: Puesto · Puntos · Tiempo · Resultado · Fecha. Ordenada por puntos (empate: menos tiempo). Filas alternas grafito / más oscuro; la partida actual en ámbar, negrita y con «»».', 'Pantalla Récords'],
            ['Icono (opcional)', 'Pausa «II» dibujado con dos barras blanco hueso.', 'HUD'],
        ], 'tight', ['18%', '58%', '24%']))

    page(h3('Estados del botón principal (Button › Transition › Color Tint, Color Multiplier 2)') + table(
        ['Estado', 'Color o efecto'], [
            ['Normal', f'Rojo <code>{BOTON}</code>, texto blanco'],
            ['Highlighted (ratón encima)', 'Un 33 % más claro (<code>#BB1B14</code>)'],
            ['Pressed (pulsado)', 'Un 30 % más oscuro (<code>#620E0A</code>)'],
            ['Selected (foco del teclado)', 'Mismo rojo + <b>marco blanco de 4 px</b> y botón un 5 % más grande (no depende del color)'],
            ['Disabled (desactivado)', '20 % más oscuro, 45 % de opacidad y no recibe foco'],
        ], 'tight', ['30%', '70%']) + fig(prep(FIG / 'preview' / '11_Guia_estilo_y_componentes.png', 'guia', width=2400, fmt='png'), 'Guía de estilo en Figma: paleta, tipografías, botón en 5 estados y los componentes.', 'guide') + '''
<p class="small">En Android los botones de los menús miden al menos 88 px de alto y los táctiles al menos 210 px (más de 1 cm en un móvil de 6"). Los botones de los menús suenan al pulsarlos; los táctiles no, porque ya suena la acción (disparo, salto, recarga).</p>''')

    page(h3('Pantalla de opciones: cuatro ajustes') + fig(cap('05b_opciones_desde_inicio_16x9', width=1200), 'Opciones abierta desde Inicio (con teclado, el foco empieza en Volumen de la música).', 'mid') + table(
        ['Ajuste', 'Control elegido', 'Alternativa descartada', 'Motivo', 'Por defecto'], [
            ['Volumen de música', 'Deslizador (Slider 0–100 %) con el valor escrito', 'Botones − / + o lista de niveles', 'Es un valor continuo: se arrastra o se mueve con ← / → de 10 en 10', '80 %'],
            ['Volumen de efectos', 'Deslizador (0–100 %); al soltarlo suena un clic de prueba', 'Casilla de silencio (solo sí/no)', 'También es continuo y así se oye el resultado', '100 %'],
            ['Mostrar botones táctiles', 'Interruptor (Toggle) SÍ / NO', 'Desplegable', 'Solo hay dos valores; un toque basta', 'SÍ en móvil o pantalla táctil, NO en PC'],
            ['Pantalla completa', 'Interruptor SÍ / NO', 'Lista de resoluciones', 'Dos valores; en Android siempre es completa y sale bloqueado («SIEMPRE (MÓVIL)»)', 'SÍ'],
        ], 'tight', ['17%', '22%', '18%', '29%', '14%']) + '''
<p><b>Cuándo se aplican:</b> al momento. El volumen cambia mientras arrastras (la música baja también al 35 % en pausa), los táctiles aparecen o desaparecen en cuanto vuelves a la partida y la pantalla completa cambia al pulsar. <b>Se guardan</b> con PlayerPrefs (<code>umbra.musica</code>, <code>umbra.efectos</code>, <code>umbra.tactiles</code>, <code>umbra.pantallaCompleta</code>) y se recuerdan al cerrar y abrir el juego (<code>GameSettings</code>).</p>''')

    # ---------------------------------------------------------------- 4.6 mensajes
    msgs = [
        ['<b>VICTORIA</b> · «Núcleo destruido. ¡Sector limpio!»', 'Al derrotar al Boss', '3 retroalimentación, 4 cierre, 1 coherencia', 'Antes «El Núcleo Mutado ha sido destruido. Protocolo Cero completado.»: demasiado largo. Título en cian, como todo lo «limpio».'],
        ['<b>GAME OVER</b> · «Te alcanzó la contaminación.»', 'Vida del Player a 0', '3, 4, 7 control (Reiniciar o Menú)', 'Antes «La contaminación te ha alcanzado.»: más corto y directo, sin culpar. Botones bloqueados 1 s (regla 5).'],
        ['«¡Vida baja! Busca un botiquín»', 'Vida por debajo del 25 %', '3, 5 prevención, 8 poca memoria', 'No existía: se añadió diciendo qué hacer; además la barra parpadea (no solo color). 5 palabras.'],
        ['«Sin balas: busca munición»', 'Al disparar con 0 balas', '3, 5, 8', 'Antes «SIN MUNICIÓN» en mayúsculas: sonaba a error y no daba salida. 4 palabras.'],
        ['«¿Volver al menú?» · «Se perderá esta partida.»', 'Menú desde la pausa', '5 prevención, 6 deshacer (Cancelar), 7 control', 'No existía: Menú salía sin preguntar. El foco empieza en Cancelar y Esc también cancela.'],
        ['«¡Nuevo récord! Puesto 2»', 'En Victoria o Game Over si entras en el top 5', '3, 4, 1', 'Se añadió el puesto, y en Récords la fila se marca con «»» y negrita.'],
        ['«Recarga con R» / «Toca RECARGAR»', 'Cargador vacío con balas en reserva', '2 atajos, 3, 8', 'Antes «RECARGA (R)» también en el móvil: ahora cambia según el dispositivo. 3 y 2 palabras.'],
        ['«Recargando...»', 'Durante la recarga (1,1 s)', '3 retroalimentación', 'Antes «RECARGANDO...»: mismo tono que el resto, sin gritar. 1 palabra.'],
        ['«¡Prepárate!» · «Saltar: Esc o toque»', 'Cinemática del Boss', '2 atajos (saltar), 7 control, 4 cierre', 'Nuevo. La ayuda para saltar está siempre visible abajo a la derecha. 1 y 4 palabras.'],
        ['«¿Seguro? Pulsa otra vez»', 'Primer toque en Borrar récords', '5 prevención, 6 deshacer (basta con no pulsar)', 'Nuevo: pide un segundo toque en 3 s para no perder los récords por error.'],
        ['«Aún no hay récords. ¡Juega una partida!»', 'Récords vacío', '3, 7, 8', 'Nuevo: la tabla vacía sin explicación parecía un fallo.'],
    ]
    page(h2('4.6 Sensaciones y mensajes') + '''
<p>La interfaz tiene que transmitir <b>tensión controlada</b>: estás en un complejo contaminado, pero la pantalla siempre te dice qué pasa y qué hacer. El negro y el grafito dejan el protagonismo al escenario; el rojo y el ámbar marcan peligro y alarma, y el cian (el visor) es lo seguro. Liberation Sans en negrita da un tono industrial y legible; las cifras en Roboto Mono recuerdan a un terminal. Los botones son sobrios y rectos, con un clic seco, y la música sube de ritmo del menú (72 bpm) al Boss (140 bpm).</p>''' + table(
        ['Mensaje (texto exacto)', 'Cuándo aparece', 'Reglas de Shneiderman que cumple', 'Cambio tras la revisión'], msgs, 'tight msg', ['28%', '19%', '23%', '30%']) + '''
<p class="small">Reglas: 1 coherencia · 2 atajos · 3 retroalimentación · 4 diálogos con cierre · 5 prevención de errores · 6 deshacer · 7 control del usuario · 8 poca carga de memoria. Cuando se habla al jugador es siempre de tú (segunda persona del singular), en positivo y sin culparle; y los que se leen en plena partida tienen menos de 6 palabras.</p>
<p class="callout"><b>Por qué el GDD tiene este aspecto:</b> el documento usa la misma paleta, las mismas fuentes y las capturas del juego, con páginas negras y bandas rojas como las pantallas de UMBRA, para que quien lo abra reconozca el juego antes de leer. El texto va en blanco hueso sobre negro (17 : 1) y a buen tamaño: el estilo no estropea la lectura.</p>''')

    # ---------------------------------------------------------------- 4.7 sonido
    page(h2('4.7 Sonido y música') + '<p>Todo el audio está <b>generado por código</b> (<code>ProceduralMusic</code> y <code>ProceduralSfx</code>, en el editor): sin licencias de terceros. La música suena en bucle en un AudioSource del <code>AudioManager</code>; los efectos, con <code>PlayOneShot</code>. Música y efectos tienen volumen propio en Opciones.</p>' + table(
        ['Pantalla', 'Cómo es la música', 'Archivo'], [
            ['Menú de inicio', 'Lenta y oscura (72 bpm), bajo profundo y acordes largos; en bucle', '<code>music_menu.wav</code>'],
            ['Nivel 1', 'Tensa pero contenida (96 bpm), arpegio frío; en bucle', '<code>music_level1.wav</code>'],
            ['Nivel 2 y Boss', 'Nivel 2 más rápida (118 bpm). Sí cambia con el Boss: al acabar la cinemática entra <code>music_boss</code> (140 bpm, más agresiva)', '<code>music_level2.wav</code>, <code>music_boss.wav</code>'],
            ['Victoria / Game Over', 'Victoria: melodía corta en tono mayor. Game Over: descenso lento (60 bpm). Sin bucle', '<code>music_victory.wav</code>, <code>music_gameover.wav</code>'],
        ], 'tight', ['20%', '55%', '25%']) + table(
        ['Acción', 'Cómo suena', 'Archivo'], [
            ['Disparo del Player', 'Golpe corto y seco con chasquido', '<code>sfx_pistol_shot</code>'],
            ['Disparo sin balas', 'Clic metálico vacío', '<code>sfx_dry_fire</code>'],
            ['Recarga (inicio / fin)', 'Deslizar del cargador / encaje', '<code>sfx_reload_start</code> / <code>_end</code>'],
            ['Impacto en un enemigo', 'Golpe húmedo y sordo', '<code>sfx_impact_flesh</code>'],
            ['Impacto en pared', 'Chispa metálica', '<code>sfx_impact_environment</code>'],
            ['Daño al Player / muerte', 'Gruñido corto / caída grave', '<code>sfx_player_hurt</code> / <code>_death</code>'],
            ['Muerte de un enemigo / del Boss', 'Chillido que se apaga; el Boss, explosión grave y larga', '<code>sfx_infected_death</code> / <code>sfx_boss_death</code>'],
            ['Aviso del Tirador / disparo enemigo', 'Carga aguda / zumbido verde', '<code>sfx_infected_windup</code> / <code>sfx_enemy_shot</code>'],
            ['Recarga de vida y de munición', 'Campanita ascendente / clac de caja', '<code>sfx_pickup_health</code> / <code>_ammo</code>'],
            ['Salto', 'Chirrido que sube con un soplo de aire', '<code>sfx_jump</code>'],
            ['Pulsar un botón / Jugar', 'Clic suave / acorde corto de inicio', '<code>sfx_ui_click</code> / <code>sfx_ui_start</code>'],
            ['Pausa / reanudar', 'Tono que baja / que sube', '<code>sfx_ui_pause</code> / <code>_resume</code>'],
            ['Puerta de salida / compuerta', 'Puerta neumática / portazo metálico', '<code>sfx_door_exit</code> / <code>sfx_gate_slam</code>'],
            ['Boss: sirena de la cinemática y embestida', 'Sirena / rugido y arrastre', '<code>sfx_boss_charge_warn</code> / <code>sfx_boss_charge</code>'],
            ['Boss: abanico, anillo, fase 2', 'Ráfaga / pulso circular / rugido distorsionado', '<code>sfx_boss_fan</code>, <code>_ring</code>, <code>_phase</code>'],
        ], 'tight', ['30%', '42%', '28%']) + '''
<pre>public AudioSource fuente;          // AudioManager: música en bucle
public AudioClip sonidoDisparo;

void Disparar() {
    fuente.PlayOneShot(sonidoDisparo);   // PlayerWeapon → AudioManager.PlaySfx
}</pre>''')

    # ---------------------------------------------------------------- 05 requisitos
    page(band('05', 'Requisitos técnicos', 'Al empezar') + table(
        ['Requisito', 'Tu especificación'], [
            ['Motor y versión', 'Unity 6000.6.1f1, Universal Render Pipeline (URP), Input System, uGUI + TextMesh Pro, AI Navigation'],
            ['Plataformas y formato', 'Windows (.exe) y Android (APK)'],
            ['Versión mínima de Android', 'API 26 (Android 8.0); solo ARM64'],
            ['Orientación y resolución', 'Horizontal (sensorLandscape); diseño a 1920 × 1080, probado también a 2400 × 1080 (20:9)'],
            ['Rendimiento', '30 FPS estables en un móvil de gama media en la pelea con el Boss; 60 FPS en PC'],
            ['Tamaño máximo del APK', 'Menos de 80 MB'],
            ['Controles', 'Teclado y ratón en PC; joystick y 3 botones táctiles en Android'],
            ['Guardado de datos', 'PlayerPrefs: opciones, top 5 de récords y desbloqueable'],
            ['Sensores', 'No se usan'],
        ], widths=['30%', '70%']) + h3('Estructura del proyecto') + '''
<div class="row two"><pre class="tree">Assets/
├─ Audio/ (Music, SFX)
├─ Fonts/ (UMBRA_Font SDF, UMBRA_Numeros SDF)
├─ Materials/  Models/  Prefabs/
├─ Scenes/ (Menu, Nivel1, Nivel2)
├─ Scripts/
│  ├─ Boss/  Combat/  Core/  Enemies/
│  ├─ Player/  Pickups/  UI/
│  └─ Editor/ (genera escenas y builds)
├─ Textures/  UI/
└─ Tests/ (EditMode, PlayMode)</pre>
<div><p><b>Escenas en Build Profiles</b></p>''' + table(['Índice', 'Escena'], [['0', 'Assets/Scenes/Menu.unity'], ['1', 'Assets/Scenes/Nivel1.unity'], ['2', 'Assets/Scenes/Nivel2.unity']]) + '<p class="small">Todo el contenido se regenera con el menú UMBRA › Reconstruir todo.</p></div></div>' + h3('Recursos externos') + table(
        ['Recurso', 'Autor o fuente', 'Licencia'], [
            ['Fuente Liberation Sans (incluida en TextMesh Pro)', 'Red Hat / Ascender · github.com/liberationfonts', 'SIL Open Font License 1.1'],
            ['Fuente Roboto Mono Bold', 'The Roboto Mono Project Authors · Google Fonts', 'Apache License 2.0'],
            ['Paquetes TextMesh Pro, Input System, AI Navigation, URP', 'Unity Technologies', 'Unity Companion License'],
            ['Modelos, texturas, icono, música (6) y efectos (29)', 'Hechos por el autor (generados por código)', 'Propios'],
        ], widths=['40%', '36%', '24%']) + '<p class="small">Detalle por archivo (ruta, autor, licencia y fecha) en <code>ASSET_REGISTER.csv</code>. No se usa ningún logo, personaje ni música de otros juegos.</p>')

    # ---------------------------------------------------------------- 06 pruebas
    tests = [
        ('El Player se mueve y no sale del suelo', 'Se mueve por el plano (Y congelada) y solo sube al saltar', 'Prueba automática <code>RubricPlayTests</code>'),
        ('Disparo con J / botón', 'Sale una bala y baja la munición', 'Automática + partida'),
        ('Sin munición no se dispara', 'No sale bala; «clic» y «Sin balas: busca munición»', 'Automática'),
        ('Recarga de vida y de munición', 'Suben sin pasar del máximo', 'Automática'),
        ('Enemigos reciben daño y mueren', 'Desaparecen al llegar a 0', 'Automática'),
        ('Daño por disparo y por contacto', 'Baja la vida del Player', 'Automática (salto: las balas pasan por debajo)'),
        ('Respawn de enemigos', 'Reaparecen en puntos al azar sin pasar del máximo', 'Automática'),
        ('Paso del nivel 1 al 2', 'Carga el nivel 2 con la vida y la munición', 'Automática + partida'),
        ('Derrotar al Boss', 'Cinemática, combate y pantalla de victoria', 'Automática + partida'),
        ('Morir y reiniciar', 'Game Over y vuelta al Nivel 1 sin pasar por el menú', 'Automática'),
        ('Menú de inicio', 'Jugar, Opciones, Récords y Salir funcionan', 'Automática'),
        ('HUD en otra resolución', 'Los textos no se descolocan (16:9 y 20:9)', 'Capturas a 1920 × 1080 y 2400 × 1080'),
        ('Opciones y récords se guardan', 'Siguen al cerrar y abrir', 'Automática (PlayerPrefs)'),
    ]
    rows = [[str(i), e(q) if '<' not in q else q, r, OK, PEND, o] for i, (q, r, o) in enumerate(tests, 1)]
    page(band('06', 'Pruebas y optimización', 'Con el juego en el móvil') + h2('6.1 Tabla de pruebas') + table(
        ['N.º', 'Qué se prueba', 'Resultado esperado', 'PC', 'Android', 'Observaciones'], rows, 'tight', ['5%', '25%', '28%', '6%', '11%', '25%']) + f'''
<p class="small">PC: comprobado con las pruebas automáticas de Unity (EditMode y PlayMode, todas en verde) y jugando la build de Windows. {medir('Android: pendiente')} En el PC de clase el emulador se cuelga al iniciar los gráficos (GPU Intel HD 4600 sin Vulkan); la columna Android se marca jugando el APK en un móvil ARM64.</p>''')

    page(h2('6.2 Rendimiento antes y después de optimizar') + '<p>Se mide en el momento más exigente: la pelea con el Boss en su fase 2 (abanicos, anillo y enemigos restantes).</p>' + table(
        ['Medida', 'Antes', 'Después'], [
            ['FPS en el momento más exigente (móvil)', medir('__ FPS'), medir('__ FPS')],
            ['Tamaño del APK', '33,9 MB (build del 03/12)', APK_AFTER],
            ['Batches en la pelea con el Boss (Profiler)', medir('__'), medir('__')],
        ], widths=['44%', '28%', '28%']) + table(
        ['Optimización aplicada', 'Por qué', 'Efecto observado'], [
            ['Pool de balas (<code>ProjectilePool</code>) en vez de Instantiate / Destroy', 'El Boss dispara hasta 12 balas a la vez', 'Sin picos del recolector de basura al disparar'],
            ['Máximo de enemigos vivos (3 / 5) y spawner parado en la arena', 'Limita IA, físicas y dibujado', 'Carga estable en toda la partida'],
            ['GPU Instancing en los materiales y pocos materiales compartidos', 'Muchas piezas iguales (cajas, paredes, balas)', 'Menos draw calls'],
            ['Solo la luz direccional da sombras; luces puntuales sin sombra', 'Las sombras son lo más caro en móvil', 'Menos coste de GPU'],
            ['Música en Vorbis comprimido y texturas pequeñas', 'Reducir el tamaño del APK y la memoria', 'APK de unos 34 MB'],
            ['Fuente de números estática (SDF) y HUD de partida apagado fuera del juego', 'Sin regenerar el atlas ni reconstruir el Canvas cada frame', 'Menos trabajo de UI'],
        ], 'tight', ['36%', '34%', '30%']) + h2('6.3 Conclusión') + f'''
<p>En PC el juego cumple todos los requisitos del apartado 05: dos niveles, Boss, menús completos, controles de teclado y guardado (los FPS de PC se anotan con el mismo contador). En Android el APK cumple el formato (ARM64, API 26, horizontal, icono propio, 34,5 MB) y los controles táctiles están dentro de la zona segura; {medir('falta medir los FPS y marcar la columna Android en un móvil real')}. Si no llegara a 30 FPS, bajaría la escala de render de URP al 80 % y quitaría las sombras en móvil.</p>''')

    # ---------------------------------------------------------------- 07 inspiración y extras
    page(band('07', 'Inspiración, cinemáticas y extras', 'Mientras desarrollas') + h2('7.1 Inspiración y competencia') + table(
        ['Juego', 'Qué tiene en común con el mío', 'En qué se diferencia el mío'], [
            ['<b>Alien Shooter</b> (Sigma Team, 2003)', 'Vista isométrica, oleadas de criaturas en un complejo industrial y munición que hay que vigilar', 'Partidas cortas de dos niveles, Boss con fases y controles táctiles'],
            ['<b>Dead Nation</b> (Housemarque, 2010)', 'Oscuridad, luces de colores que guían al jugador y apuntado con ratón o stick', 'Sin linterna ni mejoras de armas; la tensión viene de la munición y del Boss'],
            ['<b>Enter the Gungeon</b> (Dodge Roll, 2016)', 'Jefes con patrones de balas (abanicos y anillos) que se esquivan', 'Se esquiva saltando (las balas pasan por debajo) en lugar de rodar; un único jefe'],
        ], 'tight', ['24%', '40%', '36%']) + h2('7.2 Cinemáticas') + table(
        ['Campo', 'Tu cinemática'], [
            ['Nombre', 'Presentación del Boss'],
            ['Cuándo aparece', 'Al entrar en la arena del Nivel 2 (trigger <code>BossArenaTrigger</code>)'],
            ['Duración', '4,5 segundos'],
            ['Formato', 'Tiempo real: la cámara del juego viaja hasta el Boss y vuelve, con franjas negras y textos de UI (<code>BossIntro</code>)'],
            ['¿Se puede saltar?', 'Sí, con Esc o Intro en PC y tocando la pantalla o Atrás en Android (tras 0,4 s, para no saltarla sin querer)'],
            ['Estado', '<b>Implementada</b>'],
        ], widths=['26%', '74%']) + h3('Storyboard') + '<div class="row three sb">' + ''.join(
        f'<figure><img src="{cap(n, width=900)}"><figcaption><b>Viñeta {k} · {d}</b><br>{t}</figcaption></figure>' for k, n, d, t in [
            (1, '13_cine_1', '1,2 s', 'Se cierra la compuerta, suena la sirena y aparecen las franjas negras; la cámara deja al Player y viaja hacia el Boss.'),
            (2, '13_cine_2', '1,6 s', 'El Núcleo Mutado queda en el centro y aparece su nombre, «NÚCLEO MUTADO», en ámbar.'),
            (3, '13_cine_3', '1,7 s', '«¡Prepárate!»: la cámara vuelve al Player, se quitan las franjas, ruge el Boss y empieza su música.'),
        ]) + '</div>')

    page(h2('7.3 Material extra y mejoras futuras') + table(
        ['Desbloqueable', 'Cómo se consigue', 'Dónde se ve en el juego', 'Estado'], [
            ['<b>Visor de veterano</b>: el visor del Player pasa de cian a ámbar', 'Derrotar al Boss una vez', 'En el Player en todas las partidas siguientes, y el menú avisa «Visor de veterano desbloqueado»', '<b>Implementado</b>'],
            ['<b>Modo Pesadilla</b>: enemigos con ×1,5 de vida y sin cajas en la arena', 'Ganar en menos de 5 minutos', 'Botón PESADILLA en el menú de inicio', 'Planificado'],
            ['<b>Tabla de récords con nombre</b>', 'Entrar en el top 5', 'Teclado en pantalla en Victoria para escribir tres letras', 'Planificado'],
        ], 'tight', ['30%', '20%', '36%', '14%']) + '''
<p>El juego recuerda lo desbloqueado con <b>PlayerPrefs</b>, igual que las opciones y los récords:</p>
<pre>// Al derrotar al Boss (GameController.Victory)
Unlocks.UnlockVeteran();            // PlayerPrefs.SetInt("umbra.veterano", 1)

// Al crear el Player (VeteranVisor.Start)
if (Unlocks.Veteran) visor.SetPropertyBlock(ambar);

// En el menú (UnlockLabel.OnEnable)
label.SetActive(Unlocks.Veteran);</pre>
<h3>Mejoras futuras</h3>
<ol>
<li><b>Un tercer sector</b> con un enemigo nuevo que se esconda tras las cajas: alargaría la partida sin repetir situaciones.</li>
<li><b>Vibración y tamaño de los táctiles en Opciones</b>: mejor accesibilidad en móviles pequeños o grandes.</li>
<li><b>Publicarlo en Google Play</b> con logros: daría un motivo para volver además del récord.</li>
</ol>''')

    page(band('08', 'Planificación e historial', 'Al empezar y siempre') + h2('8.1 Hitos del proyecto') + table(
        ['Sesión', 'Qué tendré jugable', '¿Cumplido?', 'Si no, por qué'], [
            ['1', 'GDD apartados 1–4 y 8; Player que se mueve, cámara isométrica y disparo (Hitos 1 y 2)', OK, ''],
            ['2', 'Vida, recargas, Tirador y Corredor, respawn', OK, ''],
            ['3', 'Dos niveles, Boss con fases, menú, pausa, reinicio y sonido (entrega 005, 03/12)', OK, ''],
            ['4', 'Android, pruebas, optimización y vídeo', 'Parcial', 'APK, vídeo y pruebas en PC hechos; en el emulador de clase el APK se cuelga (GPU sin Vulkan). Falta probar en un móvil.'],
            ['5', 'Interfaz (DI 006): flujo, wireframes, Opciones, Récords, salto, cinemática y GDD final', OK, ''],
        ], 'tight', ['9%', '47%', '12%', '32%']) + h2('8.2 Historial de versiones del GDD') + table(
        ['Versión', 'Fecha', 'Qué cambió', 'Por qué'], [
            ['1.0', '03/12/2026', 'Primera versión (GDD.md de la entrega 005): flujo, controles, mecánicas, HUD, sonido y licencias', 'Inicio del proyecto final'],
            ['1.1', '03/12/2026', 'Se mantiene la vista isométrica en vez del 2.5D lateral; el Player se mueve por el suelo con Y congelada', 'Decisión del autor: encaja mejor con el estilo «survival»'],
            ['1.2', '09/12/2026', 'Interfaz (DI 006): ocho pantallas, Opciones y Récords, confirmación al salir, salto, textos ≥ 32 px, paleta y fuentes, wireframes en Figma', 'La tarea de DI y la revisión entre compañeros'],
            ['1.3', '09/12/2026', 'Capturas finales junto a cada wireframe, cinemática del Boss, visor de veterano, botones táctiles más grandes, plantilla completa', 'Versión final para PMDM y DI'],
        ], 'tight', ['10%', '14%', '48%', '28%']) + f'''
<div class="endcard"><img src="{icon}"><div><div class="t1 small-t">LEVEL COMPLETE</div><p>Mismo PDF en las dos tareas: <b>004_PMYDM_GDD_Redondo_Orillan_Miguel.pdf</b> (PMDM) y <b>006_DDI_GDD_Redondo_Orillan_Miguel.pdf</b> (DI). Figma: <a href="{FIGMA_URL}">{FIGMA_URL}</a></p></div></div>''')


def h3(t):
    return f'<h3>{e(t)}</h3>'


# Recortes de las capturas (x0, y0, x1, y1) a 1920 × 1080.
CROPS = {
    'player': (800, 340, 1160, 660),
    'enemies': (230, 420, 1130, 1020),
    'boss': (1200, 0, 1770, 380),
    'boss_cine': (480, 130, 1440, 770),
}
APK_AFTER = '34,5 MB (build del 09/12, con la interfaz 006)'


CSS = f'''
@font-face {{ font-family: "Liberation Sans"; src: url("fonts/LiberationSans.ttf"); }}
@font-face {{ font-family: "Roboto Mono"; src: url("fonts/RobotoMono-Bold.ttf"); font-weight: 700; }}
@page {{ size: A4; margin: 0; }}
* {{ box-sizing: border-box; }}
html, body {{ margin: 0; background: #444; }}
body {{ font-family: "Liberation Sans", Arial, sans-serif; color: {HUESO}; font-size: 9.6pt; line-height: 1.38; }}
.page {{ width: 210mm; height: 297mm; padding: 13mm 14mm 16mm; margin: 0 auto 6mm; background: {NEGRO}; position: relative; overflow: hidden;
        page-break-after: always; break-after: page; }}
.page:last-child {{ page-break-after: auto; }}
.page::before {{ content: ""; position: absolute; left: 0; top: 0; bottom: 0; width: 3.2mm; background: {ROJO}; }}
.foot {{ position: absolute; left: 14mm; right: 14mm; bottom: 7mm; display: flex; justify-content: space-between; font-size: 7.6pt; color: {SUAVE};
        border-top: 0.3mm solid {GRAFITO}; padding-top: 1.6mm; }}
.foot .pn {{ font-family: "Roboto Mono"; color: {AMBAR}; }}
.band {{ display: flex; align-items: baseline; gap: 4mm; background: {ROJO}; color: {NEGRO}; margin: -1mm 0 4mm; padding: 3mm 5mm; border-radius: 1.5mm; }}
.band .num {{ font-family: "Roboto Mono"; font-weight: 700; font-size: 20pt; }}
.band .bt {{ font-weight: 700; font-size: 15pt; letter-spacing: .02em; text-transform: uppercase; }}
.band .when {{ margin-left: auto; font-weight: 700; font-size: 7.6pt; text-transform: uppercase; letter-spacing: .08em; }}
h2 {{ color: {CIAN}; font-size: 13.5pt; margin: 4mm 0 2mm; letter-spacing: .01em; }}
h3 {{ color: {AMBAR}; font-size: 10.5pt; margin: 3mm 0 1.6mm; }}
p {{ margin: 0 0 2.2mm; }}
b {{ color: #FFFFFF; }}
a {{ color: {CIAN}; }}
code, .mono {{ font-family: "Roboto Mono", monospace; font-size: .86em; color: {AMBAR}; }}
pre {{ font-family: "Roboto Mono", monospace; font-size: 7.6pt; background: {GRAFITO}; color: {HUESO}; padding: 2.6mm 3.4mm; border-radius: 1.5mm;
       border-left: 1mm solid {CIAN}; margin: 2mm 0; white-space: pre-wrap; }}
table {{ width: 100%; border-collapse: collapse; margin: 1.6mm 0 3mm; font-size: 8.6pt; }}
th {{ background: {GRAFITO}; color: {CIAN}; text-align: left; padding: 1.5mm 2mm; font-weight: 700; border-bottom: .5mm solid {CIAN}; }}
td {{ padding: 1.4mm 2mm; vertical-align: top; border-bottom: .25mm solid #2A2F37; }}
tbody tr:nth-child(even) td {{ background: #121418; }}
table.tight {{ font-size: 8pt; }}
table.tight td {{ padding: 1.1mm 1.8mm; }}
.small {{ font-size: 7.8pt; color: {SUAVE}; }}
.note, .q {{ font-size: 8.8pt; }}
.q {{ border-left: 1mm solid {AMBAR}; padding-left: 3mm; }}
.callout {{ border: .4mm solid {CIAN}; border-radius: 1.5mm; padding: 2.4mm 3.4mm; background: #0F1A1E; }}
.scaler {{ border: .4mm solid {AMBAR}; border-radius: 1.5mm; padding: 2.4mm 3.4mm; background: #1D1709; }}
.ok {{ color: {CIAN}; font-weight: 700; font-size: 10pt; }}
.no {{ color: {ROJO}; font-weight: 700; font-size: 10pt; }}
.medir {{ display: inline-block; color: {AMBAR}; border: .3mm dashed {AMBAR}; border-radius: 1mm; padding: 0 1.4mm; font-size: .92em; }}
figure {{ margin: 1.5mm 0 2.5mm; }}
figure img {{ width: 100%; display: block; border-radius: 1mm; border: .3mm solid #2A2F37; }}
figcaption {{ font-size: 7.6pt; color: {SUAVE}; margin-top: 1mm; }}
figure.mid img {{ width: 72%; margin: 0 auto; }}
figure.mid figcaption {{ text-align: center; }}
figure.guide img {{ width: 100%; }}
.row {{ display: flex; gap: 4mm; align-items: flex-start; }}
.row.two > * {{ flex: 1 1 0; min-width: 0; }}
.row.three > * {{ flex: 1 1 0; min-width: 0; }}
.col40 {{ flex: 0 0 40%; }}
.col60 {{ flex: 1 1 0; }}
.checks {{ margin: 1mm 0 0; padding-left: 5mm; font-size: 9pt; }}
.checks li {{ margin-bottom: 1.2mm; }}
ol {{ padding-left: 5mm; margin: 1mm 0 2mm; }}
.pair {{ margin-bottom: 3.5mm; padding-bottom: 2.5mm; border-bottom: .3mm solid {GRAFITO}; }}
.pair:last-child {{ border-bottom: none; }}
.pair h3 {{ margin-top: 0; }}
.pair figure {{ margin: 0 0 1mm; }}
table.notes {{ font-size: 7.4pt; margin: 1mm 0 1.4mm; }}
table.notes td {{ padding: .7mm 1.4mm; border-bottom: .2mm solid #22262c; }}
table.notes tr:nth-child(even) td {{ background: transparent; }}
td.mk {{ width: 5mm; color: #FFFFFF; font-weight: 700; text-align: center; background: #C2185B !important; border-radius: 50%; }}
.anc {{ color: #F06292; font-weight: 700; }}
.change {{ font-size: 8.4pt; margin: 0; }}
.change b {{ color: {AMBAR}; }}
.pal td {{ vertical-align: middle; }}
.sw {{ display: inline-block; width: 15mm; height: 8mm; border-radius: 1mm; border: .3mm solid #555; }}
.pv {{ display: inline-block; width: 8mm; text-align: center; font-weight: 700; border-radius: .8mm; border: .2mm solid #444; margin-right: 1.2mm; }}
img.sb {{ width: 100%; border-radius: 1mm; display: block; }}
.sb figcaption {{ font-size: 8pt; color: {HUESO}; }}
.tree {{ margin: 0; font-size: 7.4pt; }}
.coverpage {{ padding: 0; }}
.coverpage::before {{ width: 0; }}
.cover {{ height: 100%; padding: 16mm 16mm 12mm; background: radial-gradient(ellipse at 70% 30%, #2a0b0a 0%, {NEGRO} 62%); position: relative; }}
.kicker {{ font-size: 8pt; text-transform: uppercase; letter-spacing: .14em; color: {SUAVE}; }}
.logo {{ display: flex; align-items: center; gap: 6mm; margin-top: 10mm; }}
.logo img {{ width: 34mm; height: 34mm; border-radius: 3mm; border: .4mm solid {ROJO}; }}
.t1 {{ font-size: 64pt; font-weight: 700; color: {ROJO}; line-height: .95; letter-spacing: .02em; }}
.t2 {{ font-size: 22pt; font-weight: 700; color: #FFF; letter-spacing: .08em; }}
.lema {{ margin-top: 6mm; font-size: 13pt; color: {HUESO}; }}
.gdd {{ margin-top: 4mm; font-family: "Roboto Mono"; font-weight: 700; color: {AMBAR}; letter-spacing: .3em; font-size: 10pt; }}
.hero {{ width: 100%; margin-top: 6mm; border-radius: 2mm; border: .4mm solid {GRAFITO}; }}
table.ficha {{ margin-top: 6mm; font-size: 9.2pt; }}
table.ficha th {{ width: 34%; background: {GRAFITO}; color: {CIAN}; border-bottom: .25mm solid #2A2F37; }}
table.ficha td {{ background: #121418; }}
.cov-foot {{ position: absolute; left: 16mm; right: 16mm; bottom: 10mm; }}
.endcard {{ display: flex; gap: 5mm; align-items: center; margin-top: 8mm; border: .4mm solid {ROJO}; border-radius: 2mm; padding: 4mm; }}
.endcard img {{ width: 24mm; border-radius: 2mm; }}
.small-t {{ font-size: 24pt; }}
@media print {{ html, body {{ background: {NEGRO}; }} .page {{ margin: 0; }} }}
'''


def render():
    fonts = OUT / 'fonts'
    fonts.mkdir(parents=True, exist_ok=True)
    shutil.copy(ROOT / 'Assets' / 'TextMesh Pro' / 'Fonts' / 'LiberationSans.ttf', fonts / 'LiberationSans.ttf')
    shutil.copy(ROOT / 'Assets' / 'Fonts' / 'RobotoMono-Bold.ttf', fonts / 'RobotoMono-Bold.ttf')
    out = []
    for i, (body, cls) in enumerate(pages, 1):
        foot = '' if cls == 'coverpage' else f'<div class="foot"><span>UMBRA: Protocolo Cero · GDD v{VERSION} · {AUTOR}</span><span class="pn">{i:02d}</span></div>'
        out.append(f'<section class="page {cls}">{body}{foot}</section>')
    doc = (f'<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>GDD · UMBRA: Protocolo Cero</title>'
           f'<style>{CSS}</style></head><body>{"".join(out)}</body></html>')
    path = OUT / 'GDD_UMBRA.html'
    path.write_text(doc, encoding='utf-8')
    return path


def export(path, make_pdf=True):
    from playwright.sync_api import sync_playwright
    with sync_playwright() as p:
        browser = p.chromium.launch(channel='msedge')
        pg = browser.new_page(viewport={'width': 900, 'height': 1200})
        pg.goto(path.resolve().as_uri())
        pg.wait_for_load_state('networkidle')
        pg.evaluate('document.fonts.ready')
        over = pg.evaluate('''() => [...document.querySelectorAll('.page')].map((p, i) => {
            const foot = p.querySelector('.foot');
            const limit = foot ? foot.getBoundingClientRect().top : p.getBoundingClientRect().bottom;
            let max = 0;
            for (const el of p.querySelectorAll('*')) {
              if (el.closest('.foot')) continue;
              const r = el.getBoundingClientRect();
              if (r.height > 0) max = Math.max(max, r.bottom);
            }
            return [i + 1, Math.round(max - limit)];
        }).filter(x => x[1] > -2)''')
        for n, px in over:
            print(f'DESBORDA página {n}: {px} px')
        if make_pdf:
            pdf = OUT / 'GDD_UMBRA.pdf'
            pg.emulate_media(media='print')
            pg.pdf(path=str(pdf), print_background=True, prefer_css_page_size=True)
            print('PDF', pdf, round(pdf.stat().st_size / 1e6, 1), 'MB')
        browser.close()
    return over


if __name__ == '__main__':
    if '--apk' in sys.argv:
        APK_AFTER = sys.argv[sys.argv.index('--apk') + 1]
    build()
    p = render()
    print('HTML', p, len(pages), 'páginas')
    export(p, make_pdf='--no-pdf' not in sys.argv)
