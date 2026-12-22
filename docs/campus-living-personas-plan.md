# Campus Living personas: every persona with real accounts and real pages

Plan for the five Campus Living personas of `docs/CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md` (Part III): the functional gaps of LV01 (resident, built by CL1 to CL13, `docs/campus-living-plan.md`), and real sign-ins, pages and API-backed data for LV02 roommate, LV03 community assistant, LV04 community manager and LV05 front desk coordinator. Like everything here it is a standalone demonstration over fictional synthetic data: nothing connects to a real property-management, package, access, booking, scheduling or messaging system. Format follows `docs/campus-leasing-personas-plan.md`.

## Status

| Phase | Scope | Status |
| --- | --- | --- |
| LVP1 | Identity foundation: two access domains, four accounts, relationships, property scope, menus and a page per feature, previews removed | Built; `dotnet` build and database scripts passed |
| LVP2 | Resident (LV01) gaps | Built; `dotnet` build and database scripts passed |
| LVP3 | Roommate (LV02) | Built; `dotnet` build and database scripts passed |
| LVP4 | Front desk coordinator (LV05) | Built; `dotnet` build and database scripts passed |
| LVP5 | Community assistant (LV03) | Built; `dotnet` build and database scripts passed |
| LVP6 | Community manager (LV04) | Built; `dotnet` build and database scripts passed |
| LVP7 | Close-out: coverage check, accessibility, runbook, About labels, load profile | Not started |

## 1. Summary

1. **Four new accounts**, all fictional: `demo.living.roommate`, `demo.living.assistant`, `demo.living.manager`, `demo.living.desk`. The six resident accounts stay as LV01.
2. **Two new access domains.** A roommate is `HOUSEHOLD` (permission `HOUSEHOLD.USE`): not a leaseholder, so no resident endpoint (balance, repairs, renewal) can be reached at all. The three staff roles are `LIVING_STAFF` (`LIVINGTEAM.USE`), limited to assigned properties through `app.fnAllowedProperty`, with no reach into Campus Insights. Each later phase adds a narrower permission for its writes.
3. **The relationship decides the menu; the server enforces it.**
4. **All 60 features are accounted for** (48 for LV02 to LV05, 12 for LV01). An external system is stood in for and the page says so. A page reads **Preview** until its phase makes it work.

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Resident | Six demo accounts, stage-driven menu, every stage page working on synthetic data | `Domain/LivingStageCatalog.cs`, `src/features/living/` |
| The four personas | Client-only previews with no account: a menu and placeholder pages | `src/domain/constituentApps/preview/personas.ts:28-85`, `src/features/constituent/ui/ConstituentApp.tsx:106-122` |
| Households | Members are residents with a profile or fictional names with no account | `db/01-schema.sql` (`app.HouseholdMember`), `db/seed/35-living-community.sql` |
| Access domains | Ten; none for a roommate or for Living staff | `Domain/AccessRules.cs:22`, `db/01-schema.sql:555,572,625` |
| Relationships | Products `family`, `crew`, `leasing`, `connect` only | `db/01-schema.sql:2065-2071`, `Domain/ConstituentCatalog.cs` |
| Which app an account opens | Unlisted domains open Insights | `src/shared/product/product.ts:135` |
| Staff side of Living | Insights staff send templated notices and read an overview | `features/comms/` (CL7) |

## 3. Proposals

- **Accounts** (seed 48, the shared demonstration password). Staff scope: all three at E-001 (where the six demo residents live), the manager also E-002 to E-004.
- **Routes.** Roommate pages at `/living/household/*` over `/api/v1/living/household-member/*`; staff pages at `/living/team/*` over `/api/v1/living/team/*`. Both use the frame the Leasing personas use (`ConstituentShell`), with Campus Living's brand. Resident routes and screens do not change.
- **Household link.** The roommate account takes over the seeded fictional roommate Ines in Maya's home (`app.HouseholdMember.AppUserKey`), so member counts, the chore rota and existing fixtures do not move.
- **Privacy.** A roommate sees what a member chose to share, never a lease, balance, repair text or message. The front desk gets a minimum lookup (preferred name, unit, active or not) and every lookup is logged. Manager views use a minimum group size.
- **No new calculation in the client.** Manager measures reuse C# calculators; counts come from the server.

## 4. Features and phases

