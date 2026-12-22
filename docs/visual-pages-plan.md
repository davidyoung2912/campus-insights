# Visual pages: pictures beside the lists in the non-Insights apps

Plan for adding timelines, calendars, rings, bars and a few signature graphics to the pages of Campus Living, Family, Crew, Leasing and Connect (and a small, optional set for the proposed apps). Campus Insights already has charts and is out of scope. Like everything here it is a standalone demonstration over fictional synthetic data.

**Additive only.** No existing page content, wording, control or CSS rule changes. Each graphic is a new block added to a page; the list, table or card below it stays exactly as it is and remains the way to act.

## Status

| Phase | Scope | Server work | Status |
| --- | --- | --- | --- |
| VP0 | Groundwork: kit, interaction and Show me, stylesheet, page register, gate, gallery | None | Proposed |
| VP0D | Fuller demonstration data | SQL seed (you run it) | Proposed |
| VP1 | Showcase in Living, Family, Crew and Leasing. **Stops for your review** | None | Proposed |
| VP2 | Living resident, first half | None | Proposed |
| VP3 | Living resident, second half | None | Proposed |
| VP4 | Family: guarantor and payer | None | Proposed |
| VP5 | Family: supporter and delegate | None | Proposed |
| VP6 | Crew | None | Proposed |
| VP7 | Leasing: public, applicant and supporter | None | Proposed |
| VP8 | Leasing: consultant and tour coordinator | None | Proposed |
| VP9 | Leasing: manager and marketing | None | Proposed |
| VP10 | Connect | None | Proposed |
| VP11 | Living roommate and staff | None | Proposed |
| VP12 | Home pages, shared frame, proposed apps, placeholders | None | Proposed |
| VP13 | Pictures that need new fields | `dotnet` | Proposed |
| VP14 | Close-out | None | Proposed |

## 1. Summary

1. **One set of shared pictures, reused everywhere.** A date looks the same on a repair, a tour and a partner obligation. That gives consistency without per-page artwork.
2. **The fields are already there.** VP1 to VP12 draw fields the pages already receive: no new endpoint or table; VP0D adds more demonstration rows.
3. **Start with what catches the eye.** A journey ribbon with Hudson on it, a "where your money is" bar, a turn-unit tile grid and a charges timeline go first, so the look can be judged before it spreads.
4. **Every page is accounted for.** Each page of every non-Insights app has a picture or a stated reason for none.
5. **Honest pictures.** Nothing is invented, estimated or compared that the server did not send. Sparse data gets a small picture or none.

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Living resident pages (37 live) | Cards and lists. Graphics: one `<progress>`, a pill stepper on repairs, a big countdown number | `src/features/living/ui/LivingReadiness.tsx:84`, `LivingFix.tsx:78` |
| Living staff (36) and roommate (12) pages | Text lists and forms; no graphic | `features/constituent/ui/Living{Desk,Assistant,Manager,Household}Pages.tsx`, `staffParts.tsx` |
| Family | Cards, `dl` facts, badges; no graphic | `FamilyMoney.tsx:51`, `FamilyDocuments.tsx:49`, `FamilySupporter.tsx`, `FamilyDelegate.tsx` |
| Crew | One `<progress>` per batch | `CrewBatches.tsx:56`, `:177` (schedule) |
| Leasing | Lists, tables, status pills; no graphic on any page | `Leasing*.tsx` |
| Connect | All live data is one long stack on `/connect/me`; the tab pages are placeholders | `ConstituentMe.tsx:49` |
| Proposed apps | Static text placeholders, no data | `domain/constituentApps/` |
| Insights charts | A dozen-plus React SVG charts, built for dashboard series (`ChartSeriesInput`), lazy loaded by `ChartWidget` | `src/shared/widgets/` |

The Insights charts are not reused here: their input model, menus and table fallbacks are dashboard-shaped, and these pages need dates, stages and small counts.

## 3. Proposals

### 3.1 The picture kit (`src/shared/visual/`)

| Picture | What it shows | Typical use |
| --- | --- | --- |
| **Journey** | Path of named stages with a "you are here" marker (Hudson or the owl) | Lease phases, application, tour route |
| **Flow** | The same path with fixed words and no data | Processes and preview pages |
| **Steps** | Compact stage stepper | Repairs, documents, hand-offs |
| **Timeline** | Vertical dated events, an icon per kind | Histories, messages, handoffs |
| **Rail** | Horizontal line with a today marker and dated marks | Deadlines and expiries |
| **Span** | One or more periods against today (stacked, a Gantt) | Lease, access, cover, campaigns |
| **Calendar** | Month grid or week strip with dots and stay spans | Tours, slots, events, shifts |
| **Lanes** | A day split into time lanes | Tour day, amenities, arrivals |
| **Ring** | Done of total | Checklists, confirmations |
| **Split** | One bar in labelled parts | Money, states, outcomes |
| **Bars** | Labelled bars with an optional target tick | Rent, capacity, spend, counts |
| **Dots** | Points by date or value, ratings | Payments, ratings, comparisons |
| **Tiles** | A grid of labelled states | Turn board, rooms, who-sees-what |
| **Arrows** | Who owes whom | Bill split |

