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

## TE2: review tools (`ReviewToolTests.cs`)

Starting values, untuned (`ReviewToolParameters`): cover 9:00 to 17:00, renewal target 60% of expiring beds, lists of 12.

| Tool | Fixture |
|---|---|
| Where to look first, My review queue | A finished record is neither waiting nor late; a pending one of someone else counts for approval |
| Reply cover by hour | 2 of 8 inquiries outside 9:00 to 17:00 is 25% |
| Signed per 100 inquiries | 10 of 100 over two properties is 10, not the mean of 50 and 5.6; no inquiries, no figure |
| Offer break-even | 1,000 up 20%: 2,400 a year, cancelled by 2 empty months |
| Acceptance needed | 10 expiring beds, 4 accepted, target 60%, 4 open: 2 needed, 50% |
| Turn overlap | 10 beds leaving 4 August: 30 bed nights |
| Slowest check, Document request wording | No finished check has no average; the draft names the open check |
| Cost of an empty week, Waiver cost | 1,300 a month: 300 a week; 2 months waived is 2,600 |
| Projects against enrolment, Deliveries by distance | 500 beds on 10,000 (the latest year) is 5%, all near |
| Stars needed, Reply workload | Three 3-star reviews need three of 5 to reach 4; 3 at 5 a day is 1 day |
| Deposit lag in beds | Half deposited last year, 40 of 100 now: 10 behind; no like day, no figure |
| Extra slots needed, Spare-slot finder | 3 over and 3 added, 1 free, slots of 4: 2 slots; 1 place free |
| Cost per attendee | 200 over 100 people is 2.00, not the mean of 100 and 1.01 |
| Who fits this unit, Units for the unplaced | A late riser does not fit beside an early one; 2 to place and 1 free bed: 1 short |
| Peer pick, Gap to median | Peers 9/10 and 50/100 are 59/110 together (0.5364); 0.9, 0.9 and 0.5: median 0.9 |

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

## TA3: Campus Family tools (`FamilyToolTests.cs`)

Today is 2 March 2026.

| Tool | Given | Expected |
|---|---|---|
| Which charges this amount covers | Open: 100 overdue, 250 in 5 days, 300 in 20; amount 400 | 2 covered, 50 left, 250 short for the next |
| Do-by planner | Due Monday 9 March | 5 working days |
| Delay check | Booked 09:00 in 2 days; expected 10:30 that day; no time | 90 minutes; Unavailable |
| Insurance cover | Policy ends 1 June, guaranty record 11 June | 10 days not covered |
| Question builder | A question holding a card number | No note |
| The rest | Rearrange what the relationship's own pages return | Covered by the run test over every tool, per relationship |

Untuned: `ToolCalculators.FamilyDueByDays` (14), `FamilyNoticeDays` (14), `FamilyToolSpecs.DefaultBufferMinutes` (30).

## TE3: money, building, people and risk reviews (`MoneyToolTests.cs`)

| Tool | Given | Expected |
|---|---|---|
| Lease bridge, Back-bill or write off | 3,000 less 100; 1,000 not billed, 100 short, 50 extra concession | 2,900 contracted, 1,750 billed, 1,100 to write off |
| Instalments around the aid date | 100 owed in 3 | 33.33, 33.33, 33.34 |
| Autopay target, Processing cost | 4 of 10 on autopay, target 60%; 5 on 1,000 | 2 more; 0.5% |
| Money waiting, Waiting list against stock | Started 31 January, 50 a month, as of 20 March; 1 free and 3 waiting | 150 since start; 1 can be given |
| Value per bed, Who approves | 30, 10 and 20 a bed; no amount typed | Median 20, 1,000 above; headroom Unavailable |

| Payback ranking | 100 with no benefit; 100 with 50 a year | 2 years first, no payback last |
| Rate rise cost | 1,000 capped at today's 5%, 1,000 uncapped, 1 point | 10, all on the uncapped loan |
| Budget driver trial | 1,000 revenue; no rates, then rent up 10% | 0, then 100 |
| Past appeal results, Filing countdown | One won 1,000 to 800, one lost; deadline in 5 days | 10% cut; 5 days |

