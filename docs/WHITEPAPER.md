# Industrial Dispatch
## Technical white paper — v0.1 | January 2027

**Research question:** Can generative AI accelerate the engineering of a small,
data-driven game while making its behavior more inspectable, reproducible, and
testable rather than simply generating more code?

**Authors and roles:** Nader Naderi initiated the project, selected the game and
technology, created and ran the baseline locally, and owns technical/product
decisions. An AI assistant helped design and implement the laboratory, tests and
documentation, then built and exercised the code against explicit verification
criteria. No uncontrolled AI functionality runs inside the game.

**Status:** Engineering prototype. The free desktop game is the product goal;
this paper describes the implemented laboratory and identifies planned systems
separately. No sales, player base, productivity uplift or commercial release is claimed.

## 1. Executive summary

Industrial Dispatch is a small logistics and automation game. Players route
cargo from sources to sinks by constructing conveyors, managing contention and
repairing failures. The laboratory already supports three editable scenarios,
pause, single-step, a speed multiplier, reset, deterministic execution, a live
cargo ledger, a visual asset atlas, and headless repeatable experiments.

The design separates player-facing graphics from a pure C# model. An engineer
can run the model thousands of times without rendering or assets, and the game
uses precisely the same rules as the tests. The deliberate decision to keep the
model small makes it practical to reason about and to verify AI-assisted code.

The intended finished experience is satisfying, approachable logistics
puzzles rather than a sprawling factory simulator: increasingly difficult
networks, constrained resources, clear objectives and useful feedback. A future
free downloadable release will include a tutorial, completed levels,
accessibility settings, saved progress, distribution packages and credits.

## 2. Scope and requirements

### Functional requirements

| ID | Requirement | v0.1 state |
|---|---|---|
| F1 | Load rectangular maps and tick/source rate from versionable JSON | Implemented and tested |
| F2 | Route identified cargo on directed tiles and handle collisions | Implemented and tested |
| F3 | Edit conveyor topology without discarding cargo or fixed structures | Implemented and tested |
| F4 | Inspect spawn, throughput, backpressure and inventory | Implemented and graphical smoke verified |
| F5 | Pause, step, reset, switch scenarios, select speed | Implemented; manual input verification remains |
| F6 | Run a scenario headlessly and return a reproducible fingerprint | Implemented and tested |
| F7 | Play progression-driven levels with a score, objective and result screen | Planned |
| F8 | Persist player progression and versioned save data | Planned |
| F9 | Distribute a complete free desktop release | Planned |

### Nonfunctional requirements

- **Correctness:** conservation, capacity, no duplicate/silent loss, deterministic
  ordering and validated inputs.
- **Testability:** no graphic-device dependency in domain state; all drivers
  operate the same model.
- **Reproducibility:** fixed tick count, scenario data, recorded metrics and a
  golden state hash; precise package versions, not a promise of bit-identical
  native executables.
- **Maintainability:** explicit boundaries, small data format, straightforward
  control flow; no speculative service abstractions.
- **Portability:** DesktopGL uses .NET 10; Windows/Linux build and headless
  execution verified in CI. Linux graphical smoke verified. Native Windows
  interactive play and macOS not yet validated.
- **Transparency:** record actual AI involvement, third-party art provenance,
  test scope, known limitations and failures.

## 3. System architecture

[Online architecture atlas](DIAGRAMS.md) contains the detailed component
relationships, sequence diagrams, tick algorithm and verification pipeline.

```mermaid
flowchart LR
    Player["Player or engineer"] -->|"Input"| Host["MonoGame host"]
    Config["Versionable scenario JSON"] --> Parser["Scenario parser"]
    Parser --> World["Pure C# DispatchWorld"]
    Host -->|"Edit / Step / Reset"| World
    World -->|"Read state and counters"| Host
    Host --> Screen["UI and grid rendering"]
    CLI["LabRunner"] --> World
    Tests["xUnit suite"] --> World
    World --> Evidence["Recorded metrics and state fingerprint"]
```

The design has one important dependency rule: presentation, CLI and tests depend
on the simulation; the simulation has no knowledge of the drivers. There is no
database, backend service, network or runtime model call.

