#!/usr/bin/env bash
# F5-2.d (D-045): Centinela adherido en N2. Cinco corridas: 1P (+), Host operador (+) con cliente
# observador, y Cliente operador (-) con host observador. Uso: tools/Run-QaAdh.sh <Fracture.exe> <salida>
set -u
B="${1:?build}"; O="${2:?salida}"; mkdir -p "$O"
W="-screen-width 800 -screen-height 450 -screen-fullscreen 0"
D="$(dirname "$0")"
timeout 120 "$B" -fracture-individual -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "+" $W -logFile "$O/adh_1p.log" < /dev/null > /dev/null 2>&1
S=QA_ADH_H_$RANDOM
( timeout 150 "$B" -fracture-host $S -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "+" $W -logFile "$O/adh_host.log" < /dev/null > /dev/null 2>&1 & ); sleep 12
timeout 140 "$B" -fracture-join $S -fracture-scene N2_CampoMagnetico -fracture-qa-adhere observe $W -logFile "$O/adh_cliente_observa.log" < /dev/null > /dev/null 2>&1; sleep 5
S=QA_ADH_C_$RANDOM
( timeout 150 "$B" -fracture-host $S -fracture-scene N2_CampoMagnetico -fracture-qa-adhere observe $W -logFile "$O/adh_host_observa.log" < /dev/null > /dev/null 2>&1 & ); sleep 12
timeout 140 "$B" -fracture-join $S -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "-" $W -logFile "$O/adh_cliente.log" < /dev/null > /dev/null 2>&1; sleep 5
for f in adh_1p adh_host adh_cliente_observa adh_host_observa adh_cliente; do
  echo "== $f"; bash "$D/Resumen-QaAdh.sh" "$O/$f.log"
done
