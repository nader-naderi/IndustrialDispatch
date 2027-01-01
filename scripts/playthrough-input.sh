#!/usr/bin/env bash
# Full campaign using the packaged game's normal entry point and real X11 input.
# The fixture is the known authored solution: not a human-solving/playtest study.
set -euo pipefail
exe="${1:?Packaged executable required}"
reference="${2:?Reference campaign evidence required}"
levels="$(dirname "$exe")/Content/Levels"
sandbox="$(mktemp -d)"
pid="" otherpid=""
cleanup(){
  for p in "$pid" "$otherpid"; do
    if [[ -n "$p" ]]; then kill "$p" 2>/dev/null || true; wait "$p" 2>/dev/null || true; fi
  done
  rm -rf "$sandbox"
}
trap cleanup EXIT
export XDG_DATA_HOME="$sandbox"
export SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null LIBGL_ALWAYS_SOFTWARE=1
mkdir -p "$sandbox/IndustrialDispatch"
printf '%s\n' '{"Version":1,"Preset":1,"RouteGuide":true,"ReducedMotion":true,"SoundEffects":false}' > "$sandbox/IndustrialDispatch/settings.json"
"$exe" > "$sandbox/game.log" 2>&1 &
pid=$!
window=""
for _ in $(seq 1 60); do
  window="$(xdotool search --onlyvisible --name 'Industrial Dispatch - Contract Campaign' 2>/dev/null | head -n1 || true)"
  [[ -n "$window" ]] && break
  kill -0 "$pid" 2>/dev/null || { cat "$sandbox/game.log"; exit 1; }
  sleep .2
done
[[ -n "$window" ]] || { cat "$sandbox/game.log"; exit 1; }
xdotool windowfocus --sync "$window"; sleep .5
eval "$(xdotool getwindowgeometry --shell "$window")"
if (( WIDTH*800 > HEIGHT*1280 )); then vh=$HEIGHT; vw=$((HEIGHT*1280/800)); else vw=$WIDTH; vh=$((WIDTH*800/1280)); fi
ox=$(((WIDTH-vw)/2)); oy=$(((HEIGHT-vh)/2))
hold_key(){
  xdotool keydown --clearmodifiers "$1"
  sleep .13
  xdotool keyup "$1"
  sleep .13
}
paint(){
  local px=$((ox + (28 + 60*$1 + 28)*vw/1280)) py=$((oy + (162+60*$2+28)*vh/800))
  xdotool mousemove --window "$window" "$px" "$py" mousedown 1
  sleep .12
  xdotool mouseup 1
  sleep .12
}
save="$sandbox/IndustrialDispatch/progress.json"
# An intentionally unsolved first contract fails without creating a completion record.
hold_key Return
hold_key space
sleep 8
[[ ! -e "$save" ]] || { echo "Unsolved shift unexpectedly recorded"; exit 1; }
hold_key Return
echo "PLAYTHROUGH-FAILURE OK: unsolved shift saved no win, retry requested"
count=0
for level in "$levels"/*.json; do
  ((count+=1))
  id="$(python -c 'import json,sys; print(json.load(open(sys.argv[1]))["id"])' "$level")"
  previous="" edits=0
  while read -r x y direction; do
    if [[ "$direction" != "$previous" ]]; then
      case "$direction" in North) key=1;; East) key=2;; South) key=3;; West) key=4;; *) exit 2;; esac
      hold_key "$key"
      previous="$direction"
    fi
    paint "$x" "$y"
    ((edits+=1))
    # Deliberately request Retry after one placement then accept the default
    # Keep Shift. If it reset the board, the eventual first victory would fail.
    if [[ "$count" == 1 && "$edits" == 1 ]]; then
      hold_key r
      hold_key Return
    fi
  done < <(python - "$level" <<'PY'
import json,sys
for h in json.load(open(sys.argv[1]))["hints"]:
    print(h["x"],h["y"],h["direction"])
PY
)
  hold_key space
  if [[ "$count" == 1 ]]; then
    # A second ordinary X11 window takes keyboard focus. The running game
    # must pause before it can win; after refocus Space resumes the same shift.
    xmessage -title "Dispatch focus sentinel" -geometry 220x80+0+0 "Focus check" >/dev/null 2>&1 &
    otherpid=$!
    other=""
    for _ in $(seq 1 30); do
      other="$(xdotool search --onlyvisible --name 'Dispatch focus sentinel' 2>/dev/null | head -n1 || true)"
      [[ -n "$other" ]] && break
      sleep .1
    done
    [[ -n "$other" ]] || { echo "Focus sentinel window missing"; exit 1; }
    xdotool windowfocus --sync "$other"
    sleep 7
    [[ ! -e "$save" ]] || { echo "Shift continued while unfocused"; exit 1; }
    xdotool windowfocus --sync "$window"; kill "$otherpid" 2>/dev/null || true; wait "$otherpid" 2>/dev/null || true; otherpid=""
    sleep .5
    hold_key space
    echo "PLAYTHROUGH-FOCUS OK: no win while unfocused; resumed on Space"
  fi
  success=0
  for _ in $(seq 1 120); do
    if [[ -s "$save" ]] && python - "$save" "$id" <<'PY'
import json,sys
try: sys.exit(0 if sys.argv[2] in json.load(open(sys.argv[1]))["Best"] else 1)
except (ValueError,OSError,KeyError): sys.exit(1)
PY
    then success=1;break;fi
    kill -0 "$pid" 2>/dev/null || { cat "$sandbox/game.log"; exit 1; }
    sleep .15
  done
  [[ "$success" == 1 ]] || { cat "$sandbox/game.log"; echo "No recorded win for $id"; exit 1; }
  python - "$save" "$reference" "$id" <<'PY'
import json,sys
data=json.load(open(sys.argv[1]));target=next(x["result"] for x in json.load(open(sys.argv[2])) if x["id"]==sys.argv[3])
actual=data["Best"][sys.argv[3]]
assert data["Version"]==1 and actual=={k:target[k] for k in ("Stars","Score","Ticks")},(sys.argv[3],actual,target)
print("PLAYTHROUGH-CONTRACT OK:",sys.argv[3],json.dumps(actual))
PY
  hold_key Return
done
[[ "$count" == 9 ]]
python - "$save" "$reference" <<'PY'
import json,sys
best=json.load(open(sys.argv[1]))["Best"]
ref=json.load(open(sys.argv[2]))
assert len(best)==len(ref)==9 and sum(x["Stars"] for x in best.values())==27
print("PLAYTHROUGH OK: 9/9 real input contracts, 27/27 stars, all scores and ticks equal reference")
PY
# Return after final win must open the Dispatch Center. Quit through Home.
hold_key Down; hold_key Down; hold_key Down; hold_key Return
for _ in $(seq 1 30);do
  if ! kill -0 "$pid" 2>/dev/null;then break;fi
  sleep .2
done
if kill -0 "$pid" 2>/dev/null;then cat "$sandbox/game.log";echo "Full game did not exit via Home";exit 1;fi
wait "$pid";pid=""
echo "PLAYTHROUGH CLEAN EXIT"
