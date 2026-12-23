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

## TA1: Campus Living resident tools (`LivingToolTests.cs`)

Today is 2 March 2026.

| Tool | Given | Expected |
|---|---|---|
| Due by a date (starts 14 days ahead) | Open charges: 800 three days ago (overdue), 45.50 in 10 days, 800 in 20 days | 845.50 due, 800 overdue, 2 charges |
| Leave-by planner | Time 09:00 on 12 March, 90 minutes journey, 30 spare | Leave by 07:00. With no booking, days is Unavailable |
| Category and urgency | "I smell gas by the oven"; "The wifi keeps dropping" | Emergency note first; Internet or cable, routine |
| Clash check | 10:00 to 11:00, 10:30 to 11:30, 11:30 to 12:00 | 1 overlap |
| Calendar file | "Tea, cake" at 09:00 | DTSTART 20260302T090000, comma escaped |
| Quiet-hours check | Quiet 22:00 to 07:00 | 23:00 and 06:00 held; 07:00 and 12:00 not |
| Settle-up message | You owe Sam 12.50 | 12.50 owed; the message has no name |
| The rest | Rearrange what the resident's own pages return | Covered by the run test over every tool |

Untuned: `ToolCalculators.LivingWeekDays` (7), `LivingDueByDays` (14), `QuietCheckHour` (22), `FoundListed` (15), `LivingToolSpecs.DefaultBufferMinutes` (30), the safety, category and urgency word lists, and half an hour as the length of a move-out booking.

## TA2: Campus Living team and roommate tools (`TeamToolTests.cs`)

| Tool | Given | Expected |
|---|---|---|
| Task load | Open tasks: 2 for roommate 1 (one private), 1 for roommate 2, 1 unassigned; 1 done | 3 open, 1 each |
| Guest rule check | A 3 night pass listed; checks of 3 and 2 nights | 3 is longer than a pass covers; 1 listed pass is over |
| Announcement check | "Please collect the box outside room 214."; "Quiet hours start tonight." | 2 points (no day or time, names a room); 0 points |
| The rest | Rearrange what the person's own pages return | Covered by the run test over every tool, per role |

Untuned: `ToolCalculators.NoShowMinutes` (15), `AssistantShiftDays` (14), `ShortRestHours` (10), `TrainingSoonDays` (60), `LongNoticeCharacters` (300).
