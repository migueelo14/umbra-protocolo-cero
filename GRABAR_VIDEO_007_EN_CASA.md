# Grabar en casa el vídeo de la 007

## 1. Descargar y abrir el proyecto
1. Descarga el proyecto. Tienes dos formas:
   - `git clone https://github.com/migueelo14/umbra-protocolo-cero.git`
   - En GitHub, **Code › Download ZIP**. Entra con tu cuenta, porque el repositorio es privado.
2. Instala en Unity Hub la versión **6000.6.1f1**. Tiene que ser esa: es la del proyecto.
3. Unity Hub › **Add › Add project from disk** y elige la carpeta descargada.
   - La primera vez tarda varios minutos, porque crea la carpeta `Library`.
   - Si te pregunta por el «Safe Mode» o por actualizar la API, acepta.
4. Si la gráfica es antigua y el editor se cuelga, añade el argumento `-force-d3d11` en Unity Hub › proyecto › **⋮ › Add command line arguments**.

## 2. Grabar (Win + Alt + R inicia y para la grabación de la Xbox Game Bar)
Unos 20 s de cada paso, en este orden y sin pasar de 2 minutos en total:

1. **Menú y Jugar:** abre `Assets/Scenes/Menu.unity`, pulsa ▶ Play, pasa el ratón por los botones y pulsa **JUGAR**.
2. **HUD:** juega unos segundos. Enseña la vida, la munición, el nivel y el botón de pausa.
3. **Pausa:** pulsa **Escape** y se abre la pausa. Vuelve a pulsar **Escape** y se cierra. Ábrela otra vez y pulsa **Continuar**: el juego sigue.
4. **Game Over:** deja que te maten los enemigos y pulsa **Reiniciar**. Es el «Reintentar» del enunciado.
5. **El prefab en Unity:**
   1. Sal de Play.
   2. Abre `Assets/UmbraUI/BotonUmbra.prefab` con doble clic.
   3. En el Inspector, cambia el **Color** del componente Image (por ejemplo, a azul). También puedes cambiar el color del texto en el hijo Texto.
   4. Vuelve a la escena Menu: todos los botones principales han cambiado. Si cambias el color del texto, cambian todos los botones, también los secundarios.
   5. Pulsa ▶ Play para enseñarlo en marcha.
   6. **Después, deshaz el cambio con Ctrl + Z o vuelve a poner el color original.**
6. **Mejora de las pruebas de uso:** solo si has hecho alguna. Si no, sáltalo.

Al final, pulsa **SALIR** en el menú. Ahí se ve que Salir funciona, aunque en el editor no cierra la ventana: en la build sí.

## 3. Entregar
- Renombra el vídeo a `007_DDI_UI_Shooter_Redondo_Orillan_Miguel.mp4`.
  - Si dura más de 2:00, recórtalo con el editor de vídeo de Windows (Clipchamp).
- El `.unitypackage` también se puede sacar en casa, con cualquiera de estas dos opciones:
  - menú **UMBRA › Exportar paquete del botón (007)**;
  - o selecciona `Assets/UmbraUI` y usa **Assets › Export Package** con «Include dependencies».
