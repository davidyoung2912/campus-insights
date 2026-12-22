# V3: costs, capital, ownership, compliance and openings (E9 to E16, E27)

Parent plan: `docs/industry-expansion-plan.md` (sections 3.4, 4, 5, 7.1 and 9). This file is the checkpoint: a fresh session can resume from it. Read "Decisions for this phase" before building a part. Branch `feat/industry-v3`.

| Part | Domain | Review code | Status |
|---|---|---|---|
| V3a | E9 Property tax and assessments | `tax` | built; builds and runs (reported by the user) |
| V3b | E10 Cash, reserves and rate hedges | `cash` | built; builds and runs (reported by the user) |
| V3c | E11 Acquisitions and disposals | `deals` | built; builds and runs (reported by the user) |
| V3d | E12 Management agreements and owner services | `agreements` | built; builds and runs (reported by the user) |
| V3e | E13 Weather, emergencies and continuity | `emergencies` | built; builds and runs (reported by the user) |
| V3f | E14 Energy performance | `energy` | built; builds and runs (reported by the user) |
| V3g | E15 Licences, permits, training and rule changes | `licences` | built; builds and runs (reported by the user) |
| V3h | E16 Furniture, pests, water and mould | `condition` | built; builds and runs (reported by the user) |
| V3i | E27 Opening a new building, and the showcase demo script (parent 7.1) | `openings` | built; builds and runs (reported by the user) |
| V3j | Exception rules; screens in other apps | | built; builds and runs (reported by the user) |
| V3k | Deep pass: tools, Winston entries, introductions, demo lines, hub events | | built; builds and runs (reported by the user) |

## Summary

Nine domains nobody can yet see: what the buildings cost, where the cash is, what is being bought or sold, what is owed to owners, what could go wrong and whether the next building opens on time. Each gets a review on the V0 workbench, as in V2.

## What the code does today

As `industry-expansion-v2-plan.md` describes it (catalogue `Domain/ReviewCatalog.cs`, pure builder over `Metrics/ReviewPage.cs`, loader partial `Data/ReviewStore.<Domain>.cs`, switch in `Services/ReviewService.cs`, the same registries), now with 19 reviews. Data to reuse rather than copy: `dw.FactLoan`, `dw.FactCovenantTest`, `dw.FactInsurancePolicy`, `dw.FactUtilityReading`, `dw.DimProject` and `dw.FactProjectMilestone` (PRJ-C004 is already at risk), and the C-004 fall leases.

`app.ReviewRecord` needs a property or a project (`CK_ReviewRecord_Anchor`), so a deal that is neither cannot carry records yet.

## Decisions for this phase

| Matter | Decision | Why |
|---|---|---|
| Facts and records | New facts are read-only `dw.*`; what a person records is `app.*`. They are never added together and no published KPI moves. | As V2 |
| One review per domain | Each domain is a review code above | Reuses the workbench, records, second-person rule, export and audit |
| Permissions | Existing codes where the persona matches. Deals get their own (`DEALS.READ`, `DEALS.WORK`, `DEALS.APPROVE`). | Parent E11 guard |
| Deals without a property | Each deal is anchored to a property we hold on its campus, so records keep the usual scope | A target is not yet a property; no constraint change |
| Proposed apps (Safety, Projects, Talent, Capital) | Screens are built in Insights for the personas the parent plan names | Parent 3.4 |
| Database | Tables in `db/01-schema.sql` (guarded). Seeds `db/seed/82-v3-*.sql` onwards, one per domain, each skipping when loaded. | One database step for the batch |
| Money | No bank connection and no payment instruction; penalty and appeal figures are estimates and say so | Parent guards |

## Phases

The parts above, back to back. Each: schema and seed, loader, builder with hand-calculated tests, registries, OpenAPI and API reference, data classification, front-end checks, one commit. Stop after V3j for the database step, `dotnet` and a look; then V3k.

## Risks

- Size: nine reviews of C# that cannot be compiled here. Errors will surface together.
- Stories must agree with the scenario catalogue (W-001 reassessed, S-003 storm and water, C-004 slips).

## Open decisions

None blocking.

## Changed from the plan

- V3b: the thirteen weeks are a CONTROL chart (value inside a range), since a fan is not a widget chart kind. The projection takes off the tax bills of V3a.
- V3i: the opening date range is a spread chart of each workstream’s finish against the planned opening, not a fan. The programme covers the C-004 second phase only.
- V3j: nine count rules, three on (tax appeal windows, expired licences, late openings).
- V3j other apps: a Crew technician records a treatment or replacement on a unit job, and the leasing manager sees late openings with signed beds. Punch items are not worked in Crew: the programme holds weekly punch counts only, with no items to close. Residents already report through existing requests.
- V3k: one tool a domain over the review's own facts. Hand-offs reuse the two V2 events, so no new seed or Slack change was needed; those about deals, fee disputes and hedges stay in the app. Conversations already anchor on review records. Count-only digests, incident channels and announcements with confirmation (collaboration C6) are not built here.