Sketches:

```
Journey (Living Home)
  Pre-arrival ──── Move-in ──── Daily life ──── Community ──── Renewal ──── Move-out
      ✓               ✓            (Hudson)          ○              ○            ○
                                  you are here

Deadline rail (Family charges)
  ──■ Nov rent (paid)────■ Utilities (overdue)──┃today┃────▲ Dec rent (in 9 days)────▲ Fee──

Split bar (Living deposit)
  [ Coming back to you ████████████ │ Agreed deductions ███ │ On hold ▒▒ ]

Turn board (Crew schedule, one row per floor)
  Bldg B · Fl 3   [✓][✓][✓][↻][ ][ ][ ]     ✓ done   ↻ rework   ! past its day
  Bldg B · Fl 4   [!][ ][ ][ ][ ][ ][ ]
```

### 3.2 Rules for every picture

- **Placement:** its own block above the list it summarises, under the `PageHeader`. On a phone it is one screen-width, at most about 200px tall, so the list is still visible.
- **One new stylesheet,** `src/styles/visuals.css`, new class names only, colours only from `themes.css` tokens. No existing rule is edited. New colour pairs join `PAIRS` in the contrast test.
- **No new library.** Hand-built SVG and CSS (ADR-013).
- **Logic is framework-free** (`shared/visual/logic/`, tested in node): date placement, month grids, segment widths. Components are in `shared/visual/ui/`. Each app maps its own data in its `domain/` folder, so `shared/` imports no feature.
- **Server dates only:** "today" is `asOfDate` or `today` from the response, never the device clock. A page with no such field gets no today marker.
- **No new figures in the client:** widths and positions are presentation; the client does not print a total, percentage or average the server did not send.
- **Hidden is not zero:** suppressed ("Fewer than 5") and unavailable values are drawn hatched and labelled, and are never worked out by subtraction.
- **Accessible:** state is shown by shape, icon and words as well as colour. Each picture has a one-sentence text label; keyboard focus reads a mark where marks carry detail. Any draw-in motion stops with Reduce motion.
- **Quiet when empty:** nothing is drawn for an empty list, and timelines and rails need at least two points.
- **Print:** pictures are hidden on printed records.

### 3.3 Interaction and polish

Added at your request on 22 December 2026. Built into the kit, so every picture gets it without per-page work. The page's own list and controls are unchanged and remain the only way to act.

| Feature | Behaviour |
| --- | --- |
| Tap to explore | Tapping, clicking or pressing Enter on a mark opens a small detail card under the picture: name, date, state and amount as the server sent them. Escape or Close dismisses it and returns focus |
| Show in list | The detail card scrolls to the matching row, moves focus there and highlights it briefly. It never filters, reorders or hides anything. A row on another tab or page gets a link instead |
| Calendar days | Tapping a day lists that day's items in the detail card |
| Linked highlighting | Pictures on one page light up the same item together (a charge on the rail and its segment in the split bar) |
| Draw-in | A short entrance as a picture first appears, off with Reduce motion or the device setting; never repeated on refresh |
| Full screen | Turn board, campaign timeline, calendars and lanes can expand in a dialog (`useDialog`: focus trap, Escape) |
| View as list | Every picture offers its own values as a plain list, for screen readers and anyone who prefers text |

Not included: export and chart-type switching, which suit analysts more than these pages.

### 3.4 Show me, with Hudson or Winston

The companion sits beside a picture with one line reading it, for example "Your utilities charge is overdue". **Show me** steps through the points that matter, spotlighting each mark in turn, with Back, Next and Done.

- **Who speaks:** the product's own companion (`Companion`, `helperName`): Hudson where the app uses Hudson, Winston (the owl) where it uses the owl.
- **Where the words come from:** fixed rules over the data already on the page, written as pure functions in each app's `domain/` folder and tested. No language model, no new endpoint, no request to Winston's or Insights' services.
- **What it may say:** states, dates and names the server sent, in a stable order (overdue, due soon, next, done). No new totals, counts or averages, no cause, no promise, nothing about other people beyond what the page already shows, and nothing worked out from a hidden value. Never "AI" or "language model".
- **Quiet:** if no rule applies there is no line. At most one companion line per page; it can be hidden, and the choice is kept per device through `deviceStorage`.
- **Campus Safety:** process explanation only, never advice in an incident.

