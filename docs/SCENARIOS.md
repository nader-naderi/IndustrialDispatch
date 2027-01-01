# Data-driven scenarios

Files reside in Content/Assets/Scenarios and are copied by the content builder
as raw JSON (not compiled XNB). Width and height are inferred from the
rectangular row array. A map has 1–128 rows and columns, and at least one source
and sink. Tick rate: 1–60; spawn period: 1–10,000 ticks. Unknown keys and symbols
are rejected rather than silently ignored.

| Symbol | Tile |
|--|--|
| . / # | Floor / wall |
| ^ > v < | Conveyor pointing North/East/South/West |
| U R D L | Source pointing North/East/South/West |
| X | Sink |

Three examples ship with the project: broken conveyor (repair missing segments),
parallel lanes (uncontended baseline), and merge junction (contended routing).
The same files drive the headless and graphical laboratories.
