#!/bin/bash
# uso: play.sh modo pasta [args] — roda o teste automático no executável
cd /c/Users/Deton/ABYSSAL; O="C:/Users/Deton/ABYSSAL/TestOutput/$2"; mkdir -p "$O"; M=$1; D=$2; shift 2; S=$(date +%s)
timeout ${T:-110} Builds/Windows/ABYSSAL.exe -screen-fullscreen 0 -screen-width ${W:-1280} -screen-height ${H:-720} -autotest $M -testout "$O" -logFile "$O/log.txt" "$@" >/dev/null 2>&1; echo "$D: saida $? em $(($(date +%s)-S)) s"; cat "$O/${M}_relatorio.txt" 2>/dev/null || tail -5 "$O/log.txt"
