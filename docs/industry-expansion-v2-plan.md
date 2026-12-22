# V2: protect leases and revenue (E25, E26, E28, E1 to E8)

Parent plan: `docs/industry-expansion-plan.md` (sections 3.4, 4, 5 and 9). This file is the checkpoint: a fresh session can resume from it. Read "Decisions for this phase" before building a part.

| Part | Domain | Review code | Status |
|---|---|---|---|
| V2a | E25 Lead desk, and review areas in the list | `leads` | built; build and tests pass (reported by the user) |
| V2b | E26 Renewal desk | `renewals` | built; build and tests pass (reported by the user) |
| V2c | E28 Revenue assurance | `assurance` | built; build and tests pass (reported by the user) |
| V2d | E1 Screening and guarantors | `screening` | built; build and tests pass (reported by the user) |
| V2e | E2 Lease changes | `changes` | built; build and tests pass (reported by the user) |
| V2f | E3 Room assignment and matching | `assignments` | built; build and tests pass (reported by the user) |
| V2g | E4 Security deposits | `deposits` | built; build and tests pass (reported by the user) |
| V2h | E5 Payments and cash timing | `payments` | built; build and tests pass (reported by the user) |
| V2i | E6 Add-on revenue | `addons` | built; build and tests pass (reported by the user) |
| V2j | E7 Summer and short stays | `shortstays` | built; build and tests pass (reported by the user) |
| V2k | E8 Move-in and move-out days | `movedays` | built; build and tests pass (reported by the user) |
| V2l | Screens in other apps (the wide pass list below); exception rules | | built; build and tests pass (reported by the user) |
| V2m | Deep pass: Home widgets, tools, Winston entries, introductions, demo lines, hub events | | built; front end checked (test, lint, tsc, build); C# and seed 77 not run |

## Summary

Eleven domains about leases that are signed but not safe and revenue that is earned but not billed. Each gets a review on the V0 workbench: figures, up to four charts, lists, actions and seeded data with a story. Residents' and prospects' own steps go in their apps (V2l).

## What the code does today

- A review is a catalogue entry (`Domain/ReviewCatalog.cs`), a pure builder (`Metrics/*Reviews.cs` over `Metrics/ReviewPage.cs`), one loader partial (`Data/ReviewStore.<Domain>.cs`) and a switch arm in `Services/ReviewService.cs:181`. People's records are `app.ReviewRecord` (lines, history and evidence codes since V0).
- Registries that name each review: `Services/ReviewDashboardBuilder.cs`, `Domain/WidgetCatalog.cs`, `Endpoints/WorklistDashboardEndpoints.cs`, `features/reviews/logic/reviewIcons.ts`, `features/home/logic/quickTasks.ts`, `features/teamwork/logic/collectionPages.ts`, `features/about/domain/latest.ts`, `tests/EmptyReviewFacts.cs`.
- Warehouse leads are `dw.FactProspect` and `dw.FactLeadEvent` (day of inquiry and response minutes; no time of day, attempts or lost reason). Leads the Leasing team works are separate: `app.LeasingLead`, `app.LeasingLeadWork`, `app.LeasingLeadHistory`, `app.LeasingTourBooking`.
- Renewal measures come from `dw.FactRenewalEvent` (counts by property and cohort). Offers residents answer are `app.ResidentRenewalOffer` and `app.ResidentRenewalDecision`.
- Leases are `dw.FactLeaseAgreement`, `dw.FactLeaseEvent` and `dw.FactLeaseChargeSchedule`; nothing checks one lease against what was billed.

## Proposals: decisions for this phase

| Matter | Decision | Why |
|---|---|---|
| Lead and renewal records against the warehouse (parent H7) | Warehouse figures stay the measures. New history is seeded as read-only `dw.*` facts keyed to the existing prospects and leases. What a person records is an `app.*` record. The two are shown side by side and never added together; each review's basis says so. | A recorded test action must not move a published KPI |
| One review per domain | Each domain is a review code above | Reuses the workbench, records, second-person rule, export and audit |
| Permissions | Reads and actions reuse existing codes where the persona matches. Screening gets its own (`SCREENING.READ`, `SCREENING.WORK`), added with its grants in the schema and seed. | Parent E1 |
| Database | New tables go in `db/01-schema.sql` (guarded, additive). Seeds are `db/seed/65-v2-*.sql` onwards, one per domain, each skipping when loaded. | One database step for the batch |
| Review list | Grouped into areas with search, built in V2a | 19 reviews after this phase |