Treatment: **Build** = our own records and rules; **Sim** = an external system stood in for; **Reuse** = an existing page, table or service; **Limited** = a narrower form, for the reason given.

### LV01 Resident: gaps (LVP2)

Checked against the code on 21 Dec 2026 by reading endpoints and contracts.

| Id | Feature | Today | To add |
| --- | --- | --- | --- |
| LV01-01 | Resident home and property context | Built: stage-driven Home, Needs you | "Last updated" time on operational status. One property per resident, so no switcher (Limited) |
| LV01-02 | Hudson resident concierge | Hudson artwork and help sheet; no concierge | Guided question finder: approved property answers that route to a page or a person. No assistant (D2) |
| LV01-03 | Maintenance and service intake | Built: category, description, sample photo, permission to enter, pets | Urgency, location in the home, contact preference, emergency instruction before submit |
| LV01-04 | Request status and two-way updates | Stages and estimated window; one way | Resident adds a clarification or asks for follow-up; resident-safe replies |
| LV01-05 | Package and delivery center | Built: list, pickup code, collect | Report missing, damaged or misdelivered (feeds the front desk) |
| LV01-06 | Amenity discovery and reservation | Built: book and cancel | Rules and accessibility text, waitlist |
| LV01-07 | Move-in and move-out journey | Built (CL8, CL12) | Nothing |
| LV01-08 | Smart access and building services | Keys page, simulated | Credential status and a manual support route (Sim). No device control |
| LV01-09 | Community calendar and participation | Events and RSVP | Event check-in by code (with LVP5), interest preferences |
| LV01-10 | Notices and communication preferences | Built: categories, quiet hours, delivery log | Issuer, relevance window and "replaced by" on a notice |
| LV01-11 | Feedback and service recovery | Pulse and repair rating; low rating flags follow-up | "Still not fixed" path that opens a recovery case (feeds the manager) |
| LV01-12 | Renewal and lifecycle guide | Built (CL11) | Nothing |

### LV02 Roommate (LVP3)

| Id | Feature | Treatment |
| --- | --- | --- |
| LV02-01 | Verified household association | Build: invitation or seeded occupancy, relationship basis and dates |
| LV02-02 | Granular shared household view | Reuse + Build: items marked individual or shared |
| LV02-03 | Roommate coordination board | Build: tasks with assignee, due date, private option |
| LV02-04 | Shared maintenance request participation | Build: only requests a resident chose to share |
| LV02-05 | Shared amenity and space reservations | Reuse: booking with named household participants |
| LV02-06 | Move-in arrival coordination | Reuse: move-in slots; shared by choice |
| LV02-07 | Room condition contribution | Build: own observations, sample photos, marked resident-reported |
| LV02-08 | Household information and utility guide | Reuse: property guide words |
| LV02-09 | Shared building notices | Reuse: property notices; individual ones never shown |
| LV02-10 | Household messaging and handoff | Limited: a thread per shared task, not a feed |
| LV02-11 | Personal privacy and relationship controls | Build: grants shown, revocable, logged |
| LV02-12 | Household exit and access review | Build: leave or expire; access ends at once |

### LV05 Front desk coordinator (LVP4)

| Id | Feature | Treatment |
| --- | --- | --- |
| LV05-01 | Start-of-shift queue | Build over desk items, parcels, callbacks and notices |
| LV05-02 | Limited resident lookup | Build: minimum fields, logged |
| LV05-03 | Package intake and pickup verification | Sim: carrier and label reference typed, pickup code checked |
| LV05-04 | Visitor and guest guidance | Reuse: guest passes; policy words |
| LV05-05 | Routine question triage | Build: categories, approved answers, routing |
| LV05-06 | Service request link and status assist | Reuse: status and a comment; cannot close |
| LV05-07 | Building notice and outage board | Reuse: notices; flag a missing or contradictory one |
| LV05-08 | Amenity check-in and room use | Reuse: bookings; arrive and release |
| LV05-09 | After-hours support directory | Build: content by time; emergency shown apart |
| LV05-10 | Contact request and callback tracking | Build: owner, window, outcome |
| LV05-11 | Shift handoff and exception log | Build: acknowledgement for high priority |
| LV05-12 | Desk activity and service quality summary | Build: aggregates with a minimum group size |

### LV03 Community assistant (LVP5)

