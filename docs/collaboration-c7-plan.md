# C7: operating cycles and write-once commentary

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C7; requirements 4.8 CYC-01 to CYC-07 and 4.9 COM-01 to COM-07). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C7a | Schema (`app.Cycle`, `.CycleStep`, `.CycleTemplateStep`, `.Commentary`, `.PartnerPackBlock`), pure rules and tests, events, data classification | built (not compiled, SQL not run) |
| C7b | Cycles: stores, service, endpoints, hourly sweep (CYC-01 to 07) | built (not compiled, SQL not run) |
| C7c | Commentary: stores, service, endpoints, partner pack blocks (COM-01 to 07) | built (not compiled, SQL not run) |
| C7d | Seed 81, OpenAPI, API reference, generated types | built (not compiled, SQL not run) |
| C7e | Screens, Winston entries, tips, About labels, code map | built (not compiled, SQL not run) |

## Summary

A recurring piece of company work (month close, turn season, a quarterly partner pack) is started once for a period. Every step has an owner and a date, completes itself where the records show it is done, and shows what it holds up when late. Each property's explanation of the period is written once, reviewed by someone else, locked, and then read by the region, the portfolio, the pre-read and the partner pack without copying.

## What the code does today

- Close tasks are a list: `dw.FactCloseTask`, shown in the close review (`Metrics/PlanReviews.cs`) and on the horizon (`Data/EarlyWarningStore.cs`). No dependencies, owners or board.
- Variance notes are one-line review records (`VARIANCE_NOTE`), with no states or reviewer.
- Material variance rule: `PlanParameters.VarianceAmount` and `VariancePercent` (`Metrics/PlanReviews.cs`).
- Duty routing: `app.fnDutyCandidates`; notices: `Data/CommHub.cs`, `Domain/CommCatalog.cs`; hourly job: `Services/ExceptionRuleRunner.cs`.
- Partner packs are counts with a second-person approval (`app.PartnerPack`, `Services/PartnerWorkService.cs`).

## Proposals

- **Six templates, in pure C#** (`Domain/CycleRules.cs`): month close, leasing and renewal review, partner pack, budget, turn season, renewal campaign. A company-wide cycle per template and period.
- **Owners** come from the responsibility map (a duty) or, where no duty fits, the first holder of a role who can see the property (regional manager, asset manager, finance, COO). Steps with nobody are listed as gaps.
- **Evidence** completes a step where a record shows it. A step with evidence cannot be ticked.
- **Start and change templates**: `RESPONSIBILITY.MANAGE` or `PLAN.APPROVE`. No new permission.
- **Late effect** is arithmetic on dependencies: an open late step moves each step behind it by the same days. It is not a prediction.
- **Commentary** is one block per place, period and subject: what, why, doing, help needed. Draft, submitted, reviewed, locked; returned with a question. The reviewer is not the author.
- **Money follows finance access.** Variance subjects and region and portfolio summaries need `FINANCE.READ`. Property narrative subjects need only property access. So in month close the property manager writes the overall block and the asset manager writes the variance blocks.
- **Outward**: a partner pack takes only chosen, locked, non-money blocks of the agreement's property, chosen while the pack is a draft; the existing second-person approval covers them.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- Two places for variance words (the old review note and commentary). The review is unchanged here.
- Step notices can be many when a cycle starts; each step tells one person once.
- Nothing before C7 has all been run against a database.

## Open decisions

None.

## Starting values (untuned)

Due days per template step (in `CycleRules`); commentary text up to 600 characters a field; a figure "changed" when actual or budget moved by 1 or more since review.

## Changed from the plan

- Regional review, variance blocks and locking go to roles (regional manager, asset manager, finance), not duties, so money stays with people who have finance access.
- `app.CycleTemplateStep` and `app.PartnerPackBlock` were added to the three tables of the parent plan.
- "Pre-reads include locked blocks" is a card on Meeting packs showing last month's locked blocks. Scheduled reports and investor packs do not carry commentary.
- Commentary is monthly. A quarterly cycle reads the quarter's last month.
- An added template step is ticked by hand and belongs to a duty. Steps cannot be removed.
- The old close-review variance note is unchanged and does not count as commentary.
- Commentary sent for review notifies the regional managers of the property; region and portfolio summaries notify nobody.
- Seed 81 ticks the November close tasks of E-001 and S-001 as review records, so their later steps can open.
- Screens pick a period from the device date; the server checks it.
