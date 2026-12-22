#!/bin/bash
# usage: sheet.sh "<clips>" out.png   (refresh+compile must already be done)
B="$(cd "$(dirname "$0")" && pwd)"
WAIT=30 "$B/send.sh" invoke LittleNinja.EditorTools.PoseSheet Render "$1;$2"; sleep 0.6; WAIT=30 "$B/send.sh" invoke LittleNinja.EditorTools.PoseSheet Capture