A free-form "ask Hudson about this picture" chat is not part of this plan.

## 4. Phases

Order: groundwork, fuller demonstration data, a showcase you approve, then one app at a time so each page is visited once, then anything needing the server. Each table lists every page in that phase. "None" means the page stays as it is, for the reason given. Every picture in VP2 to VP12 comes with the section 3.3 interactions; each app phase also writes its own Show me rules for the pages that have something worth pointing out. Flow pictures on preview pages get a companion line explaining the step, with no data.

### VP0 Groundwork (no page changes)

Everything later phases share, so that each app phase is only mapping data to pictures.

| Piece | Where | What |
| --- | --- | --- |
| Logic | `src/shared/visual/logic/` | Date placement on a rail or span, month and week grids, lane packing, segment and bar widths, suppressed and unavailable handling, the text label for each picture. Node tests |
| Components | `src/shared/visual/ui/` | Journey, Flow, Steps, Timeline, Rail, Span, Calendar (month and week), Lanes, Ring, Split, Bars (with target tick), Dots, Tiles, Arrows |
| Interaction | `src/shared/visual/ui/` | One frame around every picture: selection and detail card, Show in list, linked highlighting, draw-in, full screen, view as list (section 3.3). Selection and keyboard order are pure logic with tests |
| Show me | `src/shared/visual/` | Companion line and step-through (section 3.4); the sentence rules take facts in and give ordered points out, with tests for the wording limits |
| Styles | `src/styles/visuals.css` | New classes only, theme tokens only, four themes, text sizes, reduced motion, hidden in print |
| Contrast | `shared/design/contrast.test.ts` | New colour pairs |
| Page register | `src/shared/visual/logic/pageVisuals.ts` | One row per page of every app: its pictures, or the reason it has none. This plan's tables become its first content |
| Gate | `src/gates/visuals.test.ts` | Every page in every app definition and the Living catalogue has a register row; `visuals.css` uses tokens only; `shared/visual` imports no feature |
| Gallery | a route that exists only in the development build | Every picture with made-up sample values, with its interactions and Show me, so you can judge the look and feel without a database |

### VP0D Fuller demonstration data (you run the SQL)

Added at your request on 22 December 2026, so calendars, timelines and boards have enough on them to judge. One pass for every app, before the showcase, so you run the database step once.

**Where:** a new seed, `db/seed/60-visual-density.sql`, listed in `db/reset-manifest.json` and `run-all.sql`. No schema change. It only adds rows; existing rows, accounts and stories stay as they are.

| Area | What gets added (targets, untuned) |
| --- | --- |
| Living residents | A year of charges and payments, more requests at different stages with notes, parcels, guest passes, amenity bookings, events across two months, announcements, chores, bills, touchpoints |
| Living roommate and staff | Shifts and duties over four weeks, handoffs, callbacks, inspections, pulse rounds, shared tasks and bookings |
| Family | Charges and payments across several months, tasks with spread due dates, notices, delegate activity, help cases |
| Crew | Jobs across two weeks, turn batches with enough units per floor to fill the board, document and clearance expiry dates |
| Leasing | Tour slots and bookings across the month, leads with contact histories, application timelines, campaigns that overlap, spend months |
| Connect | Obligations across a year, several approved reporting packages, records, evidence and comments |

Aim: a calendar month shows activity in most weeks, a timeline has 5 to 12 events, a turn board has 20 or more tiles, and at least one person in each role still has a quiet, empty state to check.

**Rules for the rows**

- Dates are offsets from the demonstration's today, so pictures do not go stale; history is never dated after it.
- Product limits are respected (guest passes, upcoming bookings, saved places, board posts), and every status has the earlier events that lead to it.
- Fictional people, codes and figures only; no links, phone numbers or card data.
- One transaction, skips itself when already loaded, like the other seeds.

**Knock-on effects, checked in this phase**

- `db/02-verify.sql` holds exact row counts (for example five resident requests): those checks are updated with the new totals.
- Hand calculations in `docs/kpi-fixtures.md` that are read from the seed are recalculated.
- Some of these rows feed Campus Insights and Mycroft (leasing funnel, vendor scorecards, resident communications, exceptions). The aim is to leave the property stories unchanged: rows are placed on the demonstration accounts, and where a measure would still move, the phase report names it.
- Existing lists on these pages get longer, since the pictures and lists read the same rows.

