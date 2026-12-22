#!/bin/bash
# usage: propsheet.sh "Name,Name" out.png [yaw] [columns]     (refresh must already be done)
B="$(cd "$(dirname "$0")" && pwd)"
WAIT=40 "$B/send.sh" invoke LittleNinja.EditorTools.PropSheet Render "$1;$2;${3:-0};${4:-6}"; sleep 0.8; WAIT=40 "$B/send.sh" invoke LittleNinja.EditorTools.PropSheet Capture
