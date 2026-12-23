# Tool fixtures

One hand-worked case for each calculating tool from the tool expansion (docs/tool-expansion-plan.md). Starting values are named constants and are untuned.

## TE1: the record tools (`RecordToolTests.cs`)

| Tool | Given | Expected |
|---|---|---|
| This record's clock | Action opened 1 March, due 17 March, today 20 March, no blockers | Open 19 days, 3 days late, days left Unavailable, 0 blockers |
| This record's clock | A closed case | Every figure Unavailable |
| This record's clock | Exception found 10 March, no open action with a date | Open 10 days; days left and late Unavailable |
| Who do I ask | Leasing has a primary and no backup; Facilities has nobody | 1 duty with nobody, 1 with no backup |
| Who do I ask | No property in scope | Unavailable, not 0 |
| Open items here, Record brief | Rearrange what the person's own lists and record page return; no arithmetic beyond counts | Covered by the run test over every tool |

Untuned: `ToolCalculators.ListedItems` (10 lines from each list), `ToolService.OpenItemRead` (100 items read from each list).
