#!/bin/bash
# refresh the project in Unity and report compile errors. Says so plainly when the editor does not answer.
B="$(cd "$(dirname "$0")" && pwd)"
p=$(WAIT=10 "$B/send.sh" ping) || { echo "EDITOR NOT ANSWERING: $p"; exit 2; }
rm -f "$B/outbox/compile.json" 2>/dev/null; "$B/send.sh" cleanup outbox >/dev/null
r=$("$B/send.sh" refresh)
case "$r" in *'"compiling":true'*) ;; *) echo "nothing to compile: $r"; exit 0;; esac
for i in $(seq 1 80); do if grep -q '"status":"\(ok\|failed\)"' "$B/outbox/compile.json" 2>/dev/null; then break; fi; sleep 2; done
python3 - "$B/outbox/compile.json" <<'PY'
import json,sys
try:
    d=json.load(open(sys.argv[1]))
    print(d['status'], d.get('errorCount'), d.get('at'))
    for e in d.get('errors',[])[:40]: print(e)
except Exception as ex: print('NO RESULT', ex)
PY
