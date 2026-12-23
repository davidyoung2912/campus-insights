# V5: making the company faster

Parent plan: `docs/industry-expansion-plan.md` (sections 3.3 and 3.4). This file is the checkpoint: a fresh session can resume from it. Branch `feat/industry-v5`.

| Part | Contents | Database | Status |
|---|---|---|---|
| V5a | Opportunity board | none | built, awaiting your `dotnet` run |
| V5b | Playbooks: a fired rule drafts an action with a checklist, an owner and a measure to watch | none | built, awaiting your `dotnet` run |
| V5c | Planners in the tool drawer | none | built, awaiting your `dotnet` run |
| V5d | Benchmark workbench | none | built, awaiting your `dotnet` run |
| V5e | Field mode: phone checklists with condition codes | additive | built, awaiting your `dotnet` run and database step |
| V5f | Winston entries and briefing; the V4n deep pass (V4 reviews) | none | built, awaiting your `dotnet` run |

## Summary

Nothing new is measured. V5 puts what the 40 reviews already hold where a person can act on it: one ranked list of findings with money, a drafted action when a rule fires, checklists on a phone, a property comparison for any governed measure, and calculators.

## What the code does today

| # | Finding | Where |
|---|---|---|
| F1 | Money sits on rows of separate reviews; nothing lists them together. Each list shows 60 rows | `Metrics/ReviewPage.cs` (`MaxRows`, `ReviewLine.Amount`) |
| F2 | Playbooks are recommendation steps keyed by measure condition, not by exception rule, with one step of text and no checklist | `app.Playbook`, `Domain/Recommendations.cs`, `db/seed/14-playbooks.sql` |
| F3 | An action can be drafted from an exception; actions have a checklist table | `features/work/ui/ExceptionScreen.tsx`, `app.ActionChecklistItem` |
| F4 | Exceptions already have owners by responsibility | collaboration C0 |
| F5 | Most planners named in the parent already exist: `deposit-clock`, `addon-price`, `appeal-value`, `summer-block`, `move-staffing`, `cash-outlook`, `cash-stress`, `energy-penalty` | `Domain/ToolCatalog.cs` |
| F6 | Strip, bump and small-multiple chart forms exist; per-property history does not reach any one screen | `shared/widgets`, `/kpis/{metricCode}` |
| F7 | Field work exists in pieces: Crew job checklists, resident move-in inspection and move-out, common-area inspections. No staff pest or water check, no shared condition scale | `CrewFieldRules.cs`, `app.ResidentInspection`, `app.CommonAreaInspection` |
| F8 | No Winston page entry or tool for the V4 reviews and several older ones; V4n was never built | `Domain/WinstonPageCatalogue.cs`, `industry-expansion-v4-plan.md` |

## Proposals

### V5a Opportunity board
**Owner:** Finance (P03), Insights. **Also:** COO, Regional Manager, Asset Manager.

A review (`opportunities`) on the workbench, so it has filtering, export and a phone layout already. Every list is ranked by amount, each row says its basis and opens the review that owns it. Money of different meaning is never in one list, and no figure adds two kinds, because a lease can appear in more than one.

| List | Kinds (permission) |
|---|---|
| Owed or claimable, one time | billing differences and excess concessions (finance), unpaid rent (finance), service credits (operations), warranty claims (operations), utility overage (operations) |
| Each month | unfilled beds against target (leasing), leases fallen through and not re-let (leasing), add-ons in use and not billed (portfolio) |
| Savings an appeal might bring (estimate) | open tax appeal windows (finance) |
| At risk if a date is missed | open deposits near or past deadline (portfolio), energy penalty estimate (operations) |

A kind the person may not read is absent, not zero. Reserve draws not claimed, named in the parent, are left out: no data says which draws are eligible.

### V5b Playbooks
**Owner:** the exception's owner. A pure C# catalogue by rule kind: checklist steps, due in days, measure to watch. `GET` returns a draft for one exception; a person edits and creates the action, and nothing is created on its own. Owner suggestion comes from responsibility (F4).

### V5c Planners
Keep the existing tools under their codes (F5) and add only `hold-sell` (Asset Manager: keep and sell at the same cap rate, read-only) and `penalty-exposure` (Legal and Risk, COO: late deposit statements, energy estimate and overdue licences side by side, never added).

### V5d Benchmark workbench
**Owner:** Analyst (P08), Insights. Pick a governed measure: all properties as a strip, small charts and rank over months. Ratios of sums; a month without a value is a gap.

### V5e Field mode
**Owners:** Property Manager (P06, Insights) for move-in and move-out days and unit inspections; Field Technician (CR04, Crew) for pest and water checks. New `app.FieldCheck` and `app.FieldCheckItem`; condition codes GOOD, WORN, DAMAGED, MISSING, NOT_CHECKED; online only; no photos, files or free-text about people.

### V5f Winston and the V4 deep pass
Page entries for every review without one, briefing items from the board and field checks, tools for the V4 reviews that end in a calculation, introductions, demo lines, hub events. Confirm-first as everywhere; the same nine read-only tools.

## Phases

The parts above, back to back, one commit each. Stop after V5f for one `dotnet` run and the V5e database step.

## Risks

- C# cannot be built here, so errors surface together at the end.
- A ranked list invites adding it up: no totals across kinds, and the page says why.
- Estimates (tax appeal, penalty) sit apart from money owed and name their untuned constants.
- The board reads several reviews' facts in one request; load time should be looked at.

## Open decisions

| # | Question | Taken as |
|---|---|---|
| 1 | V4n (deep pass for V4) was never built | folded into V5f |
| 2 | New planner codes for the parent's names, or keep the existing tools? | keep existing |
| 3 | Who does field checks? | P06 for moves and units, CR04 for pest and water |

## Changed from the plan

- V5d: a review (`benchmarks`) with a measure picker, three measures, small charts by region rather than by property (nine panels at most).
- V5c: `hold-sell` is listed for the Asset Manager only (the Executive cannot read finance). `penalty-exposure` runs on whichever of its three sources the person may read.
- V5b: the draft is offered on the exception's page ("Draft the suggested plan"); the steps are saved as the action's checklist. Watching a figure stays a written line, not an automatic re-measure.
- V5a: the board is review `opportunities`, with Home widgets like the others. Utility overage already sent for billing shows as Raised rather than being removed.
- V5e: a check is saved whole (there is no open or draft state). Move-in and move-out are recorded by staff only; a technician records pest, water and unit checks on the job they are at, for that job's unit. A small seed (`110-v5-field.sql`) shows three checks at E001. A flagged check can draft an action; nothing is raised on its own.
- V5f: page entries for the 22 reviews that had none. Two briefing items: amounts at risk by a date (property, regional, finance, asset and COO roles only, because the board reads many reviews) and flagged field checks from the last 7 days (property, regional and facilities). The V4 deep pass is two calculators (Reorder point, Total monthly cost), twelve hand-offs (none for conduct or accommodations) and a demo script section. No new introductions were needed beyond the tool lists, and no new confirm-first proposal: the drafted action of V5b covers it.
