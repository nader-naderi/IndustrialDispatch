# Architecture atlas
## Online, versioned diagrams

Every Mermaid diagram below renders directly on GitHub. All diagrams marked
**implemented** depict the v0.1 repository, not a proposed enterprise stack.
The last diagram is explicitly planned. Use these alongside the
[technical white paper](WHITEPAPER.md) and [architecture contracts](ARCHITECTURE.md).

## 1. Context — implemented

```mermaid
flowchart LR
    Player["Player: route and repair cargo"] --> Desktop["DesktopGL game"]
    Engineer["Engineer: headless experiment"] --> CLI["LabRunner"]
    Author["Level author: JSON"] --> Files["Scenario data"]
    Art["CC0 PNG source assets"] --> Pipeline["Content Builder"]
    Files --> Pipeline
    Pipeline --> Desktop
    Files --> CLI
    Desktop --> Logic["Simulation library"]
    CLI --> Logic
    Tests["xUnit verification"] --> Logic
    Desktop --> View["Rendered laboratory and metrics"]
    CLI --> Evidence["JSON experiment evidence"]
```

The game and CLI run entirely offline. No external service, inference API or
database is required.

## 2. Components and dependency direction — implemented

```mermaid
flowchart TB
    subgraph External["Input and output"]
        Keys["Keyboard / mouse"]
        JSON["JSON scenario files"]
        PNG["PNG spritesheets"]
        Monitor["Desktop window"]
    end
    subgraph Presentation["Presentation boundary"]
        Game["Game1"]
        Font["PixelText"]
        Canvas["1280 x 800 render target"]
        Clock["Fixed-step accumulator"]
    end
    subgraph Core["Pure .NET simulation"]
        Loader["Scenario.Load / Parse"]
        State["DispatchWorld"]
        Tiles["Tile[] topology"]
        Buffers["Current / next cargo arrays"]
        Res["Reservation array"]
        Metrics["DispatchMetrics"]
        Hash["StateHash (SHA-256)"]
    end
    subgraph Verification["Engineering drivers"]
        Runner["LabRunner"]
        Unit["24 xUnit regression tests"]
        CI["Windows / Linux CI"]
    end
    Keys --> Game
    Game --> Clock
    Game --> Loader
    JSON --> Loader
    Loader --> State
    Clock -->|"Step"| State
    Game -->|"TrySetBelt / inspect"| State
    State --> Tiles
    State --> Buffers
    State --> Res
    State --> Metrics
    State --> Hash
    Metrics --> Game
    Game --> Font
    PNG --> Game
    Font --> Canvas
    Game --> Canvas
    Canvas --> Monitor
    Runner --> Loader
    Runner --> State
    Unit --> State
    CI --> Unit
    CI --> Runner
    CI --> Game
```

Arrows indicate dependencies or calls/data access. Inside the simulation no edge
returns to MonoGame.

## 3. Data and content lifecycle — implemented

```mermaid
flowchart LR
    subgraph Source["Repository inputs"]
        CSharp["C# source"]
        Tiles["Content/Assets/Textures PNG"]
        Data["Content/Assets/Scenarios JSON"]
    end
    subgraph Build["dotnet build"]
        Managed["Compiler and project references"]
        Builder["MSBuild BuildContent target"]
        XNB["Texture importer + processor"]
        Copy["IncludeCopy rule"]
    end
    subgraph Output["Desktop output"]
        DLL["Game + simulation DLL"]
        Content["Content/Textures XNB"]
        RuntimeJSON["Content/Scenarios JSON"]
    end
    CSharp --> Managed --> DLL
    Tiles --> Builder --> XNB --> Content
    Data --> Builder --> Copy --> RuntimeJSON
    DLL --> Run["MonoGame runtime"]
    Content --> Run
    RuntimeJSON --> Run
```

Textures are platform-built graphics content. JSON remains inspectable and
editable data, not a hardcoded texture or logic definition.

## 4. A single tick — implemented

```mermaid
flowchart TD
    Start["Increment tick"] --> Copy["Copy current occupancy to next; clear reservations"]
    Copy --> Loop{"More occupied cells in row-major order?"}
    Loop -->|Yes| Target["Compute directed neighbor"]
    Target --> Valid{"In bounds, valid type, empty at start, unreserved?"}
    Valid -->|No| Block["Increment blocked moves; cargo stays"]
    Block --> Loop
    Valid -->|Yes| Reserve["Reserve destination; clear next origin"]
    Reserve --> Sink{"Destination is sink?"}
    Sink -->|Yes| Delivery["Increment delivered; decrement inventory"]
    Sink -->|No| Transfer["Write cargo ID to next occupancy"]
    Delivery --> Loop
    Transfer --> Loop
    Loop -->|No| Cadence{"Spawn period reached?"}
    Cadence -->|Yes| Spawn["Fill empty sources; increment generated and inventory"]
    Cadence -->|No| Swap["Swap current and next buffers"]
    Spawn --> Swap
    Swap --> Finish["Publish metrics; next tick"]
```

