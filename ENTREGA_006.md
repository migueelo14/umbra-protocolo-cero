# ENTREGA 006_DDI_GDD_Interfaz (y 004_PMYDM_GDD)

El mismo PDF se entrega dos veces:
- `Entrega/006_DDI_GDD_Redondo_Orillan_Miguel.pdf` (DI)
- `Entrega/004_PMYDM_GDD_Redondo_Orillan_Miguel.pdf` (PMDM)

## Lo que falta hacer a mano

1. **Figma** (https://www.figma.com/design/4Xs0qZPTkYFMwUNkOTytpe, equipo de «Ale»):
   - Renombra el archivo a `006_Redondo_Orillan_Shooter`.
   - Arrastra al lienzo los SVG de `Builds/Figma/`: `00_Flujo.svg`, los diez `01…10_*.svg` y `11_Guia_estilo_y_componentes.svg`. Cada uno entra como un frame con capas con nombre.
   - Comparte el archivo: Share › «Anyone with the link» › **can view**.
   - Para exportar un frame a PNG 1x: selecciona el frame › Export › PNG 1x. Ya están exportados en `Builds/Figma/png_1x/`.
2. **Móvil Android** (ARM64): instala `Builds/Android/UMBRA_ProtocoloCero.apk` y:
   - Marca la columna Android de la tabla 6.1.
   - Mide los FPS en la pelea con el Boss, antes y después (apartado 6.2).
   - Sustituye los recuadros ámbar «a medir» del PDF. Están en `Tools/gdd/make_gdd.py`: busca `medir(` y `PEND`.
3. Regenera el PDF y las copias con los dos nombres:
   ```
   python Tools/gdd/make_gdd.py
   ```
   Después copia `Builds/GDD/GDD_UMBRA.pdf` a `Entrega/` con los dos nombres.

## Cómo se regenera todo

| Paso | Comando |
|---|---|
| Escenas y prefabs | UMBRA › Reconstruir todo (o `UmbraContentBuilder.BuildFromCommandLine`) |
| Capturas 16:9 y 20:9, storyboard y mapas | test explícito `Umbra.Tests.CapturasInterfaz` → `Builds/Capturas` |
| Wireframes, flujo y guía de estilo (SVG) | `python Tools/wireframes/make_wireframes.py` → `Builds/Figma` |
| PNG a 1x | `python Tools/wireframes/render_png.py Builds/Figma/png_src Builds/Figma/png_1x` |
| GDD (HTML + PDF) | `python Tools/gdd/make_gdd.py` → `Builds/GDD` |

## Qué se añadió al juego en la 006

- **Salto** (Espacio / SALTAR): las balas enemigas pasan por debajo.
- **Opciones**: música, efectos, táctiles y pantalla completa. Se guardan con PlayerPrefs.
- **Récords**: top 5.
- **Confirmación** al volver al menú desde la pausa.
- **Avisos** de vida baja y munición.
- **Foco visible**: marco blanco y botón un 5 % más grande. Cada estado del botón tiene su color.
- **Bloqueo de 1 s** en Game Over y Victoria.
- **Textos de al menos 32 px**.
- **Fuente de números**: Roboto Mono.
- **Botones táctiles**:
  - Todos miden al menos 120 px.
  - Hay 24 px entre botones.
  - Quedan dentro de la zona segura de 100 px.
- **Cinemática «Presentación del Boss»**: dura 4,5 s y se salta con Esc, Intro o un toque.
- **Desbloqueable «Visor de veterano»**: al ganar una vez, el visor del Player pasa a ámbar.

Pruebas: `InterfazPlayTests` y `InterfazSetupTests`, además de las de la 005.