| Deal against comparable sales | 10 beds for 1,000 and 90 for 7,000 | 80 a bed, not the mean of 100 and 77.8 |
| Punch burn-down | 50, 40, 30; then 30, 30 | 3 weeks; Unavailable |
| Order quantity and transfer source | 4 on hand, level 10, 2 a week for 8; 17 elsewhere | 22 to order (66), 7 spare |

| Project payback, Intensity cut | 60 against a limit of 50 on 1,000 sq ft; a project saving 20% for 5,000 | 2 years; cut 16.67% (`SiteToolTests.cs`) |
| Days to recover uptime, Credit owed | Days at 90%, 100%, 100%, target 99%, 20 a day | 1 day; 20 |
| Unreturned key charges, Treatment days | Two keys, one already asked, 25; 5 reports at 4 a day | 25; 2 days |

| People to train for the floor | 8 of 11 trained, floor 90% | 2 |
| Relocation capacity, Drill and plan calendar | Latest month: 5 and 20 empty; a plan review 400 days old, no drill | 5 near, 25 in all; 1 overdue, 1 due now |

| Queue rebalance, Sample size | Queues of 30 and 10; a control rated 3 by 2 | 20 and 20; 40 items, 2 may fail |

Untuned: `SiteToolParameters.TestsPerWeek` (5), the sample sizes (40, 25, 15), rating bands (6, 3) and `FailShare` (5%).

Untuned: `SiteToolParameters.VisitsPerDay` (4), `CreditDays` (30), `PatrolWeeks` (4).

Untuned: `MoneyToolParameters.CoverWeeks` (8), `MoneyToolParameters.PunchWeeks` (8), `MoneyToolParameters.RateShiftPercent` (1), `MoneyToolParameters.Instalments` (3). The approval limit is `SupplyParameters.PurchaseApprovalLimit` and the autopay target `PaymentReviews.AutopayTarget`.

## Campus Leasing (TA4, `LeasingToolTests.cs`)

One property, one two-bed plan at 1,000 a bed a month with 10 or 12 month leases, a 150 one-off fee, a 50 monthly parking permit and a 300 deposit.

| Tool | Input | Result |
|---|---|---|
| Lease cost estimate | 10 months with parking | 10,650; 1,065 a month; deposit 300 apart |
| Lease cost estimate | 6 months, not offered | The longest, 12 months: 12,150 |
| Roommate split | Bills 90, two beds | 45 each; 1,045 a month |
| Plans within a budget | 900 | None |
| Tour slot finder | Morning, only a 14:00 time | None |
| Callback draft | A note with an email address | No draft |

Untuned: `ToolCalculators.LsgListLimit` (12) and the 12 months used when none are typed.

## Campus Leasing team (TA5, `LeasingTeamToolTests.cs`)

| Tool | Input | Result |
|---|---|---|
| Funnel back-solver | 20 leases; application to lease 50%, lead to application 25% | 40 applications; 160 prospects |
| Conversion by response time | Two leads: one answered in 2 hours and applied, one not answered | Within a day 100%; after 3 days has no rate |
| Cost per lead, tour and application | 1,000 for 4 leads and 600 for 6 | 160 overall; 250 for the first; no cost per tour without a tour |
| Budget move what-if | 500 from 250 a lead to 100 a lead | 3 more leads at those costs |
| Route timer | Two open stops, nothing typed | 18 minutes |
| Copy checker | "Guaranteed room from 900" | 2 points: a promise and a figure |
| Lead call brief | A lead with a masked address | No address in the text |

Untuned: `ToolCalculators.LtListLimit` (15), `LtWeekDays` (7), `LtStopMinutes` (4), `LtWalkMinutes` (10), `LtDefaultTarget` (20), and the response bands (a day, three days).

