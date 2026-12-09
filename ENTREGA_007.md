# ENTREGA 007_DDI_UI_Shooter

Hay que subir tres archivos a Teams, en `Entrega/`:

| Archivo | Se genera con |
|---|---|
| `007_DDI_UI_Shooter_Redondo_Orillan_Miguel.pdf` | `python Tools/ui007/make_007.py` → `Builds/UI007/` |
| `007_DDI_UI_Shooter_Redondo_Orillan_Miguel.unitypackage` | menú **UMBRA › Exportar paquete del botón (007)** → `Builds/Paquete/` |
| `007_DDI_UI_Shooter_Redondo_Orillan_Miguel.mp4` | `bash Tools/make_video_007.sh` → `Builds/Video007/` |

## Lo que tienes que hacer tú

### 1. Pruebas de uso
Es lo único que no se puede inventar.

1. Imprime `Builds/UI007/Hoja_pruebas_de_uso.pdf`. Trae una hoja por persona, con la tabla y el cuestionario SUS.
2. Busca **tres personas** que no conozcan el juego. Que jueguen solas en la build de PC (`Builds/Windows/UMBRA.exe`).
   - Tú no expliques nada: solo cronometra y apunta.
   - Las tareas son tres:
     1. Empezar una partida.
     2. Pausar, volver y salir al menú.
     3. Cambiar el volumen y comprobar que se guarda.
3. Al terminar, cada persona rellena el SUS.
4. Haz una foto o una captura de una de las pruebas y guárdala, por ejemplo en `Tools/ui007/foto_prueba.jpg`.
5. Pasa los datos a `Tools/ui007/pruebas.json`:
   - `ok`: sí / ayuda / no.
   - `tiempo`: en segundos.
   - `sus`: las 10 respuestas de 1 a 5.
   - `problemas`: los tres más repetidos.
   - `foto`: la ruta de la foto.
6. El PDF calcula solo la puntuación SUS de cada persona y la media.

### 2. Capturas del editor de Unity
Abre el proyecto. Con **Win + Mayús + S**, recorta solo la ventana de Unity y guarda las capturas en `Tools/ui007/capturas/` con estos nombres:

| Archivo | Qué se ve |
|---|---|
| `u1_carpeta_prefabs.png` | Ventana Project en `Assets/UmbraUI`, con `BotonUmbra` y `BotonUmbra_Secundario` |
| `u2_inspector_jugar.png` | Escena **Menu**, selecciona `BotonJugar`. El Inspector debe enseñar **Boton Umbra › Texto = JUGAR** y **Button › On Click → GameController.StartGame** |
| `u3_inspector_continuar.png` | Escena **Nivel1**, `Canvas › PanelPausa › Boton_Continuar` (actívalo un momento). El Inspector debe enseñar Texto = Continuar y On Click → GameController.Resume |

### 3. Paso 6 del vídeo (opcional)
Si a partir de las pruebas haces una mejora, graba unos 15 s enseñándola (Win + Alt + R) y guarda el vídeo como `Builds/Video007/parte6_mejora.mp4`.

También puedes grabar tú el paso 5 en el editor y guardarlo como `Builds/Video007/parte5_unity.mp4`:
1. Abre BotonUmbra.
2. Cámbiale el color.
3. Enseña el menú.

Si no lo grabas, el script usa el render automático del editor.

### 4. Regenerar el PDF y el vídeo
Después de los pasos anteriores, vuelve a generarlos y cópialos a `Entrega/`:

```
python Tools/ui007/make_007.py
bash Tools/make_video_007.sh
```

## Qué se cambió en el juego para la 007

- **Prefab `Assets/UmbraUI/BotonUmbra.prefab`:**
  - Es el botón principal, en rojo.
  - Su variante `BotonUmbra_Secundario` es gris grafito.
  - Todos los botones de las tres escenas son instancias suyas: si cambias el prefab, cambian todos.
  - Lleva los componentes BotonUmbra (el texto como propiedad), BotonSonido (el clic) y FocusFrame (el marco de foco).
  - Va en su propio ensamblado (`UmbraUI`), así que funciona en un proyecto vacío.
- **Segundo prefab `Assets/Prefabs/UI/BotonTactil.prefab`:** se usa en DISPARAR, SALTAR y RECARGAR.
- **Pruebas nuevas `PrefabBotonTests` (EditMode):**
  - Todos los botones son instancias del prefab.
  - Al cambiar el prefab, cambian todos los botones.
- **Captura nueva `16_estados_boton`:** los cinco estados del botón, provocados de verdad.
- **Modo demo `ui007`:** genera el vídeo en el orden del enunciado. Escape se pulsa con el teclado del Input System.
- **Proyecto vacío de prueba:** `D:\umbra_paquete_prueba`, que solo tiene uGUI.
