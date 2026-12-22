#!/bin/bash
# usage: bsheet.sh out_prefix cols rows width [crop w:h:x:y]   -> contact sheets of shots/burst_*.png, in order
B="$(cd "$(dirname "$0")" && pwd)"; out="$1"; cols="$2"; rows="$3"; width="$4"; crop="${5:-}"
vf="scale=${width}:-2,tile=${cols}x${rows}"; [ -n "$crop" ] && vf="crop=${crop},${vf}"
ffmpeg -y -loglevel error -framerate 10 -start_number 0 -i "$B/shots/burst_%03d.png" -vf "$vf" -q:v 4 "${out}_%02d.jpg" && ls "${out}"_*.jpg