**Run list:** `npm run db:check` (mine), then you run the new seed and `db/02-verify.sql`, or a full `db/reset-db.ps1`. VP1 is built while you do.

### VP1 Showcase (stop for your review)

One signature picture in each of four apps (two in Living), each with the full interaction set and Show me, so you can try all of it before it spreads.

| App and page | Picture | Data already there |
| --- | --- | --- |
| Living Home | Journey of the six lease phases, Hudson on "you are here"; lease term span | `stage`, `leaseStart`, `leaseEnd`, `today` |
| Living Deposit tracker | Split (returning, agreed, on hold) and Steps | `MoveOutData.deposit`, `steps` |
| Family Charges | Rail and paid and due split | `charges[]`, `asOfDate`, `balanceDue` |
| Crew Schedule | Turn board: unit tiles by building and floor | `batches[].units[]` |
| Leasing tour roster | Day lanes by host and capacity bars | `tours[]`, `capacity[]` |

Those pages are then finished; the app tables below still list them for completeness. You look at them on a phone and a desktop, light and dark, and say what to change before the pictures spread, including whether Show me earns its place.

### VP2 Campus Living resident: frame, Pre-arrival, Move-in, Daily routine

**Frame pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Home | Journey, Span | the six lease phases with Hudson; lease term |
| Updates | Split, Rail | needs you, open, done; due dates |
| Update detail | Timeline | what happened, when, by whom |
| Me | Journey, Span | phase and lease term |
| My records | Timeline | acknowledgements and requests by date |
| Family access | Span, Tiles | sharing window; person by topic |
| How you are told | Lanes | quiet hours on a 24-hour band |
| Welcome | Journey | where this phase sits |
| Words, Privacy, All sections, Settings, Sign in, record search | None | reference, form and settings pages |

**Pre-arrival**

| Page | Picture | Shows |
| --- | --- | --- |
| Readiness | Ring | required items done, one ring per group |
| Documents | Steps | each document from not started to verified |
| Insurance | Steps | proof from started to verified |
| Move in slot | Calendar | days with open places, your slot marked |
| Fast pass | Calendar | arrival date tile, drawn like a ticket |
| Parking | Span | your loading window against the time now |
| Countdown | Calendar | month with the days left to move-in |

**Move-in**

| Page | Picture | Shows |
| --- | --- | --- |
| Inspection | Tiles | one tile per room area: recorded, has a defect, to do |
| First 48 hours | Flow | the six steps as a path |
| Pulse | None | a short question |
| Keys | Flow | collect, use, lost, return |
| Contacts | None | a contact list |

**Daily routine**

| Page | Picture | Shows |
| --- | --- | --- |
| Balance | Split, Bars | due, overdue, upcoming; ledger lines by month |
| Report | Flow | what happens after you send it |
| Track | Steps, Span | stages; expected window against today |
| Rate | Dots | the rating you gave |
| Packages | Bars | days each parcel has waited |
| Guests | Calendar, Ring | stays as spans; passes used of the limit |
| Amenities | Lanes | each day’s slots: open, full, yours |

### VP3 Campus Living resident: Community, Renewal, Move-out

**Community**

| Page | Picture | Shows |
| --- | --- | --- |
| Introductions | Tiles | who shares which interest |
| Agreement | Ring | who has confirmed |
| Chores | Tiles, Ring | this week’s rota; done of total |
| Events | Calendar | month with dots on event days |
| Announcements | Timeline | posts by date |
| Board | Bars | posts by category |
| Clubs | Bars, Ring | members per club; clubs joined of the limit |
| Packing | Ring, Bars | claimed of total, by group |
| Bills | Arrows, Bars | who pays whom; paid against share |

**Renewal**

| Page | Picture | Shows |
| --- | --- | --- |
| Your offer | Rail | offered, early rate ends, closes, new term |
| Sync | Ring | who has answered |
| Options | Bars | each option’s rent against today’s |

**Move-out**

| Page | Picture | Shows |
| --- | --- | --- |
| Self audit | Ring, Calendar | checks done; open booking days |
| Tracker | Split, Steps | returning, agreed, on hold; where it has got to |
| Forwarding | None | a form only |
| Donations | None | a static list of places |
| Final bills | Ring, Span | bills done; days left on the lease |
| Farewell | Journey | your year, all six phases |

### VP4 Campus Family: guarantor and payer

**Money**

