# v0.2 — Contract campaign

A data-driven puzzle layer now sits on top of the original laboratory simulation.
It is intentionally a small game rather than an engine demo. The player has a
clear goal, a finite construction budget, a deadline, room to plan/experiment
without pressure, and feedback from the actual cargo engine.

## Design

1. **Plan:** inspect the map and remaining stock; create or rotate conveyors. No
   simulation time passes during planning.
2. **Dispatch:** run the route. One tick advances each item at most one cell.
   Delivery and remaining ticks update immediately. Cargo interpolates visually
   between simulation states; interpolation cannot change game rules.
3. **Diagnose:** pause and edit. Blocked movement count and delivery meter show
   performance. The player can single-step and request one highlighted hint.
4. **Complete:** deliveries at or above the contract goal by the tick limit win.
   First reaching both on the same tick counts as victory. Failure freezes
   simulation; Retry reconstructs the original map.
5. **Improve or advance:** results earn bronze/silver/gold (1–3 stars) and score.
   Each contract unlocks the following one. Retry for higher score without
   sacrificing a previous best.

One star for completion, one for hitting the explicit GoldTickTarget, one for
using no hints. Score = 1,000 + 10 × remaining ticks + 25 × remaining added belts
− 50 × hints, clamped to nonnegative. Every authored contract has a verified
three-star route. Existing belt rotation is free; placing a belt on original
floor charges a stock unit; removal refunds only an additional empty conveyor.

## Contracts

| Contract | Intended challenge | Cargo goal | Deadline | Stock |
|---|---|---:|---:|---:|
| Emergency repair | Teach the controls with three missing segments | 22 | 48 | 3 |
| The long way round | Navigate around a barrier with a tight budget | 16 | 68 | 13 |
| Double shift | Both supply lines needed to meet deadline | 36 | 54 | 4 |
| The switchback | Longer detour, one spare belt for mistakes | 18 | 78 | 16 |
| Night dispatch | Repair dual lines at tight throughput | 40 | 60 | 8 |

These are five designed, mechanically verified puzzles. Actual fun, difficulty
curve, visual quality and accessibility still require player feedback. The
reference solver already establishes feasibility without guessing or inventing
results, and CI verifies all five on both platforms.

## Architecture

```mermaid
flowchart TB
    Data["Contract JSON + scenario"] --> Validation["Contract.Parse & Scenario.Parse"]
    Validation --> Session["ContractSession"]
    Session --> World["DispatchWorld"]
    Input["Mouse / keyboard commands"] --> Game["CampaignGame"]
    Game --> Session
    World --> Session
    Session -->|"Readonly world + phase + result"| Game
    Game --> Store["ProgressStore"]
    Store --> Local["Version 1 local progress JSON"]
    Local --> Backup["Previous valid save backup"]
    CLI["Headless reference runner"] --> Session
    Tests["Campaign regression tests"] --> Session
    Tests --> Store
```

```mermaid
stateDiagram-v2
    [*] --> Planning
    Planning --> Running: Run
    Planning --> Paused: Single step
    Running --> Paused: Pause / focus loss
    Paused --> Running: Resume
    Running --> Won: Delivery goal
    Paused --> Won: Single step reaches goal
    Running --> Lost: Deadline
    Paused --> Lost: Single step reaches deadline
    Won --> Planning: Next / retry
    Lost --> Planning: Retry
```

The pure C# contract layer owns budget, deadline, state transitions, hints,
reward calculation and win/loss, and exposes a read-only world view for the
renderer. The game host owns input and time accumulation. Mode switching does
not mutate the original lab's rules or golden hashes.

## Data

Campaign contracts reside in `Content/Assets/Levels`, loaded in filename order
with unique IDs. Required fields: ID, title, briefing, deliveryGoal, tickLimit,
goldTickTarget, beltBudget, nested scenario, and optional coordinate/direction
reference hints. JSON validation rejects invalid maps, bounds, duplicate IDs and
unaffordable or illegal hints. Campaign maps are capped at 14×8 for the current
UI; the underlying laboratory keeps its 128×128 bound.

Reference route analysis:

```sh
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
```

This headless tool executes the reference layout through the same public
ContractSession editing API and returns completion, reward and deterministic
state hash. [Raw outputs](evidence/campaign-contracts.json).

## Persistence and failure handling

Best completed contracts live in versioned local JSON. Save uses a temporary
file in the same directory, flushes it, creates a backup from a valid previous
version, then replaces the primary file. Load rejects invalid or oversized
files and can recover a previous valid backup. A corrupt save is not silently
overwritten during loading. In-progress maps are not persisted; the player
restarts a contract after relaunch. No cloud data or account.

The entry point records a local crash log if a fatal runtime exception occurs and
returns a nonzero exit code to automation. File permission failures are surfaced
rather than treated as success. The laboratory continues to be available with
`--lab`, and the game can be tested using `--campaign-smoke` (scripted model
commands through actual graphics rendering; not physical input simulation).
