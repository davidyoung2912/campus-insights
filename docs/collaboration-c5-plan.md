# C5: early warning

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C5; requirements 4.7 EWS-01 to EWS-09). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C5a | Schema (`app.HeadsUp`, `ops.KnockOnRule`, `app.KnockOnAlert`), pure rules and tests, events, data classification, seed 80 | built (not compiled, SQL not run) |
| C5b | Horizon: 14, 30 and 90 days, readiness, load by duty and week, projected items (EWS-01, 02, 03, 09) | built (not compiled, SQL not run) |
| C5c | Knock-on alerts on the hourly job, answers, not-relevant rates (EWS-04, 05, 06) | built (not compiled, SQL not run) |
| C5d | Heads-ups: raise and close (EWS-07, 08) | built (not compiled, SQL not run) |
| C5e | OpenAPI, API reference, generated types | built; api:check and api:gen:check pass |
| C5f | Screen `/work/ahead`, Slack cards, Winston entries, About labels, code map | built; test, lint, tsc and build pass; not seen in a browser |

## Summary

A person sees what is coming at their properties in the next 14, 30 or 90 days, with a stated reason when something is not ready. When one team's problem may affect another, the other team is told once. Anyone on staff can say that something is about to go wrong.

## What the code does today

- Dates exist but each on its own screen: `app.TurnBoardItem`, `dw.FactRenewalOffer`, `dw.FactVendorContract`, `dw.FactPartnershipObligation`, `dw.FactProjectMilestone`, `dw.FactCloseTask`, `app.MeetingPack`, `dw.FactLoan`, `dw.FactInsurancePolicy` (`db/01-schema.sql`).
- Duty routing: `app.fnDutyCandidates` (`db/01-schema.sql:4653`), `Domain/ResponsibilityRules.cs`.
- One hub writes events and bell rows: `Data/CommHub.cs`; catalogue `Domain/CommCatalog.cs`.
- Hourly job: `Services/ExceptionRuleRunner.cs`. The 30 s app sweep (`Services/AppEventRunner.cs`) tells one duty about its own work, not other teams.
- Projections: `Metrics/TurnRisk.cs` (stages still to do against days left), project forecast dates.
- No horizon view, knock-on alert or heads-up.

## Proposals

- **Horizon is computed, not stored.** One query over the sources, limited to the person's properties; each kind also needs the permission of the screen it comes from. Items late and still open stay on it.
- **Readiness** in this order: at risk (late, or the source says it will not make it), no owner (nobody on the responsibility map for the duty there), no activity (the source tracks activity and there is none), on track. The rule that applied is shown on the item.
- **Load** is a count of items by duty and week. No person is named.
- **Projected** items are labelled and state their basis and lead time. No exception row is made for them.
- **Knock-on rules** are pure C# with a switch in `ops.KnockOnRule`. An alert is one row per rule, subject, ISO week and receiver. Receivers are the first person for a duty at the property. Words are "may affect", with a suggestion, never a cause. Past `SummaryCap` new alerts for one person in a run, one summary notice replaces the single ones.
- **Answers**: useful, not relevant, or a case. Holders of `RESPONSIBILITY.MANAGE` see not-relevant rates by rule and can switch a rule off. No rate is shown by person.
- **Heads-ups**: property, duty, a short text and an expected date. The duty holder is told. Closed as happened, prevented or did not happen by who raised it, who owns it or a `RESPONSIBILITY.MANAGE` holder. Never counted by person.
- No new permissions.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screen.

## Risks

- Alert noise: caps, one alert a week for a subject, not-relevant rates and the rule switch.
- The horizon reads many tables; if slow, it needs indexes (not measured).
- C0 to SL3 have not all been run against a database.

## Open decisions

None.

## Starting values (untuned)

Summary cap 5; heads-up text 10 to 300 characters; turn alert 7 days before move-in; milestone slip over 14 days; rate approvals of the last 7 days; leasing pace down more than 3 points of target in 28 days; contract or certificate within 30 days; utility cost over the same month last year by more than 20 percent; obligation evidence missing within 14 days; no activity: turn stage unchanged 5 days.

## Changed from the plan

- Seed 80 gives the rule switches and two heads-ups; alerts are not seeded, the hourly job raises them (first run 30 seconds after the API starts).
- Projected items are turns and project milestones only. Leasing pace appears as an alert, not as a projected item.
- A projected item is not an exception row: nothing is added to the exception list.
- Vendor documents held by vendors (`app.VendorDocument`) have no property and are not on the horizon; contract insurance dates are.
- Knock-on rules cover the eleven triggers of section 4.7. The further rows of parent section 5 (industry domains) are not built.
- "Regional" means whoever keeps General matters for the region. "Marketing" is the Leasing duty.
- "Why you" is the duty the person holds. A feed alert has none: it goes to open case leads and owners of meeting packs due within a week.
- An answer can be changed. "Open a case" starts an ordinary case with the alert's words as its title; the case holds no link back.
- Living and Leasing team staff can raise and close heads-ups; the horizon and alerts are Campus Insights only.
- There is no rule-by-rule threshold editing; a rule is only switched on or off.
