# Industrial Dispatch — product & engineering roadmap

**Product direction:** a small, free desktop logistics puzzle game, not another
unfinished engine. The architecture is deliberately separated into pure
simulation, MonoGame presentation, content and reproducible verification.
See [white paper](WHITEPAPER.md) and [online diagram atlas](DIAGRAMS.md).

## Updated path to 1.0.0

| Version | Focus | Required evidence |
|---|---|---|
| 0.1 | Deterministic laboratory (complete) | Golden hashes, 24 original tests, graphical smoke |
| 0.2 | Five-contract playable campaign (complete) | 34 tests, package artifacts, Linux scripted input victory |
| 0.3 | Readable route planning, reversible editing, onboarding (complete) | Topology and undo tests, updated player guide, runtime verification |
| 0.4 | District logistics, individual depot quotas, three themed contracts (complete) | Eight authored reference solutions, quota regression, graphical district checks |
| 0.5 | Dispatch center, contract board, settings, reduced motion and letterboxing | Navigation/settings tests, actual keyboard/mouse resize and saved-win checks |
| 0.6 | Round-robin routing comparison, fair-junction contract, pressure overlay, SFX and particles | Same-input replay measurements, source quota and feedback regression, package runtime |
| 0.7 | Quality checkpoint: source review, safe persistence, objective/readability and shift navigation | Reproduced-defect regression, screenshots, complete nine-contract real-input playthrough, verified package |
| 0.8 | Reliability and deployment/distribution preparation | Save compatibility, clean install/launch, crash diagnostics |
| 0.9 | Release candidate | No blocking defects; owner and external playtest feedback |
| 1.0.0 | Release | All release gates verified; owner approves license/distribution |

Prioritize game feel and clarity over new infrastructure. Versions represent
scope, not calendar deadlines. If a milestone fails its acceptance gates, fix
the defect before integration. No accounts, multiplayer or custom engine.

## Decision gates

- Stable baseline: work on an isolated branch; verify before integration.
- Preserve v0.1 golden replays and old campaign saves.
- Route inspection is static reachability, not a throughput or score promise.
- Fairness milestone: change only the arbitration policy first; compare
  identical maps, cadences and tick counts.
- Make the game fun before adding more infrastructure.
- External playtesting, license and distribution decisions are release gates.
  CI alone cannot certify market readiness.

## Evidence discipline

Record the changed behavior, tests, reproducible commands, observed results and
limitations at every milestone. Distinguish the owner's design decisions
and initial implementation from AI-assisted code. See [release gates](RELEASE.md)
and [campaign](CAMPAIGN.md).
