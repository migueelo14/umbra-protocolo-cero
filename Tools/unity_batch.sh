#!/usr/bin/env bash
# Usage: unity_batch.sh <logfile> <max_tries> -- <unity args...>
# Runs Unity in batchmode; kills it if the log doesn't change for 300 s and retries.
UNITY="C:/Program Files/Unity/Hub/Editor/6000.6.1f1/Editor/Unity.exe"
LOG="$1"; TRIES="$2"; shift 3
STALL=${UMBRA_STALL:-300}
for ((t=1; t<=TRIES; t++)); do
  rm -f "$LOG"
  "$UNITY" -batchmode -force-d3d11 -logFile "$LOG" "$@" &
  PID=$!
  last=$(date +%s); lastsize=-1; killed=0
  while kill -0 $PID 2>/dev/null; do
    sleep 10
    size=$(stat -c %s "$LOG" 2>/dev/null || echo 0)
    now=$(date +%s)
    if [ "$size" != "$lastsize" ]; then lastsize=$size; last=$now; fi
    if (( now - last > STALL )); then
      echo "[watchdog] log sin cambios ${STALL}s, matando Unity (intento $t)"
      WP=$(ps | awk -v p=$PID '$1==p{print $4}'); taskkill //F //T //PID $WP >/dev/null 2>&1 || kill -9 $PID
      killed=1; break
    fi
  done
  wait $PID; rc=$?
  if (( killed == 0 )); then echo "[watchdog] Unity terminó con código $rc (intento $t)"; exit $rc; fi
done
echo "[watchdog] agotados $TRIES intentos"; exit 99
