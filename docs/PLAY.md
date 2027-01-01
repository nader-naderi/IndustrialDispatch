# Industrial Dispatch v0.7 — Player guide

## Launch

Extract the entire archive. On Windows run IndustrialDispatch.exe. On Linux
extract the tar.gz (preserves the executable permission) then run
`./IndustrialDispatch` from the extracted directory. If you have a compatible
Linux desktop and native OpenGL drivers but startup fails, check the error
message and the local crash log.

The Dispatch Center is the default screen. Continue starts the first unfinished contract; Contracts opens the board with locked/unlocked state, best stars and scores; Settings changes the starting window size, default route guide and reduced motion. Quit exits. Pass `--lab` for the experimental
unrestricted simulation mode. No internet connection or account is required.

## Your first contract

1. Choose Continue on the Dispatch Center. Then choose East with 2. Look for red-bordered route breaks. Click the missing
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

## Fair junction (contract 9)

Repair three gaps in a shared feeder route. Both marked loading bays must deliver
at least nine crates and total deliveries must reach twenty. Fair merge rotates
among currently eligible incoming cells at a destination; it does not invent
capacity. The source quotas count deliveries by original loading bay regardless
of which route the crate took. Yellow W markers mean two or more consecutive
blocked ticks; red means five or more. Press T to hide or reveal the pressure
overlay. The number caps its display at 99, not the underlying measurement.
Use the Contract Board's page buttons or Page Up / Page Down for the ninth shift. Arrow keys move within the visible grid; Tab still advances through all cards.

## Keyboard and mouse

- Scroll up/down over the board or compass to rotate clockwise/counterclockwise (wraps); 1–4 and compass buttons still select directions directly. Left mouse paints, right mouse removes. Arrow keys
  move the focus cursor; P places and Delete removes with keyboard only.
- Space runs/pauses, N steps, H reveals a hint (costs a star and score), R retries,
  Tab requests the next unlocked contract, +/- changes simulation speed, Esc opens the shift menu.
- U undoes the last successful route edit since the last simulation tick;
  stock is restored and hint penalties remain. V toggles the route check; T toggles live pressure.
- Retry does not erase previously recorded best results. Retry, switching contracts, returning to the center, or quitting through the menu requires confirmation if there are edits, hints or simulation ticks to lose. Keep Shift is selected by default. Focus loss pauses a shift and ignores inactive input; refocus and press Space to resume.

## Menus and display

- Use arrow keys (Up/Down; Left/Right for contract cards or setting values; Page Up/Down for contract pages), Tab, and Enter/Space, or click a card.
- Choose Continue to start the first incomplete shift. Finished campaigns can replay the last contract; all unlocked contracts remain available in the contract board.
- On the contract board, locked cards cannot start a session. Esc or Back returns to the Dispatch Center.
- In Settings, choose 960×600, 1280×800 or 1600×1000. Oversized presets fall back to a smaller available size. The window can be dragged to a different aspect ratio; the 16:10 canvas is letterboxed, not stretched.
- Route Guide controls the default route diagnostics; Reduced Motion turns off cargo interpolation, delivery pulses and particles without changing simulation ticks. Sound Effects toggles short original non-musical build, removal, denied edit, delivery and completion cues. Audio failure does not stop the shift.
- Apply and Back saves preferences; Esc/Cancel discards un-applied edits. Settings persist separately in IndustrialDispatch/settings.json.
- In a shift, Esc opens a pause menu. Resume leaves the simulation paused until Space. Returning to center or quitting discards the incomplete shift, not completed best results.

## Progress

Completed contracts, best score and stars are saved automatically in
IndustrialDispatch/progress.json under your user-data directory (usually
%LOCALAPPDATA% on Windows and ~/.local/share or $XDG_DATA_HOME on Linux).
A previous valid save backup is retained; it is used when the primary is corrupt or missing. Invalid preferences fall back to defaults. Incomplete shifts restart on relaunch. Closing the window directly is not a save operation.

Game is a playable development version; report defects with contract name,
control sequence, operating system, and any crash log, without sharing
sensitive personal files. See the [public repository](https://github.com/nader-naderi/IndustrialDispatch)
for current status, release gates, and asset provenance.
