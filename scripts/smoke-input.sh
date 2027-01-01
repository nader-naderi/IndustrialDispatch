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
hold_key(){
  xdotool keydown --clearmodifiers "$1"
  sleep .18
  xdotool keyup "$1"
  sleep .15
}
# Keyboard-only settings flow: Home -> Settings -> smallest preset, reduced motion -> Apply.
hold_key Down
hold_key Down
hold_key Return
hold_key Left
hold_key Down
hold_key Down
hold_key Return
hold_key Down
hold_key Return
hold_key Down
hold_key Return
pref="$sandbox/IndustrialDispatch/settings.json"
for _ in $(seq 1 30); do [[ -s "$pref" ]] && break; sleep .1; done
[[ -s "$pref" ]] || { cat "$sandbox/game.log"; echo "Settings file not persisted"; exit 1; }
python - "$pref" <<'PYSET'
import json,sys
data=json.load(open(sys.argv[1]))
assert data == {"Version":1,"Preset":0,"RouteGuide":True,"ReducedMotion":True,"SoundEffects":False}
print("SETTINGS-INPUT OK:",json.dumps(data))
PYSET
sleep .4
read_geometry(){
  geometry="$(xdotool getwindowgeometry --shell "$window")"
  width="$(printf '%s\n' "$geometry" | sed -n 's/^WIDTH=//p')"
  height="$(printf '%s\n' "$geometry" | sed -n 's/^HEIGHT=//p')"
  [[ "$width" =~ ^[0-9]+$ && "$height" =~ ^[0-9]+$ ]]
}
read_geometry
[[ "$width" == 960 && "$height" == 600 ]] || { echo "Preset geometry was $width x $height"; exit 1; }
# Deliberately resize to a 1100x600 non-16:10 window. Actual mouse hits below verify
# the letterbox offset and scale; black side bars are not gameplay coordinates.
xdotool windowsize "$window" 1100 600
sleep .6
xdotool windowfocus --sync "$window"
read_geometry
[[ "$width" == 1100 && "$height" == 600 ]] || { echo "Resize geometry was $width x $height"; exit 1; }
if (( width*800 > height*1280 )); then vh=$height; vw=$((height*1280/800)); else vw=$width; vh=$((width*800/1280)); fi
ox=$(((width-vw)/2)); oy=$(((height-vh)/2))
paint(){
  local px=$(( ox + $1 * vw / 1280 )) py=$(( oy + $2 * vh / 800 ))
  xdotool mousemove --window "$window" "$px" "$py" mousedown 1
  sleep .15
  xdotool mouseup 1
  sleep .15
}
# Mouse opens Contracts; keyboard tries a locked contract and returns to Repair.
paint 300 380
paint 1120 716
hold_key Return
paint 900 716
hold_key Right
hold_key Return
hold_key Left
hold_key Return
# First level: three missing east-facing belts. No hints.
# Rotate N -> W (wheel down, wraps), W -> N -> E (two wheel-up events).
# Place all three belts with that selected direction, not a direction button.
hold_key 1
xdotool mousemove --window "$window" "$((ox+296*vw/1280))" "$((oy+250*vh/800))"
xdotool click 5
sleep .18
xdotool click 4
sleep .18
xdotool click 4
sleep .18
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
# Exit by the actual pause-menu flow after the verified saved victory.
xdotool windowfocus --sync "$window"
hold_key Escape
hold_key Down
hold_key Down
hold_key Return
echo "MENU-INPUT OK: settings saved, resize $width x $height, mouse menu, locked contract gated, page buttons, compass wheel used, sound disabled"
for _ in $(seq 1 30); do
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep .2
done
if kill -0 "$pid" 2>/dev/null; then
  cat "$sandbox/game.log"
  echo "Saved win verified, but menu shutdown did not complete."
  exit 1
fi
wait "$pid"
pid=""
echo "INPUT-SMOKE CLEAN EXIT"
