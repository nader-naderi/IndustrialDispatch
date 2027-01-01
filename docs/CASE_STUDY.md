# Industrial Dispatch: AI-assisted engineering under test

## Why this project exists

The challenge is not to generate the most lines of game code. It is to use AI
to accelerate the move from a fresh MonoGame template to a reproducible system
that a developer can examine, test, run, and challenge. Nader Naderi initialized
the project locally, installed the .NET 10 SDK and MonoGame templates, and
resolved the build-time YamlDotNet security advisory by upgrading to 18.1.2.
He imported the CC0 art, corrected a content-path mismatch, ran the visible
factory spritesheet demo and committed the 42-file baseline (261228f).

The subsequent laboratory is explicitly AI-assisted. It preserves the original
project and replaces the demonstration-only Game1 loop with a functional
conveyor routing experiment. No claim is made that the code was written without
assistance, that an external model controls the game, or that its prototype is a
shipped commercial title.

## Hypothesis

Separating an engine from its presentation and configuring scenarios with data
allows AI-generated proposals to be checked with concrete evidence: invariants,
repeatable replay hashes, headless measurements, and interactive observations.
The pure C# implementation can evolve without requiring a graphics device for
every test.

## Experimental method

1. Define explicit map syntax, simulation ordering and cargo conservation.
2. Implement the smallest useful model, including conflict handling and safe edits.
3. Exercise invalid inputs, routing, contention, source cadence and replay.
4. Run each scenario for a fixed number of ticks twice. Compare deterministic
   hashes; record execution time separately as environment-dependent evidence.
5. Exercise the same world inside the MonoGame window. The Linux smoke entry
   point opens the graphical runtime and exits automatically after 30 draws.
6. Review code, test evidence and known limitations before integrating the
   branch. A human maintainer is responsible for evaluating the result.

## Evidence

See the [repository Actions](https://github.com/nader-naderi/IndustrialDispatch/actions)
for build and test outputs and headless JSON artifacts. Baseline code on Windows
was built and rendered by the owner. Headless results and UI smoke checks for the
laboratory must not be attributed to the owner or claimed successful until
verified. Benchmark results are illustrative on the measured host, not
generalized performance promises.

This is a **methodology case study**, not a controlled scientific study of AI
productivity. No human-only baseline, labor-time comparison or percentage of
productivity gain has been measured. The development method demonstrates how AI
can create a proposal and verification artifacts; it does not establish that AI
alone can certify quality.

### Measured local experiment: 10,000 simulation ticks

| Scenario | Spawned | Delivered | In transit | Blocked moves | Conservation |
|---|---:|---:|---:|---:|---|
| Parallel lanes | 10,000 | 9,992 | 8 | 0 | PASS |
| Merge junction | 5,007 | 4,995 | 12 | 54,959 | PASS |
| Broken conveyor | 7 | 0 | 7 | 69,959 | PASS |

All results reproduced exactly, including their SHA-256 state fingerprints, in
a second process; golden-hash tests now guard these values. The difference
between blocked and repaired states illustrates the value of diagnosis via
explicit telemetry. A test additionally proves that fixing the three missing
conveyors in the broken map produces the same state hash as the parallel-lane
baseline. These scenario comparisons are not claims of a controlled AI speedup.

The Linux release build and 24 regression tests passed locally. The real MonoGame
runtime drew 30 frames with an offscreen SDL OpenGL context and executed the
scripted repair through the public editing API, producing deliveries and a
successful conservation check. [Rendered screenshot](media/laboratory.png) and
[raw JSON evidence](evidence/local-linux.json). The screenshot was captured from
the render target, not a mockup. Interactive keyboard and mouse controls and
Windows graphical execution remain unverified until manually exercised.

## Limitations and future comparisons

The current engine uses deterministic row-major arbitration with intentional
backpressure. It is not fair under all workloads. No concurrency, save format,
networking, publication or commercial playtesting is claimed. Next experiment:
compare alternate arbitration policies under identical workloads, asserting
conservation and reproducibility and recording throughput and wait times.
