# Industrial Dispatch

**A data-driven logistics simulation laboratory in C# and MonoGame.** Route cargo,
repair stalled conveyor lines, and inspect how a deterministic simulation responds
to changing topology. The goal is a small, free-to-play desktop game backed by
reproducible engineering evidence rather than a black-box demo.

> Status: v0.1 engineering prototype. The interactive laboratory is not a finished
> commercial release. Windows was used for initial asset-pipeline validation;
> subsequent verification results are recorded in CI and the case study.

![Actual rendered laboratory screenshot after scripted conveyor repair](docs/media/laboratory.png)

## Verified local evidence

Linux Release build: zero build warnings or errors, 23 content entries, **24/24 regression tests**. All three 10,000-tick experiments reproduced identical state hashes on repeat. The graphical smoke repaired the broken conveyor layout, delivered cargo and drew 30 frames using SDL offscreen OpenGL. [Raw evidence](docs/evidence/local-linux.json).

## Try it

.NET 10 SDK and a desktop system with OpenGL support are required.

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release
dotnet run --project Platforms/DesktopGL -c Release --no-build
```

The first scenario starts paused. Select east (2), paint the missing belts, and
press Space to run. The right-hand panel displays generated cargo, successful
deliveries, inventory and contention. Use N to inspect a single tick.

| Control | Action |
|---|---|
| 1 / 2 / 3 / 4 | Choose north / east / south / west conveyor |
| Left / right mouse | Place or erase a conveyor |
| Space / N | Play or pause / step |
| R / Tab | Reset / switch between three scenarios |
| + / - | Speed up / slow down |
| F2 | Inspect the imported factory art atlas |
| Esc | Exit |

## Architecture

```mermaid
flowchart LR
    JSON["JSON scenario"] --> Validation["Scenario parser + validation"]
    Validation --> World["Pure C# DispatchWorld"]
    Input["Commands: paint, step, reset"] --> World
    World --> Metrics["Metrics and deterministic state hash"]
    World --> UI["MonoGame renderer"]
    World --> CLI["Headless laboratory runner"]
    World --> Tests["Automated regression suite"]
    Assets["CC0 PNGs"] --> Pipeline["Content Builder"]
    Pipeline --> UI
```

| Path | Responsibility |
|---|---|
| [Simulation/](Simulation/) | No MonoGame dependency; validated scenarios, fixed-tick dispatch, state and invariants |
| [Source/](Source/) | Input, visualization and runtime pacing; no simulation rules |
| [Tools/LabRunner/](Tools/LabRunner/) | Repeatable, non-graphical experiments and benchmark measurements |
| [Tests/](Tests/) | Scenario validation, regression and deterministic replay |
| [Content/](Content/) | Original art, versionable JSON, automatic texture/scenario pipeline |
| [Platforms/DesktopGL/](Platforms/DesktopGL/) | Desktop entry point |
| [docs/](docs/) | Engineering decisions, verification, limitations and third-party credits |

## Engineering laboratory

```sh
dotnet test IndustrialDispatch.sln -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- Content/Assets/Scenarios/parallel.json 10000
dotnet run --project Tools/LabRunner -c Release --no-build -- Content/Assets/Scenarios/junction.json 10000
```

The runner reports cargo counts and a SHA-256 state fingerprint plus wall-clock
time. Equal input and edit/tick sequences must produce equal state hashes;
wall-clock timing is deliberately **not** included in the hash. The allocator-free
tick loop scans the grid once and uses two occupancy buffers and a reservation
array: O(width × height) time and space. Message delivery order is row-major,
not an assertion of optimal scheduling or fairness. See [architecture](docs/ARCHITECTURE.md).

## Case study and development

Read the [technical white paper](docs/WHITEPAPER.md), [online architecture atlas](docs/DIAGRAMS.md), [AI-assisted engineering case study](docs/CASE_STUDY.md), [scenario
format](docs/SCENARIOS.md), [asset credits](THIRD_PARTY_ASSETS.md) and
[roadmap](docs/ROADMAP.md). The initial project setup and first rendering were
performed by Nader Naderi; the laboratory implementation, tests and documentation
were AI-assisted, with verification gates designed to make results inspectable.
The project does not call an AI model at runtime.

[Continuous verification](https://github.com/nader-naderi/IndustrialDispatch/actions)
records build, regression, headless and graphical smoke execution. No result or
platform is considered verified until its corresponding check actually passes.

## Licensing

The third-party assets are distributed under their listed CC0 terms; artwork
credits are preserved. No license for the original game source is implied by
public repository visibility. A release/source license will be selected by the
project owner before broad distribution.
