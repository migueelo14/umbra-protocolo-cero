#!/usr/bin/env bash
# Genera el vídeo de la entrega (6:00 = 4:00 PMDM + 2:00 DDI) a partir de la build de PC.
# Uso (Git Bash):  bash Tools/make_video.sh
# Requisitos: Builds/Windows/UMBRA.exe actualizado (UMBRA > Build > Windows x64), ffmpeg y Python con numpy.
# Resultado: Builds/Video/UMBRA_video_005.mp4  (renómbralo con Tools/preparar_entrega.ps1).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/Builds/Video"
EXE="$ROOT/Builds/Windows/UMBRA.exe"
FF="$(command -v ffmpeg)"
[[ "$FF" == *.exe ]] || FF="$FF.exe"
FFW="$(cygpath -w "$FF")"
OUTW="$(cygpath -m "$OUT")"
mkdir -p "$OUT"
[ -f "$EXE" ] || { echo "Falta $EXE: compila la build de Windows."; exit 1; }

for part in pmdm ddi; do
  echo "== Grabando $part (se abre una ventana del juego; el audio no suena, se rehace después) =="
  rm -f "$OUT/$part".*
  "$EXE" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
    -umbraDemo "$part" -umbraFfmpeg "$FFW" -umbraOut "$OUTW/$part" -logFile "$OUTW/$part.player.log"
  [ -f "$OUT/$part.video.mp4" ] || { echo "No se generó $part.video.mp4 (ver $part.player.log)"; exit 1; }
  cat "$OUT/$part.log.txt" 2>/dev/null || true
  python "$ROOT/Tools/mix_demo_audio.py" "$OUT/$part.audio.tsv" "$ROOT/Assets/Audio" "$OUT/$part.wav"
  ffmpeg -v error -y -i "$OUT/$part.video.mp4" -i "$OUT/$part.wav" -map 0:v -map 1:a \
    -c:v copy -c:a aac -b:a 192k -ar 44100 -shortest "$OUT/$part.mp4"
done

printf "file '%s'\nfile '%s'\n" "$OUTW/pmdm.mp4" "$OUTW/ddi.mp4" > "$OUT/concat.txt"
ffmpeg -v error -y -f concat -safe 0 -i "$OUT/concat.txt" -t 359.9 -c copy -movflags +faststart "$OUT/UMBRA_video_005.mp4"

for f in pmdm ddi UMBRA_video_005; do
  d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$OUT/$f.mp4")
  echo "$f.mp4: ${d} s"
done
echo "Listo: $OUT/UMBRA_video_005.mp4"
