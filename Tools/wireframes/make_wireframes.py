"""Genera los wireframes (grises y anotados), el diagrama de flujo y la guía de estilo
de UMBRA como SVG editables para importar en Figma (arrastrar al lienzo), y una versión
«solo pantalla» de cada wireframe para exportar a PNG a 1x.

Las cajas usan las mismas medidas que UmbraScenes.cs (lienzo de referencia 1920×1080,
Match = 1): lo que se ve aquí es lo que construye el juego.

Uso:  python Tools/wireframes/make_wireframes.py  → Builds/Figma/*.svg
"""
import html
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Builds', 'Figma')
OUT = os.path.normpath(OUT)
FONT = "Arimo, 'Liberation Sans', Arial, sans-serif"
MONO = "'Roboto Mono', Consolas, monospace"

# Grises del wireframe y un único color de anotación (no es del juego).
BG = '#EDEDED'
SCENE = '#D4D4D4'
PANEL = '#A8A8A8'
PANEL_D = '#8A8A8A'
BTN = '#9A9A9A'
BTN_P = '#5E5E5E'
INK = '#1E1E1E'
INK_S = '#4A4A4A'
ANN = '#C2185B'


def esc(s):
    return html.escape(s, quote=True)


class Svg:
    def __init__(self, w, h, title):
        self.w, self.h, self.title = w, h, title
        self.parts = []

    def add(self, s):
        self.parts.append(s)

    def group(self, name, inner):
        self.add(f'<g id="{esc(name)}">{"".join(inner)}</g>')

    def render(self, bg='#FFFFFF'):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" '
                f'viewBox="0 0 {self.w} {self.h}"><title>{esc(self.title)}</title>'
                f'<rect id="Fondo" x="0" y="0" width="{self.w}" height="{self.h}" fill="{bg}"/>'
                + ''.join(self.parts) + '</svg>')


def rect(x, y, w, h, fill=PANEL, stroke=INK_S, sw=2, rx=10, dash=None, op=None, name=None):
    d = f' stroke-dasharray="{dash}"' if dash else ''
    o = f' fill-opacity="{op}"' if op is not None else ''
    s = f' stroke="{stroke}" stroke-width="{sw}"' if stroke else ''
    n = f' id="{esc(name)}"' if name else ''
    return f'<rect{n} x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}"{o}{s}{d}/>'


def text(x, y, s, size=32, weight=400, fill=INK, anchor='start', font=FONT, name=None):
    n = f' id="{esc(name)}"' if name else ''
    return (f'<text{n} x="{x}" y="{y}" font-family="{font}" font-size="{size}" font-weight="{weight}" '
            f'fill="{fill}" text-anchor="{anchor}">{esc(s)}</text>')


def ctext(x, y, w, h, s, size=32, weight=700, fill=INK, font=FONT):
    return text(x + w / 2, y + h / 2 + size * 0.35, s, size, weight, fill, 'middle', font)


def lines(x, y, rows, size=32, weight=400, fill=INK, anchor='start', gap=1.25, font=FONT):
    return ''.join(text(x, y + i * size * gap, r, size, weight, fill, anchor, font) for i, r in enumerate(rows))


def placeholder(x, y, w, h, label, name='Escenario'):
    return (f'<g id="{name}">' + rect(x, y, w, h, SCENE, '#B5B5B5', 2, 0)
            + f'<line x1="{x}" y1="{y}" x2="{x + w}" y2="{y + h}" stroke="#BDBDBD" stroke-width="3"/>'
            + f'<line x1="{x + w}" y1="{y}" x2="{x}" y2="{y + h}" stroke="#BDBDBD" stroke-width="3"/>'
            + text(x + w - 130, y + 220, label, 30, 700, '#8F8F8F', 'end') + '</g>')


def button(x, y, w, h, label, primary=False, disabled=False, name=None, size=None):
    fill = BTN_P if primary else BTN
    txt = '#FFFFFF' if primary else INK
    dash = '10 8' if disabled else None
    op = 0.45 if disabled else None
    sz = size or (44 if primary else 40)
    return (f'<g id="{esc(name or "Boton " + label)}">' + rect(x, y, w, h, fill, INK_S, 2, 12, dash, op)
            + ctext(x, y, w, h, label, sz, 700, txt if not disabled else '#6A6A6A') + '</g>')


def circle_btn(cx, cy, r, label, size, name):
    return (f'<g id="{esc(name)}"><circle cx="{cx}" cy="{cy}" r="{r}" fill="{PANEL}" stroke="{INK_S}" stroke-width="2"/>'
            + text(cx, cy + size * 0.35, label, size, 700, INK, 'middle') + '</g>')


def marker(n, x, y):
    return (f'<g id="Nota {n}"><circle cx="{x}" cy="{y}" r="24" fill="{ANN}"/>'
            + text(x, y + 10, str(n), 28, 700, '#FFFFFF', 'middle') + '</g>')


def safe_zone(w, h):
    s = ''
    for x in (0, w - 100):
        s += rect(x, 0, 100, h, ANN, ANN, 2, 0, '12 8', 0.10)
    s += text(50, h / 2, 'ZONA SEGURA 100 px', 22, 700, ANN, 'middle').replace(
        '<text ', f'<text transform="rotate(-90 50 {h / 2})" ')
    s += text(w - 50, h / 2, 'ZONA SEGURA 100 px', 22, 700, ANN, 'middle').replace(
        '<text ', f'<text transform="rotate(-90 {w - 50} {h / 2})" ')
    return f'<g id="Zona segura">{s}</g>'


