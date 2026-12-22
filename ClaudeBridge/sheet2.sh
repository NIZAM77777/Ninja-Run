#!/bin/bash
# usage: sheet2.sh out.jpg cols width file...   -> contact sheet of screenshots
B="$(cd "$(dirname "$0")" && pwd)"
out="$1"; cols="$2"; width="$3"; shift 3
n=$#; rows=$(( (n + cols - 1) / cols ))
args=(); for f in "$@"; do args+=(-i "$f"); done
filt=""; for i in $(seq 0 $((n-1))); do filt+="[$i:v]scale=${width}:-2[s$i];"; done
for i in $(seq 0 $((n-1))); do filt+="[s$i]"; done
layout=""; h=$(( width * 9 / 16 ))
for i in $(seq 0 $((n-1))); do c=$((i % cols)); r=$((i / cols)); [ -n "$layout" ] && layout+="|"; layout+="$((c*width))_$((r*h))"; done
if [ "$n" -gt 1 ]; then filt+="xstack=inputs=$n:layout=$layout:fill=black[o]"; else filt="[0:v]scale=${width}:-2[o]"; fi
ffmpeg -y -loglevel error "${args[@]}" -filter_complex "$filt" -map "[o]" -frames:v 1 -q:v 4 "$out" && echo "$out"