| Page | Picture | Shows |
| --- | --- | --- |
| Charges | Rail, Split | due dates; paid, due, overdue |
| Pay | Rail, Split | the same pair above the pay rows |
| Authority | Span | when your authority starts and ends (today marker in VP13) |
| Payments | Dots | payments by date and status |
| Recovery | Timeline | declined and reversed payments |
| Autopay | Span | the mandate inside your authority |
| Reminders | Tiles | reminder by channel |
| Billing answers | None | written answers only |
| Payment help | Timeline | asked and answered |

**Documents**

| Page | Picture | Shows |
| --- | --- | --- |
| Tasks | Rail, Ring | deadlines; done of total |
| Guaranty | Steps | sent, signed, submitted, accepted |
| Insurance | Steps, Span | proof status; cover to expiry |
| Obligation | Span | cover period against today |
| Obligation changes | Span | each version’s period, stacked |
| Access history | Timeline | signatures, proofs, payments, views |
| Guaranty help | Timeline | asked and answered |

**Move-in**

| Page | Picture | Shows |
| --- | --- | --- |
| Arrival | Flow, Timeline | arrive, park, unload; notices by date |
| Checklist | Ring | items done |
| Notices | Timeline | notices by date |

### VP5 Campus Family: supporter and delegate

**Supporter**

| Page | Picture | Shows |
| --- | --- | --- |
| Shared move in progress | Journey | the shared milestones |
| Property and arrival information | Calendar | the move-in appointment |
| Family move in coordination checklist | Ring, Rail | tasks done and due |
| Shared document and task reminder | Rail | open tasks by due date |
| Resident shared resource guide | None | static guides and links |
| Family assistant for shared information | None | question and answer text |
| Emergency and property notice subscription | Timeline | notices by date |
| Family communication preferences | Tiles | category by channel |
| Support request and human contact | Timeline | asked and answered |
| Verified family invitation and account | Tiles | shared, not shared, never |
| Share scope and expiry dashboard | Span, Tiles | access window; what it covers |
| Share revocation and account closure | Span | the access window you can end |

**Delegate**

| Page | Picture | Shows |
| --- | --- | --- |
| Move in appointment and arrival pass | Calendar | appointment as a date tile |
| Assigned logistics task checklist | Ring, Rail | tasks done and due |
| Authorized item or key pickup verification | Steps | open, released or expired |
| Travel and property logistics guide | Flow | before you go, on arrival, unloading |
| Emergency contact verification | Steps | number entered, code sent, verified |
| Emergency notice and contact preference center | Tiles | category by channel |
| Property help and handoff directory | Flow | who to go to, in order |
| Selected resident shared status | Tiles | one tile per shared fact |
| Arrival delay and exception coordination | Span | expected arrival against the new one |
| Purpose specific delegate invitation | Tiles | what a delegate will and will not see |
| Temporary share expiry and revocation | Span | access window |
| Delegate activity receipt | Timeline | what was done, when |

**Shared Family pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Me (notifications) | Split | sent and held |
| Invitation link | Span, Tiles | days left; will see, will not see |

### VP6 Campus Crew

| Page | Picture | Shows |
| --- | --- | --- |
| Queue | Calendar, Split | week strip by window date; job states. Work-on-site dialog: Ring, Tiles, Steps |
| Detail | Flow | a job from offer to completion |
| Evidence | Flow | what evidence a visit needs |
| Batches | Calendar, Bars | batches over the plan horizon; units against lead capacity |
| Schedule | Tiles | turn board by building and floor |
| Invoices | Flow | work done to invoice paid |

| Page | Picture | Shows |
| --- | --- | --- |
| Me (company) | Rail, Split | expiry dates; roster by state |
| Me (your performance) | Ring | each rate with its counts |

### VP7 Campus Leasing: visitor, prospect, applicant, co-applicant, guarantor, supporter

**Visitor and prospect**

| Page | Picture | Shows |
| --- | --- | --- |
| Search | Bars | rent from, per property |
| Property | Bars, Tiles | rent and open beds per plan; bed layout |
| Pricing | Bars | rent per plan |
| Compare | Bars | chosen plans side by side |
| Book | Calendar, Timeline | open slots; your tour |
| Self | Ring, Steps | eligibility checks; what to do |
| Questions | None | question and answer text |
| Person | None | a form only |
| Saved | Ring, Timeline | saved of the limit; history |
| Apply | Steps | saved, handed off, lease, invite |
| Share | Span, Dots | expiry; days it was opened |

**Applicant**

