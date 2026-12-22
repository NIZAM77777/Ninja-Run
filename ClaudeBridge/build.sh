#!/bin/bash
# refresh assets and wait for the compile result; prints errors if any
B="$(cd "$(dirname "$0")" && pwd)"
before=$(cat "$B/outbox/compile.json" 2>/dev/null)
r=$("$B/send.sh" refresh)
case "$r" in *'"compiling":true'*) ;; *) echo "no recompile needed: $r"; exit 0;; esac
for i in $(seq 1 120); do s=$(cat "$B/outbox/compile.json" 2>/dev/null); if [ "$s" != "$before" ]; then case "$s" in *'"status":"ok"'*|*'"status":"failed"'*) break;; esac; fi; sleep 0.5; done
python3 - "$B/outbox/compile.json" <<'PY'
import json,sys
d=json.load(open(sys.argv[1])); print("compile:",d.get("status"),"errors:",d.get("errorCount"),"warnings:",d.get("warnings"))
for e in d.get("errors",[]): print("  ",e)
PY
case "$s" in *'"status":"ok"'*) d0=$(cat "$B/outbox/domain.json"); for i in $(seq 1 40); do [ "$(cat "$B/outbox/domain.json")" != "$d0" ] && break; sleep 0.5; done; sleep 1;; esac
