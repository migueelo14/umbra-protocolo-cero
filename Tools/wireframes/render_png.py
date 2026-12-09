"""Convierte SVG a PNG a 1x (mismo tamaño en píxeles que el SVG) con Edge/Chromium headless.
Uso: python Tools/wireframes/render_png.py <carpeta_svg> <carpeta_png>"""
import os
import re
import sys
from pathlib import Path

from playwright.sync_api import sync_playwright


def main(src, dst):
    os.makedirs(dst, exist_ok=True)
    files = sorted(Path(src).glob('*.svg'))
    with sync_playwright() as p:
        browser = p.chromium.launch(channel='msedge')
        for f in files:
            svg = f.read_text(encoding='utf-8')
            m = re.search(r'width="(\d+)" height="(\d+)"', svg)
            w, h = int(m.group(1)), int(m.group(2))
            page = browser.new_page(viewport={'width': w, 'height': h}, device_scale_factor=1)
            page.goto(f.resolve().as_uri())
            page.screenshot(path=str(Path(dst) / (f.stem + '.png')), clip={'x': 0, 'y': 0, 'width': w, 'height': h})
            page.close()
            print(f.stem, w, h)
        browser.close()


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
