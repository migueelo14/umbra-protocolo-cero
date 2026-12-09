"""PDF de la tarea 007_DDI_UI_Shooter (6-10 páginas) y hoja imprimible de las pruebas de uso.

Uso: python Tools/ui007/make_007.py            -> Builds/UI007/007_UI.html + .pdf + Hoja_pruebas.pdf
     python Tools/ui007/make_007.py --no-pdf   -> solo HTML

Lee las capturas del juego (Builds/Capturas), los wireframes del GDD (Builds/Figma/png_1x),
las capturas del editor que haces tú (Tools/ui007/capturas/), los fotogramas de la 005
(Tools/ui007/antes/), la prueba del paquete (Builds/Paquete) y los resultados de las pruebas
de uso (Tools/ui007/pruebas.json). Lo que falte sale en ámbar como «pendiente».
"""
import json
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'Tools' / 'gdd'))
import make_gdd as g  # noqa: E402

OUT = ROOT / 'Builds' / 'UI007'
g.OUT = OUT
g.IMG = OUT / 'img'
HERE = Path(__file__).resolve().parent
USER = HERE / 'capturas'      # capturas del editor de Unity (las haces tú)
ANTES = HERE / 'antes'        # fotogramas del vídeo de la 005
PKG = ROOT / 'Builds' / 'Paquete'
WIRE = ROOT / 'Builds' / 'Figma' / 'png_1x'
DATA = json.loads(Path(sys.argv[sys.argv.index('--datos') + 1] if '--datos' in sys.argv else HERE / 'pruebas.json').read_text(encoding='utf-8'))

AUTOR = 'Miguel Redondo Orillan'
BASE = '007_DDI_UI_Shooter_Redondo_Orillan_Miguel'
e, table, fig = g.e, g.table, g.fig
NEGRO, GRAFITO, ROJO, CIAN, AMBAR, HUESO = g.NEGRO, g.GRAFITO, g.ROJO, g.CIAN, g.AMBAR, g.HUESO
pages = []


def page(body, cls=''):
    pages.append((body, cls))


def band(num, title, ce):
    return g.band(num, title, ce)


def pend(t='pendiente'):
    return f'<span class="medir">{e(t)}</span>'


def cap(name, **kw):
    return g.cap(name, **kw)


def wire(name):
    return g.prep(WIRE / f'{name}.png', 'wf_' + name, width=1400, fmt='png')


def user_img(name, caption, how):
    """Captura del editor de Unity hecha a mano; si aún no está, un hueco con lo que hay que capturar."""
    for ext in ('png', 'jpg', 'jpeg'):
        src = USER / f'{name}.{ext}'
        if src.exists():
            return fig(g.prep(src, 'user_' + name, width=1400), caption)
    return (f'<div class="hole"><b>Captura pendiente</b> · <code>Tools/ui007/capturas/{name}.png</code><br>{how}</div>'
            f'<div class="small">{caption}</div>')


# ------------------------------------------------------------------ pruebas de uso

SUS_ITEMS = [
    'Creo que me gustaría jugar a este juego con frecuencia.',
    'Encontré el juego innecesariamente complejo.',
    'Pensé que el juego era fácil de usar.',
    'Creo que necesitaría ayuda de una persona con conocimientos técnicos para usarlo.',
    'Las funciones del juego (menú, pausa, opciones) estaban bien integradas.',
    'Pensé que había demasiadas incoherencias en el juego.',
    'Imagino que la mayoría de la gente aprendería a usarlo muy rápido.',
    'Encontré el juego muy incómodo de usar.',
    'Me sentí muy seguro/a usando el juego.',
    'Necesité aprender muchas cosas antes de poder manejarme con el juego.',
]
TAREAS = ['1. Empezar una partida desde el menú',
          '2. Pausar, volver a la partida y salir al menú',
          '3. Cambiar una opción (volumen) y comprobar que se guarda']


def sus_score(answers):
    if len(answers) != 10 or not all(isinstance(a, int) and 1 <= a <= 5 for a in answers):
        return None
    total = sum((a - 1) if i % 2 == 0 else (5 - a) for i, a in enumerate(answers))
    return total * 2.5


def sus_grade(s):
    return ('excelente' if s >= 85 else 'buena' if s >= 71 else 'aceptable' if s >= 68 else
            'por debajo de la media' if s >= 51 else 'mala')


# ------------------------------------------------------------------ contenido