| Page | Picture | Shows |
| --- | --- | --- |
| Application continuity and secure launch | Journey | the application stages reported so far |
| Applicant identity verification | Steps | identity check state |
| Personalized application checklist | Ring, Rail | tasks done; due dates |
| Secure document submission and tracking | Steps | each version: sent, reviewed, outcome |
| Co applicant and guarantor invitation | Tiles | each invited person’s progress |
| Application status timeline | Timeline | observed status changes |
| Missing information and correction loop | Ring | accepted against required |
| Decision and communication center | Timeline | messages by date |
| Electronic signature handoff | Tiles | who has signed |
| Payment and fee task handoff | Split | paid and due |
| Plain language terms and fee explanation | None | explanatory text |
| Lease confirmed resident transition | Flow | from lease to Campus Living |

**Family supporter**

| Page | Picture | Shows |
| --- | --- | --- |
| Family friendly tour mode | Calendar | shared tour dates |
| Shared property shortlist | Bars | rent from, per place |
| Coordinated tour party and logistics | Tiles | who is coming |
| Tour notes and prospect controlled sharing | Span | how long the share lasts |
| Prospect privacy and share controls | Tiles, Span | what is shared and until when |
| Housing cost and fee guide | Split | the estimate, line by line |
| Family leasing faq | None | questions and answers |
| Guarantor process preview | Flow | the guarantor steps |
| Move in travel and logistics guide | Flow | the move-in sequence |
| Leasing team contact and callback request | Timeline | callback requests |
| Family notification preferences | Timeline | notices and preference changes |
| Verified handoff to campus family | Steps | hand-off state |

**Shared pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Me | Steps | verification state |
| Campaign landing page | Tiles | amenities as icons |
| Invitation link | Span, Tiles | days left; will see, will not see |
| Co applicant and guarantor workspace | Ring, Timeline, Steps | the applicant pictures, for their own tasks |

### VP8 Campus Leasing: consultant and tour coordinator

**Consultant**

| Page | Picture | Shows |
| --- | --- | --- |
| Unified assigned lead inbox | Split | leads by owner and reply state |
| Lead de duplication and ownership | Bars | leads per owner |
| Contact preference and context card | Tiles | allowed channels, verified facts |
| Next best follow up queue | Bars | waiting time against the response target |
| Omnichannel interaction timeline | Timeline | every contact by date |
| Prospect specific next step plan | Calendar | next step inside the latest date |
| Human escalation from leasing concierge | Split | handled, waiting, overdue |
| Availability and pricing share cards | Bars | rate and open beds |
| Tour scheduling workbench | Calendar | week agenda of tours |
| Application handoff visibility | Bars | leads by application stage |
| Source system activity capture | Timeline | activity by day |
| Consultant coaching and quality view | Ring | each measure with its counts |

**Tour coordinator**

| Page | Picture | Shows |
| --- | --- | --- |
| Daily tour roster and capacity board | Lanes, Bars | day by host; booked against capacity |
| Visitor check in and identity match | Ring | arrived of booked |
| Property specific tour route | Journey | numbered stops, closed ones marked |
| Tour talking points and verified feature notes | None | notes to read |
| Self guided tour credential console | Tiles | eligibility checks passed |
| Tour access and entry event monitor | Timeline | entry events |
| Model unit and property readiness check | Ring | readiness items passed |
| Tour outcome capture | Split | attended and not |
| No show and reschedule workflow | Timeline | contact attempts |
| Tour exception and safety escalation | Split | open and closed |
| Tour day communications | Timeline | messages per visitor |
| Tour operations closeout | Split | the day’s outcomes |

### VP9 Campus Leasing: manager and marketing

**Leasing manager (recovery now; the nine measure pages wait for VP13)**

| Page | Picture | Shows |
| --- | --- | --- |
| Mycroft leasing exception review | Bars, Rail | findings by severity and age |
| Recovery plan and outcome tracking | Bars, Rail | baseline, current, target; milestones |
| Hudson leasing review brief | Tiles | facts, gaps and open items |

**Marketing manager**

| Page | Picture | Shows |
| --- | --- | --- |
| Property content publishing workflow | Steps | draft, review, published |
| Campaign landing page builder | Steps | page version state |
| Property listing quality monitor | Bars | days since verified, issues |
| Campaign and lead source registry | Ring, Bars | source coverage; leads per campaign |
| Creative and message experiment manager | Bars | A against B; progress to minimum views |
| Campaign calendar and cross property coordination | Span | Gantt of campaigns with today |
| Referral and university channel toolkit | Bars | leads per channel |
| Demand spend and pacing view | Bars | spend against plan and budget |
| Marketing attribution and executive pack | Bars | spend to applications |
| Qualified lead quality scorecard | Bars | reached, toured, applied per source |
| Reputation and feedback theme monitor | Bars, Dots | themes; ratings |
| Audience and message preference rules | Split | eligible, no consent, at limit |

### VP10 Campus Connect

**Live sections on `/connect/me`**

