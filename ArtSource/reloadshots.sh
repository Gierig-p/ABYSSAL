#!/bin/bash
# uso: reloadshots.sh Arma [passo] — folha de fotos da recarga (sem e com poder)
cd /c/Users/Deton/ABYSSAL; rm -rf TestOutput/rl_$1; T=60 ArtSource/play.sh reload rl_$1 -res 1 -weapon $1 -step ${2:-0.12} | cut -c1-200
python ArtSource/sheet.py TestOutput/rl_$1/a.png 4 480 $(ls TestOutput/rl_$1/reload_*_$1_*.png | grep -v _p_ | head -24); python ArtSource/sheet.py TestOutput/rl_$1/b.png 4 480 $(ls TestOutput/rl_$1/reload_*_p_$1_*.png | head -20)