| Module | Key responsibilities | Interface |
|---|---|---|
| Simulation/Scenario.cs | Deserialize and validate maps, immutable initial topology | Load, Parse |
| Simulation/DispatchWorld.cs | Cargo state, tick, topology edits, counters and hash | Step, TrySetBelt, TileAt, CargoAt, Metrics, StateHash |
| Source/Game1.cs | Input, fixed-tick clock, render target, scenario selection | MonoGame lifecycle |
| Source/Presentation/PixelText.cs | Original bitmap font atlas and text rendering | Draw |
| Content/Builder/Builder.cs | Build textures, copy scenario JSON | MSBuild content target |
| Tools/LabRunner/Program.cs | CLI experiments, timing, JSON evidence | scenario path and ticks |
| Tests/IndustrialDispatch.Tests | Regression, invalid inputs, conservation, replay and golden hashes | dotnet test |

## 4. Formal model

Let the map be a finite rectangular grid of N = W × H cells. Each cell has type
floor, wall, conveyor, source or sink; conveyors and sources have a cardinal
direction. At tick t, occupancy O_t maps each cell to either empty or a single
positive cargo identifier. The source period, tick frequency and topology come
from a scenario. The simulation owns its tick counter, counts of spawned and
delivered cargo, active cargo and blocked movement attempts.

The transition first snapshots occupancy. For each occupied cell in row-major
order, it calculates exactly one neighbor from its direction. A move is admissible
when the destination lies in the map, was empty at tick start, is a conveyor or
sink, and is not already reserved for this tick. A winning transfer reserves
the destination and writes to the next occupancy buffer. A sink consumes the
cargo instead of retaining it. Then sources refill any empty source cell on the
configured period. Finally the current/next buffers swap.

A source may spawn only after movement; its new cargo cannot move before the
next tick. Empty-at-start semantics intentionally create backpressure and exclude
swaps. Row-major conflict resolution guarantees deterministic behavior but does
not guarantee fairness. An occupied belt may change direction; deleting it is
rejected. Fixed structures cannot be edited.

**Invariant:** generated cargo = delivered cargo + in-transit cargo. The tick
maintains this invariant by adding exactly one generated and in-transit unit on
spawn, subtracting exactly one in-transit unit and adding one delivery at a
sink, or changing only position for a normal move. The reservation rule prevents
two agents writing to the same destination.

### Complexity

The tick copies N occupancy entries, clears N reservation entries, scans N cells
for movements and potentially scans the sources. Time is O(N) and storage O(N);
the buffers are preallocated, so the tick loop allocates no heap objects.
Rendering is a separate O(N) grid traversal. The state fingerprint explicitly
serializes N cells and hashes the snapshot; it takes O(N) space and time and is
used for verification rather than frame-by-frame computation.

These are asymptotic claims about the implemented algorithm, not claims about
GPU performance or optimal routing.

## 5. Data and content

A scenario provides a name, ticks per second (1–60), source period (1–10,000), and
1–128 equal-width rows of characters. It must include a source and a sink.
Unknown fields, invalid symbols, missing structures and ragged rows are rejected.
See [scenario grammar](SCENARIOS.md).

The build transforms source PNGs into XNB textures and copies scenario JSON to
the runtime content folder. Art and code are separate inputs. Twenty imported
CC0 texture files, three JSON scenarios and original runtime-generated HUD glyphs
form the current content foundation. The paper does not claim that all sprites
are used in gameplay; the laboratory uses the freight sprite and exposes the
factory atlas for inspection.

## 6. Experiments and results

Run from the root:

```sh
dotnet build IndustrialDispatch.sln -c Release
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- Content/Assets/Scenarios/parallel.json 10000
```

### Experiment design

- Hold tick count and engine version constant.
- Vary the scenario structure and source cadence; compare delivery counts,
  congestion, inventory and conservation.
- Run each input twice in separate processes, check equality of the deterministic
  state hashes and metrics, and record wall-clock times separately.
- Repair the broken topology through the public edit API. Verify equivalence to
  the parallel baseline under the same period and tick count.
- Test invalid and edge-case inputs, conflicts, source cadence and edit sequences.

### Verified baseline: 10,000 ticks on Linux

| Layout | Generated | Delivered | In transit | Blocked moves | Conservation |
|---|---:|---:|---:|---:|---|
| Parallel lanes | 10,000 | 9,992 | 8 | 0 | PASS |
| Merge junction | 5,007 | 4,995 | 12 | 54,959 | PASS |
| Broken conveyor | 7 | 0 | 7 | 69,959 | PASS |

The 24 regression tests passed; the build produced zero warnings/errors and
23 content entries. All three experiment fingerprints repeated exactly.
Observed first-run times were roughly 27–35 ms for 10,000 ticks; those small-map
figures are host-specific, not generalized performance guarantees. Raw hashes,
timings, test counts and smoke outcome:
[local-linux.json](evidence/local-linux.json).

