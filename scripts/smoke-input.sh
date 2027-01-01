#!/usr/bin/env bash
# Execute under a dedicated Xvfb display. Use the actual packaged renderer,
# XTEST input events, and the game's own persisted victory record.
set -euo pipefail
exe="${1:?Packaged IndustrialDispatch executable path required}"
sandbox="$(mktemp -d)"
pid=""
cleanup(){
  if [[ -n "$pid" ]]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; fi
  rm -rf "$sandbox"
}
trap cleanup EXIT
export XDG_DATA_HOME="$sandbox"
export SDL_AUDIODRIVER=dummy LIBGL_ALWAYS_SOFTWARE=1
"$exe" > "$sandbox/game.log" 2>&1 &
pid=$!
window=""
for _ in $(seq 1 50); do
  window="$(xdotool search --onlyvisible --name 'Industrial Dispatch - Contract Campaign' 2>/dev/null | head -n1 || true)"
  [[ -n "$window" ]] && break
  kill -0 "$pid" 2>/dev/null || { cat "$sandbox/game.log"; exit 1; }
  sleep .2
done
[[ -n "$window" ]] || { cat "$sandbox/game.log"; echo "Game window not found"; exit 1; }
xdotool windowfocus --sync "$window"
sleep .5
geometry="$(xdotool getwindowgeometry --shell "$window")"
width="$(printf '%s\n' "$geometry" | sed -n 's/^WIDTH=//p')"
height="$(printf '%s\n' "$geometry" | sed -n 's/^HEIGHT=//p')"
[[ "$width" =~ ^[0-9]+$ && "$height" =~ ^[0-9]+$ ]]
paint(){
  local px=$(( $1 * width / 1280 )) py=$(( $2 * height / 800 ))
  xdotool mousemove --window "$window" "$px" "$py" mousedown 1
  sleep .15
  xdotool mouseup 1
  sleep .15
}
# First level: three missing east-facing belts. No hints.
xdotool key --clearmodifiers 2
paint 296 250
paint 356 250
paint 356 370
# Undo the last painted cell, then re-place it. The resulting saved
# three-star victory proves undo did not consume stock or hints.
xdotool keydown --clearmodifiers u
sleep .2
xdotool keyup u
sleep .15
paint 356 370
xdotool keydown --clearmodifiers space
sleep .2
xdotool keyup space
save="$sandbox/IndustrialDispatch/progress.json"
for _ in $(seq 1 80); do
  [[ -s "$save" ]] && break
  kill -0 "$pid" 2>/dev/null || { cat "$sandbox/game.log"; exit 1; }
  sleep .2
done
if [[ ! -s "$save" ]]; then cat "$sandbox/game.log"; echo "No saved win after input"; exit 1; fi
python - "$save" <<'PY'
import json,sys
data=json.load(open(sys.argv[1]))
assert data["Version"]==1
result=data["Best"]["repair"]
assert result["Stars"]==3 and result["Score"]>0
print("INPUT-SMOKE OK:",json.dumps(result))
PY
# The game samples held key state once per Update. A key press and release
# in the same frame can be missed; keep Escape down across several frames.
xdotool windowfocus --sync "$window"
xdotool keydown --clearmodifiers Escape
sleep .35
xdotool keyup Escape
for _ in $(seq 1 30); do
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep .2
done
if kill -0 "$pid" 2>/dev/null; then
  cat "$sandbox/game.log"
  echo "Saved win verified, but normal Escape shutdown did not complete."
  exit 1
fi
wait "$pid"
pid=""
echo "INPUT-SMOKE CLEAN EXIT"