def build():
    g.IMG.mkdir(parents=True, exist_ok=True)
    icon = g.prep(ROOT / 'Assets' / 'Textures' / 'Icon_UMBRA.png', 'icono', width=400, fmt='png')

    # 1. Portada ---------------------------------------------------------------
    page(f'''<div class="cover">
<div class="kicker">Desarrollo de Interfaces · 2.º DAM · primer trimestre · tarea 007_DDI_UI_Shooter</div>
<div class="logo"><img src="{icon}"><div><div class="t1">UMBRA</div><div class="t2">PROTOCOLO CERO</div></div></div>
<div class="lema">La interfaz de mi Shooter: estilo, pantallas, prefab de botón, paquete, pruebas de uso y mejoras.</div>
<img class="hero" src="{cap('01_inicio_16x9')}">
<table class="ficha"><tbody>
<tr><th>Alumno</th><td>{AUTOR}</td></tr>
<tr><th>Juego</th><td>UMBRA: Protocolo Cero · shooter isométrico de horror industrial (Unity 6000.6.1f1, URP, uGUI + TextMesh Pro)</td></tr>
<tr><th>Archivos entregados</th><td><code>{BASE}.pdf</code><br><code>{BASE}.unitypackage</code><br><code>{BASE}.mp4</code></td></tr>
<tr><th>Viene de</th><td>Tarea 005_PMYDM_Shooter (el juego) y GDD de la 006 (apartado 4: paleta, fuentes y wireframes)</td></tr>
</tbody></table>
<div class="cov-foot small">Captura: menú de inicio a 1920 × 1080, sacada del juego (Builds/Capturas/01_inicio_16x9.png).</div>
</div>''', 'coverpage')

    # 2. Mi estilo --------------------------------------------------------------
    pal = [
        (NEGRO, 'Negro Umbra', 'Fondos de pantallas y paneles'),
        (GRAFITO, 'Grafito', 'Botón secundario, paneles del HUD, botones táctiles'),
        (g.BOTON, 'Rojo botón', 'Botón principal (JUGAR, Continuar, Reiniciar)'),
        (ROJO, 'Rojo contaminación', 'Título UMBRA, GAME OVER, barra de vida'),
        (CIAN, 'Cian visor', 'Nivel 1, VICTORIA, deslizadores'),
        (AMBAR, 'Ámbar alerta', 'Munición, avisos, Boss, récord'),
        (HUESO, 'Blanco hueso', 'Texto y marco de foco'),
    ]
    sw = ''.join(f'<div class="swc"><div class="sw2" style="background:{h}"></div><b>{e(n)}</b><br><code>{h}</code><br>'
                 f'<span class="small">{e(u)}</span></div>' for h, n, u in pal)
    page(band('02', 'Mi estilo', 'CE1d') + f'''
<h2>Colores que usa el juego de verdad</h2>
<div class="swrow">{sw}</div>
<p class="small">Son los colores de los materiales y de la UI del proyecto (constantes de <code>UmbraScenes.cs</code>), los mismos que la paleta del GDD (apartado 4.3).
El texto blanco hueso sobre negro tiene un contraste de {g.ratio(HUESO, NEGRO):.1f} : 1 y el blanco sobre el rojo del botón, {g.ratio('#FFFFFF', g.BOTON):.1f} : 1 (WCAG pide 4,5 : 1).</p>
<h2>Fuentes</h2>
{table(['Fuente', 'Muestra', 'Dónde'], [
        ['<b>Liberation Sans</b> (Bold y Regular) · OFL', '<span style="font-size:15pt;font-weight:700">PAUSA · JUGAR</span> <span style="font-size:11pt">¿Volver al menú? Año, niño</span>', 'Títulos (110-190 px), botones (40-44 px) y textos (≥ 32 px a 1920 × 1080)'],
        ['<b>Roboto Mono Bold</b> · Apache 2.0', '<span class="mono" style="font-size:14pt;color:#FFBF33">12 / 36 · 100 / 100</span>', 'Cifras del HUD, resultados y récords: al ser monoespaciada, los números no bailan'],
    ], '', ['30%', '40%', '30%'])}
<h2>El estilo en tres frases</h2>
<p>UMBRA es un <b>horror industrial</b>: un complejo contaminado visto desde arriba, por eso la interfaz es oscura, sobria y con aspecto de terminal (negro y grafito, cifras en Roboto Mono). Los colores tienen significado: <b>lo frío es tuyo</b> (cian del visor, Nivel 1, victoria) y <b>lo cálido es peligro</b> (rojo de la contaminación y de la vida, ámbar de la munición y las alarmas). Se parece a <b>Alien Shooter</b> y <b>Dead Nation</b> (vista isométrica, oscuridad, luces de color que guían), con un HUD mínimo en las esquinas como Contra o Broforce.</p>
<h2>Menú y HUD: el mismo juego</h2>
<div class="row two">{fig(cap('01_inicio_16x9'), 'Menú de inicio.')}{fig(cap('02_nivel1_16x9'), 'HUD durante la partida (Nivel 1).')}</div>
<p class="q">Comparten la fuente, el negro/grafito con esquinas de 8 px, el rojo y el escenario 3D detrás. El panel del jugador usa el mismo grafito que los botones secundarios, y la pausa, el Game Over y la victoria usan los mismos botones (el prefab <b>BotonUmbra</b>).</p>''')

    # 3-4. Mis pantallas ----------------------------------------------------------
    screens = [
        ('Menú de inicio', '01_Inicio_16x9', '01_inicio_16x9', 'Título, acción principal JUGAR en rojo y tres secundarias apiladas a la izquierda; el escenario 3D se ve detrás.',
         'Igual que el wireframe. La franja oscura es semitransparente para que se vea el escenario, y arriba a la derecha sale «Visor de veterano desbloqueado» solo después de ganar.'),
        ('HUD 16:9 (1920 × 1080)', '02_Nivel1_16x9', '02_nivel1_16x9', 'Vida y munición arriba a la izquierda, nivel arriba en el centro y pausa arriba a la derecha: el centro queda libre.',
         'El nivel pasó a dos líneas (NIVEL 1 + sector): en una sola no cabía a 32 px. Los avisos solo aparecen cuando hacen falta.'),
        ('HUD 20:9 (2400 × 1080) con táctiles', '10_Nivel1_Tactil_20x9', '10_nivel1_tactil_20x9', 'Mismo HUD en un móvil alargado: el Canvas Scaler ajusta por el alto, así que lo que sobra de ancho es escenario.',
         'SALTAR y RECARGAR crecieron de 180 a 210 px y pasaron de blanco translúcido a grafito con aro claro: sobre el suelo claro no se leían.'),
        ('Pausa', '04_Pausa_16x9', '04_pausa_16x9', 'El juego se congela detrás del fondo oscuro; Continuar es la acción principal y debajo están los controles.',
         'Se añadieron Opciones y la confirmación de Menú. El título PAUSA se montaba sobre la vida: el HUD se oculta mientras hay una pantalla encima.'),
        ('Opciones', '05_Opciones_16x9', '05_opciones_16x9', 'Música y efectos con deslizador, táctiles y pantalla completa con interruptor SÍ/NO. Se guardan al momento.',
         'Igual que el wireframe; la fila con foco lleva el marco blanco y abajo se recuerda cómo se maneja con el teclado.'),
        ('Game Over', '07_GameOver_16x9', '07_gameover_16x9', 'Título rojo, una frase corta, el resultado y dos salidas: Reiniciar (principal) y Menú.',
         'El subtítulo se acortó («Te alcanzó la contaminación.») y los botones esperan 1 s para no reintentar sin querer.'),
        ('Victoria', '06_Victoria_16x9', '06_victoria_16x9', 'Título en cian, resultado en Roboto Mono, «¡Nuevo récord!» en ámbar y tres botones.',
         'El título pasó del verde de la 005 al cian de la paleta y se añadieron la línea de resultado y el botón Récords.'),
        ('Récords', '08_Records_16x9', '08_records_16x9', 'Top 5 con puesto, puntos, tiempo, resultado y fecha; la partida nueva se marca en ámbar.',
         'Se añadió en la 006 (no estaba en la 005). La fila destacada lleva «»» y negrita, no solo color.'),
    ]

    def pair(t, w, c, phrase, change):
        return (f'<div class="pr"><h3>{e(t)}</h3><div class="row two">{fig(wire(w), "Wireframe (GDD, Figma)")}'
                f'{fig(cap(c, width=1200), "Captura del juego")}</div>'
                f'<p class="change">{e(phrase)} <b>Qué cambió y por qué:</b> {e(change)}</p></div>')

    page(band('03', 'Mis pantallas', 'CE1b · CE1c · CE1d') + ''.join(pair(*s) for s in screens[:3]))
    page(''.join(pair(*s) for s in screens[3:6]))
    hud_rows = [
        ['Vida y munición', 'Arriba izquierda', OK2(), OK2()],
        ['Nivel y sector', 'Arriba centro (franja de 110 px)', OK2(), OK2()],
        ['Pausa II (120 × 120)', 'Arriba derecha', OK2(), OK2()],
        ['Avisos', 'Debajo del panel del jugador, solo cuando hacen falta', OK2(), OK2()],
        ['Barra del Boss', 'Abajo centro, solo en su arena', OK2(), OK2()],
        ['Joystick y botones táctiles', 'Esquinas inferiores, dentro de la zona segura de 100 px', '—', OK2()],
    ]
    page(''.join(pair(*s) for s in screens[6:]) + '<h3>Comprobación del HUD en 16:9 y 20:9</h3>' +
         table(['Elemento', 'Dónde está', '16:9', '20:9'], hud_rows, 'tight', ['30%', '50%', '10%', '10%']) +
         '<p class="small">Canvas Scaler: Scale With Screen Size, 1920 × 1080, Match = 1 (alto). En 20:9 el HUD mide lo mismo y queda pegado a sus esquinas; el centro nunca se tapa.</p>')

    # 5. Mi prefab de botón ----------------------------------------------------------
    n_buttons = 'todos los'
    page(band('04', 'Mi prefab de botón', 'CE1d · CE3a-CE3e · CE3h') + f'''
<div class="row two"><div>{user_img('u1_carpeta_prefabs', 'El prefab en la carpeta: <code>Assets/UmbraUI/BotonUmbra</code> y su variante <code>BotonUmbra_Secundario</code>.', 'Ventana Project abierta en Assets/UmbraUI (y Assets/Prefabs/UI con BotonTactil).')}</div>
<div>{fig(cap('16_estados_boton', crop=(0, 380, 1920, 700), width=1400), 'Los cinco estados del prefab en el juego (cada copia recibe su evento de verdad).')}
{table(['Estado', 'Color'], [['Normal', 'Rojo <code>#8C140F</code>, texto blanco'], ['Highlighted', '33 % más claro <code>#BB1B14</code>'], ['Pressed', '30 % más oscuro <code>#620E0A</code>'], ['Selected', 'Marco blanco de 4 px y un 5 % más grande'], ['Disabled', '45 % de opacidad y sin foco']], 'tight', ['30%', '70%'])}</div></div>
<h3>Ficha del prefab BotonUmbra</h3>
{table(['', ''], [
        ['<b>Herramienta</b> (CE3a)', 'Prefab Mode de Unity: doble clic en BotonUmbra abre el prefab solo; lo que cambias se aplica a todas sus instancias. En Figma lo mismo es un <b>componente</b> (Main component) con sus <b>instancias</b>, y el secundario sería una <b>variante</b>.'],
        ['<b>Propiedades</b> (CE3c)', 'Cada uso solo cambia el <b>Texto</b> (componente BotonUmbra), la posición, el tamaño y el On Click; el color, la fuente, los estados y el sonido vienen del prefab.'],
        ['<b>Eventos</b> (CE3d)', 'El mismo prefab hace una cosa distinta en cada pantalla: <code>BotonJugar</code> → <code>GameController.StartGame</code> (menú); <code>Boton_Continuar</code> → <code>GameController.Resume</code> (pausa).'],
        ['<b>Prueba</b> (CE3e)', f'¿Se ve igual en todas las pantallas? <b>Sí</b> ({n_buttons} botones de las tres escenas son instancias de BotonUmbra: prueba <code>PrefabBotonTests</code>).<br>¿Cambia de color al pasar el ratón? <b>Sí</b> (Highlighted, captura de arriba y vídeo).<br>¿Al pulsarlo hace lo que dice? <b>Sí</b> (JUGAR, Continuar, Reiniciar y SALIR en el vídeo; pruebas PlayMode).'],
    ], 'tight', ['20%', '80%'])}
<div class="row two"><div>{user_img('u2_inspector_jugar', 'Inspector de <b>BotonJugar</b> (menú): Texto «JUGAR» y On Click → GameController.StartGame.', 'Escena Menu, selecciona BotonJugar; que se vean BotonUmbra (Texto) y Button (On Click).')}</div>
<div>{user_img('u3_inspector_continuar', 'Inspector de <b>Boton_Continuar</b> (pausa): Texto «Continuar» y On Click → GameController.Resume.', 'Escena Nivel1, Canvas › PanelPausa › Boton_Continuar.')}</div></div>''')

    # 6. Segundo prefab y paquete --------------------------------------------------------
    pkg_list = (PKG / f'{BASE}.contenido.txt')
    contents = pkg_list.read_text(encoding='utf-8').split() if pkg_list.exists() else []
    contents_html = '<br>'.join(f'<code>{e(c)}</code>' for c in contents) if contents else pend('exporta el paquete')
    test_png = PKG / 'prueba_proyecto_vacio.png'
    test_fig = fig(g.prep(test_png, 'prueba_vacio', width=1400), 'Proyecto vacío (solo uGUI) con el paquete importado: tres botones del prefab y, tras pulsar JUGAR, su On Click escribe «Has pulsado JUGAR». Render del propio Unity.') if test_png.exists() else pend('prueba en proyecto vacío')
    size = f'{(PKG / (BASE + ".unitypackage")).stat().st_size / 1024:.0f} KB' if (PKG / (BASE + '.unitypackage')).exists() else '—'
    page(band('05', 'Segundo prefab y paquete', 'CE3f · CE3g · CE3h') + f'''
<h2>Segundo prefab: BotonTactil (Android)</h2>
<div class="row two"><div>{fig(cap('10_nivel1_tactil_20x9', crop=(1700, 560, 2400, 1080), width=900), 'Las tres instancias de BotonTactil en 20:9.')}</div>
<div><p>Círculo grafito con aro claro y la palabra de la acción (no un icono, para que se entienda sin aprenderlo). Al pulsarlo se pone rojo. Se usa tres veces con distinto texto, tamaño y acción: <b>DISPARAR</b> 240 px, <b>SALTAR</b> 210 px y <b>RECARGAR</b> 210 px (todos ≥ 120 px, 24 px entre ellos y dentro de la zona segura).</p>
<p class="small">Archivo: <code>Assets/Prefabs/UI/BotonTactil.prefab</code> · componente <code>TouchButton</code> (acción Fire, Jump o Reload).</p></div></div>
<h2>Cómo se usa el paquete</h2>
<p><code>{BASE}.unitypackage</code> ({size}) trae el prefab <b>BotonUmbra</b> y su variante <b>BotonUmbra_Secundario</b>, sus scripts (BotonUmbra, BotonSonido, FocusFrame), la fuente Liberation Sans con su licencia, la imagen de esquinas redondeadas UI_Panel.png y el sonido del clic. Se exportó con <b>Assets › Export Package</b> sobre <code>Assets/UmbraUI</code> con «Include dependencies».
Para usarlo: <b>Assets › Import Package › Custom Package…</b>, arrastrar BotonUmbra a un Canvas, escribir su Texto y añadir la acción en On Click. Si Unity pide «Import TMP Essentials», se acepta.</p>
<div class="row two"><div>{test_fig}</div><div><h3>Contenido del paquete</h3><div class="tree">{contents_html}</div></div></div>''')

    # 7. Pruebas de uso ------------------------------------------------------------------
    if DATA.get('modo') == 'recorrido':
        W = [
            ['1. Empezar una partida', 'JUGAR es el botón más grande, rojo y con el foco de inicio', 'Sí', 'Clic o Intro en JUGAR', 'Ninguno: es la acción principal y la primera que se lee.'],
            ['2. Pausar, volver y salir al menú', 'Esc o el botón II arriba a la derecha', 'Con dudas', 'Esc › Continuar; Esc › Menú › Salir al menú', 'En PC nada en pantalla dice que Esc pausa (solo está en el menú de inicio); el II se ve, pero quien juega con teclado no lo busca.'],
            ['3. Cambiar el volumen y comprobar que se guarda', 'OPCIONES en el menú y en la pausa', 'Con dudas', 'Opciones › arrastrar el deslizador › Volver', 'No hay ningún aviso de «guardado»: hay que salir y volver a entrar para comprobarlo.'],
        ]
        page(band('06', 'Pruebas de uso', 'CE4h') + f"""
<div class="callout"><b>Recorrido cognitivo (sin usuarios).</b> Todavía no he podido hacer las pruebas con personas. Mientras tanto, recorro yo las tres tareas del enunciado como lo haría alguien que abre el juego por primera vez, preguntándome en cada paso: ¿sabe qué tiene que hacer?, ¿ve el control?, ¿entiende la respuesta del juego? No hay tiempos ni cuestionario SUS porque no hay participantes: esos datos se añadirán cuando haga las pruebas reales con la hoja preparada (Hoja_pruebas_de_uso.pdf).</div>
{table(['Tarea', 'Qué ve el jugador', '¿Se consigue?', 'Pasos', 'Dónde puede dudar'], W, 'tight', ['17%', '23%', '10%', '20%', '30%'])}
<h3>Los tres problemas que salen del recorrido</h3>
<ol><li><b>La tecla de pausa no se ve durante la partida</b> en PC: solo aparece en el menú de inicio.</li>
<li><b>Opciones no confirma que se ha guardado</b>: el jugador no sabe si el cambio se queda.</li>
<li><b>Al empezar nadie explica los controles</b> (saltar con Espacio, recargar con R): hay que leerlos en el menú.</li></ol>
<p class="small">Plan de las pruebas reales: tres personas que no conozcan el juego, build de PC, sin ayuda; tabla de la hoja, tiempo por tarea y SUS al terminar.</p>""")
    else:
        people = DATA['personas']
        filled = [p for p in people if any(t.get('ok') for t in p['tareas'])]
        rows = []
        for p in people:
            for i, t in enumerate(p['tareas']):
                rows.append([e(p['id']) if i == 0 else '', TAREAS[i].split(' ', 1)[1],
                             e(t['ok']) if t['ok'] else pend('—'), e(f"{t['tiempo']} s") if t['tiempo'] else pend('—'),
                             e(t['nota']) if t['nota'] else pend('—')])
        scores = [(p['id'], sus_score(p['sus'])) for p in people]
        valid = [s for _, s in scores if s is not None]
        mean = sum(valid) / len(valid) if valid else None
        sus_rows = [[e(i), f'{s:.1f}' if s is not None else pend('—')] for i, s in scores]
        sus_rows.append(['<b>Media</b>', f'<b>{mean:.1f}</b> ({sus_grade(mean)})' if mean is not None else pend('—')])
        cost = ''.join(f'<li><b>{e(p["id"])}</b>: {e(p["lo_que_mas_costo"]) if p["lo_que_mas_costo"] else pend()}</li>' for p in people)
        probs = ''.join(f'<li>{e(x) if x else pend()}</li>' for x in DATA['problemas'])
        photo = DATA.get('foto')
        photo_html = fig(g.prep(ROOT / photo, 'foto_prueba', width=1000), 'Una de las pruebas.') if photo and (ROOT / photo).exists() else \
            '<div class="hole"><b>Foto pendiente</b> · pon la ruta en <code>pruebas.json › foto</code></div>'
        who = ', '.join(f'{e(p["id"])} ({e(p["perfil"])})' for p in people if p['perfil']) or pend('quién probó el juego')
        page(band('06', 'Pruebas de uso', 'CE4h') + ('<div class="ej">EJEMPLO DE MAQUETACIÓN · DATOS FICTICIOS · SUSTITUIR POR LOS DE LAS PRUEBAS REALES</div>' if DATA.get('ejemplo') else '') + f'''
    <p><b>Quién:</b> {who}. <b>Cuándo:</b> {e(DATA['fecha']) if DATA['fecha'] else pend('fecha')}. Juegan solos en la build de PC; yo solo miro y apunto, sin explicar nada. Tres tareas, una a una:</p>
    <ol>{''.join(f'<li>{e(t.split(" ", 1)[1])}.</li>' for t in TAREAS)}</ol>
    {table(['Persona', 'Tarea', '¿Lo consigue?', 'Tiempo', 'Dónde dudó o qué dijo'], rows, 'tight', ['12%', '30%', '13%', '9%', '36%'])}
    <div class="row two"><div><h3>Cuestionario SUS (0-100)</h3>{table(['Persona', 'Puntuación'], sus_rows, 'tight')}
    <p class="small">10 preguntas de 1 a 5. Impares: respuesta − 1; pares: 5 − respuesta; la suma × 2,5. Por encima de 68 es una usabilidad aceptable.</p></div>
    <div>{photo_html}</div></div>
    <h3>Lo que más le costó a cada persona</h3><ul class="checks">{cost}</ul>
    <h3>Los tres problemas más repetidos</h3><ol>{probs}</ol>''')

    # 8. Mejoras ------------------------------------------------------------------------
    done = [
        ('Pausa que se leía mal', g.prep(ANTES / '005_pausa.png', 'antes_pausa', width=1000), cap('04_pausa_16x9', width=1000),
         'En la 005 el título PAUSA se montaba sobre los controles y la vida seguía visible debajo. Ahora el HUD se oculta, los controles van en dos líneas y hay Opciones y confirmación al salir.'),
        ('Avisos de munición y vida', g.prep(ANTES / '005_municion.png', 'antes_municion', width=1000), cap('11_avisos_hud_16x9', width=1000),
         'Antes «RECARGA (R)» era pequeño, rojo y en mayúsculas. Ahora el aviso dice qué hacer («Recarga con R» o «Toca RECARGAR» en el móvil) a 36 px en ámbar, y aparece «¡Vida baja! Busca un botiquín».'),
        ('Botones táctiles que no se veían', g.prep(ANTES / '005_tactiles.png', 'antes_tactiles', width=1000), cap('10_nivel1_tactil_20x9', width=1000),
         'Antes eran blancos translúcidos y RECARGAR casi no se leía sobre el suelo claro. Ahora son el prefab BotonTactil: grafito con aro claro, 210-240 px y uno nuevo, SALTAR.'),
    ]
    rows_done = ''.join(f'<div class="ba"><h3>{e(t)}</h3><div class="row two">{fig(a, "Antes (vídeo de la 005)")}{fig(b, "Después (juego actual)")}</div>'
                        f'<p class="change">{e(txt)}</p></div>' for t, a, b, txt in done)
    page(band('07', 'Mejoras', 'CE4h') + f'''
<p class="small">Estas tres mejoras ya están hechas en el juego; salieron de revisar la interfaz con las reglas de la 006, antes de las pruebas de uso. Las pruebas dirán si hacen falta más.</p>
{rows_done}
<h3>Mejoras futuras (por importancia)</h3>
{table(['#', 'Mejora', 'Por qué', 'Coste'], [
        ['1', 'Tutorial de 10 s al empezar (mover, disparar, recargar, saltar)', 'Quien no ha jugado no sabe que se salta ni qué tecla recarga', 'Medio'],
        ['2', 'Vibración y tamaño de los táctiles en Opciones', 'Los móviles pequeños y las manos grandes necesitan otro tamaño', 'Poco'],
        ['3', 'Reasignar teclas en Opciones', 'Accesibilidad: zurdos y teclados de otros idiomas', 'Mucho'],
    ], 'tight', ['5%', '40%', '43%', '12%'])}''')