def dim(x1, y1, x2, y2, label, side=0):
    """Cota con texto (anotación de medidas)."""
    mx, my = (x1 + x2) / 2, (y1 + y2) / 2
    return (f'<g id="Cota {esc(label)}"><line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{ANN}" stroke-width="3"/>'
            f'<circle cx="{x1}" cy="{y1}" r="5" fill="{ANN}"/><circle cx="{x2}" cy="{y2}" r="5" fill="{ANN}"/>'
            + rect(mx - len(label) * 7.5 - 10, my - 20 + side, len(label) * 15 + 20, 34, '#FFFFFF', ANN, 2, 6)
            + text(mx, my + 7 + side, label, 24, 700, ANN, 'middle') + '</g>')


# ------------------------------------------------------------------ pantallas

def hud(W, level, sector, boss=False, touch=False, alerts=True):
    s = []
    s.append('<g id="PanelJugador">' + rect(100, 40, 600, 200, PANEL, INK_S, 2, 12)
             + text(124, 86, 'VIDA', 32, 700, INK)
             + rect(124, 98, 552, 56, '#7A7A7A', INK_S, 2, 8)
             + rect(128, 102, 380, 48, '#5E5E5E', None, 0, 6)
             + ctext(124, 98, 552, 56, '72 / 100', 38, 700, '#FFFFFF', MONO)
             + text(124, 196, 'MUNICIÓN', 32, 700, INK)
             + text(360, 222, '12 / 36', 60, 700, INK, font=MONO) + '</g>')
    if alerts:
        s.append('<g id="PanelAvisos">' + rect(100, 256, 600, 112, PANEL_D, INK_S, 2, 12, '12 8', 0.6)
                 + text(124, 300, '¡Vida baja! Busca un botiquín', 36, 700, INK)
                 + text(124, 346, 'Recarga con R', 36, 700, INK) + '</g>')
    cx = W / 2
    s.append('<g id="TextoNivel">' + rect(cx - 280, 36, 560, 110, 'none', '#8F8F8F', 2, 8, '8 6')
             + text(cx, 86, level, 44, 700, INK, 'middle') + text(cx, 128, sector, 32, 700, INK_S, 'middle') + '</g>')
    px = W - 100 - 120
    s.append('<g id="BotonPausa">' + rect(px, 40, 120, 120, BTN, INK_S, 2, 12)
             + rect(px + 33, 72, 18, 56, INK, None, 0, 2) + rect(px + 69, 72, 18, 56, INK, None, 0, 2) + '</g>')
    if boss:
        bx = cx - 350
        s.append('<g id="PanelBoss">' + rect(bx, 920, 700, 120, PANEL, INK_S, 2, 12)
                 + text(cx, 966, 'NÚCLEO MUTADO', 36, 700, INK, 'middle')
                 + rect(bx + 20, 978, 660, 48, '#7A7A7A', INK_S, 2, 8) + rect(bx + 24, 982, 430, 40, '#5E5E5E', None, 0, 6) + '</g>')
    if touch:
        s.append('<g id="TouchControls">'
                 + f'<g id="Joystick"><circle cx="260" cy="880" r="160" fill="{PANEL}" fill-opacity="0.7" stroke="{INK_S}" stroke-width="2"/>'
                 + f'<circle cx="260" cy="880" r="70" fill="{BTN}" stroke="{INK_S}" stroke-width="2"/>'
                 + text(260, 890, 'MOVER', 28, 700, INK, 'middle') + '</g>'
                 + circle_btn(W - 220, 920, 120, 'DISPARAR', 40, 'BotonDisparar')
                 + circle_btn(W - 469, 935, 105, 'SALTAR', 34, 'BotonSaltar')
                 + circle_btn(W - 220, 671, 105, 'RECARGAR', 32, 'BotonRecargar') + '</g>')
    return s