### E25 (V2a)

- New facts: `dw.FactLeadContact` (prospect, when, channel, outcome) and `dw.FactLeadLoss` (prospect, reason code). Inquiry hour comes from the first contact record.
- Charts: inquiry to signed by week of inquiry (FUNNEL), hours to first reply (HISTOGRAM), when inquiries arrive (PUNCHCARD), attempts against conversion (SCATTER), lost reasons (PARETO).
- Actions in Insights are for the lead's manager only (ask for follow-up on a property's waiting leads). The work itself stays on the Leasing lead screens, which gain a lost reason (V2l).

## Phases

The parts above, back to back. Each: schema and seed, loader, builder with hand-calculated tests, registries, OpenAPI and API reference, data classification, front-end checks. Stop after V2l for the database step, `dotnet` and a look; then V2m.

## Screens in other apps (V2l)

| Domain | App and screen | Adds |
|---|---|---|
| E25 | Leasing, lead work | Lost reason |
| E2 | Living | Confirm arrival, ask to cancel |
| E3 | Living | Matching preferences, room change request |
| E5 | Living, Family | Autopay enrolment (payer autopay exists) |
| E6 | Living | Ask for parking, pet, furniture or storage, or join the waitlist |
| E7 | Leasing | Short-stay or group enquiry |
| E8 | Living | Book an arrival slot (check what exists) |

## Risks

- Size: eleven reviews of C# that cannot be compiled here, on top of V0, V1 and any collaboration runs still waiting. Errors will surface together.
- Seed volume: lead contacts and lease checks are per prospect or lease. Estimate rows before writing each seed.
- Rule kinds multiply noise: seeded off except one or two a domain.

## Open decisions

None blocking. The V0, V1 and collaboration runs are yours and are assumed still to be done.

## Changed from the plan

- V2a: exception rule kinds are built together after the eleven reviews, not part by part. The funnel leaves out tours, which the data does not nest between reply and application.
- V2b: beds at risk by floor plan is a stacked column, not a stack plan, which shows states of single units. Answers can be recorded on any open offer.
- V2c: found and put right are two columns side by side, not stacked, since one is part of the other. Unbilled add-ons (the parking story) are checked in E6, where the allocations are.
- V2d: the flow chart shows where each kind of check ends up, since applications have no single path through them. The work is offered in Insights to leasing and property managers until the Leasing consultant screens take it (V2l).
- V2g: history is in `dw.FactDeposit`; `app.ResidentDeposit` holds only Campus Living's demonstration residents, so they are listed and their lines are not written from here.
- V2i: amenity capacity stays in Campus Living (LV04-03), so add-ons are parking, pets, furniture and storage.
- V2j: revenue by source is a donut, not a sunburst, which is not a widget chart kind.
- V2k: arrivals against plan is two running lines, not a fan; readiness is by property, not building.
- Exception rules: ten kinds, one for each domain except assignments, lease changes counted as unconfirmed arrivals; three on.
- V2l: E5 adds nothing (Family payers already set up autopay) and E8 adds nothing (Living residents already book arrival slots; those bookings are not in the Insights move-in review). Residents' asks are one card on the Living Me page, not a page each.
- V2m: Home widgets already came with the wide pass (figures and first chart for each review). Conversations already anchor on review records, so no new thread anchor was needed.
- V2m: one tool a domain, over the review's own facts. Move-weekend and deposit-clock are two of the planners listed for V5; `cash-outlook` repeats the last quarter and is not the 13-week forecast planned there.
- V2m: hand-offs are two events (with and without account money) rather than one per domain, sent on the record being made, to one duty holder. Count-only Slack digests, restricted threads, the move-day temporary channel and the knock-on alerts in collaboration section 5 are not built here.
- V2m: a warehouse measure or a second-person decision raises no hand-off; decisions already reach the approvals inbox.
