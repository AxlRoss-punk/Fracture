#!/usr/bin/env bash
# Resume un log [QA-ADH] (F5-2.d, D-045): transiciones de estado/adhesión/plazas, duración,
# deriva horizontal y variación vertical durante la adhesión, y ticks entre liberación y Search.
f="${1:?log}"
grep "^\[QA-ADH\] rol=" "$f" | awk '
{ for(i=1;i<=NF;i++){ split($i,kv,"="); v[kv[1]]=kv[2] }
  match($0,/pose=\([^)]*\)/); pose=substr($0,RSTART+6,RLENGTH-7); split(pose,p,", ");
  key=v["estado"]" adh="v["adherido"]" signo="v["signo"]" +"v["plazas+"]" -"v["plazas-"];
  if (key!=last) { printf "tick=%s obs=%s %s vence=%s pose=(%s)\n", v["tick"], v["observado"], key, v["vence"], pose; last=key }
  if (v["adherido"]=="True") {
    if (!a0) { a0=v["tick"]; x0=p[1]; y0=p[2]; z0=p[3] }
    a1=v["tick"]; dx=p[1]-x0; dz=p[3]-z0; d=sqrt(dx*dx+dz*dz); if (d>dmax) dmax=d
    dy=p[2]-y0; if (dy<0) dy=-dy; if (dy>ymax) ymax=dy
  } else if (a0 && !r0) { r0=v["tick"]; ry=p[2] }
  if (r0 && !s0) { dy=p[2]-ry; if (dy<0) dy=-dy; if (dy>rymax) rymax=dy; if (v["estado"]=="Search") s0=v["tick"] }
}
END {
  if (!a0) { print "adhesion: no observada"; exit }
  printf "adhesion: ticks %s..%s (%d ticks) deriva_horizontal_max=%.4f m variacion_y_max=%.4f m\n", a0, a1, a1-a0+1, dmax, ymax
  if (s0) printf "liberacion: tick %s -> Search tick %s (+%d ticks) variacion_y_hasta_search=%.4f m\n", r0, s0, s0-r0, rymax
  else print "liberacion: sin Search observado"
}'
grep -E "^\[QA-ADH\] (done|ready|boot|timeout|error)" "$f"
echo "errores/excepciones: $(grep -c -i -E "exception|\berror\b" "$f")"
