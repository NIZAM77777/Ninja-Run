#!/bin/bash
# usage: send.sh <cmd> [a] [b] [c] ; env WAIT=seconds (default 20)
B="$(cd "$(dirname "$0")" && pwd)"
ID="c$(date +%H%M%S%N | cut -c1-12)"
esc() { python3 -c 'import json,sys; print(json.dumps(sys.argv[1]))' "$1"; }
printf '{"id":"%s","cmd":%s,"a":%s,"b":%s,"c":%s}' "$ID" "$(esc "$1")" "$(esc "${2:-}")" "$(esc "${3:-}")" "$(esc "${4:-}")" > "$B/inbox/$ID.tmp"
mv "$B/inbox/$ID.tmp" "$B/inbox/$ID.json"
for i in $(seq 1 $(( ${WAIT:-20} * 4 ))); do
  if [ -f "$B/outbox/$ID.json" ]; then cat "$B/outbox/$ID.json"; echo; exit 0; fi
  sleep 0.25
done
echo "TIMEOUT waiting for $ID (is the Unity editor open on this project?)"; exit 1