| Section | Picture | Shows |
| --- | --- | --- |
| Agreement header | Rail | last review, today, next, end |
| Property summary | Split, Ring | leased and vacant by building; occupancy |
| Scorecard | Ring | each measure, hidden ones hatched |
| Reporting packages | Dots | measures across approved packs |
| Obligations | Ring, Steps | complete of total; each submission |
| Calendar and records | Rail | Campus and partner lanes |
| Evidence room | Timeline | packs, comments, acceptances |

**Tab pages (still previews, so a static process path, no figures)**

| Page | Picture | Shows |
| --- | --- | --- |
| Summary | Flow | where the partnership summary comes from |
| Scorecard | Flow | measure to published figure |
| Register | Flow | obligation to accepted evidence |
| Calendar | Flow | the reporting cycle |
| Evidence | Flow | submit, review, accept or return |
| Milestones | Flow | project stages |
| Decisions | Flow | proposed to recorded |
| Packs | Flow | draft to approved pack |
| Room | Flow | publish, read, comment, reply |

### VP11 Campus Living roommate and staff

**Roommate**

| Page | Picture | Shows |
| --- | --- | --- |
| Verified household association | Flow | invited, verified, member |
| Granular shared household view | Ring, Rail | shared tasks done and due |
| Household messaging and handoff | Timeline | notes by date |
| Roommate coordination board | Tiles | who has which task |
| Shared maintenance request participation | Steps | each repair’s status |
| Shared amenity and space reservations | Calendar | bookings by day |
| Move in arrival coordination | Lanes | arrivals by date and time |
| Room condition contribution | Tiles | areas and their condition |
| Household information and utility guide | None | reference text |
| Shared building notices | Timeline | notices by date |
| Personal privacy and relationship controls | Timeline | changes you made |
| Household exit and access review | Flow | what happens when you leave |

**Community assistant**

| Page | Picture | Shows |
| --- | --- | --- |
| Explicit staff mode and context switch | Span | your assignment with days left |
| Shift schedule and on duty status | Calendar | week strip with cover |
| Assigned duty task center | Ring, Rail | steps done; due duties |
| Event setup and operations checklist | Ring, Bars | setup by phase; places taken |
| Qr event check in and attendance summary | Ring | attended of going |
| Approved resident announcements | Steps | waiting, approved or returned |
| Common area inspection and issue capture | Ring, Timeline | answered of total; past inspections |
| Structured concern intake and escalation | Bars | concerns by place |
| Offline field capture and safe sync | Ring | draft items answered |
| Supervisor handoff and review | Timeline | handoffs, acknowledged or not |
| Training and role eligibility gate | Span | each certificate’s validity |
| Term end offboarding and access expiry | Rail | end date with open duties |

**Community manager**

| Page | Picture | Shows |
| --- | --- | --- |
| Resident content and service directory manager | Rail | review dates |
| Community calendar and campaign publisher | Calendar, Bars | month of events; places taken |
| Property communications planner | Timeline, Bars | sends; audience size |
| Lifecycle touchpoint planner | Journey | each rule placed on the lease |
| Amenity capacity and issue console | Span, Bars | closures; bookings and waiting |
| Resident service recovery queue | Bars, Dots | age of open cases; ratings |
| Resident issue pattern review | Bars | counts by source, hidden ones hatched |
| Mycroft service findings handoff | Split | handed on and not |
| Resident experience pulse designer | Bars | response and rating |
| Community staff task and event assignment | Split, Rail | duties by state and date |
| Resident facing you said we did updates | Tiles | you said, we did pairs |
| Resident experience performance pack | Tiles | measure tiles; rings once values are numbers (VP13) |

**Front desk**

| Page | Picture | Shows |
| --- | --- | --- |
| Front desk start of shift queue | Split | queue by kind and priority |
| Limited resident lookup | None | a privacy-limited search, kept plain |
| Routine question triage | Bars | questions by category |
| Package intake and pickup verification | Bars | days held; delegate expiry |
| Visitor and guest guidance | Ring | arrived of expected today |
| Amenity check in and room use | Lanes | today by amenity (to scale in VP13) |
| Service request link and status assist | Steps | request status |
| Building notice and outage board | Timeline | notices and flags |
| After hours support directory | Tiles | who is open now |
| Resident contact request and callback tracking | Split, Bars | state; age |
| Shift handoff and exception log | Timeline | handoffs by date |
| Desk activity and service quality summary | Bars | questions by topic, hidden ones hatched |

### VP12 Home pages, shared frame, placeholders and proposed apps

**Shared frame (all constituent apps)**

