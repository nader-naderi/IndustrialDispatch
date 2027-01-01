# Architecture and correctness contracts

## Boundaries

The simulation project references only the base class library. The renderer
depends on simulation, never the reverse. The CLI and unit tests share the same
engine used by the game. Map dimensions, tile types and source cadence are read
from validated JSON files rather than hidden in rendering code.

A tick reads the current occupancy array. Each cargo chooses a neighbor from
the direction on its tile. Only empty tick-start conveyors and sinks qualify;
a reservation array limits each destination to one winner. Row-major order
breaks conflicts deterministically. Sources refill after movement according to
the configured period. Double buffering ensures an item cannot move twice in a
tick and blocks swaps. Sinks consume items at a rate of one per tick.

## Invariants

- Cargo conservation: spawned = delivered + in transit.
- An occupied cell holds one cargo identifier, and only sources or belts can
  hold cargo.
- One move per item and one accepted transfer per destination per tick.
- A map edit cannot remove a source, sink, wall, or occupied conveyor.
- Equal initialized states plus identical edits and tick counts produce the same
  fingerprint. Hash includes dimensions, tick cadence, topology, cargo IDs and
  counters, not wall-clock time.

## Performance

For N = width × height, tick time O(N) and storage O(N); three preallocated
occupancy/reservation buffers, no heap allocations in the tick loop. A state
hash is an explicit O(N) measurement that allocates a binary snapshot; it is not
called on every frame. Row-major contention is simple and auditable, but can
starve a later source in a saturated merge. This is a deliberately constrained
simulation model, not an optimal logistics planner. Traffic-aware arbitration
is a future experiment, whose effects can be measured against the baseline.

The desktop clock accumulates elapsed wall time and advances fixed simulation
ticks. Pause/single-step, speed multiplier and reset let the player investigate
causal behavior. Frame-time catch-up is bounded to prevent an unbounded update.
No continuous integration run can prove the absence of all bugs; the test suite
records specific properties and measured execution.
