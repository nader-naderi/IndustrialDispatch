# v0.4.0 engineering case study — district logistics

## Design direction and ownership

Nader established the MonoGame project, imported CC0 art, repaired an initial
dependency vulnerability, ran the starter project, and asked for an
autonomously developed, fun and progressively challenging game with explicit
agentic-AI case studies. He reported positive feedback on the preceding
playable release. For v0.4 he requested new challenges and meaningful use of
the existing art. The agent selected, authored and verified this increment;
it is not a claim that Nader manually implemented its new code or that a
controlled human-vs-AI productivity experiment was conducted.

The design issue: the original five contracts use one aggregate cargo objective.
Connecting any productive lane can eventually fill that meter, even if a
different loading district is left without supplies. Individual quotas add a
meaningful allocation requirement, and the next contracts build from two
independent depots to a junction and then three constrained routes.

## Implementation boundary

- `DispatchWorld` records a per-cell cumulative depot delivery ledger at the
  existing delivery event. The overall conservation identity and move/spawn
  rules are unchanged. `StateHash()` deliberately remains the legacy transport
  fingerprint; per-depot counts are reported and compared separately.
- `Contract` accepts optional JSON `theme` and `depotGoals`. Validation rejects
  duplicate/non-sink cells, nonpositive minima, out-of-bounds coordinates,
  more than three minima, and minima whose sum exceeds the aggregate goal.
  Old contracts default to no extra quotas and the factory theme.
- `ContractSession` completes only when both the aggregate and every specified
  depot goal are met. The existing deadline, scoring, hints and stored
  best-result format stay the same. Old campaign IDs remain unchanged.
- `CampaignArt` consumes the existing factory, warehouse and city artwork using
  bounded atlas rectangles. Five vehicle images mark loading and depot
  stations; nine available freight textures vary by cargo ID. This is purely
  presentation; freight type does not change delivery value or simulation.
  The two chroma-key variants are retained as source assets rather than
  rendering duplicate graphics. See [asset provenance](../THIRD_PARTY_ASSETS.md).
- All contract maps and target values reside in JSON. No runtime model,
  API call, new package, or additional external art is required.

```mermaid
flowchart LR
  JSON["Contract JSON"] --> Session["ContractSession"]
  Session --> World["DispatchWorld (fixed ticks)"]
  World --> Ledger["Aggregate + per-depot counts"]
  Ledger --> Session
  Session --> Goal["All quotas and total?"]
  Session --> UI["CampaignGame"]
  JSON --> Art["CampaignArt: theme + texture regions"]
  Art --> UI
  Ledger --> UI
```

## Actual local verification

Linux .NET SDK 10.0.405, Release build: zero warnings and errors,
**57/57 xUnit tests passed**, including the previous 47 and ten new quota/
compatibility regression cases. All eight authored reference routes won with
three stars; old five results were unchanged. The original laboratory golden
hash regression tests passed.

| Contract | Belt edits used / available | Actual depot deliveries / minimums | Total delivered | Win tick / gold target | Blocked moves | Score |
|---|---:|---|---:|---:|---:|---:|
| Warehouse allocation | 3 / 4 | 11/10, 10/10 | 21 | 32 / 36 | 0 | 1285 |
| Market rush | 6 / 8 | 20/20, 14/14 | 34 | 53 / 63 | 153 | 1240 |
| Night network | 14 / 15 | 16/16, 16/15, 17/16 | 49 | 45 / 48 | 0 | 1155 |

Warehouse regression: intentionally routing only the first lane reaches the
aggregate target of 20 but leaves depot B at zero and loses at the deadline.
This isolates the new rule from a cosmetic theme change. The market junction
produces 153 blocked moves in the accepted solution: static reachability is
not the same as throughput. The reference route is not claimed optimal.

The actual DesktopGL entry point executed the original first contract and
all three new reference scenarios under SDL offscreen/software rendering,
with undo/replacement, terminal victory and quota satisfaction observed.
These screenshots are renders from the executable, not mockups.

![Warehouse planning: two quota-controlled stations](media/v04-warehouse.png)

![Market rush: moving freight in the shared junction](media/v04-city.png)

![Night network: three separate quotas](media/v04-night.png)

[Full local headless reference evidence](evidence/v04-contracts.json).

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
dotnet run --project Platforms/DesktopGL -c Release --no-build -- --campaign-smoke-level 7 --screenshot district.png
```

## Agentic AI workflow / limits

The agent reviewed existing simulation, save schema, tests and actual sprite
sheets before modifying code. It computed reference paths, iterated on quota
constraints with an independent Python sketch, implemented the C# rule and
authored the data, verified the whole solution with .NET, and inspected the
actual renderer output. The independent sketch was a design tool; the
committed executable and tests are authoritative evidence.

CI verifies all eight reference routes, old scenario replay, new district
rendering and self-contained packages; Windows CI builds packages but does
not prove native Windows gameplay. The local screenshots show automated
reference play, not a usability study. Difficulty targets are authored
hypotheses; independent players may find a better route, confusing indicators
or a poor difficulty curve. No market-ready claim, commercial launch, paid
asset use, or human-only versus agent productivity estimate.

Next: accessible menus, resolution/settings, real user feedback and a
stronger objective progression before release polish.
