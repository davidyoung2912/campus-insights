# V6: records, causes, plans, time and value

Parent plan: `docs/industry-expansion-plan.md` (sections 7.3 to 7.7). This file is the checkpoint: a fresh session can resume from it. Branch `feat/industry-v6`.

| Part | Contents | Database | Status |
|---|---|---|---|
| V6a | Record pages for ten kinds, search and conversation on them | public IDs on five tables, new thread subjects | built, awaiting your database step and `dotnet` run |
| V6b | Why did it move: the NOI tree | none | built, awaiting your `dotnet` run |
| V6c | Planners that propose | plans and vendor quotes | built, awaiting your `dotnet` run |
| V6d | Where the company's time goes | process steps and process changes, seeded | built, awaiting your `dotnet` run |
| V6e | What the app was worth: value record | findings, seeded | built, awaiting your `dotnet` run |
| V6f | Winston entries, introductions, demo lines, About labels, code map | none | not started |

All schema changes are additive and make one database step, handed over after V6f.

## Summary

V6 adds little data. It joins what the domains hold: one address for each record, one path from NOI to the records behind it, proposals a person can accept, the path work takes and where it waits, and what came of each finding.

## What the code does today

| # | Finding | Where |
|---|---|---|
| F1 | Only a property has a detail page. Project has an endpoint only, a lead a desk card. Building, unit, lease, vendor, equipment, campus and deal have none | `src/app/App.tsx:73-76`, `DevelopmentEndpoints.cs:15`, `features/constituent/ui/LeasingDesk.tsx` |
| F2 | `DimBuilding`, `DimUnit`, `FactLeaseAgreement`, `DimVendor` and `FactDeal` have no `PublicId` | `db/01-schema.sql:168,181,255,311,5329` |
| F3 | Search returns property, action, project, report and metric only | `Data/AnnotationStore.cs:103`, `Domain/AnnotationRules.cs:47-55` |
| F4 | Threads anchor to 16 subject types; none for building, unit, lease, vendor, equipment, campus or deal | `Domain/ThreadRules.cs`, `Data/ThreadStore.cs:122-200` |
| F5 | Who answers is a duty by property, region or organization, never per record | `app.Responsibility`, `Domain/ResponsibilityRules.cs` |
| F6 | Budget-to-actual NOI already bridges by account category with a reconciliation check; contributors are "a measured difference, never a cause" | `Metrics/FinanceCalculator.cs:292`, `Metrics/NoiVarianceContributors.cs` |
| F7 | Room proposals are greedy and accept only writes a review record; no turn, move, technician or capital sequencer; no vendor quotes anywhere | `Metrics/AssignmentReviews.cs:25-55`, `Domain/ToolCatalog.cs` |
| F8 | No API code writes room assignment, arrival, work order or turn facts; accepted work goes to `app.*` overlays | `Data/ReviewStore.cs:217` |
| F9 | Application stages, lead contacts and deposits have real dated history. Turns, purchases and approvals do not; `ActionActivity.Detail` holds a person's name | `db/01-schema.sql:302,2574,2695`, `ActionStore.cs:343` |
| F10 | The opportunity board is computed on each read, so a finding has no identity or first-found date | `Metrics/OpportunityReviews.cs` |
| F11 | Measured results exist for leasing pace only, in points | `Domain/OutcomeRules.cs`, `app.ActionTarget` |

## Proposals

### V6a Record pages
One route, `/records/:kind/:id`, and one endpoint, `GET /records/{kind}/{id}`. A record is header facts, sections from other domains, a timeline, open items, conversation and who answers. A section the person may not read is absent, not empty. A kind's own permission is checked and the property scope applied before anything is resolved.

| Kind | Owner (app) | Read permission |
|---|---|---|
| Property | Property Manager P06 (Insights); links the existing performance, structure and finance pages | PORTFOLIO.READ |
| Building, Unit | Property Manager P06; Facilities P11 | PORTFOLIO.READ; work and turns OPERATIONS.READ |
| Lease | Property Manager P06 | LEASING.READ. Codes and terms only, no resident |
| Lead | Leasing Manager LE06 (Leasing) | the existing lead permission; no new exposure to Insights |
| Vendor | Procurement P12 | OPERATIONS.READ; spend FINANCE.READ |
| Equipment | Facilities P11 | OPERATIONS.READ |
| Project | Development P13 | FINANCE.READ and OPERATIONS.READ, as today |
| Campus | University Partnership P10 | PORTFOLIO.READ |
| Deal | Asset Manager P04 | DEALS.READ |

