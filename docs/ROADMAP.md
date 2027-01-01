# Industrial Dispatch — product & engineering roadmap

**Product direction:** a small, free desktop logistics puzzle game, not another
unfinished engine. The architecture is deliberately separated into pure
simulation, MonoGame presentation, content and reproducible verification.
See [white paper](WHITEPAPER.md) and [online diagram atlas](DIAGRAMS.md).

Dates are planning targets contingent on development/test progress, not commitments.

| Milestone | Target | Scope | Acceptance gate |
|---|---|---|---|
| 0.1 | Foundation | 3 JSON scenarios, deterministic grid transfers, editor, live cargo ledger, CLI, regression and documentation | 24 tests passing; golden 10k-tick hashes; Windows/Linux CI; Linux graphical smoke and screenshot |
| 0.2 | Week 1–2 | Replace/compare row-major arbitration with round robin; per-source counters | Identical workload rules, no cargo loss/duplication; deterministic replay of both policies; report throughput and max/mean wait per source, with measured fairness |
| 0.3 | Week 2–3 | First real puzzle slice, objective/score, designed level progression, tutorial, visual/audio feedback | Three finishable authored puzzles, explicit completion screen; score tests; 3 independent people complete tutorial and provide notes; actual Windows interaction smoke |
| 0.4 | Week 3–4 | Settings, progress persistence with version/migration, retry loop, packaging and performance profiling | Save/reload/recovery test, invalid save handling; Windows/Linux package builds and at least one manual run on each; report frame timings on named hardware; third-party/license review |
| 1.0 | Release candidate | Content polish, accessible controls, authored art cohesion, documentation, public downloadable release | Owner-selected license and distribution venue; 5 outside playtests; no unresolved blocking defects; verified download and launch on supported platforms |

## Decision gates

- Stable baseline: protect main by working in a branch and testing before
  integration; preserve the initial commit and evidence.
- Fairness milestone: change only the arbitration policy first, not map cadence.
  Compare identical scenario data and tick counts.
- Make the game fun before adding more infrastructure. A working laboratory
  alone does not establish a good game.
- Publish/version only when the owner approves distribution and licensing.
- Scope cuts: no multiplayer, online accounts, custom engine or live AI
  integration before v1.0.

## Current backlog

| ID | Work | Priority | Status |
|---|---|---|---|
| LAB-01 | Scenario validation and deterministic transfer | P0 | Implemented |
| LAB-02 | Regression/golden hashes and CLI artifacts | P0 | Implemented |
| LAB-03 | Graphical lab, rendering smoke, CC0 asset audit | P0 | Implemented; manual input verification outstanding |
| LAB-04 | White paper, diagrams, case study, evidence guide | P0 | Documented |
| LAB-05 | Review automated verification on main | P0 | Integration gate |
| ROUTE-01 | Baseline per-source throughput and wait accounting | P1 | Planned |
| ROUTE-02 | Deterministic round-robin alternative | P1 | Planned |
| ROUTE-03 | Controlled baseline vs round-robin report | P1 | Planned |
| GAME-01 | Goals, score and level-completion rules | P1 | Planned |
| GAME-02 | Tutorial and three authored puzzles | P1 | Planned |
| OPS-01 | Release packages, save recovery and manual input checks | P1 | Planned |

## Evidence discipline

Every milestone records the commit, changed behavior, tests, reproducible
commands, actual result and limitations. CI and screenshot links are part of
the portfolio, not decorative claims. User-defined design decisions and
AI-generated implementation proposals are distinguished.

## v0.2 scope update

The playable campaign was prioritized before the fair-routing experiment.
Five constrained contracts, progression, three-star scores, editable maps,
keyboard/mouse controls, save recovery and package jobs now exist as a v0.2
release candidate. All original v0.1 verification is preserved. The next gates
are owner/manual playtesting and independent player feedback; fair arbitration
is a separate future engineering experiment. See [campaign](CAMPAIGN.md) and
[release checklist](RELEASE.md) for what is verified versus still outstanding.