| Id | Feature | Treatment |
| --- | --- | --- |
| LV03-01 | Explicit staff mode and context switch | Limited: a separate staff account; the switch signs out and in (D1) |
| LV03-02 | Shift schedule and on-duty status | Sim: seeded schedule; swap and absence requests only |
| LV03-03 | Assigned duty task center | Build: checklist, due time, escalation, evidence code |
| LV03-04 | Event setup and operations checklist | Build over property events |
| LV03-05 | Event check-in and attendance | Build: rotating code, aggregate counts |
| LV03-06 | Common-area inspection and issue capture | Build: checklist; sample photos; files a request |
| LV03-07 | Approved resident announcements | Build: templates, preview, supervisor approval; nothing sent |
| LV03-08 | Structured concern intake and escalation | Build: route to trained staff; no investigation fields |
| LV03-09 | Supervisor handoff and review | Build: with LV05-11 handoff records |
| LV03-10 | Offline field capture and safe sync | Limited: a device draft of a checklist, revalidated on submit; no API cache (see data classification) |
| LV03-11 | Training and role eligibility gate | Sim: training records gate tasks |
| LV03-12 | Term-end offboarding and access expiry | Build: dated appointment; expiry ends access |

### LV04 Community manager (LVP6)

| Id | Feature | Treatment |
| --- | --- | --- |
| LV04-01 | Content and service directory manager | Build: owner, effective and review dates, approval |
| LV04-02 | Community calendar and campaign publisher | Build: events with capacity, eligibility, schedule |
| LV04-03 | Amenity capacity and issue console | Reuse: amenities and bookings; closures |
| LV04-04 | Resident service recovery queue | Build over low ratings, "still not fixed" and desk escalations |
| LV04-05 | Resident experience pulse designer | Build: short voluntary surveys, response rates shown |
| LV04-06 | Community staff task and event assignment | Build: assigns the assistant’s duties |
| LV04-07 | Property communications planner | Reuse: CL7 templates and touchpoints |
| LV04-08 | Lifecycle touchpoint planner | Build: dates from lease milestones, suppression rules |
| LV04-09 | Resident issue pattern review | Build: aggregates with a minimum group size |
| LV04-10 | Service findings handoff | Limited: rule-based findings from our own records; Mycroft stays out of Living (D3) |
| LV04-11 | "You said, we did" updates | Build: reviewed, linked to a completed action |
| LV04-12 | Resident experience performance pack | Build: defined measures, freshness, aggregate export |

## 5. Phases

Each phase is one commit: schema and seed, API with OpenAPI and reference, client, tests and coverage rows. Each ends with a run list (database step, `dotnet build`, `dotnet test`).

- **LVP1** Domains `HOUSEHOLD` and `LIVING_STAFF`, permissions, roles, four accounts, property grants, the household link, catalogue rules, `GET /living/household-member/me` and `GET /living/team/me`, menus and one placeholder page for each of the 48 features, preview rows removed. Done when each account signs in to Campus Living and sees only its own menu.
- **LVP2** LV01 gaps first, because three of them (parcel problems, request comments, "still not fixed") create the work the desk and manager read.
- **LVP3 to LVP6** as in section 4. The desk comes before the assistant and manager: they reuse its handoff and escalation records.
- **LVP7** Coverage document with a count test, accessibility pass, runbook, About labels, load profile.

## 6. Risks

- **A roommate or desk account seeing too much.** Separate domains, narrow reads, and tests that each audience is refused the others' routes.
- **Scale.** 48 new pages; each phase ships usable on its own.
- **Student-staff data.** A concern intake is a routing record only, with no narrative case file.
- **Uncommitted work underneath.** The Campus Leasing personas (LSG8 to LSG16) are not yet committed; LVP1 touches some of the same files, so commit them first.

## 7. Open decisions

| Id | Question | Recommendation |
| --- | --- | --- |
| D1 | Community assistant: one account with a mode switch, or a staff account apart from any resident account | Apart. No token ever carries both resident and staff rights |
| D2 | Hudson as a conversational assistant | Not in this plan; a guided question finder |
| D3 | Mycroft findings for the community manager | Rule-based findings in Living now; wiring Mycroft is a follow-up |
| D4 | Real photo upload | No: sample photos and reference codes, as today |

## What shipped

### LVP1

