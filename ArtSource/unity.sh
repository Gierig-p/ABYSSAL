#!/bin/bash
# uso: unity.sh Metodo [log]  — executa um comando do editor em lote e resume o log
U="/c/Program Files/Unity/Hub/Editor/6000.3.31f1/Editor/Unity.exe"; cd /c/Users/Deton/ABYSSAL; L=Logs/${2:-u}.log; S=$(date +%s)
timeout 590 "$U" -batchmode -quit -projectPath "C:/Users/Deton/ABYSSAL" -executeMethod Abyssal.EditorTools.BuildTool.$1 -logFile $L >/dev/null 2>&1; echo "saida $? em $(($(date +%s)-S)) s"
grep -E "error CS|Shader error|Exception|\[KIT\]|\[BUILD\]|sem a peça|usente|inexistente|Error build" $L | sort | uniq -c | head -${3:-40}
