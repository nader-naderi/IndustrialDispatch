# v0.3.0 engineering case study — route planning and reversible editing

The v0.2 campaign requires a player to infer whether a line connects to a depot.
This iteration adds an optional read-only route check (V), contextual messages
and undo (U). It does not reveal the authored solution or simulate ahead.

A route starts at a loading bay, follows the directed tile edge and stops on
a depot, floor gap, wall, edge of the map, another loading bay, or a repeated
tile. A visited set bounds a trace to the number of grid cells plus one terminal
edge. With S sources and N cells, worst-case inspection is O(S*N) time and
O(N+S) auxiliary space. The campaign bounds N to 112. The renderer caches results
by edit revision; advancing time without changing topology doesn't retrace.

```mermaid
flowchart LR
    A["Player changes a belt"] --> B["ContractSession"]
    B --> C["Edit revision"]
    C --> D["RouteInspection on read-only world"]
    D --> E["Connected bays and first obstruction"]
    B --> F["Undo log: maximum 256 edits"]
    G["Simulation tick"] --> H["Discard undo history"]
```

Connected means there is a directed path, not that the path is fast enough.
The core transport rules and state hashes remain unchanged. Pausing enables
editing, and undo reverses accepted changes before the next simulation tick.
Repeated paint on an already identical cell does not add undo entries.
Hint use is not refundable and the score is still calculated by ContractSession.

## Verification

Run the regression suite and scripted campaign smoke. Exercise mouse and
keyboard: paint a gap, undo, verify its stock and obstruction return; re-place
it and win. The static route check detects graph cycles and terminal conditions
without modifying the world or accruing hint penalties. Real player feedback
is still needed to evaluate whether these indicators make the game easier to learn.

![Actual rendered initial planning state](media/route-planning.png)

Local .NET 10.0.405 Linux verification: 47 passing xUnit cases (13 new),
Release build 0 warnings and 0 errors. All five reference contracts retain
their three-star outcomes and the original golden replays remain unchanged.
The SDL offscreen graphical smoke rendered this planning view, validated
coverage before and after undo, re-placed the removed belt, and completed the
first contract: 22 deliveries in 30 ticks, 3 stars, score 1180. Physical Windows
input on this revision and independent playtest feedback remain outstanding.


## Agentic AI workflow and ownership

Nader established the MonoGame project, asset imports, original rendering
baseline and repository. After trying v0.2, he reported that the game was good
and directed the next development pass toward a fun, progressively challenging
release. This increment was AI-assisted implementation in an isolated branch,
not a claim that the owner personally wrote these new files.

The agent inspected the existing campaign and selected a small, testable design
change: expose the player's actual directed topology without automatically
solving a puzzle. It implemented the pure C# inspection and bounded undo,
added regression coverage for endpoint classifications, stock, hints and edit
history, built the complete solution, ran the tests and five existing
reference solutions, then exercised the actual graphical entry point and
inspected screenshots. The branch is submitted for cross-platform CI before
integration. No measured AI-versus-human development-speed comparison was
conducted.

The main trade-off is exposing enough feedback to help first-time players
without eliminating meaningful decisions. V disables the route check; H
remains a separate reference hint that penalizes the score. U undoes only
changes since the last simulation tick, avoiding hidden rewinding of cargo.
The next experiment is richer puzzle progression and making the existing
vehicle, city, indoor and freight assets meaningful in the game. A future
playtest can assess completion, confusion and enjoyment; this case study
does not claim those outcomes in advance.

Earlier versions: [v0.1 laboratory](CASE_STUDY.md) and [v0.2 campaign](CAMPAIGN.md).
