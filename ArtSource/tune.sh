#!/bin/bash
# uso: tune.sh Arma passo "indices" "tune1" "tune2" ... — uma linha de fotos por ajuste
cd /c/Users/Deton/ABYSSAL; W=$1; S=$2; I=$3; shift 3; n=0; F=""; rm -rf TestOutput/tn_*
for t in "$@"; do T=60 ArtSource/play.sh reload tn_$n -res 1 -weapon $W -step $S -tune "$t" >/dev/null & n=$((n+1)); [ $((n%4)) = 0 ] && wait; done; wait
for ((k=0;k<n;k++)); do for i in $I; do F="$F $(ls TestOutput/tn_$k/*_${W}_$i.png | grep -v _p_)"; done; done
python ArtSource/sheet.py TestOutput/tune.png $(echo $I | wc -w) ${WD:-480} $F