def screen(W, kind):
    """Devuelve (lista de capas, lista de marcadores (n, x, y))."""
    H = 1080
    L = [placeholder(0, 0, W, H, 'ESCENARIO 3D (cámara isométrica) · llega al borde')]
    M = []
    if kind == 'inicio':
        L.append('<g id="Franja oscura">' + rect(0, 0, 1100, H, '#9A9A9A', None, 0, 0, op=0.55) + '</g>')
        L.append('<g id="Cabecera">' + text(110, 260, 'UMBRA', 190, 700, INK)
                 + text(116, 360, 'PROTOCOLO CERO', 64, 700, INK)
                 + lines(118, 420, ['Shooter de horror industrial con vista isométrica.',
                                    'Cruza dos sectores y destruye al Núcleo Mutado.'], 32, 400, INK_S) + '</g>')
        L.append('<g id="Botonera">' + button(118, 505, 560, 104, 'JUGAR', True, name='BotonJugar')
                 + button(118, 633, 560, 88, 'OPCIONES', name='BotonOpciones')
                 + button(118, 745, 560, 88, 'RÉCORDS', name='BotonRecords')
                 + button(118, 857, 560, 88, 'SALIR', name='BotonSalir')
                 + rect(108, 495, 580, 124, 'none', ANN, 4, 16, None) + text(700, 568, 'foco (Selected)', 24, 700, ANN) + '</g>')
        L.append('<g id="Controles">' + lines(118, 994, ['PC  WASD: mover · Ratón: apuntar · J/clic: disparar · R: recargar · Espacio: saltar · Esc: pausa',
                                                         'Android  Joystick: mover · DISPARAR · RECARGAR · SALTAR · II o Atrás: pausa'], 32, 400, INK_S) + '</g>')
        M = [(1, 80, 120), (2, 720, 520), (3, 80, 970), (4, 1080, 60), (5, W - 300, 540)]
    elif kind in ('nivel1', 'nivel2', 'tactil'):
        lvl, sec = ('NIVEL 2', 'LABORATORIO DEL NÚCLEO') if kind == 'nivel2' else ('NIVEL 1', 'SECTOR DE CONTENCIÓN')
        L += hud(W, lvl, sec, boss=kind == 'nivel2', touch=kind == 'tactil', alerts=True)
        L.append(f'<g id="Player"><circle cx="{W / 2}" cy="560" r="34" fill="#7A7A7A" stroke="{INK_S}" stroke-width="2"/>'
                 + text(W / 2, 630, 'Player', 26, 700, INK_S, 'middle') + '</g>')
        M = [(1, 730, 60), (2, 730, 290), (3, W / 2 + 280, 70), (4, W - 250, 60)]
        if kind == 'nivel2':
            M.append((5, W / 2 + 410, 940))
        if kind == 'tactil':
            M += [(5, 470, 760), (6, W - 600, 640)]
    elif kind in ('pausa', 'opciones', 'victoria', 'gameover', 'records'):
        L.append('<g id="Fondo oscuro (Stretch)">' + rect(0, 0, W, H, '#6E6E6E', None, 0, 0, op=0.7) + '</g>')
        title = {'pausa': 'PAUSA', 'opciones': 'OPCIONES', 'victoria': 'VICTORIA', 'gameover': 'GAME OVER', 'records': 'RÉCORDS'}[kind]
        L.append('<g id="Titulo">' + text(960, 238, title, 110, 700, '#FFFFFF', 'middle') + '</g>')
        if kind == 'pausa':
            L.append('<g id="Recordatorio controles">' + lines(960, 305, ['PC  WASD: mover · Ratón: apuntar · J/clic: disparar · R: recargar · Espacio: saltar · Esc: pausa',
                                                                           'Android  Joystick: mover · DISPARAR · RECARGAR · SALTAR · II o Atrás: pausa'], 32, 400, '#F2F2F2', 'middle') + '</g>')
            L.append('<g id="Botonera">' + button(680, 432, 560, 96, 'Continuar', True) + button(680, 552, 560, 96, 'Opciones')
                     + button(680, 672, 560, 96, 'Reiniciar') + button(680, 792, 560, 96, 'Menú') + '</g>')
            M = [(1, 640, 200), (2, 120, 300), (3, 1290, 470), (4, 1780, 120)]
        elif kind == 'opciones':
            rows = [('Volumen de la música', 'slider', '80 %'), ('Volumen de los efectos', 'slider', '100 %'),
                    ('Mostrar botones táctiles', 'toggle', 'NO'), ('Pantalla completa', 'toggle', 'SÍ')]
            g = ''
            for i, (label, kind2, val) in enumerate(rows):
                y = 288 + i * 120
                g += f'<g id="Fila {esc(label)}">' + rect(310, y, 1300, 104, PANEL, INK_S, 2, 12) + text(350, y + 66, label, 40, 400, INK)
                if kind2 == 'slider':
                    pct = 0.8 if i == 0 else 1.0
                    g += rect(870, y + 42, 480, 20, '#7A7A7A', None, 0, 10) + rect(870, y + 42, 480 * pct, 20, '#4A4A4A', None, 0, 10)
                    g += f'<circle cx="{870 + 30 + 420 * pct}" cy="{y + 52}" r="30" fill="#FFFFFF" stroke="{INK_S}" stroke-width="2"/>'
                    g += text(1570, y + 68, val, 44, 700, INK, 'end', MONO)
                else:
                    on = val == 'SÍ'
                    g += rect(870, y + 16, 140, 72, '#7A7A7A', INK_S, 2, 12)
                    if on:
                        g += rect(870 + 140 - 72, y + 24, 64, 56, '#4A4A4A', None, 0, 10)
                    g += text(1040, y + 68, val, 44, 700, INK)
                g += '</g>'
            if True:
                g += rect(300, 278, 1320, 124, 'none', ANN, 4, 16) + text(1630, 346, 'foco', 24, 700, ANN)
            L.append('<g id="Filas">' + g + '</g>')
            L.append(button(680, 792, 560, 96, 'Volver', True))
            L.append(text(960, 962, 'Flechas: elegir y cambiar · Intro: aceptar · Esc: volver', 32, 400, '#F2F2F2', 'middle'))
            M = [(1, 700, 200), (2, 260, 340), (3, 1290, 830), (4, 400, 952)]
        elif kind in ('victoria', 'gameover'):
            sub = 'Núcleo destruido. ¡Sector limpio!' if kind == 'victoria' else 'Te alcanzó la contaminación.'
            L.append(text(960, 329, sub, 40, 400, '#F2F2F2', 'middle'))
            L.append('<g id="Datos partida">' + text(960, 404, '9.340 puntos · 4:12 · 21 enemigos' if kind == 'victoria' else '1.400 puntos · 2:05 · 14 enemigos', 40, 400, '#FFFFFF', 'middle', MONO)
                     + rect(660, 423, 600, 70, 'none', '#FFFFFF', 2, 8, '8 6') + text(960, 476, '¡Nuevo récord!', 52, 700, '#FFFFFF', 'middle') + '</g>')
            if kind == 'victoria':
                L.append('<g id="Botonera">' + button(680, 532, 560, 96, 'Volver a jugar', True) + button(680, 652, 560, 96, 'Récords')
                         + button(680, 772, 560, 96, 'Menú') + '</g>')
            else:
                L.append('<g id="Botonera">' + button(680, 532, 560, 96, 'Reiniciar', True) + button(680, 652, 560, 96, 'Menú') + '</g>')
                L.append(text(1260, 590, 'bloqueados 1 s', 24, 700, ANN) )
            M = [(1, 600, 200), (2, 600, 410), (3, 1290, 570), (4, 1780, 120)]
        elif kind == 'records':
            widths = [180, 300, 220, 380, 320]
            heads = ['Puesto', 'Puntos', 'Tiempo', 'Resultado', 'Fecha']
            data = [['» 1', '9.340', '4:12', 'Victoria', '09/12/2026'], ['2', '3.150', '4:51', 'Nivel 2', '09/12/2026'],
                    ['3', '1.400', '2:40', 'Nivel 1', '09/12/2026'], ['4', '600', '1:15', 'Nivel 1', '09/12/2026']]
            g = ''
            x = 260
            for i, hd in enumerate(heads):
                g += text(x + (30 if i == 3 else widths[i] / 2), 322, hd, 36, 700, '#F2F2F2', 'start' if i == 3 else 'middle')
                x += widths[i]
            for r in range(5):
                y = 350 + r * 92
                g += f'<g id="FilaRecord{r + 1}">' + rect(260, y, 1400, 80, PANEL if r % 2 == 0 else PANEL_D, INK_S if r < 4 else '#8F8F8F', 2, 10, None if r < 4 else '8 6', None if r < 4 else 0.4)
                if r < 4:
                    x = 260
                    for i, v in enumerate(data[r]):
                        g += text(x + (30 if i == 3 else widths[i] / 2), y + 54, v, 40, 700 if r == 0 else 400, INK,
                                  'start' if i == 3 else 'middle', FONT if i == 3 else MONO)
                        x += widths[i]
                else:
                    g += text(960, y + 54, '(fila vacía: no se muestra)', 28, 400, INK_S, 'middle')
                g += '</g>'
            L.append('<g id="Tabla">' + g + '</g>')
            L.append('<g id="Botonera">' + button(380, 852, 560, 96, 'Volver', True) + button(980, 852, 560, 96, 'Borrar récords') + '</g>')
            M = [(1, 700, 200), (2, 220, 320), (3, 220, 400), (4, 1580, 900)]
    return L, M