The actual MonoGame graphical execution completed 30 rendered frames following
scripted repair through the public editing API and delivered cargo. The image
below is the actual render target output; it is not marketing concept art.

![Actual v0.1 laboratory render](media/laboratory.png)

Separate Windows and Linux CI jobs both passed build, regression and replay,
and Linux passed the virtual-display graphical smoke on the
[initial laboratory PR run](https://github.com/nader-naderi/IndustrialDispatch/actions/runs/53081192412).
This verifies the indicated commit only; consult the latest workflow for the
current revision.

### Interpretation

The parallel case delivers almost all generated cargo with an eight-item pipeline
inventory. The merge has fewer delivered units and considerable blocking; it
illustrates a resource contention problem, not an isolated causal measurement
of topology because cadence also differs. The damaged map blocks delivery
entirely while retaining cargo; the repair-equivalence test more directly isolates
topology. A separate controlled experiment comparing arbitration policies under
identical scenarios is proposed for v0.2.

## 7. AI-assisted engineering governance

AI is used as a development tool, not as the simulation's decision-maker. The
owner controls direction and approves the deliverable. The workflow is:

1. Define a constrained problem and its executable acceptance criteria.
2. Generate or revise the code, tests and documentation.
3. Build and execute independently of the generated explanation.
4. Use errors, invariant failures, test logs and actual graphical output as
   decision evidence; fix root causes rather than suppress them.
5. Record what worked, what was not exercised, who did what, and the exact
   commit/run against which the claim applies.
6. Review a small branch and integrate only when its gates pass.

This project provides a case study of an evidence-based AI-assisted workflow,
not a randomized experiment measuring productivity. A future study would track
elapsed engineering time, token or tool costs, rework, defect escape rate and
acceptance criteria on comparable human-only and AI-assisted tasks. At
present no percentage speedup or claim of autonomous correctness is supportable.

## 8. Roadmap to a free desktop game

See [versioned milestone gates](ROADMAP.md). The near-term goal is not building a
new engine, but adding increasingly meaningful logistics gameplay to the verified
core. v0.2 compares fair routing policies; v0.3 delivers the first game-like
vertical slice; v0.4 hardens it for external playtesting; v1.0 is a release only
after actual distribution, licensing and usability checks.

## 9. Risks and open problems

| Risk | Mitigation or next test |
|---|---|
| Row-major priority can starve a source | Compare round-robin policy on identical data; measure per-source wait |
| Large grids or repeated edits can stress UI | Profile representative workloads and cap shipped scenario dimensions |
| Asset style is not cohesive yet | Use one coherent set, replace placeholder icons, test readability |
| Data format may change | Add explicit version before save/progression; validate migrations |
| Native dependency/platform issues | Pinned package versions; matrix CI and manual platform smoke |
| Automated graphical smoke bypasses physical inputs | Record user-driven mouse/keyboard test on Windows; add scripted input integration |
| Artificially inflated portfolio claims | Preserve baseline, enumerate AI contributions, link exact evidence |
| Public repository/source license undecided | Owner selects and verifies licensing before declaring a commercial release |

## 10. Decision and conclusion

Build the real game incrementally on the smallest reproducible model. The
laboratory already offers useful evidence of systems design, state invariants,
asymptotic reasoning, data-driven authoring, repeatable measurement and
continuous delivery practices. It earns credibility by making results inspectable
rather than through project size. The next decision is fair routing versus
baseline contention; only after the resulting loop is fun should scope expand.

**Related documents:** [Architecture atlas](DIAGRAMS.md) · [Local evidence](evidence/local-linux.json)
· [Architecture contracts](ARCHITECTURE.md) · [Scenario schema](SCENARIOS.md) ·
[Case study](CASE_STUDY.md) · [Milestones](ROADMAP.md) · [Asset provenance](../THIRD_PARTY_ASSETS.md).

## 11. v0.2 follow-up: game rules and release candidate

The initial v0.1 study is preserved above as a historical verified baseline.
The next implementation adds a five-contract puzzle campaign and a pure
ContractSession wrapper, time/stock constraints, reward and persistence logic,
player feedback and self-contained packaging. Existing simulation semantics and
golden hashes remain unchanged. The new design and verified level-feasibility
results are in [Campaign](CAMPAIGN.md), [raw campaign evidence](evidence/campaign-contracts.json),
and [Release readiness](RELEASE.md). The fairness experiment is still future
work; a bounded playable game was prioritized over alternate arbitration.
