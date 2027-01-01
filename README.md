# Industrial Dispatch

**A free desktop logistics puzzle game and deterministic engineering laboratory built in C# and MonoGame.**

Manage nine freight contracts, repair and route conveyor belts with limited stock,
and meet a delivery deadline. Earn three-star ratings, improve your routes, and
unlock the next shift. A separate laboratory makes the same simulation measurable,
testable and reproducible.

> **v0.7 quality checkpoint: safer saves, deliberate shift navigation, clearer objectives and full campaign input verification.** The original v0.1 laboratory
> remains available. Automated verification and package builds are evidence of
> engineering readiness, not a claim that external playtesting or commercial
> release is complete.

![Actual v0.7 fair junction running in MonoGame](docs/media/v07-fair-junction.png)

## Play

Requirements for source builds: .NET 10 SDK and a desktop system with OpenGL.

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet run --project Platforms/DesktopGL -c Release --no-build
```

The Dispatch Center opens on launch. Continue resumes the first unfinished contract, Contracts allows replay of unlocked shifts, and Settings stores a window preset and visual preferences. All contracts begin paused so you can plan. Choose a direction and fill missing
conveyors. Press Run; crates advance, your deadline counts down, and the delivery
meter progresses. Pause to change the route or single-step. Win to unlock the next
contract. Improvement earns more points, and each puzzle has a tested three-star
reference solution. A hint highlights one missing segment but costs a star and
score. The stock budget applies only to extra belt cells; removing an added empty
belt refunds it. Fixed structures and occupied belts cannot be deleted. The optional route check traces each loading bay to its actual destination, identifies gaps and loops, and never guarantees throughput. Undo restores an edit and stock before the next tick. Contracts 6–8 require each labeled depot to reach its individual quota; the aggregate delivery target alone does not win. Contract 9 uses round-robin merge arbitration and individual loading-bay delivery quotas. Amber/red wait markers report consecutive blocked ticks; T toggles the overlay. Original procedural sound effects and delivery/build particles provide optional feedback.

| Control | Action |
|---|---|
| Mouse wheel (over board or compass) | Rotate clockwise / counterclockwise, wrapping at N/W |
| 1 / 2 / 3 / 4 | Choose north / east / south / west belt |
| Left / right mouse | Paint / remove conveyor |
| Arrow keys + P / Delete | Move cursor and place / remove without mouse |
| Space / N | Play or pause / step |
| H | Reveal one directional hint |
| T | Toggle live wait / congestion overlay |
| U / V | Undo most recent edit (before next tick) / toggle route check |
| R / Tab | Retry / cycle unlocked contracts |
| + / - | Speed up / slow down |
| Enter | Advance after winning, retry after losing |
| Esc | Open shift menu / return from menus / cancel discard |

Menu actions work with keyboard arrows/Enter or mouse clicks. Retry, cycle, return and quit now ask before discarding incomplete work. The resizable window preserves the 16:10 logical canvas and ignores letterbox clicks. Reduced motion disables cargo interpolation and delivery pulses.

Your best results and unlocked contracts are stored locally in the
IndustrialDispatch user-data directory (no online account needed).
[Campaign rules and save format](docs/CAMPAIGN.md).

## Engineering laboratory

Launch the original lab separately:

```sh
dotnet run --project Platforms/DesktopGL -c Release --no-build -- --lab
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- Content/Assets/Scenarios/parallel.json 10000
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
dotnet run --project Tools/LabRunner -c Release --no-build -- --compare Content/Assets/Scenarios/junction.json 10000
```

The lab's Tab key cycles three scenarios, F2 displays the factory atlas, and N
single-steps the simulation. The headless runner returns metrics and SHA-256 state
fingerprints. Equal input and edit/tick sequences yield identical hashes; wall-clock
timing is not hashed. The fixed-tick engine uses preallocated buffers, O(N) time and
space. Row-major and per-destination round-robin are deterministic alternatives. The controlled junction comparison records per-source delivery and consecutive wait, plus local timing; it does not imply universal throughput gains.

## Architecture

```mermaid
flowchart LR
    Level["Contract JSON"] --> Contract["ContractSession"]
    Scenario["Lab scenario JSON"] --> World["Pure DispatchWorld"]
    Contract --> World
    Campaign["CampaignGame UI"] --> Contract
    Lab["Game1 laboratory UI"] --> World
    Progress["ProgressStore: local JSON with backup"] <--> Campaign
    CLI["LabRunner"] --> Contract
    CLI --> World
    Tests["xUnit"] --> Contract
    Tests --> World
    Tests --> Progress
    Assets["CC0 PNGs"] --> Pipeline["Content Builder"]
    Pipeline --> Campaign