## TE4: the desks' own pages (`InsightToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Open work by property | A has an overdue action raised 10 days ago and an exception 3 days ago; B one action. 2 actions; A reads 1, 1, 1, 10 |
| What would move it | 80 of 100 against 90%: top alone +10; bottom alone 80 / 0.9 - 100 = -11.1 |
| Trend check | 5, 9, 4, (none), 6, 7: two steps up, highest 9, lowest 4 |
| Beds to reach the average | Average 170 / 200 = 85%; A at 80.5 of 100 needs 4.5, rounded up to 5 |
| Renewal target | 50% of 33 eligible is 16.5, so 17; 10 signed leaves 7, with 4 undecided |
| Funnel stage leak | 60 of 200 prospects apply across two properties (30%); here 20 of 100, so 10 short |
| Run-rate year end | Ten months of 10 to 100: 550 to date, average of the last three 90, two months left: 730 |
| Account what-if | Repairs 200 up 10% with NOI 1,000: 980 |
| Recover a share of the gap | NOI -60 with Repairs -80 and Utilities +20; half of the adverse 80 is 40, leaving -20 |
| Payback on an improvement | 300 over 100 a year is 3 years; 100 at a 5% cap rate is 2,000 |
| Underwriting variance with a change | NOI 100 against 105 is -5; NOI up 10% gives +5 |
| What changed between two dates | Leased 80% then, 90% now: +10 points |

Starting values, untuned (`InsightToolParameters`): 20 rows a table; 12 trend points; 90 days ahead for expiring records; 3 months in the run rate; 25% of a gap recovered; within 2 points counts as close to the watchlist; 4 scenarios side by side; 30 days back for the dates tool.

## TE5: operations, commercial, resident, partner, legal and data desks (`OfficeToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| SLA recovery rate | 80 of 100 on time, target 90% over 100 more: 180 of 200, so all 100 |
| Replacement plan under a yearly cap | Two items of 60 in 2026 under a cap of 100: one moves to 2027 |
| Daily target by stage | One unit due in 4 days (0.25 a day), two due in 5 (0.4): 0.4 |
| Split open units across vendors | One vendor has 2, the other none; 2 loose units both go to the second |
| Spend concentration | 40, 30, 20, 10: the largest two hold 70%; two vendors make up half |
| Chase list for your calls | A promise still to fall due is left out; one call goes to the broken promise |
| Next month's buckets | Band 1 moved half to band 2: 10 gives 5; band 2's 4 have no history and stay, so 9 |
| Whole-plan revenue mix | 10 beds at 500, then 550: +500 a month |

Starting values, untuned (`OfficeToolParameters`): 20 rows a table; 95% on time; 5 preventive visits a week; the largest 3 vendors; 1 day faster; 10 leases; 10 calls; answers needed in 14 days; review pace over 28 days; 4 quarters of capital.

## TE6: engine pages, findings (`EngineToolTests.cs`) and DataScope (`readings.test.ts`)

| Tool | Hand-worked case |
|---|---|
| Threshold finder | Figures 85, 105, 125 and one missing against "above 100": 2 as saved, 3 at 80 (two properties), 1 at 120 |
| Range from the miss record | 200 with a relative miss of 10%: 180 to 220 |
| Found but not acted on | 10 and 30 open, 99 acted on: 2 findings, 40, 30 first |
| Days open and history | Opened 1 Mar, read 11 Mar: 10 days |
| Distance from threshold | Actual 12 against 10: 2 |
| Pivot reading | 25 and 75 of 100: 25% and 75% |
| Small-group reading | A hidden row total and its cell: 2 figures |

Starting values, untuned (`EngineToolParameters`): limits tried at 80, 90, 100, 110 and 120% of a watch's own; 5 examples of a trigger; 20 rows a table.

## TE7 parts 1 to 3: the Work tab (`WorkToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Clear my queue | One late (due 19 Mar), one due 25 Mar, one undated waiting since 1 Mar: late 1, soon 1, oldest 19 days, late first |
| What my absence would leave open | Away 23 to 27 Mar, cover 23 and 24: 3 days uncovered; one item due inside |
| Will these finish | 6 open, 2 completed in 28 days: 0.5 a week, 12 weeks; no completions: no figure |
| Days in each stage | Opened 1 Mar, moves 4 and 10 Mar, read 20 Mar: 3, 6 and 10 days |
| Back-plan | Month from 1 Apr, offsets 1 and 5: 2 and 6 Apr, 5 days |
| Finish forecast | 2 done in 28 days, 2 left: 4 weeks, 17 Apr, 21 days past 27 Mar; none done: no figure |

