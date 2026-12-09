#!/usr/bin/env bash
# Vídeo de la tarea 007_DDI_UI_Shooter (máximo 2:00), en el orden del enunciado:
#   1 menú y Jugar · 2 HUD · 3 Esc abre/cierra la pausa y Continuar · 4 Game Over y Reiniciar
#   5 en Unity, el prefab de botón cambia de color y cambian todos · 6 una mejora de las pruebas (si existe)
#   y al final Salir.
# Uso (Git Bash):  bash Tools/make_video_007.sh
# Requisitos: Builds/Windows/UMBRA.exe actualizado, ffmpeg, Python con numpy y el proyecto cerrado en Unity.
# Opcional: Builds/Video007/parte5_unity.mp4 (tu grabación del editor) sustituye al paso 5 automático;
#           Builds/Video007/parte6_mejora.mp4 añade el paso 6.
# Resultado: Builds/Video007/007_DDI_UI_Shooter_Redondo_Orillan_Miguel.mp4
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/Builds/Video007"
EXE="$ROOT/Builds/Windows/UMBRA.exe"
FF="$(command -v ffmpeg)"
[[ "$FF" == *.exe ]] || FF="$FF.exe"
FFW="$(cygpath -w "$FF")"
OUTW="$(cygpath -m "$OUT")"
FINAL="$OUT/007_DDI_UI_Shooter_Redondo_Orillan_Miguel.mp4"
mkdir -p "$OUT"
[ -f "$EXE" ] || { echo "Falta $EXE: compila la build de Windows."; exit 1; }
ENC=(-c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p -r 30 -c:a aac -b:a 192k -ar 44100 -ac 2)

echo "== Pasos 1-4 y Salir: se abre una ventana del juego (el audio se rehace después) =="
rm -f "$OUT"/ui007.*
"$EXE" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -umbraDemo ui007 -umbraFfmpeg "$FFW" -umbraOut "$OUTW/ui007" -logFile "$OUTW/ui007.player.log"
[ -f "$OUT/ui007.video.mp4" ] || { echo "No se generó ui007.video.mp4 (ver ui007.player.log)"; exit 1; }
cat "$OUT/ui007.log.txt"
python "$ROOT/Tools/mix_demo_audio.py" "$OUT/ui007.audio.tsv" "$ROOT/Assets/Audio" "$OUT/ui007.wav"
ffmpeg -v error -y -i "$OUT/ui007.video.mp4" -i "$OUT/ui007.wav" -map 0:v -map 1:a -shortest "${ENC[@]}" "$OUT/ui007.mp4"

# Corte antes de «Salir» (el paso 5 y el 6 van entre medias).
CUT=$(grep -o '^\[[0-9.]*s\] segmento salir' "$OUT/ui007.log.txt" | grep -o '[0-9.]*' | head -1)
ffmpeg -v error -y -i "$OUT/ui007.mp4" -t "$CUT" "${ENC[@]}" "$OUT/a_pasos1-4.mp4"
ffmpeg -v error -y -ss "$CUT" -i "$OUT/ui007.mp4" "${ENC[@]}" "$OUT/z_salir.mp4"

if [ -f "$OUT/parte5_unity.mp4" ]; then
  echo "== Paso 5: uso tu grabación parte5_unity.mp4 =="
  ffmpeg -v error -y -i "$OUT/parte5_unity.mp4" -f lavfi -i anullsrc=r=44100:cl=stereo \
    -vf "scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2" \
    -map 0:v -map "0:a?" -map 1:a -shortest "${ENC[@]}" "$OUT/b_paso5.mp4" 2>/dev/null || \
  ffmpeg -v error -y -i "$OUT/parte5_unity.mp4" -f lavfi -i anullsrc=r=44100:cl=stereo \
    -vf "scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2" \
    -map 0:v -map 1:a -shortest "${ENC[@]}" "$OUT/b_paso5.mp4"
else
  echo "== Paso 5: el editor de Unity renderiza el cambio de color del prefab =="
  UMBRA_STALL=600 bash "$ROOT/Tools/unity_batch.sh" "$ROOT/Tools/out/video007_editor.log" 1 -- \
    -projectPath "$(cygpath -m "$ROOT")" -executeMethod Umbra.EditorTools.UmbraVideo007.RecordFromCommandLine
  ffmpeg -v error -y -framerate 30 -i "$OUT/editor/f%04d.png" -f lavfi -i anullsrc=r=44100:cl=stereo \
    -map 0:v -map 1:a -shortest "${ENC[@]}" "$OUT/b_paso5.mp4"
fi

LIST="$OUT/concat.txt"
printf "file '%s'\n" "$OUTW/a_pasos1-4.mp4" "$OUTW/b_paso5.mp4" > "$LIST"
if [ -f "$OUT/parte6_mejora.mp4" ]; then
  ffmpeg -v error -y -i "$OUT/parte6_mejora.mp4" "${ENC[@]}" "$OUT/c_paso6.mp4"
  printf "file '%s'\n" "$OUTW/c_paso6.mp4" >> "$LIST"
fi
printf "file '%s'\n" "$OUTW/z_salir.mp4" >> "$LIST"
ffmpeg -v error -y -f concat -safe 0 -i "$LIST" -c copy -movflags +faststart "$FINAL"

d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$FINAL")
echo "Listo: $FINAL (${d} s)"
awk -v d="$d" 'BEGIN { if (d > 120.0) print "AVISO: pasa de 2:00, recorta algún paso." }'
