# Industrial Dispatch v0.4 — Player guide

## Launch

Extract the entire archive. On Windows run IndustrialDispatch.exe. On Linux
extract the tar.gz (preserves the executable permission) then run
`./IndustrialDispatch` from the extracted directory. If you have a compatible
Linux desktop and native OpenGL drivers but startup fails, check the error
message and the local crash log.

The campaign is the default mode. Pass `--lab` for the experimental
unrestricted simulation mode. No internet connection or account is required.

## Your first contract

1. Choose East with 2. Look for red-bordered route breaks. Click the missing
   floor tiles in the first two delivery lanes. The route check shows how many
   loading bays have a directed path to a depot.
2. Check stock, connected bays and delivery deadline. Connected routes can still
   congest; only dispatching proves that your plan meets the goal. Press Space or the Run button.
3. Watch crates reach OUT depots and the delivery meter fill.
4. Pause and change routes as needed. N moves exactly one simulation tick.
5. Win the contract to unlock the next one. Enter advances. R retries.

## District logistics (contracts 6–8)

- Warehouse allocation: each marked depot has a minimum independent of the total cargo count.
- Market rush: a congested junction combines two arrivals while a separate depot also needs supplies.
- Night network: three separate districts need supplies before the deadline, on limited belt stock.
- The sidebar lists depot A/B/C counts and minima. A full total does not count as a win if any depot quota is short.
- Vehicle sprites mark loading bays; crate variants help differentiate cargo visually but have equal delivery value. The warehouse, city and night surfaces are presentation-only: build and route rules stay the same.

Existing completed contracts and stars remain intact. Complete the fifth contract to unlock the warehouse.

## Keyboard and mouse

- 1–4 select directions; left mouse paints, right mouse removes. Arrow keys
  move the focus cursor; P places and Delete removes with keyboard only.
- Space runs/pauses, N steps, H reveals a hint (costs a star and score), R retries,
  Tab cycles unlocked contracts, +/- changes simulation speed, Esc exits.
- U undoes the last successful route edit since the last simulation tick;
  stock is restored and hint penalties remain. V toggles the route check.
- Retry does not erase previously recorded best results. Focus loss pauses a shift.

## Progress

Completed contracts, best score and stars are saved automatically in
IndustrialDispatch/progress.json under your user-data directory (usually
%LOCALAPPDATA% on Windows and ~/.local/share or $XDG_DATA_HOME on Linux).
A previous valid save backup is retained. Incomplete shifts restart on relaunch.

Game is a playable development version; report defects with contract name,
control sequence, operating system, and any crash log, without sharing
sensitive personal files. See the [public repository](https://github.com/nader-naderi/IndustrialDispatch)
for current status, release gates, and asset provenance.