Starting values, untuned (`WorkToolParameters`): rate over 28 days; due soon is 7 days; a moved date starts 7 days on; 30 records read in full; 5 pages of a queue; 15 lines listed.

## TE7 part 4: commentary and decisions (`WorkToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Did last period's plan show up | Budget 100; actual 130 last month with something under way, 110 now: 1 plan, 1 gap narrowed |
| What is missing | One required block with no words: 1 not written |
| Weighted options | Savings 100 and 50, days 10 and 5, weights 3 and -1: scores 50 and 25 |
| Votes in and days left | 1 of 3 votes in, needed 27 Mar, read 20 Mar: 2 waiting, 7 days |

Starting values, untuned: a weight starts at 1 and lies from -100 to 100; the first 4 figure names are weighed.

## TE7 parts 5 and 6: the other Work pages (`WorkToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Working days to each date | Read Friday 20 Mar, date 24 Mar: 2 working days |
| Plain reading check | "Water is off." and one of 21 words: 24 words, 2 sentences, 12 a sentence, 1 long |
| Units not checked lately | 7 days, read 20 Mar, 101 checked 18 Mar, 102 on 1 Mar, 103 never: 2 listed |

Starting values, untuned (`WorkToolParameters`): a unit is stale after 90 days, a place quiet after 30; the horizon is 90 days; knock-on looks 14 days on; 6 busiest weeks; a long sentence is over 20 words; 3 messages quoted.

## TE8 part 1: the Me pages (`MeToolTests.cs`, `packReadiness.test.ts`)

| Tool | Hand-worked case |
|---|---|
| Agenda timer | 70 minutes, two agenda items and one open topic: 23 each, 1 spare from 1:09 |
| Carried topics | Carried 1, 2 and 0: 2 listed, the twice-carried first |
| When would I hear | Email as it happens, quiet 22:00 to 07:00, hour 22: held until quiet hours end |
| Compare two snapshots | Earlier A 89%, B; later A 91%, C: 1 changed, 1 added, 1 gone |
| Decisions with no or late action | One with no action, one with an action due 10 Mar read 20 Mar: 1 and 1, late first |
| Ratio of sums checker | 9 of 10 and 10 of 90: 19% as a ratio of sums, 50.56% as an average |
| Gap to best | Available beds 12 and 4: gaps 8 and 0 (lower is better); a measure with one value has no best |
| Can I send this? | Current, stale with 2 uncertified, and unavailable: 2 of 3 flagged |

Starting values, untuned (`MeToolParameters`): a meeting is 60 minutes; "When would I hear" starts at 22:00 UTC; a share ends soon within 30 days; "What changed since" looks back 7 days.

## TE8 part 2: access, governance, responsibilities and reports (`MeToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Reviews per week to finish | Never, 100 days and 10 days ago on a 90-day cycle, one you may not review, one never: 3 due, 2 a week over 2 weeks |
| Freshness headroom | Limit 24: ages 30, 20 and 2 are 6 hours overdue, 4 left and 22 left; 1 within a quarter |
| If someone is away | Leads two duties, one with no backup: 2 and 1 |

Starting values, untuned (`MeToolParameters`): an access review is spread over 4 weeks; a delegation ends soon within 14 days, a download within 3; the certification runway is 90 days; 20 reports are read.

## TE8 part 3: Mycroft and Winston setup (`MeToolTests.cs`)

| Tool | Hand-worked case |
|---|---|
| Threshold what-if | 105 and 130 over 100, 70 and 40 under 80: moved -10% drops none; +20% keeps 3; -50% drops 1 |
| Low-acceptance proposals | 2 confirmed and 6 dismissed is listed; 2 dismissed alone is too few: 1 |
| Time saved at a typed rate | 11 confirmations at 10 minutes is 1.8 hours |

Starting values, untuned (`MeToolParameters`): 500 events cleared an hour; 200 findings read for the noisy rules and 30 for the threshold what-if; 5 minutes saved per confirmation; 5 resolved proposals before a kind is listed.