NOTES = {
    'inicio': [
        ('Cabecera: título, subtítulo y lema', 'Ancla: Top Left', 'Gestalt: proximidad (tres líneas = un bloque) y jerarquía por tamaño 190 / 64 / 32 px.'),
        ('Botonera JUGAR · OPCIONES · RÉCORDS · SALIR', 'Ancla: Top Left', 'Gestalt: semejanza (mismo ancho y forma), proximidad (24 px), continuidad (borde izquierdo común). JUGAR, rojo y más alto: figura principal.'),
        ('Recordatorio de controles PC / Android', 'Ancla: Bottom Left', 'Gestalt: región común con la franja; lejos de la botonera para que no parezca un botón.'),
        ('Franja oscura', 'Ancla: Stretch vertical + Left (de arriba abajo)', 'Gestalt: figura-fondo y región común. Fondo: llega al borde.'),
        ('Escenario 3D', 'Cámara (no es UI)', 'Fondo de borde a borde; en 20:9 se ve más escenario.'),
    ],
    'nivel1': [
        ('Panel del jugador: VIDA (barra + «72 / 100») y MUNICIÓN «12 / 36»', 'Ancla: Top Left (100, −40)', 'Gestalt: región común (un panel), proximidad (cada etiqueta sobre su valor), semejanza (VIDA y MUNICIÓN con el mismo estilo). Cifras en Roboto Mono, más grandes.'),
        ('Avisos («¡Vida baja! Busca un botiquín», «Recarga con R»)', 'Ancla: Top Left, debajo del panel', 'Gestalt: continuidad (misma columna que el panel). Solo aparece si hay aviso; la vida baja además parpadea.'),
        ('Nivel y sector', 'Ancla: Top Center', 'Gestalt: simetría (centrado, lejos de lo que se mira en combate) y proximidad (nivel + sector).'),
        ('Botón de pausa 120×120', 'Ancla: Top Right (−100, −40)', 'Gestalt: figura-fondo (aislado en la esquina). También vale con ratón.'),
    ],
    'nivel2': [
        ('Panel del jugador (igual que en Nivel 1)', 'Ancla: Top Left', 'Gestalt: región común, proximidad, semejanza. Mismo sitio en los dos niveles.'),
        ('Avisos', 'Ancla: Top Left', 'Gestalt: continuidad con el panel.'),
        ('Nivel 2 · Laboratorio del Núcleo', 'Ancla: Top Center', 'Color del sector en el juego (rojo); aquí, gris.'),
        ('Pausa', 'Ancla: Top Right', 'Gestalt: figura-fondo.'),
        ('Vida del Boss (solo en su arena)', 'Ancla: Bottom Center (0, 40)', 'Gestalt: proximidad (nombre + barra), región común. Abajo y centrada: no tapa al Boss ni choca con el HUD del jugador.'),
    ],
    'pausa': [
        ('Título PAUSA', 'Ancla: Middle Center', 'Jerarquía: 110 px.'),
        ('Recordatorio de controles', 'Ancla: Middle Center', 'Gestalt: proximidad con el título (contexto de la pantalla).'),
        ('Continuar · Opciones · Reiniciar · Menú', 'Ancla: Middle Center', 'Gestalt: semejanza y proximidad (24 px). Continuar primero, rojo y con el foco: la acción más probable. Menú pide confirmación.'),
        ('Fondo oscuro de borde a borde', 'Ancla: Stretch (los 4 lados)', 'Gestalt: figura-fondo. El juego se ve congelado detrás.'),
    ],
    'opciones': [
        ('Título OPCIONES', 'Ancla: Middle Center', ''),
        ('4 filas: etiqueta | control | valor', 'Ancla: Middle Center', 'Gestalt: región común (cada fila es un panel), semejanza (mismo alto) y alineación en columnas. El valor va escrito (80 %, SÍ/NO): no depende del color.'),
        ('Volver', 'Ancla: Middle Center', 'Vuelve a la pantalla de origen (Inicio o Pausa).'),
        ('Ayuda de teclado', 'Ancla: Middle Center', 'Recuerda flechas / Intro / Esc.'),
    ],
    'victoria': [
        ('Título VICTORIA', 'Ancla: Middle Center', 'En el juego, cian (color «limpio»).'),
        ('Puntos · tiempo · enemigos y «¡Nuevo récord!»', 'Ancla: Middle Center', 'Gestalt: proximidad (resultado junto al título).'),
        ('Volver a jugar · Récords · Menú', 'Ancla: Middle Center', 'Semejanza + proximidad. Bloqueados 1 s al aparecer.'),
        ('Fondo oscuro', 'Ancla: Stretch', 'Figura-fondo.'),
    ],
    'gameover': [
        ('Título GAME OVER', 'Ancla: Middle Center', 'En el juego, rojo.'),
        ('Resultado y récord (si lo hay)', 'Ancla: Middle Center', 'Proximidad con el título.'),
        ('Reiniciar · Menú', 'Ancla: Middle Center', 'Reiniciar va al Nivel 1 sin pasar por el menú. Botones bloqueados 1 s: no se reintenta sin querer con J, clic o Intro.'),
        ('Fondo oscuro', 'Ancla: Stretch', 'Figura-fondo.'),
    ],
    'records': [
        ('Título RÉCORDS', 'Ancla: Middle Center', ''),
        ('Cabecera de columnas', 'Ancla: Middle Center', 'Gestalt: alineación/continuidad (cada dato bajo su cabecera).'),
        ('5 filas (componente «fila de récords»)', 'Ancla: Middle Center', 'Semejanza + región común; filas alternas más oscuras. La partida recién jugada lleva «»» y negrita (no solo color).'),
        ('Volver · Borrar récords', 'Ancla: Middle Center', 'Borrar está desactivado si no hay récords y pide pulsar dos veces.'),
    ],
    'tactil': [
        ('Panel del jugador', 'Ancla: Top Left', 'Igual que en 16:9: el HUD no cambia de tamaño (Match = alto).'),
        ('Avisos', 'Ancla: Top Left', ''),
        ('Nivel', 'Ancla: Top Center', 'Se recoloca en el centro del lienzo de 2400.'),
        ('Pausa 120×120', 'Ancla: Top Right', 'Se pega a la derecha (zona segura de 100 px).'),
        ('Joystick (320×320, pomo 140)', 'Ancla: Bottom Left (260, 200)', 'Gestalt: proximidad (moverse a la izquierda, separado de las acciones).'),
        ('DISPARAR 240 · SALTAR 210 · RECARGAR 210', 'Ancla: Bottom Right', 'Gestalt: proximidad (acciones juntas bajo el pulgar derecho) y tamaño = importancia. ≥120×120, 24 px entre ellos, 40 px del borde inferior, dentro de la zona segura.'),
    ],
}