No move reads the next buffer to decide whether a destination was available.
This avoids order-dependent multi-cell movement. Reserve once per destination;
the conservative rule creates observable backpressure.

## 5. Interaction and simulation pacing — implemented

```mermaid
sequenceDiagram
    actor Player
    participant Game as MonoGame host
    participant World as DispatchWorld
    participant Render as Renderer
    Player->>Game: Choose brush and place belt
    Game->>World: TrySetBelt(x, y, direction)
    World-->>Game: accepted or rejected
    Player->>Game: Space to run / N to step
    Game->>Game: Accumulate fixed-tick budget
    loop While fixed-tick budget remains
        Game->>World: Step()
        World-->>Game: Updated state and metrics
    end
    Game->>Render: Draw tiles, cargo and counters
    Render-->>Player: Window frame
```

Frame rate does not define simulation rule ordering. Reset reconstructs the world
from scenario data. Removing an occupied belt fails rather than silently dropping cargo.

## 6. Contention example — implemented

```mermaid
flowchart TB
    subgraph AtStart["Tick start"]
        A["Cargo A - earlier row"]
        B["Cargo B - later row"]
        Empty["Empty target"]
        A --> Empty
        B --> Empty
    end
    subgraph Decisions["Reservation"]
        Win["A reserves target"]
        Wait["B sees reserved target and waits"]
    end
    A --> Win
    B --> Wait
    Win --> EndA["Next: target contains A"]
    Wait --> EndB["Next: B remains at origin"]
```

The example is intentionally not a fair scheduler. The later source may wait
repeatedly under congestion. This is the v0.2 experiment opportunity.

## 7. Automated verification pipeline — implemented

```mermaid
flowchart LR
    Commit["Reviewable commit"] --> Matrix{"CI matrix"}
    Matrix --> Win["Windows runner"]
    Matrix --> Linux["Linux runner"]
    Win --> WBuild["Restore and build"]
    Linux --> LBuild["Restore and build"]
    WBuild --> WTests["24 regression tests + 3 paired experiments"]
    LBuild --> LTests["24 regression tests + 3 paired experiments"]
    LTests --> Gui["X11 virtual-display smoke: scripted repair, 30 frames"]
    WTests --> Artifacts["TRX and JSON evidence"]
    Gui --> Artifacts
    Artifacts --> Gate{"All required checks pass?"}
    Gate -->|Yes| Review["Eligible for reviewer integration"]
    Gate -->|No| Fix["Investigate logs and repair failure"]
    Fix --> Commit
```

Two replays per scenario compare full metrics, hashes and cargo balance. Golden
hash tests make deterministic behavior stable across independent runners.
CI does not validate manual interactive usability or guarantee a release.

## 8. Product evolution — planned, not implemented

```mermaid
flowchart LR
    A["v0.1 lab: deterministic core, tests, UI"] --> B["v0.2: arbitration experiments"]
    B --> C["v0.3: objective-driven puzzle slice"]
    C --> D["v0.4: saves, settings, playtesting, packages"]
    D --> E["v1.0: verified free desktop release"]
    B -.-> Fair["Per-source wait / throughput"]
    C -.-> Levels["Tutorial and objectives"]
    D -.-> Verify["Recovery and platform validation"]
    E -.-> Publish["Owner-approved distribution"]
```

Future components are bounded by the [milestone acceptance gates](ROADMAP.md);
they are not represented as working features today.

## 9. Campaign boundary — v0.2 implemented

```mermaid
flowchart LR
    ContractJSON["Five contract constraints and maps"] --> Session["Pure ContractSession"]
    Session --> World["Existing deterministic DispatchWorld"]
    Game["Campaign presentation"] --> Session
    Session --> Rewards["Win/loss and score"]
    Game --> Progress["ProgressStore"]
    Rewards --> Progress
    Progress --> Save["Versioned JSON and backup"]
    Solver["Headless reference solver"] --> Session
    Verification["Regression tests"] --> Session
    Verification --> Progress
```

See the complete [v0.2 campaign state machine and rules](CAMPAIGN.md).