```

| Path | Responsibility |
|---|---|
| [Simulation/](Simulation/) | Pure .NET simulation, contract rules and progression, local save |
| [Source/](Source/) | MonoGame presentation, input, and visual feedback |
| [Tools/LabRunner/](Tools/LabRunner/) | Repeatable headless experiments and all-contract reference validation |
| [Tests/](Tests/) | Automated regression, every puzzle's feasibility, budget, outcome, recovery |
| [Content/](Content/) | Original art, versionable JSON, automatic content pipeline |
| [Platforms/DesktopGL/](Platforms/DesktopGL/) | Desktop entry point |
| [scripts/](scripts/) | Standalone package scripts |
| [docs/](docs/) | White paper, architecture atlas, campaign case study, evidence, milestones |

## Release readiness

Package for Windows via PowerShell or Linux via Bash:

```powershell
./scripts/package.ps1 -Runtime win-x64
```
```sh
bash scripts/package.sh linux-x64
```

The scripts build self-contained .NET packages and verify required runtime files.
[GitHub Actions](https://github.com/nader-naderi/IndustrialDispatch/actions)
builds Windows/Linux, runs the automated regression suite, validates all nine reference
solutions, replays the original lab, runs Linux graphical smoke, and uploads
standalone packages and evidence when jobs pass. These are CI artifacts, not
public release announcements. Linux package still needs a compatible desktop
OpenGL/system-library stack; Windows/manual input validation and independent
player feedback are outstanding. [Release checklist](docs/RELEASE.md).

## Evidence and case study

- [v0.2 campaign rules, mechanics and architecture](docs/CAMPAIGN.md)
- [v0.3 route planning, undo and topology inspection](docs/ROUTE_PLANNING.md)
- [v0.4 depot quotas, district logistics, art integration](docs/DISTRICT_LOGISTICS.md)
- [v0.5 dispatch center, settings and input verification](docs/FRONT_END.md)
- [v0.6 controlled routing experiment, pressure and feedback](docs/FAIR_ROUTING.md)
- [v0.7 source review and quality checkpoint](docs/QUALITY_CHECKPOINT.md)
- [Technical walkthrough and interview review questions](docs/ENGINEERING_WALKTHROUGH.md)
- [Manual playtest checklist](docs/PLAYTEST_CHECKLIST.md)
- [v0.2 reference-route results](docs/evidence/campaign-contracts.json)
- [v0.1 technical white paper](docs/WHITEPAPER.md) and [online architecture atlas](docs/DIAGRAMS.md)
- [Original engineering case study](docs/CASE_STUDY.md), [baseline lab evidence](docs/evidence/local-linux.json)
- [Milestones](docs/ROADMAP.md)

Nader Naderi established and ran the initial project. AI helped design and
implement the laboratory and campaign, tests and documentation; actual evidence
must come from execution, not the generator's explanation. No model calls occur
at runtime. No quantified human-only vs AI speedup has been measured.

## Licensing

[Third-party assets](THIRD_PARTY_ASSETS.md) are listed under CC0. The project's
original source-code license and final release distribution require the owner's
decision. Template placeholder icons should be replaced before commercial
publication.