def board(name, title, W, kind, extra=None):
    H = 1080
    L, M = screen(W, kind)
    scr = ''.join(L) + safe_zone(W, H) + ''.join(marker(*m) for m in M)
    if extra:
        scr += extra
    # Solo pantalla (para PNG 1x).
    only = Svg(W, H, title)
    only.add(f'<g id="{esc(title)}">{scr}</g>')
    with open(os.path.join(OUT, 'png_src', name + '.svg'), 'w', encoding='utf-8') as f:
        f.write(only.render(BG))
    # Tablero: pantalla + notas.
    NW = 900
    b = Svg(W + NW + 120, H + 160, title)
    b.add(text(0, 70, title, 48, 700, INK))
    b.add(f'<g id="Pantalla {esc(title)}" transform="translate(0 120)">' + rect(0, 0, W, H, BG, INK, 2, 0) + scr + '</g>')
    y = 180
    notes = [text(W + 80, y, 'Anotaciones', 36, 700, INK)]
    y += 50
    for i, (block, anchor, gestalt) in enumerate(NOTES[kind], 1):
        notes.append(marker(i, W + 104, y + 14))
        notes.append(text(W + 145, y + 24, block, 26, 700, INK))
        y += 38
        notes.append(text(W + 145, y + 20, anchor, 24, 700, ANN))
        y += 34
        if gestalt:
            for ln in wrap(gestalt, 62):
                notes.append(text(W + 145, y + 20, ln, 24, 400, INK_S))
                y += 32
        y += 18
    tail = ['Zona segura: 100 px a izquierda y derecha para HUD y botones;',
            'los fondos llegan al borde. Texto mínimo: 32 px a 1920×1080.']
    for ln in tail:
        notes.append(text(W + 80, y + 20, ln, 24, 400, ANN))
        y += 32
    b.add('<g id="Anotaciones">' + ''.join(notes) + '</g>')
    with open(os.path.join(OUT, name + '.svg'), 'w', encoding='utf-8') as f:
        f.write(b.render())