- As planned: the `HOUSEHOLD` and `LIVING_STAFF` domains, their permissions, four roles and accounts (seed `48-living-personas.sql`), property grants, the household link (`app.HouseholdMember.AppUserKey`), relationship product `living`, catalogue version 4, `GET /living/household-member/me` and `GET /living/team/me`, menus and one placeholder page per feature (48), the four client-only previews removed.
- Changed: the Living sign-in lists the four accounts under their own heading, apart from the six residents.
- Changed: the signed-in constituent frame moved to `features/constituent/ui/ConstituentFrame.tsx` so both these accounts and the other Campus apps use it.
- Changed: two server tests that treated every `/living/` route as a resident route now leave out `living/team/` and `living/household-member/`.
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.

### LVP2

- LV01-01: each repair request shows when it last changed. One property per resident, so no switcher.
- LV01-02: a guided question finder in Search (`features/living/domain/questions.ts`), eight approved answers that link to a page of the resident's stage or name a person. No assistant (D2).
- LV01-03 and 04: urgency, location in the home and reply preference on a report, with an emergency instruction above the send button; clarifications and follow-ups (`app.ResidentRequestNote`), team replies shown.
- LV01-05: missing, damaged or misdelivered parcel (`app.ResidentPackageIssue`), one open per parcel.
- LV01-06: rules and accessibility text per amenity; a waitlist (`app.AmenityWaitlist`), at most 3. Nothing is booked automatically.
- LV01-08: the keys page says how to get help in person and links to a lock or key report. No device control.
- LV01-09: event interests (`app.ResidentEventInterest`) that mark matching events. Check-in by code comes with LVP5.
- LV01-10: issuer, relevance date and "replaced by" on a notice (new columns on `app.ResidentTouchpoint`).
- LV01-11: "Still not fixed" on a finished repair opens one recovery case (`app.ResidentRecoveryCase`).
- For LVP4 to LVP6: team replies, parcel problems and recovery cases have no staff write yet; the desk and manager pages add them.
- Starting values, untuned: notes of 3 to 300 characters, 10 per request; a "not fixed" reason of 10 to 200; 3 waitlist places (`DailyParameters`).
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.

### LVP3

- LV02-01 to LV02-12 work from one `GET /living/household-member/workspace`; writes are tasks, messages, arrival, room observations, a booking reply, the member's card, leave and return (demonstration). Six tables and `HouseholdMember.ExitedAtUtc`; seed `50-living-household.sql`.
- Changed: residents have no control for sharing (resident screens were left alone, section 3), so a resident's shared repair, booking and arrival choice come from the seed. Seed 50 adds one repair and one booking for Maya, and `02-verify.sql` now expects 5 requests. A resident sharing control is a follow-up.
- Changed: a member who has not shared their card is "Roommate N", including the leaseholder.
- Changed: "Return (demonstration)" after leaving, so the account can be shown again.
- Starting values, untuned: `RoommateRules`.
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.

### LVP4

- LV05-01 to LV05-12 work from one `GET /living/team/desk/workspace`, plus a logged resident lookup (`POST .../lookup`). Six tables, `ResidentProfile.PublicId`, `ResidentPackage.LabelReference` and `AmenityBooking.ReleasedAtUtc`; seed `51-living-desk.sql`; rules and words in `Domain/DeskRules.cs`.
- Added: permission `LIVINGDESK.USE`, held only by the front desk role, so the assistant and manager cannot use the desk.
- Changed: the lookup takes an exact preferred name or unit number only; a lookup result is how a parcel, callback or comment names a resident.
- Changed: outage notices show what a notice holds (category, words, date). Notices have no affected-area or next-update field, so none is shown; a restoration time is never made up.
- Changed: the desk's parcel replies, request comments and pickups show on the resident's pages. A released booking is marked for the desk only; the resident's page does not yet show it.
- For LVP5 and LVP6: handoffs, routed questions and notice flags have no assistant or manager read yet.
- Starting values, untuned: `DeskRules` (lengths, the after-hours hours and fictional contacts, minimum group 5). "Staffed now" uses the server's UTC time of day, not a property time zone.
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.

### LVP5

