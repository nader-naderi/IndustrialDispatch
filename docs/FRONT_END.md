# v0.5.0 — Dispatch Center: making the laboratory a game

## Design question

The v0.4 campaign had eight distinct contracts, but launch still dropped a player
directly into the first unfinished puzzle. The project owner directed a more
polished and progressively playable simulation, then explicitly asked for scroll
wheel direction cycling. The implementation choices below were made by the
assisting coding agent. They are not claims of independently handwritten code.

This milestone turns the existing gameplay into a discoverable flow without
changing the dispatch algorithm or the eight level data files.

![Actual Dispatch Center rendered by the Linux game](media/v05-home.png)

## Implementation

- **Dispatch Center:** continue the first unfinished shift, inspect the contract
  board, change settings, or quit. The board distinguishes locked, ready, and
  completed contracts, including saved stars and scores. It refuses to open a
  locked contract even through keyboard activation. A completed shift can be replayed.
- **Pause:** Escape stops a running shift and opens resume / return / quit.
  Returning discards the incomplete shift, while recorded best results persist.
- **Input:** arrow keys, Tab, Enter or Space and mouse clicks navigate menus.
  The compass brush now rotates clockwise on wheel-up and counterclockwise on
  wheel-down while the active pointer is over the playfield or compass. It wraps;
  buttons and 1–4 remain available. No rotation occurs in menus, outcome
  overlays, letterbox bars or an inactive window.
- **Display:** 960×600, 1280×800 and 1600×1000 presets, resize with aspect-correct
  letterboxing, default route guide, and reduced motion. A separate versioned
  settings document uses an atomic write and leaves the existing progress file
  unchanged. Invalid preferences fall back without deleting the user's file.
  Reduced motion changes interpolation/pulse presentation, not simulated ticks.

![Actual Settings screen rendered by the Linux game](media/v05-settings.png)

```mermaid
flowchart LR
  Input[Keyboard, mouse, wheel] --> Nav[CampaignNavigation]
  Nav --> Home[Dispatch Center]
  Nav --> Board[Contract board]
  Nav --> Pref[Display settings]
  Board -->|Unlocked| Game[CampaignGame]
  Home -->|Continue| Game
  Game -->|Pause| Nav
  Pref --> Store[settings.json]
  Game --> Existing[ContractSession and deterministic simulation]
  Existing --> Results[progress.json]
  Input --> Map[CanvasViewport inverse mapping]
  Map --> Game
```

Pure navigation state, preferences, viewport mapping and compass rotation can be
tested without a graphics device. The MonoGame rendering/input layer translates
screen coordinates into the same logical 1280×800 coordinate space used by the
UI. Existing campaign core, progress schema, asset credits and replay hashes are
preserved.

## Experiment and observed evidence

The agent inspected the v0.4 game loop and persistence boundaries, extracted
testable menu state and display geometry, then implemented the MonoGame UI. A
first screenshot check found that the settings capture duplicated the home
screen; the smoke was revised to allow each screen to render before advancing.
The wheel addition caused one compile failure (an unintended LINQ dependency);
the explicit fixed-size compass loop resolved it. These are concrete examples of
verification changing the agent's implementation, rather than a claim that the
first generated patch worked.

| Check | Local Linux result |
|---|---|
| Release solution build | 0 warnings, 0 errors (7.77 seconds in this environment) |
| Unit/regression suite | 73 passed, 0 failed, 0 skipped (16 added cases) |
| Eight reference contracts | Byte-identical JSON against v0.4 evidence, including state hashes |
| Actual MonoGame DesktopGL offscreen menu run | Settings applied, locked contract blocked, first shift started |
| Actual scripted graphical completion | Emergency Repair, 22 delivered, 3 stars, score 1180 |
| Visual checks | Real Home, Settings and running shift screenshots inspected |

![Actual running game with mouse wheel help](media/v05-game.png)

These results are direct observations from the agent's Linux environment. The
graphical smoke uses scripted menu actions, not a human player. The GitHub CI
also exercises the packaged executable using X11 keyboard/mouse events to
apply preferences, resize the window, try a locked contract, rotate the compass
with the wheel, build routes, undo/repaint and save a three-star result before
quitting. Review the [CI runs](https://github.com/nader-naderi/IndustrialDispatch/actions)
for the result for the exact commit; the local run alone does not establish
packaged X11 or Windows GUI behavior.

## Reproduce

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
dotnet run --project Platforms/DesktopGL -c Release --no-build
dotnet run --project Platforms/DesktopGL -c Release --no-build -- --menu-smoke --screenshot menu.png
```

The existing [v0.4 results](evidence/v04-contracts.json) are the reference
comparison. See the [player guide](PLAY.md) and [release gates](RELEASE.md).

## What this does not prove

No independent player trial, accessibility certification, native Windows
interactive play or high-DPI compatibility study was performed locally. The
screenshots use a logical canvas, not every possible physical display. The menu
is a usable increment, not a guarantee of fun or a production/commercial release.
The owner should play through the new front end and report where real users get
stuck. No quantified claim about AI productivity or comparative human ability is
made.