| Page | Picture | Shows |
| --- | --- | --- |
| Home, Family guarantor, payer, supporter, delegate | Ring, Rail | Open tasks and next dates for the role |
| Home, Crew | Calendar, Split | Today and this week's jobs |
| Home, Leasing staff (and applicant) | Rail, Split | What is due today |
| Home, Connect | Ring, Rail | Obligations and next review |
| Home, roommate and Living staff | Rail, Split | What is due today |
| All sections | Split | Working and preview pages per tab |
| Welcome | Flow | The first steps in order |
| Sign-in, Display settings, app launcher | None | Forms and settings |

Home strips reuse the queries the tab pages already make (no new endpoint). A persona who may not reach a tab gets no picture of it.

**Proposed apps: every page gets a Flow** (three to five steps taken from its own text, no figures, Preview label kept). Home pages show the app's tabs as one path.

| App | Pages |
| --- | --- |
| Capital | Performance; Packs; Documents; Events; Notices; Inquiries; Covenants; Briefs; Scenarios; Partners |
| Projects | Register; Gates; Decisions; Design; Schedule; Progress; Cost; Changes; Inspections; Deficiencies; Commissioning; Package |
| Talent | Roles; Preboarding; Onboarding; Paths; Competencies; Knowledge; Coverage; Development; Trends |
| Marketplace | Services; Offers; Bookings; Payments; Support; Listings; Fulfilment; Providers; Quality; Settlement |
| Safety | Guidance; Plans; Rosters; Drills; Concern; Mine; Triage; Messages; Cases; Actions; Trends |

**Other placeholders** (preview personas of Crew, Connect and any other `/preview` page): the same Flow, from their feature text. Safety diagrams make no dispatch or emergency claim.

### VP13 Pictures that need new fields (you run `dotnet`)

| Pictures | Server change |
| --- | --- |
| Leasing manager's nine measure pages | A typed numeric series beside the text cells (`Contracts/LeasingManagerContracts.cs:7`) |
| Living performance pack rings | Numeric values, numerators and denominators |
| Amenity, shift and duty lanes drawn to scale | Start and end minutes beside the time text |
| Fill bars on resident events and move-out times | Capacity beside `spotsLeft` |
| Dated repair and deposit steps | Step timestamps |
| Family payer authority today marker | An as-of date in the response |
| Application journey with stages still to come | The stage order from the server |

Each follows the usual rule: OpenAPI file, API reference and generated types in the same commit. Fields that need new tables or seed history are not in this plan.

### VP14 Close-out

Every picture in the four themes, at 150% text and on a narrow phone; keyboard and screen-reader labels, including the detail card and Show me; motion off with Reduce motion; print check; bundle size check; the gallery matches the kit; code map entry; this plan records what shipped and what changed.

### Verification

Each phase: `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`, `npm run contrast`; one commit per phase when you ask for commits. Phases run back to back after the VP1 review. The looks need your eyes: each phase ends with a short list of pages and demonstration accounts to open. VP13 adds `dotnet build` and `dotnet test` for you.

## 5. Risks

| Risk | Handling |
| --- | --- |
| Seed data is thin (often 0 to 3 rows), so pictures look empty | VP0D adds rows; a two-point rule still covers quiet accounts |
| Pictures push the list down on a phone | Height limit; reviewed at VP1 |
| Sameness or noise across well over two hundred pages | At most two pictures a page; forms and text pages get none |
| Show me says something wrong or alarming | Fixed tested rules, server facts only, section 3.4 limits |
| Show me becomes nagging | One line a page, hideable; judged at VP1 |
| Tap targets are too small on dense pictures | 44px hit areas; where marks crowd, tapping opens the group as a list |
| A picture disagrees with its list | Both draw from the same response; mapping is tested |
| Bundle size | Small kit, no library, loaded with each app's own chunk |
| Many pages still await your database and `dotnet` runs | The VP0 gallery shows the look; a page's picture is seen where the page loads |

## 6. Decisions

| # | Question | Answer |
| --- | --- | --- |
| - | A new additive stylesheet | **Accepted** (22 Dec 2026) |
| - | Tap to explore, polish and Show me | **Add all three** (22 Dec 2026) |
| - | Add more fictional demonstration data | **Yes** (22 Dec 2026, VP0D) |
| - | Order of work, and coverage of all non-Insights apps | **Mine to order; cover everything** (22 Dec 2026) |
| 1 | Connect's tab pages are previews. Keep live pictures on `/connect/me` only? | Assumed yes; moving content to tabs is a separate change |

Not covered: Campus Insights itself and the public About sites (marketing pages, outside the apps). Not proposed: maps, photos or trend lines, which have no data behind them.