def OK2():
    return g.OK


EXTRA_CSS = f'''
.swrow {{ display: grid; grid-template-columns: repeat(7, 1fr); gap: 2.4mm; margin: 2mm 0 2mm; font-size: 7.6pt; }}
.sw2 {{ height: 13mm; border-radius: 1.2mm; border: .3mm solid #555; margin-bottom: 1.2mm; }}
.hole {{ border: .4mm dashed {AMBAR}; color: {AMBAR}; border-radius: 1.5mm; padding: 5mm 3mm; font-size: 8.2pt; text-align: center; min-height: 34mm;
         display: flex; flex-direction: column; justify-content: center; margin-bottom: 1mm; }}
.pr {{ margin-bottom: 2.4mm; padding-bottom: 1.6mm; border-bottom: .3mm solid {GRAFITO}; }}
.pr h3 {{ margin: 0 0 1mm; }}
.pr figure {{ margin: 0; }}
.pr figure img {{ height: 52mm; object-fit: contain; background: #000; }}
.ba {{ margin-bottom: 2mm; }}
.ba h3 {{ margin: 1mm 0 1mm; }}
.ba figure {{ margin: 0; }}
.ba figure img {{ height: 40mm; object-fit: cover; object-position: left top; }}
.tree {{ font-size: 7pt; line-height: 1.35; }}
.ej {{ background: #F23326; color: #000; font-weight: 700; text-align: center; padding: 2mm; margin-bottom: 2mm; border-radius: 1mm; }}
'''


