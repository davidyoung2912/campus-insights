# V4: residents, buildings and how the company works (E17 to E24, E29 to E32)

Parent plan: `docs/industry-expansion-plan.md` (sections 3.4, 4, 5 and 9). This file is the checkpoint: a fresh session can resume from it. Read "Decisions for this phase" before building a part. Branch `feat/industry-v4`.

| Part | Domain | Review code | Status |
|---|---|---|---|
| V4a | E17 Fees and price disclosure | `fees` | built; builds and passes (reported by the user) |
| V4b | E18 Resident requests and response | `requests` | built; builds and passes (reported by the user) |
| V4c | E19 Community programmes | `programmes` | built; builds and passes (reported by the user) |
| V4d | E20 Reputation and public reviews | `reputation` | built; builds and passes (reported by the user) |
| V4e | E21 Conduct and community standards | `conduct` | built; builds and passes (reported by the user) |
| V4f | E22 Accommodation requests | `accommodations` | built; builds and passes (reported by the user) |
| V4g | E23 Internet and building technology | `network` | built; builds and passes (reported by the user) |
| V4h | E24 Access, keys and site security | `access` | built; builds and passes (reported by the user) |
| V4i | E29 Head office and shared services | `sharedservices` | built; builds and passes (reported by the user) |
| V4j | E30 Controls and internal audit | `controls` | built; builds and passes (reported by the user) |
| V4k | E31 Stores, turn materials, equipment and warranties | `supplychain` | built; builds and passes (reported by the user) |
| V4l | E32 Campus intelligence | `campus` | built; builds and passes (reported by the user) |
| V4m | Exception rules; screens in other apps | | built; builds and passes (reported by the user) |
| V4n | Deep pass: tools, Winston entries, introductions, demo lines, hub events | | to do, after your database step, `dotnet` run and a look |

## Summary

Twelve domains about the resident's year, the buildings and how head office and sites work together. Each gets a review on the V0 workbench, as in V2 and V3.

## What the code does today

- The review pattern of `industry-expansion-v2-plan.md`: catalogue `server/CampusInsights.Api/Domain/ReviewCatalog.cs`, pure builder in `Metrics/<Domain>Reviews.cs` over `Metrics/ReviewPage.cs`, loader partial `Data/ReviewStore.<Domain>.cs`, switch in `Services/ReviewService.cs`, then the registries commit `6e8f4ae` (V3h) touches. 28 reviews.
- Already held elsewhere, to read or extend and not duplicate: resident requests (`app.ResidentRequest`, `db/01-schema.sql:2942`), community events and check-ins (`app.CommunityEvent` :3051, `app.EventAttendance` :4539), concern routing (`app.ConcernRoute` :4557), listings (`app.LeasingListing` :3482), work orders (`dw.FactWorkOrder` :453), equipment and warranty dates (`dw.DimEquipment` :2604), purchase orders and invoices (:2695), surveys (:2729), close tasks and staff weeks (:2750), campus enrolment (:2714), academic terms (:214).

## Decisions for this phase

| Matter | Decision | Why |
|---|---|---|
| Facts and records | New facts are read-only `dw.*`; what a person records is `app.*` (the workbench's records). They are never added together and no published KPI moves. | As V2 and V3 |
| Living and Leasing records | The Insights reviews read seeded portfolio facts. Work on a single resident's request or event stays on the Living and Leasing staff screens. | Parent decision 12 |
| Restricted domains | Conduct gets `CONDUCT.READ`, `CONDUCT.WORK`; accommodations get `ACCOMMODATION.READ`, `ACCOMMODATION.WORK`, `ACCOMMODATION.DECIDE`. | Parent E21, E22 guards |
| Sensitive data | Codes, dates and counts only. No names, narrative, diagnosis, documents or movement records. `docs/data-classification.md` is written with the schema. | Parent section 10 |
| Slack | Conduct and accommodations send nothing. | Parent section 9 |
| Proposed apps | Patrol coverage is built in Insights under Facilities. | Parent decision 13 |
| Database | Tables in `db/01-schema.sql` (guarded). Seeds `db/seed/94-v4-*.sql` onwards, one per domain, each skipping when loaded. | One database step for the batch |
| Fixtures | `docs/kpi-fixtures.md` from section 103; limits are named constants flagged untuned. | Convention |

## Phases

The parts above, back to back. Each: schema and seed, loader, builder with hand-calculated tests, registries, OpenAPI and API reference, data classification, front-end checks, one commit. Stop after V4m for the database step, `dotnet` and a look; then V4n.

## Risks

- Size: twelve reviews of C# that cannot be compiled here. Errors will surface together.
- Stories must agree with the scenario catalogue (C-003 slow turns and late materials, W-001 longer live-on rule).
- Breadth over depth: each domain needs a story that ends in a decision.

## Open decisions

None blocking. Parent decision 3 (include conduct and accommodations as process tracking only) is taken as yes, since V4 names both.

## Changed from the plan

- V4m rules: nine count rules (seed `106-v4-rules.sql`), three on (internet below contract, fobs live after move-out, urgent work waiting on a part). No rule reads the conduct, accommodation or control tables.
- V4m other apps: a Living resident can ask for an accommodation, report a lockout or a lost fob; a Crew technician records a used part or a door repair; the public listing shows mandatory monthly fees.
- Deferred: the conduct notice to a resident, front desk lockout entry and the leasing manager's fee waiver proposal. The Community Assistant concern log and Connect liaison dates already exist.
- Seed numbers passed 99, so the two seed checks sort file names numerically, and the seed check now understands table variables.
