# Release hardening and verification gates

## What v0.2 adds

- The default launch is a complete five-contract puzzle campaign with completion,
  failure, retry, hints, stars, scores and progressive unlocking.
- Save version 1 persists best results with recovery. No service is required.
- The lab, deterministic state hashes, previous test cases and asset credits are
  preserved.
- Cross-platform CI builds game and lab, executes headless reference solutions,
  tests and replays, and creates self-contained Windows/Linux package artifacts.
  Linux graphical smoke launches both the project and final packaged executable.

## Local verification records

The Linux Release build finished with zero warnings/errors; all 34 tests passed,
all five authored contract reference routes earned three stars, and the actual
campaign renderer completed its first contract. The self-contained Linux package
was built and its executable independently completed the same graphical smoke
from the repository root. See [local evidence](evidence/campaign-local-linux.json).
This does not certify physical input or Windows packaged launch.

[Player quickstart](PLAY.md) is shipped alongside the program and asset credits.

## Build from a clean checkout

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
```

After adding project references, restoring the full solution avoids stale NuGet
project metadata (NU1105). The original clean Windows setup was verified by the
owner. See current CI for new revision evidence.

## Package

```powershell
./scripts/package.ps1 -Runtime win-x64
```
```sh
bash scripts/package.sh linux-x64
```

Run the packaged game executable directly; do not move individual files out of
the package. Both scripts check executable, engine DLL, XNB and JSON data.
Native graphics/system drivers remain system requirements. CI artifacts may be
downloaded from successful workflow runs. No public release has been created.

## Checklist before a 1.0 free release

| Gate | State |
|---|---|
| Strict data validation, core invariants and repeatable original lab | Automated |
| Every campaign level achievable, reward/budget validation, saved progress | Automated |
| Windows/Linux package build and layout | CI |
| Linux package actual graphical startup and completion | Automated smoke |
| Windows actual mouse/keyboard session and packaged launch | Owner must verify |
| Independent players try all nine contracts, UI/accessibility and pacing | Pending |
| High-DPI, alternative resolutions, audio/accessibility options | Pending |
| Distinct app icon, assets and source/binary license chosen by owner | Pending |
| Distribution venue, install/removal experience and download verification | Pending |

The release candidate is playable, not a claim of market readiness. Do not mark
the unchecked gates passed based on test counts alone.

## v0.3 development gate

The owner reported playing v0.2 and liking it; this is qualitative owner
feedback, not an independent usability study or proof of a packaged Windows
launch. v0.3 preserves the existing campaign and adds route inspection and
bounded undo. Local Linux build and 47 unit/regression cases passed; the
graphical smoke rendered the planning view and finished the first contract.
[Details and actual screenshot](ROUTE_PLANNING.md).


## v0.5 presentation verification

The game now starts in the Dispatch Center. The original direct campaign and lab
smoke switches remain test-only routes. The Linux packaged input smoke exercises
the real settings screen, a persisted 960×600 preset, a manually resized
1100×600 window, letterboxed mouse hits, locked contract handling, a first
contract victory and pause-menu shutdown. The standalone build is still a CI
artifact, not a public release. Native Windows interactive play, larger/smaller
display feedback and independent human playtesting remain release gates.


## v0.6 fairness and presentation verification

The ninth authored contract uses per-destination round-robin and loading-bay
quotas. The original eight reference results, transport fingerprints and save
schema are unchanged. Compare identical inputs through LabRunner --compare.
The new sound toggle accepts older preference files without deleting them.
Procedural effects and particles are presentation-only. See [specific experiment
and verification](FAIR_ROUTING.md). Physical audio quality, native Windows
interactive play and independent balancing remain open.


## v0.7 quality checkpoint

Preserves all nine reference results and legacy replay hashes. Reproduced
malformed-version settings/save crashes and missing-primary backup recovery
gap are covered by targeted regressions. Real game input workflow checks are
extended to the complete campaign (known routes, not independent problem solving).
Review [quality evidence](QUALITY_CHECKPOINT.md), [technical walkthrough](ENGINEERING_WALKTHROUGH.md)
and [manual playtest checklist](PLAYTEST_CHECKLIST.md). Pause product feature
expansion until owner feedback on this candidate; no production release implied.
