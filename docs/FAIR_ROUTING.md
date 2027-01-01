# v0.6 — Fairness, pressure and responsive feedback

## A real engineering question

The original transport model deliberately used row-major destination reservation.
That keeps deterministic behavior simple but a saturated junction can repeatedly
prefer the same incoming lane. In v0.6 the owner requested the next milestone,
then explicitly requested effects and more engaging feedback. The coding agent
implemented a contained comparison and a new playable puzzle, with original
procedural sound effects, particles and optional presentation settings. This is
AI-assisted implementation and verification, not independently handwritten work.

## Controlled experiment

Both runs use the existing 14×8 junction.json, source period 1 simulation tick,
identical map, 10,000 simulated ticks, same source/depot geometry, same two-pass
occupancy/grant rules, and the same telemetry. Only the arbitration policy
parameter changes. No wall-clock time controls transport.

| Measurement | Row-major | Round-robin |
|---|---:|---:|
| Upper bay delivered | 4,994 | 2,497 |
| Lower bay delivered | 1 | 2,498 |
| Absolute delivery spread | 4,993 | 1 |
| Upper bay max consecutive wait (ticks) | 1 | 3 |
| Lower bay max consecutive wait (ticks) | 9,993 | 3 |
| Total delivered | 4,995 | 4,995 |
| In transit | 12 | 12 |
| Blocked moves | 54,959 | 64,947 |
| Local median elapsed milliseconds (five measured replicas) | 30.95 | 37.36 |

The lower bay is practically starved under row-major in this particular saturated
fixture. The rotating grant distributes access much more evenly without
increasing total delivery. It is not a universal improvement in throughput:
blocked moves increase here, and the same-machine measured runtime is higher in
this sample. The median comes from five fresh replicas following one unmeasured
warmup per policy. The elapsed time includes the per-tick conservation check,
is order-sensitive, is hardware/runtime-dependent, and is not an FPS or
general speed claim. Compare deterministic counters and hashes independently of
timing. Raw [local comparison output](evidence/v06-fairness-local.json).

Wait is the longest consecutive number of blocked move attempts for any crate
from a source (including currently waiting cargo), not end-to-end latency.
It resets when that crate moves; a newly spawned crate starts with zero wait.
Blocked moves count attempted moves that cannot enter a valid empty destination
or lose a simultaneous contention. Source metrics count actual spawned,
delivered, remaining and blocked cargo by original loading bay. They do not
count unsatisfied opportunities to spawn when a source is occupied.

## Implementation and complexity

```mermaid
flowchart TD
    Start[Tick-start occupancy] --> Target[First pass: eligible destinations]
    Target --> Grant[Per-destination grant selection]
    Grant --> Policy{Policy}
    Policy -->|Legacy| First[First row-major contender]
    Policy -->|Round-robin| Rotate[Next eligible incoming index after last grant]
    First --> Commit[Second pass: commit moves]
    Rotate --> Commit
    Commit --> Pressure[Source attribution / blocked wait]
    Commit --> Spawn[Spawn sources after moves]
    Pressure --> UI[Read-only pressure and quota UI]
    Spawn --> End[Swap buffers]
```

All contender decisions read tick-start occupancy. Grants are per destination,
not per global tick: among eligible incoming cells, choose the first index
strictly after its last grant, wrapping if necessary. Empty, blocked or absent
approaches do not consume turns. The winner and last-winner arrays avoid
allocations per arbitration. Work is O(width × height) per tick; auxiliary
space and telemetry are O(width × height). Row-major still picks the first
eligible contender and retains exactly its v0.1 fingerprint. The round-robin
hash additionally includes grant history, source origins, waits and source
accounting so replay comparison checks its hidden policy state too.

## Playable consequence

The ninth contract, Fair Junction, is unlocked when the eighth has been
completed, including by previously saved progress. Repair three missing belt
cells, then supply at least nine deliveries from each of the two marked bays;
total delivery needs twenty. A three-star no-hint reference run completes on
tick 50 with 10/10 source deliveries, three belts, 1,100 score, 303 blocked
moves and conserved cargo. The first eight reference solutions match the old
v0.4 result records exactly. The new contract uses the round-robin policy by
default, while the other eight continue to use legacy row-major. It is a
deliberate distinction, not a mid-game policy switch.

![Actual fair-junction game screen](media/v06-fair-junction.png)

The presentation shows current wait (amber at W2, red at W5) and source quotas.
The wait overlay can be hidden with T. Page controls let a player reach the
ninth contract with a mouse or keyboard. The game has short, locally synthesized
non-musical noise transients on build/removal, rejection, delivery and completion.
No external audio or melody is used. Audio is optional and failures are isolated
from the simulation. The separate sound toggle is persisted; older settings
files load with sound on. A 96-slot fixed particle pool adds visual feedback,
not game rules. Reduced motion removes particles, delivery pulses and
interpolation; no effect may alter a simulation tick.

![Actual settings with sound effects and reduced motion](media/v06-settings.png)

## Reproduction and evidence

Local Release solution build succeeded (zero warnings/errors), 89 of 89 tests
passed (16 added), and real MonoGame DesktopGL offscreen smoke completed Fair
Junction at tick 50. The virtual OpenAL device accepted 9 of 9 sound playback
attempts in the captured run, and the particle pool reached its 96-slot cap.
The mute/reduced-motion menu smoke completed Emergency Repair with no sound
attempts and zero particles. An intentionally unavailable OpenAL backend
raised NoAudioHardwareException; the game handled it and still completed Fair
Junction with the identical score and delivery count. See [runtime evidence](evidence/v06-runtime-local.json).
The screenshot review caught unsupported punctuation in new UI strings, which
was corrected before the final build.

```sh
dotnet restore IndustrialDispatch.sln
dotnet build IndustrialDispatch.sln -c Release --no-restore
dotnet test Tests/IndustrialDispatch.Tests -c Release --no-build
dotnet run --project Tools/LabRunner -c Release --no-build -- --compare Content/Assets/Scenarios/junction.json 10000
dotnet run --project Tools/LabRunner -c Release --no-build -- --campaign Content/Assets/Levels
dotnet run --project Platforms/DesktopGL -c Release --no-build
```

The engineering workflow began with the existing transport rules, modeled
contention in a tiny independent fixture to select realistic quota/deadline
values, then used the actual C# LabRunner to obtain measurements. The original
eight reference records and new ninth result are [committed evidence](evidence/v06-contracts.json).
The expanded regression suite checks policy repeatability, per-source cargo
conservation, pressure reset, quota validation, progress/paging, legacy settings,
bounded particle lifetimes and reproducible short PCM cues. The exact latest
commit's [CI run](https://github.com/nader-naderi/IndustrialDispatch/actions)
is the place to verify build, replay and complete packaged runtime results.

No independent playtest or physical speaker listening test is claimed.
Virtual audio-device playback, if available, is not evidence that the volume
or timbre is pleasing. Native Windows interactive play, larger/smaller device
display feedback and balancing all nine contracts remain user-facing release
gates. The goal is a reviewable incremental engineering workflow, not inflated
productivity numbers or a premature commercial-release claim.