def render():
    fonts = OUT / 'fonts'
    fonts.mkdir(parents=True, exist_ok=True)
    shutil.copy(ROOT / 'Assets' / 'TextMesh Pro' / 'Fonts' / 'LiberationSans.ttf', fonts / 'LiberationSans.ttf')
    shutil.copy(ROOT / 'Assets' / 'Fonts' / 'RobotoMono-Bold.ttf', fonts / 'RobotoMono-Bold.ttf')
    out = []
    for i, (body, cls) in enumerate(pages, 1):
        foot = '' if cls == 'coverpage' else f'<div class="foot"><span>UMBRA: Protocolo Cero · 007_DDI_UI_Shooter · {AUTOR}</span><span class="pn">{i:02d}</span></div>'
        out.append(f'<section class="page {cls}">{body}{foot}</section>')
    doc = (f'<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>007_DDI_UI_Shooter · UMBRA</title>'
           f'<style>{g.CSS}{EXTRA_CSS}</style></head><body>{"".join(out)}</body></html>')
    path = OUT / '007_UI.html'
    path.write_text(doc, encoding='utf-8')
    return path


def sheet():
    """Hoja imprimible (fondo blanco): guion del observador, tabla y SUS para cada persona."""
    rows = ''.join(f'<tr><td>{t}</td><td></td><td></td><td></td></tr>' for t in TAREAS)
    sus = ''.join(f'<tr><td>{i}</td><td>{e(q)}</td>' + ''.join('<td class="c">☐</td>' for _ in range(5)) + '</tr>'
                  for i, q in enumerate(SUS_ITEMS, 1))
    one = f'''<section class="p"><h1>UMBRA · Prueba de uso · Persona ____</h1>
<p><b>Perfil</b> (edad, ¿juega a videojuegos?, PC/móvil): ______________________________________ <b>Fecha</b>: ____________</p>
<p class="i">Para quien observa: no expliques nada. Lee cada tarea, cronometra y apunta dónde duda o qué dice. «¿Lo consigue?»: sí / con ayuda / no.</p>
<table><thead><tr><th style="width:36%">Tarea</th><th style="width:16%">¿Lo consigue?</th><th style="width:12%">Tiempo</th><th>Dónde dudó o qué dijo</th></tr></thead><tbody>{rows}</tbody></table>
<p><b>Lo que más le costó:</b> ____________________________________________________________________________</p>
<h2>Cuestionario SUS (lo rellena la persona al terminar)</h2>
<p class="i">Marca una casilla: 1 = totalmente en desacuerdo · 5 = totalmente de acuerdo.</p>
<table class="sus"><thead><tr><th>#</th><th>Afirmación</th><th>1</th><th>2</th><th>3</th><th>4</th><th>5</th></tr></thead><tbody>{sus}</tbody></table>
</section>'''
    css = '''@page { size: A4; margin: 12mm; } body { font-family: Arial, sans-serif; font-size: 10pt; color: #000; }
.p { page-break-after: always; } h1 { font-size: 15pt; margin: 0 0 3mm; } h2 { font-size: 12pt; margin: 5mm 0 2mm; }
table { width: 100%; border-collapse: collapse; } th, td { border: .3mm solid #444; padding: 2.2mm; vertical-align: top; }
th { background: #eee; text-align: left; } td { height: 11mm; } .sus td { height: auto; padding: 1.6mm; } .c { text-align: center; width: 7mm; }
.i { color: #444; font-size: 9pt; }'''
    path = OUT / 'Hoja_pruebas.html'
    path.write_text(f'<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><style>{css}</style></head><body>{one * 3}</body></html>', encoding='utf-8')
    return path


def export(path, pdf_name, check=True):
    from playwright.sync_api import sync_playwright
    with sync_playwright() as p:
        browser = p.chromium.launch(channel='msedge')
        pg = browser.new_page(viewport={'width': 900, 'height': 1200})
        pg.goto(path.resolve().as_uri())
        pg.wait_for_load_state('networkidle')
        pg.evaluate('document.fonts.ready')
        if check:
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
        pdf = OUT / pdf_name
        pg.emulate_media(media='print')
        pg.pdf(path=str(pdf), print_background=True, prefer_css_page_size=True)
        print('PDF', pdf, round(pdf.stat().st_size / 1e6, 1), 'MB')
        browser.close()


if __name__ == '__main__':
    if g.IMG.exists():
        shutil.rmtree(g.IMG)
    build()
    p = render()
    print('HTML', p, len(pages), 'páginas')
    if '--no-pdf' not in sys.argv:
        export(p, ('MAQUETA_EJEMPLO_' if DATA.get('ejemplo') else '') + BASE + '.pdf')
        export(sheet(), 'Hoja_pruebas_de_uso.pdf', check=False)