def wrap(s, n):
    out, cur = [], ''
    for w in s.split():
        if len(cur) + len(w) + 1 > n:
            out.append(cur)
            cur = w
        else:
            cur = (cur + ' ' + w).strip()
    if cur:
        out.append(cur)
    return out


# ------------------------------------------------------------------ flujo

def flow():
    W, H = 2660, 1720
    g = Svg(W, H, 'Flujo de pantallas')
    g.add(text(60, 70, 'Flujo de pantallas · UMBRA: Protocolo Cero', 44, 700, INK))
    g.add(text(60, 112, 'Cada flecha: acción en PC / acción en Android. Opciones y Récords vuelven a la pantalla desde la que se abrieron.', 26, 400, INK_S))
    nodes = {
        'records': (330, 300, 340, 120, 'RÉCORDS'),
        'inicio': (330, 760, 340, 120, 'INICIO'),
        'salir': (330, 1260, 240, 90, 'Cerrar juego'),
        'nivel1': (950, 760, 380, 120, 'NIVEL 1'),
        'nivel2': (1550, 760, 380, 120, 'NIVEL 2 y BOSS'),
        'opciones': (750, 1260, 340, 120, 'OPCIONES'),
        'pausa': (1250, 1260, 340, 120, 'PAUSA'),
        'confirm': (750, 1520, 340, 110, '¿Volver al menú?'),
        'cine': (1600, 520, 360, 90, 'Cinemática del Boss'),
        'victoria': (2250, 300, 340, 120, 'VICTORIA'),
        'gameover': (2250, 1260, 340, 120, 'GAME OVER'),
    }
    g.add('<defs><marker id="flecha" viewBox="0 0 12 12" refX="11" refY="6" markerWidth="12" markerHeight="12" orient="auto-start-reverse">'
          f'<path d="M0,0 L12,6 L0,12 z" fill="{INK}"/></marker></defs>')
    g.add('<g id="Partida">' + rect(700, 640, 1100, 240, 'none', INK_S, 3, 20, '14 10')
          + text(720, 866, 'PARTIDA (juego en marcha)', 24, 700, INK_S) + '</g>')
    for key, (cx, cy, w, h, label) in nodes.items():
        fill = '#5E5E5E' if key in ('inicio',) else ('#FFFFFF' if key == 'salir' else '#D4D4D4')
        col = '#FFFFFF' if key == 'inicio' else INK
        rx = 45 if key == 'salir' else 14
        g.add(f'<g id="Nodo {esc(label)}">' + rect(cx - w / 2, cy - h / 2, w, h, fill, INK, 3, rx, '10 6' if key in ('confirm', 'cine') else None)
              + ctext(cx - w / 2, cy - h / 2, w, h, label, 28 if key in ('salir', 'cine') else 34, 700, col) + '</g>')

    def edge(pts, label, sub, lx, ly, both=False, dashed=False):
        d = 'M' + ' L'.join(f'{x},{y}' for x, y in pts)
        start = ' marker-start="url(#flecha)"' if both else ''
        da = ' stroke-dasharray="10 8"' if dashed else ''
        w = max(len(label) * 13.5, len(sub) * 11.2) + 28
        hh = 62 if sub else 38
        s = (f'<g id="Flecha {esc(label)}"><path d="{d}" fill="none" stroke="{INK}" stroke-width="3"{da} marker-end="url(#flecha)"{start}/>'
             + rect(lx - w / 2, ly - hh / 2, w, hh, '#FFFFFF', '#9A9A9A', 1.5, 8)
             + text(lx, ly - (6 if sub else -8), label, 24, 700, INK, 'middle'))
        if sub:
            s += text(lx, ly + 22, sub, 20, 400, INK_S, 'middle')
        g.add(s + '</g>')

    # Inicio
    edge([(500, 740), (760, 740)], 'JUGAR', 'Intro o clic / toque', 615, 690)
    edge([(240, 700), (240, 360)], 'RÉCORDS', 'Intro o clic / toque', 240, 600)
    edge([(420, 360), (420, 700)], 'Volver', 'Esc o Intro / Atrás o toque', 420, 470)
    edge([(330, 820), (330, 1215)], 'SALIR', 'Intro o clic / toque', 330, 1020)
    edge([(470, 820), (470, 1230), (580, 1230)], 'OPCIONES', 'Intro o clic / toque', 470, 1120)
    edge([(640, 1200), (640, 790), (500, 790)], 'Volver', 'Esc o Intro / Atrás o toque', 640, 960)
    # Partida
    edge([(1140, 740), (1360, 740)], 'Puerta de salida', 'automático (al llegar)', 1250, 690)
    edge([(1215, 880), (1215, 1200)], 'Pausar ↓ · Continuar ↑', 'Esc / II o Atrás · Esc / Atrás', 1215, 1010, both=True)
    edge([(1405, 1200), (1405, 880)], 'Reiniciar (va al Nivel 1)', 'Intro o clic / toque', 1565, 1110)
    edge([(1080, 1240), (920, 1240)], 'Opciones', 'Intro o clic / toque', 1000, 1180)
    edge([(920, 1290), (1080, 1290)], 'Volver (sigue en pausa)', 'Esc o Intro / Atrás o toque', 1000, 1345)
    edge([(1180, 1320), (1180, 1480), (920, 1480)], 'Menú', 'Intro o clic / toque', 1050, 1480)
    edge([(920, 1550), (1300, 1550), (1300, 1320)], 'Cancelar', 'Esc o Intro / Atrás o toque', 1110, 1550)
    edge([(580, 1520), (180, 1520), (180, 820)], 'Salir al menú', 'Intro o clic / toque', 380, 1520)
    edge([(1480, 700), (1480, 565)], 'Entrar en la arena', 'automático', 1462, 640)
    edge([(1720, 565), (1720, 700)], 'Fin (4,5 s) o saltar', 'Esc · Intro · toque', 1740, 604)
    # Fin de partida
    edge([(1700, 880), (1700, 1240), (2080, 1240)], 'Vida a 0', 'automático', 1890, 1240)
    edge([(2250, 1200), (2250, 840), (1800, 840)], 'Reiniciar (va al Nivel 1)', 'Intro o clic / toque · bloqueado 1 s', 2110, 950)
    edge([(1800, 700), (2180, 700), (2180, 360)], 'Boss derrotado', 'automático', 1990, 700)
    edge([(2080, 340), (1300, 340), (1300, 640)], 'Volver a jugar (Nivel 1)', 'Intro o clic / toque · bloqueado 1 s', 1690, 340)
    edge([(2200, 240), (2200, 170), (400, 170), (400, 240)], 'Récords', 'Intro o clic / toque', 1300, 170)
    edge([(500, 260), (2080, 260)], 'Volver', 'Esc o Intro / Atrás o toque', 1690, 260)
    edge([(2420, 300), (2560, 300), (2560, 1680), (100, 1680), (100, 730), (160, 730)], 'Menú', 'Intro o clic / toque', 1400, 1680)
    edge([(2420, 1290), (2480, 1290), (2480, 1620), (135, 1620), (135, 790), (160, 790)], 'Menú', 'Intro o clic / toque', 1700, 1620)
    g.add(text(60, H - 10, 'No hay callejones sin salida: desde cualquier pantalla se llega a Inicio y a la partida.', 24, 400, INK_S))
    with open(os.path.join(OUT, '00_Flujo.svg'), 'w', encoding='utf-8') as f:
        f.write(g.render())


