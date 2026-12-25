#!/bin/bash
# uso: unity.sh Metodo [log]  — executa um comando do editor em lote e resume o log
# Se a Unity estiver em outro lugar: UNITY="/d/caminho/Unity.exe" ArtSource/unity.sh Player
U="${UNITY:-/c/Program Files/Unity/Hub/Editor/6000.3.31f1/Editor/Unity.exe}"; cd "$(dirname "$0")/.."; mkdir -p Logs; L=Logs/${2:-u}.log; S=$(date +%s)
timeout 590 "$U" -batchmode -quit -projectPath "$(pwd -W)" -executeMethod Abyssal.EditorTools.BuildTool.$1 -logFile $L >/dev/null 2>&1; echo "saida $? em $(($(date +%s)-S)) s"
grep -E "error CS|Shader error|Exception|\[KIT\]|\[BUILD\]|sem a peça|usente|inexistente|Error build" $L | sort | uniq -c | head -${3:-40}