Search gains these kinds. Review rows, tables and chart marks that name a record link to it. Threads gain the missing subject types. "Who answers" is the property's duty holder; a record without a property (campus, deal) says so.

### V6b Why did it move
**Owner:** Finance P03. **Also:** COO, Asset Manager. A tree on its own page under Finance: NOI, then revenue and expense, then account categories, then properties, then accounts. Built from the existing bridge (F6), so the parts add to the whole and the unexplained remainder is shown. Operating measures (occupancy, rent per bed, add-ons, turns, work orders) hang beside a node drawn dashed and labelled "related, not proven"; they are never added in. Each category names its owner role (C# constant). A node opens a figure question (existing) or a case. Drawn as an accessible nested list with lines, not a chart widget.

### V6c Planners that propose
Pure C# engines, each returning a proposal, its goal, and what it could not satisfy. A person edits and accepts; accepting saves a plan (`app.Plan`, `app.PlanLine`) and, where a review action already exists, raises it. Nothing writes `dw.*` and nothing applies itself.

| Planner | Owner | Proposes | Constraints shown | Accept also |
|---|---|---|---|---|
| Room assignment | P06 | lease to bed | floor plan, preferences, holds, signed first | `accept-bed` records |
| Turn schedule | P11 | order of units and crew days | move-in dates, crews and days available (entered) | none |
| Move weekend | P06 | slots and desk staff by hour | desk capacity, ready units | `plan-staffing` record |
| Technician day | CR04 (Crew) | work order order by building | priority, age, parts waiting | none |
| Capital allocation | P04 | which requests to fund | budget (entered), safety first, covenant headroom | `rank-request` records |
| Vendor award | P12 | a choice among quotes | price, record, insurance date | none |

Vendor award needs `app.VendorQuote`, seeded.

### V6d Where the company's time goes
**Owner:** COO P02. A review (`processtime`): for lead, turn, purchase, deposit and approval, the steps, median days waiting, how often it comes back, and before and after a recorded process change. By step and team only; no query selects a person. Lead and deposit come from existing facts; turn and purchase from a new `dw.FactProcessStep`; approvals from `app.ReviewRecordEvent`. Changes are `dw.FactProcessChange`. Before and after is shown as two figures with their counts, not as an effect.

### V6e Value record
**Owner:** Executive P01. **Also:** Finance. `app.ValueFinding`: what was found (kind, subject, property, first date, amount), when it was acted on, and then one of **measured** (a later fact shows it), **estimated** (a named, stated rule) or **not known**. The three are never added. Findings are captured from the opportunity board when the exception rule run runs, so they keep an identity after the source facts move on. A quarterly summary for the executive.

### V6f Around it
Winston page entries (no new tools beyond the existing nine read-only ones), introductions, demo lines, About labels, code map.

## Phases

V6a to V6f back to back, one commit each. Stop after V6f for the database step and one `dotnet` run.

## Risks

- XL and C# cannot be built here, so errors surface together at the end.
- Record pages cross many permissions: each section is checked on the server, and the ID gate covers the new routes.
- Adding `PublicId` to seeded tables needs a default, so existing seed files stay unchanged.
- A tree reads as cause: dashed links, fixed wording, related measures never summed.
- Planners trusted blindly: goal, constraints and unmet items are always shown.
- Process views used to watch staff: no person column in the source tables or queries.
- Seeded process history is invented; the page says it is synthetic.

## Open decisions

| # | Question | Taken as |
|---|---|---|
| 1 | Record pages for all ten kinds, or the five with no page first? | all ten, one shared layout |
| 2 | May accepting a plan raise review records, or only save the plan? | raise where an action already exists, after a confirm |
| 3 | Capture findings at the rule run, or compute on read? | rule run |
| 4 | Capital budget and crew hours: new tables or entered on the planner? | entered, starting values named and flagged untuned |

## Changed from the plan

- V6a: a lead has no `/records` page; it stays on the leasing desk, and Insights gets no new way to read one. Review rows and chart marks do not link to records yet; search, the property page and the record pages do.
- V6b: related measures are links without values. A node asks a figure question (on `FIN-007` at a property); it does not open a case, which has no link type for a part of a tree.
- V6c: the technician planner belongs to facilities, not the crew audience, which is a vendor. Accepting
  raises records only where a matching review action exists (beds, capital requests, staffing).
- V6d and V6e: standalone pages with their own endpoints, not reviews.
- V6e: the record is updated by a person with "Update the Record", not by the exception rule run, so it
  reads exactly what that person may read.
- V6c to V6e share one commit.