# ------------------------------------------------------------------ guía de estilo

PALETTE = [
    ('Negro Umbra', '#0A080A', 'Fondos de pantallas y paneles (con transparencia)', 'Cielo / fondo de cámara'),
    ('Grafito', '#1F242B', 'Botón secundario, filas, ventanas', 'Paredes frías y arma'),
    ('Rojo contaminación', '#F23326', 'Título UMBRA, GAME OVER, vida, Nivel 2', 'Cristal rojo, cruz del botiquín'),
    ('Cian visor', '#59E6FF', 'Nivel 1, VICTORIA, relleno de deslizadores', 'Visor del Player, cristal cian'),
    ('Ámbar alerta', '#FFBF33', 'Munición, Boss, récords, avisos', 'Mira, franja de munición, núcleo del Boss'),
    ('Blanco hueso', '#F0F0F0', 'Texto y marco de foco', 'Cuerpo del Player'),
]


def style_guide(states_png=None):
    W, H = 2400, 2050
    g = Svg(W, H, 'Guía de estilo y componentes')
    g.add(text(60, 80, 'Guía de estilo · UMBRA: Protocolo Cero', 48, 700, INK))
    # Paleta
    g.add(text(60, 160, 'Paleta (6 colores, sacados de los materiales del juego)', 32, 700, INK))
    for i, (n, hx, use, mat) in enumerate(PALETTE):
        x = 60 + i * 385
        g.add(f'<g id="Color {esc(n)}">' + rect(x, 190, 360, 200, hx, '#555555', 2, 14)
              + text(x, 430, n, 28, 700, INK) + text(x, 466, hx, 26, 700, INK_S, font=MONO)
              + ''.join(text(x, 500 + k * 28, ln, 20, 400, INK_S) for k, ln in enumerate(wrap('Uso: ' + use, 34)))
              + ''.join(text(x, 570 + k * 28, ln, 20, 400, ANN) for k, ln in enumerate(wrap('Material: ' + mat, 34))) + '</g>')
    # Tipografía
    y0 = 680
    g.add(text(60, y0, 'Tipografía (2 fuentes libres, con ñ, tildes, ¿ y ¡)', 32, 700, INK))
    samples = [
        ('Liberation Sans Bold 190', 'UMBRA', 120, 700, FONT), ('Liberation Sans Bold 110', 'PAUSA · GAME OVER', 64, 700, FONT),
        ('Liberation Sans Bold 44/40', 'JUGAR · Opciones', 44, 700, FONT), ('Liberation Sans 32–40', '¿Volver al menú? ¡Sector limpio! Año, niño', 36, 400, FONT),
        ('Roboto Mono Bold 60/38', '12 / 36   72 / 100', 52, 700, MONO),
    ]
    y = y0 + 40
    for lab, smp, sz, wt, fam in samples:
        g.add(text(60, y + sz * 0.85, smp, sz, wt, INK, font=fam))
        g.add(text(1500, y + sz * 0.6, lab, 24, 700, ANN))
        y += sz + 36
    # Botón 5 estados
    y = 1300
    g.add(text(60, y, 'Botón principal: 5 estados', 32, 700, INK))
    st = [('Normal', '#8C140F', '#FFFFFF', False, 1.0, 1), ('Highlighted (ratón)', '#BB1B14', '#FFFFFF', False, 1.0, 1),
          ('Pressed', '#620E0A', '#E0E0E0', False, 1.0, 1), ('Selected (teclado)', '#8C140F', '#FFFFFF', True, 1.05, 1),
          ('Disabled', '#700F0C', '#FFFFFF', False, 1.0, 0.45)]
    for i, (lab, fill, tc, frame, sc, op) in enumerate(st):
        x = 60 + i * 460
        w, h = 400 * sc, 96 * sc
        bx, by = x + (400 - w) / 2, y + 40 + (96 - h) / 2
        s = f'<g id="Boton principal · {esc(lab)}" opacity="{op}">' + rect(bx, by, w, h, fill, None, 0, 12) + ctext(bx, by, w, h, 'JUGAR', 44, 700, tc)
        if frame:
            s += rect(bx - 10, by - 10, w + 20, h + 20, 'none', '#F0F0F0', 4, 16) + rect(bx - 14, by - 14, w + 28, h + 28, 'none', '#1E1E1E', 2, 18)
        s += '</g>'
        g.add(s + text(x + 200, y + 180, lab, 24, 700, INK, 'middle'))
    g.add(text(60, y + 225, 'Selected no depende del color: marco blanco de 4 px y botón un 5 % más grande. Disabled: 20 % más oscuro, 45 % de opacidad y no recibe foco.', 22, 400, INK_S))
    # Componentes
    y = 1590
    g.add(text(60, y, 'Componentes', 32, 700, INK))
    g.add('<g id="Componente Botón principal">' + rect(60, y + 30, 400, 96, '#8C140F', None, 0, 12) + ctext(60, y + 30, 400, 96, 'JUGAR', 44, 700, '#FFFFFF') + '</g>')
    g.add('<g id="Componente Botón secundario">' + rect(500, y + 30, 400, 88, '#1F242B', None, 0, 12) + ctext(500, y + 30, 400, 88, 'OPCIONES', 40, 700, '#FFFFFF') + '</g>')
    g.add('<g id="Componente Panel">' + rect(940, y + 30, 420, 200, '#0A080A', None, 0, 14, op=0.85) + text(964, y + 78, 'VIDA', 32, 700, '#C8CCD1')
          + rect(964, y + 92, 372, 48, '#D91F1A', None, 0, 8) + ctext(964, y + 92, 372, 48, '100 / 100', 34, 700, '#FFFFFF', MONO) + '</g>')
    g.add('<g id="Componente Botones táctiles">'
          + f'<circle cx="1530" cy="{y + 130}" r="100" fill="#1F242B" stroke="#B5B5B5" stroke-width="4"/>'
          + text(1530, y + 142, 'DISPARAR', 34, 700, '#FFFFFF', 'middle')
          + f'<circle cx="1720" cy="{y + 160}" r="70" fill="#1F242B" stroke="#B5B5B5" stroke-width="4"/>'
          + text(1720, y + 171, 'SALTAR', 28, 700, '#FFFFFF', 'middle') + '</g>')
    g.add('<g id="Componente Fila de récords">' + rect(1840, y + 60, 500, 80, '#1F242B', None, 0, 10)
          + text(1880, y + 114, '» 1', 36, 700, '#FFBF33', font=MONO) + text(1990, y + 114, '9.340', 36, 700, '#FFBF33', font=MONO)
          + text(2160, y + 114, 'Victoria', 34, 700, '#FFBF33') + '</g>')
    for x, lab in [(60, 'Botón principal'), (500, 'Botón secundario'), (940, 'Panel'), (1430, 'Botones táctiles'), (1840, 'Fila de récords')]:
        g.add(text(x, y + 280, lab, 24, 700, INK))
    g.add(text(60, H - 40, 'Rojo + cian + ámbar sobre negro: horror industrial (contaminación, laboratorio, alarma). Cifras en Roboto Mono para que no bailen al cambiar.', 24, 400, INK_S))
    with open(os.path.join(OUT, '11_Guia_estilo_y_componentes.svg'), 'w', encoding='utf-8') as f:
        f.write(g.render())


