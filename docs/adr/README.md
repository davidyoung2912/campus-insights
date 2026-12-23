# Architecture decision records

One short file per decision that shapes the build. Copy `000-template.md`, number it, and link it from the phase that applies it. A decision that is replaced stays in the folder, marked "Superseded by ADR-NNN".

| ADR | Decision |
| --- | --- |
| 001 | Stack and pinned versions |
| 002 | BIGINT keys inside, GUID public ids outside |
| 003 | Sign-in follows `princess`, not an external OIDC provider |
| 004 | Dapper with hand-written SQL, no EF Core |
| 005 | One modular API; the server owns every number |
| 006 | Fictional data only, and a standalone product |
| 007 | The app shell works offline; business data never does |
| 008 | English only |
| 009 | The UX follows `princess` |
| 010 | Database changes after the baseline |
| 011 | Schema revision 1 (before any API code) |
| 012 | Charts are hand-built SVG, not a chart library (amended by 013) |
| 013 | d3 layout modules (hierarchy, sankey, shape) for treemap, Sankey and similar; we still draw the SVG |
| 014 | Mycroft is part of the modular monolith, hybrid by design (proposed) |
| 015 | A virtual capture layer, with SQL Server CDC simulated by triggers in the demonstration (proposed) |
| 016 | SignalR carries hints; a durable change cursor is the guarantee (proposed) |
| 017 | The hybrid AI boundary: Claude explains, suggests and proposes; code decides (proposed) |
| 018 | Resetting the demonstration data from inside the app (proposed) |
| 019 | Depth in pictures is hand-built isometric SVG and CSS |
| 020 | DataScope compiles queries from hand-written registry fragments |
