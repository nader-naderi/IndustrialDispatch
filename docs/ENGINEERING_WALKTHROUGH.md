# Industrial Dispatch v0.1–0.7: technical walkthrough

Use this as a source-reading guide, not interview answers to memorize. The owner
set up the initial MonoGame project and imported the assets, committed the
rendering baseline, directed the data-driven experiment and successive product
goals, and has reported trying earlier working builds. The coding agent
implemented and verified subsequent changes with those directions. Exactly
which revision the owner's latest informal positive feedback covered is not
established. Do not imply you personally wrote, independently playtested or
benchmarked all agent-authored code; demonstrate you understand and can modify it.

## Read and run in this order

| Milestone | Main source / evidence | What to inspect hands-on |
|---|---|---|
| v0.1 | [Scenario](../Simulation/Scenario.cs), [DispatchWorld](../Simulation/DispatchWorld.cs), [original lab](WHITEPAPER.md) | JSON validation, double buffers, tick-start occupancy, cargo conservation, state hash |
| v0.2 | [ContractSession](../Simulation/Campaign.cs), [CampaignProgress](../Simulation/ProgressStore.cs), [campaign](CAMPAIGN.md) | budget, hints, retry, win/loss, best-result comparisons |
| v0.3 | [RouteInspection](../Simulation/RouteInspection.cs), [planning case study](ROUTE_PLANNING.md) | topology vs actual throughput, undo semantics before a tick |
| v0.4 | [district logistics](DISTRICT_LOGISTICS.md), [level JSON](../Content/Assets/Levels/) | multi-depot quotas, thematic presentation, reference solutions |
| v0.5 | [CampaignNavigation](../Simulation/CampaignNavigation.cs), [DisplayPreferences](../Simulation/DisplayPreferences.cs), [front-end](FRONT_END.md) | screen flow, lock gating, logical canvas, input geometry, wheel wrapping |
| v0.6 | [DispatchWorld](../Simulation/DispatchWorld.cs), [feedback](../Source/Presentation/CampaignGame.Feedback.cs), [fairness experiment](FAIR_ROUTING.md) | per-destination grant rule, source attribution and max wait, bounded particles, transient SFX |
| v0.7 | [ProgressStore](../Simulation/ProgressStore.cs), [discard UI](../Source/Presentation/CampaignGame.Discard.cs), [quality tests](../Tests/IndustrialDispatch.Tests/QualityTests.cs), [review](QUALITY_CHECKPOINT.md) | reproduced bugs, persistence fallback, focus guard, deliberate loss prevention, actual input path |

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
dotnet run --project Tools/LabRunner -c Release --no-build -- --compare Content/Assets/Scenarios/junction.json 10000
dotnet run --project Platforms/DesktopGL -c Release --no-build
```

Open the debugger and place breakpoints in Step, Prefer, ContractSession.Tick,
ProgressStore.ReadValid, CampaignGame.Update and CanvasViewport.TryMap.
Trace one cargo from source to depot, one blocked attempt, the award of a star,
a three-star save, and a focus change. Verify the values in the debugger match
the HUD. Change a single fixture on a separate local branch; predict the
outcome before running the relevant test.

## Questions worth defending

1. Why read only tick-start occupancy? What happens if a crate could move
   through newly vacated cells in the same tick? Explain why the two-pass grant
   and commit avoids order-dependent eligibility. Time O(width × height), space
   O(width × height); the scan processes even empty cells. No claim that it is
   optimal for a sparse huge world.
2. What is the invariant? Spawned equals delivered plus in-transit. Attribution
   adds per-source sums. Show counter updates on move, sink delivery and spawn.
   Conservation does not prove a contract is solvable or fair.
3. How did the fairness experiment isolate the variable? Same 14×8 map, source
   cadence, 10,000 ticks, and instrumented engine; only arbitration policy changes.
   Row-major yields 4,994/1 vs round-robin 2,497/2,498, both total 4,995. Explain
   why blocked moves increased and measured elapsed time is not a general FPS
   claim. State the difference between consecutive blocked ticks and latency.
4. Why is static route reachability not simulation validation? A connected lane
   can be congested. Show a route loop and a feasible source quota solution.
5. Why not serialize in-flight freight? The product deliberately saves completed
   best results, not current shift state. Discuss benefits, drawbacks, atomic
   replacement and backup tradeoffs. Reproduce invalid-version JSON, missing
   primary and sparse progress on test files, not personal data.
6. Why does the view have a logical canvas? One coordinate system for rendering
   and input, scale/letterbox transform, reject clicks in bars. Explain why
   display fit and focus checks matter independently of simulation.
7. How do you keep effects from changing game rules? Noise transients and fixed
   particle slots are presentation-only. Reduced motion and mute change no
   simulation tick. Virtual audio playback is not a hearing test.
8. What prevents AI-generated code from being presented as competence by itself?
   Walk through an actual defect, evidence, minimal correction, regression,
   review and CI gate. Be ready to perform the same reasoning live without
   relying on a generated explanation. Discuss where you accepted, questioned
   or changed an agent's decision.
9. What remains unproved? Native Windows interactive play, listening quality,
   independent player discovery/pacing, actual accessibility feedback, high-DPI
   coverage and owner's distribution/license approval. No commercial release.

## Review exercises

- Run an altered junction cadence on a scratch file and explain why balanced
  throughput could change. Compare policies under a nonsaturated configuration.
- Add a new malformed save shape and write the regression before changing code.
- Change a UI letterbox transform on a private scratch branch and observe a
  failed actual click test; reverse it.
- Try completing a quota shift with only the aggregate target. Explain why it
  cannot win. Then consider a more efficient connected route without the hint.
- Investigate an actual playtest complaint using a reproducible scenario and
  evidence instead of automatically adding more features.

The project is a legitimate agent-assisted engineering case study because the
code, measurements and limitations are inspectable. It does not by itself prove
seniority, unusually high productivity, or successful commercial shipping.