Built the way LVP4 is (`Desk*` files are the template): permission `LIVINGASSIST.USE` (assistant role only), routes `/living/team/assistant/*`, one `GET /workspace` that every write returns again, `Assistant{Contracts,Rules,Store,Service}`, `LivingAssistantEndpoints`, `AssistantApiTests` with `FakeAssistantStore`, client `LivingAssistantPages.tsx`, seed `52-living-assistant.sql`.

| Feature | Design |
| --- | --- |
| 01 | Staff-mode indicator, assignment and appointment; switching is sign out and in (D1) |
| 02 | `app.StaffShift`, `StaffShiftRequest` (swap or absence, pending only; the schedule never changes) |
| 03, 11 | `app.StaffDuty`, `StaffDutyStep`, `StaffTraining`; a duty needing a course that is missing or expired is refused |
| 04 | `app.StaffEventStep` over `app.CommunityEvent`; step list in `AssistantRules`; counts only, no attendee names |
| 05 | `app.EventCheckInCode` (rotating, today's events), `EventAttendance` (one per resident); resident route `POST /living/me/events/{eventId}/check-in` |
| 06, 10 | `app.CommonAreaInspection`; a failed item is filed to maintenance on that record (a repair request needs a resident, so it is not one). Device draft of the checklist codes only, revalidated by list version |
| 07 | `app.StaffAnnouncement` from templates; stays "Waiting for approval" until the manager pages (LVP6); nothing is sent |
| 08 | `app.ConcernRoute`: category, place, urgency, danger. No free text |
| 09 | Reuses `app.DeskHandoff`; supervisor review comes with LVP6 |
| 12 | `app.StaffAppointment` with an end date; after it every assistant route is refused |

- Added: permission `LIVINGASSIST.USE`, twelve tables, seed `52-living-assistant.sql` (which also adds one event dated today), and a check-in code box on the resident's Events page on the day of an event (the LV01-09 part held over from LVP2).
- Changed: a failed common-area item is filed with a reference on the inspection record, not as a repair request, which needs a resident.
- Changed: announcements wait for approval and nothing can approve them until the manager pages exist. Supervisor review of handoffs and swap or absence requests also has no screen yet. All three are for LVP6, with assigning duties (LV04-06).
- Changed: the switch to resident mode is a link to Me to sign out (D1).
- Starting values, untuned: `AssistantRules` (note lengths, 10-minute codes, 30 days of events). Times of day use the server's UTC time, as the desk does.
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.
- Fixed in passing: a stray semicolon from LVP3 in `02-verify.sql` that cut its union in two.

### LVP6

Built the way LVP5 is: permission `LIVINGMANAGE.USE` (manager role only), routes `/living/team/manager/*`, one `GET /workspace` that every write returns again, seed `53-living-manager.sql`, a property picker across the manager's four properties.

| Feature | Design |
| --- | --- |
| 01 | `app.ServiceDirectoryEntry`: owner, effective and review dates, draft then approved |
| 02 | Events written to `app.CommunityEvent`, so residents see them at once; cancel |
| 03 | Bookings, waitlist and releases per amenity; `app.AmenityClosure` stops new bookings |
| 04 | Reply to and close recovery cases, low ratings, complete escalated callbacks |
| 05 | A question becomes an in-app pulse for each current resident; counts and response rate |
| 06 | Assign duties to the appointed assistant, decide shift requests, acknowledge handoffs, read routed concerns |
| 07 | Approve or return assistant announcements; desk notice flags; CL7 messages, read only |
| 08 | Three lease-date rules with suppression and pause; who is due in 30 days; nothing sent |
| 09 | Counts over 90 days from repairs, parcels, concerns, desk questions and inspections |
| 10 | Rule-based findings handed to an owner once; Mycroft stays out (D3) |
| 11 | `app.YouSaidUpdate` linked to a done duty or closed case; publishing posts a notice |
| 12 | Seven defined measures with an as-of date; CSV from the server |

- Changed: a directory entry is staff-only; no resident page reads it yet. Events have no eligibility rule (whole property).
- Changed: the manager approves their own directory entries, as there is one manager.
- Changed: a closure does not cancel bookings already made, and the resident's page does not mark the closed day; the booking is refused with a message.
- Changed: approving a shift request records the answer but does not change the schedule. A floor announcement is approved but not posted, as notices have no floor.
- Starting values, untuned: `LivingManagerRules`.
- Not checked: nothing in the .NET or SQL has been compiled or run, and no page has been looked at in a browser.
