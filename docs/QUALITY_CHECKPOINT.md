# v0.7 — Review, fix, verify, then stop

The owner asked for an engaging game without AI slop and reported positive
informal feedback while trying a working build. The exact revision and
independence of that feedback were not established. The owner directed the
milestone; the coding agent performed the source review, implementation and
verification. This release intentionally adds no simulation algorithm, puzzle,
or game framework.

## Reproduced defects

The agent ran a tiny standalone .NET diagnostic against the unchanged v0.6 main
before editing the repository. The output was:

```text
settings THREW: InvalidDataException
progress THREW: InvalidDataException
missing primary: 0 best records, warning=<none>
sparse progress: third unlocked=True
```

| Defect | Correction | Verification |
|---|---|---|
| Valid JSON but unsupported settings version throws at startup | Explicitly catch InvalidDataException; use defaults and preserve file | Semantic-invalid and missing field test cases |
| Invalid save schema throws instead of recovering | Load validated complete snapshot; recover valid backup, never replace during load | Version/result/null validation and backup preservation tests |
| Missing primary silently discards valid backup | Attempt recovery even with missing primary | Valid and invalid backup regression |
| Sparse progress can skip an earlier locked shift | Require all previous completion records; retain existing records | Sparse save regression |
| Small displays launch at an oversized minimum preset | Use same fit helper on initial launch and settings | 800×480 and 640×480 mathematical tests |
| Arrow navigation wraps to invisible/bad grid positions | Arrow keys follow visible two-column page; Tab/page controls remain | Grid edge and last-page regression |
| Retrying/cycling/leave can discard active work unexpectedly | Explicit discard dialog; Keep Shift selected by default | Guard tests and actual first-shift cancellation in playthrough |
| Focus loss was checked after input processing | Reject inactive input, reset edge state, pause first | Normal-entry-point focus test in packaged game |
| Tiny briefing, color-only quota status and unclear score breakdown | Two-line readable brief, MET/OPEN indicators, three star conditions and failure detail | Actual rendered capture inspection |

The source review specifically found the .NET exception hierarchy mistake:
InvalidDataException is not IOException. This is precisely why a semantic
invalid test matters in addition to broken JSON syntax. No changes were made to
the core transport algorithm or schema, and all prior reference evidence is kept.

![Actual v0.7 fair junction running](media/v07-fair-junction.png)

![Actual v0.7 score breakdown](media/v07-outcome.png)

## Local results

The recovered clean Linux checkout restored dependencies and built the Release
solution with zero warnings and errors (31.89 seconds). 109/109 tests passed,
including 20 new targeted regression cases. All nine headless reference records
are equal to the v0.6 evidence. Actual MonoGame DesktopGL offscreen smoke
completed Fair Junction (20 deliveries, 50 ticks, 3 stars, score 1100); virtual
OpenAL accepted 10/10 playback calls, and the 96-slot particle pool remained
bounded. The menu smoke completed Emergency Repair with mute/reduced motion:
zero audio attempts and zero particles. The screenshots above are the actual
rendered game, not a mockup. Native speaker quality remains unverified.

[Local evidence](evidence/v07-local.json).

## Verification strategy

The headless runner is necessary to validate every authored reference and
legacy replay, but it does not exercise human-facing controls. The normal
packaged entry point therefore also receives real X11 keyboard/mouse actions
through a fresh temporary profile. The script first runs an unsolved shift,
retries, requests Retry after a correct placement then cancels, transfers focus
to another X11 window and resumes, plays every known reference route and checks
the actual persisted Best records against the v0.6 evidence for all nine shifts.
It exits through the game's Home screen. This is scripted input replay, not an
independent test of how enjoyable or discoverable the puzzles are.

See [script](../scripts/playthrough-input.sh), [manual checklist](PLAYTEST_CHECKLIST.md),
[technical walkthrough](ENGINEERING_WALKTHROUGH.md) and
[CI](https://github.com/nader-naderi/IndustrialDispatch/actions). Windows build
and packaging do not by themselves prove interactive Windows operation.
Physical speaker audio, independent player feedback, high-DPI behavior and
distribution approval still require human review. Keep the scope of the next
milestone bounded until that evidence exists.
