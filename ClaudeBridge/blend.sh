#!/bin/bash
# usage: blend.sh <script relative to the project> "<args>"   (env WAIT seconds, default 170; TAIL lines of log)
B="$(cd "$(dirname "$0")" && pwd)"
r=$("$B/send.sh" blender "$1" "$2"); id=$(echo "$r" | sed -n 's/.*blender_\(c[0-9]*\)\.log.*/\1/p')
[ -z "$id" ] && { echo "$r"; exit 1; }
for i in $(seq 1 $(( ${WAIT:-170} * 2 ))); do [ -f "$B/outbox/blender_$id.done" ] && break; sleep 0.5; done
echo "exit: $(cat "$B/outbox/blender_$id.done" 2>/dev/null | tr -d '\r\n ')"; grep -v "^\s*$" "$B/outbox/blender_$id.log" | tail -${TAIL:-14}