def main():
    os.makedirs(os.path.join(OUT, 'png_src'), exist_ok=True)
    flow()
    specs = [
        ('01_Inicio_16x9', '01 · Inicio · 16:9 (1920×1080)', 1920, 'inicio'),
        ('02_Nivel1_16x9', '02 · Nivel 1 · 16:9 (1920×1080)', 1920, 'nivel1'),
        ('03_Nivel2_Boss_16x9', '03 · Nivel 2 y Boss · 16:9 (1920×1080)', 1920, 'nivel2'),
        ('04_Pausa_16x9', '04 · Pausa · 16:9 (1920×1080)', 1920, 'pausa'),
        ('05_Opciones_16x9', '05 · Opciones · 16:9 (1920×1080)', 1920, 'opciones'),
        ('06_Victoria_16x9', '06 · Victoria · 16:9 (1920×1080)', 1920, 'victoria'),
        ('07_GameOver_16x9', '07 · Game Over · 16:9 (1920×1080)', 1920, 'gameover'),
        ('08_Records_16x9', '08 · Récords · 16:9 (1920×1080)', 1920, 'records'),
        ('09_Inicio_20x9', '09 · Inicio · 20:9 (2400×1080)', 2400, 'inicio'),
    ]
    for name, title, w, kind in specs:
        board(name, title, w, kind)
    W = 2400
    extra = (dim(W - 100, 1060, W, 1060, '100 px', -40) + dim(W - 340, 1040, W - 340, 1080, '40 px', 0)
             + dim(W - 364, 935, W - 340, 935, '24 px', -60) + dim(W - 220, 776, W - 220, 800, '24 px', 0)
             + dim(W - 340, 1000, W - 100, 1000, '240 px', -30))
    board('10_Nivel1_Tactil_20x9', '10 · Nivel 1 con controles táctiles · 20:9 (2400×1080)', 2400, 'tactil', extra)
    style_guide()
    print('SVG en', OUT)


if __name__ == '__main__':
    main()
