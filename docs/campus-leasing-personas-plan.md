# Campus Leasing personas: every persona with real accounts and real pages

Plan for the seven Campus Leasing personas of `docs/CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md`: real sign-ins, pages and API-backed data for LE02 to LE07, and the gaps in LE01 (visitor and verified prospect, built by LSG1 to LSG7, `docs/campus-ecosystem-plan.md`). Like everything here it is a standalone demonstration over fictional synthetic data: nothing connects to a real CRM, property-management, tour, payment, signature, access-control or advertising system.

## Status

| Phase | Scope | Status |
| --- | --- | --- |
| LSG8 | Identity foundation: team access domain, seven accounts, relationships, property scope, menus and pages for all six personas | Built (front end checked with test, lint, tsc, build, db and api checks), awaiting your database step and `dotnet` run |
| LSG9 | Visitor and verified prospect gaps: search, term and bed fit, fees, comparison, shortlist, neighborhood, tour details, preferences | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG10 | Applicant workspace: resume, identity check, checklist, documents, status, corrections, messages, explanations | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG11 | Co-applicant and guarantor invitations, signing, fees, hand-over to Campus Living | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG12 | Family supporter: sharing, tour party, costs, FAQ, privacy, contact, hand-over to Campus Family | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG13 | Leasing consultant: lead inbox, ownership, context, queue, timeline, next steps, quality | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG14 | Tour coordinator: roster, check-in, route, readiness, outcomes, closeout | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG15 | Leasing manager: funnel, coverage, conversion, response, capacity, policy, recovery | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG16 | Marketing manager: content, campaigns, spend, quality, reputation, consent, calendar, pack | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| LSG17 | Close-out: coverage check, accessibility, runbook, About labels | Not started |

## 1. Summary

1. **Seven personas.** LE02 to LE07 get seven new accounts. The applicant and co-applicant are two accounts, because the point of LE02-05 is that each sees only their own tasks.
2. **Two audiences, one app.** The applicant, co-applicant and supporter are outside people in the existing `PROSPECT` access domain. The consultant, tour coordinator, leasing manager and marketing manager are staff who work in Campus Leasing: a new `LEASING_STAFF` domain with its own permissions (`LEASINGTEAM.*`), limited to assigned properties through `app.fnAllowedProperty`. They cannot reach Campus Insights, and Insights accounts cannot reach their routes.
3. **The relationship decides the menu; the server enforces it.** A supporter and a verified prospect are both prospects to the permission filter, so the prospect's own routes also check the relationship.
4. **All 84 features are accounted for** (72 for LE02 to LE07 and LE01's 12), each with its treatment in section 4. An external system is stood in for and the page says so. A page reads **Preview** until its phase makes it work.

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| The six personas | Client-only previews with no account: a menu and placeholder pages | `src/domain/constituentApps/preview/personas.ts:28-110`, `src/features/constituent/ui/ConstituentApp.tsx:109` |
| Leasing app definition | Two profiles, visitor and verified | `src/features/constituent/domain/apps.ts:118` |
| Relationship catalogue | One leasing rule, `VERIFIED` | `server/CampusInsights.Api/Domain/ConstituentCatalog.cs:41` |
| Access domains | Nine; none for leasing staff | `Domain/AccessRules.cs:20`, `db/01-schema.sql` (three CHECK constraints) |
| Which app an account opens | `PROSPECT` opens Leasing, every unlisted domain opens Insights | `src/shared/product/product.ts:135` |
| Prospect routes | Any `LEASING.USE` holder may call `/leasing/me/*` | `Endpoints/LeasingProspectEndpoints.cs` |
| Data already there | Listings, leads, questions, tour windows and bookings, verification, saved places, application hand-off | `app.Leasing*` in `db/01-schema.sql`, seeds 25 to 28 |
| Staff leasing work | Funnel measures and waiting work, in the data model for Insights roles only | `Endpoints/LeasingFunnelEndpoints.cs` |
| Working pages | Browse, ask, tour booking, saved and apply | `src/features/constituent/domain/familyTasks.ts:80` |

## 3. Proposals

- **Accounts** (seed 39, the shared demonstration password): `demo.leasing.applicant`, `demo.leasing.coapplicant`, `demo.leasing.supporter`, `demo.leasing.consultant`, `demo.leasing.tours`, `demo.leasing.manager`, `demo.leasing.marketing`.
- **Staff scope** (seeded grants): consultant E-001 and E-002; tour coordinator E-001; manager E-001 to E-004; marketing manager the East region.
- **Routes:** `/leasing/me/*` stays the person's own; `/leasing/public/*` stays anonymous; staff work goes under `/leasing/team/*`. The Insights `/leasing/funnel/*` routes stay as they are.
- **Permissions:** LSG8 adds `LEASINGTEAM.USE`, held by four team roles. Each staff phase adds the narrower permission its writes need (for example leads, tours, content, approval), so a marketing account never reads lead contact details.
- **Sharing with a supporter** (LSG12) is a consent grant the prospect creates and can revoke. Choosing a role never widens access.
- **No new calculation in the client.** Manager and marketing measures reuse the existing C# calculators under the team account's own property scope.

## 4. Features and phases

### LE01 Visitor and verified prospect (already has accounts): gaps

Built by LSG1 to LSG7. Checked against the catalogue on 21 Dec 2026.

| Id | Feature | Today | Phase | To add |
| --- | --- | --- | --- | --- |
| LE01-01 | Guided Property Discovery | Partial: text, bedrooms, amenities and "looks open" filters; the filter is lost on leaving the list | LSG9 | Add move-in term, budget band, pet policy and accessibility filters, "why this matches", search state kept in the address. No map: the data has no coordinates |
| LE01-02 | Academic-Term and Bed-Fit Matching | Partial: floor plans, next Fall only | LSG9 | Choose the term; private or shared room and lease length per plan; beds, never a whole unit, as the thing rented |
| LE01-03 | Fresh Availability and Price Display | Built: dated estimate, confidence, published rent. No fees, deposits or utilities | LSG9 | Published fee, deposit and included-utility facts per property, each dated; no all-in total |
| LE01-04 | Room, Floor-Plan and Bed Comparison | Missing | LSG9 | Compare up to three floor plans side by side; savable without an inquiry |
| LE01-05 | Property Detail and Amenity Guide | Partial: words, amenities, floor plans | LSG9 | Parking, transit, policies, contact route, property questions, last-reviewed date. Photography is not built (no images of fictional buildings); publishing comes with LSG16 |
| LE01-06 | Saved Shortlist and Compare Workspace | Partial: five saved properties after verification | LSG9 | Device shortlist before sign-in, kept on verification; labels and notes; compare from the list. Sharing comes with LSG12 |
| LE01-07 | Campus and Neighborhood Context | Missing: one walking note per listing | LSG9 | Fictional nearby places with estimated times, source and review date; no safety score |
| LE01-08 | Tour Booking and Availability | Built: book, move, cancel by reference. No party size, access need, host or calendar file | LSG9 | Those four, and a verified prospect sees their own tours when signed in |
| LE01-09 | Self-Guided Tour Eligibility and Preparation | Planned | LSG14 | Simulated, expiring credential for an approved property and verified visitor, with a staffed fallback; opens no door |
| LE01-10 | Leasing Concierge and Question Routing | Built in part: fixed answers and hand-off to a person; no assistant | LSG9 | Property-specific approved answers with a link to the fact they rest on. No assistant (D3) |
| LE01-11 | Prospect Profile and Communication Preferences | Partial: follow-up choice with consent version | LSG9 | Optional marketing consent apart from tour and application messages, opt-out, preferred term, "delete my saved details", retention note |
| LE01-12 | Application Entry and Next-Step Handoff | Built: simulated hand-off, lease report, invitation code | LSG10 | "Started" and "submitted" as separate states, on the applicant's status timeline |

Treatment: **Build** = our own records and rules; **Sim** = an external system stood in for; **Reuse** = an existing calculation or service; **Limited** = a narrower form, for the reason given.

### LE02 Applicant or co-applicant

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE02-01 | Application Continuity and Secure Launch | LSG10 | Build + Sim: application record resumed from the LSG5 hand-off; one open application per person |
| LE02-02 | Applicant Identity Verification | LSG10 | Sim: identity check states (pending, verified, needs review, failed) from a stand-in provider; reuses LSG5 email verification; no identity document held |
| LE02-03 | Personalized Application Checklist | LSG10 | Build: checklist per property and applicant type, with source, due date and status |
| LE02-04 | Secure Document Submission and Tracking | LSG10 | Sim: sample-document picker and reference code, never a file (D2) |
| LE02-05 | Co-applicant and Guarantor Invitation | LSG11 | Build: co-applicant and guarantor invitation by hashed, expiring link (the FAM1 pattern) |
| LE02-06 | Application Status Timeline | LSG10 | Build: status timeline over source-reported states with last-observed time |
| LE02-07 | Missing Information and Correction Loop | LSG10 | Build: applicant-visible exceptions, resubmission and version history |
| LE02-08 | Decision and Communication Center | LSG10 | Build: decisions and requests as dated messages from the named source, kept apart from reminders |
| LE02-09 | Electronic Signature Handoff | LSG11 | Sim: signature ceremony stand-in; only provider status is stored |
| LE02-10 | Payment and Fee Task Handoff | LSG11 | Sim: hosted payment stand-in (the FAM3 pattern); no card or bank field |
| LE02-11 | Plain-Language Terms and Fee Explanation | LSG10 | Build: approved, versioned explanations; fixed text, no model |
| LE02-12 | Lease-Confirmed Resident Transition | LSG11 | Build + Sim: lease report issues the Campus Living invitation (extends LSG5) |

### LE03 Family supporter on a tour

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE03-01 | Family-Friendly Tour Mode | LSG12 | Build: a prospect shares one tour with a supporter; view only |
| LE03-02 | Shared Property Shortlist | LSG12 | Build: revocable, expiring share of chosen properties and notes |
| LE03-03 | Housing Cost and Fee Guide | LSG12 | Build: published rent and fees with a calculator over published values only; labelled estimate |
| LE03-04 | Family Leasing FAQ | LSG12 | Build: public family FAQ, fixed approved answers |
| LE03-05 | Coordinated Tour Party and Logistics | LSG12 | Build: party size, arrival and access needs, seen only by the assigned tour staff |
| LE03-06 | Tour Notes and Prospect-Controlled Sharing | LSG12 | Build: the prospect shares notes and links after a tour; no staff notes |
| LE03-07 | Guarantor Process Preview | LSG12 | Build: informational page; creates no relationship |
| LE03-08 | Move-In Travel and Logistics Guide | LSG12 | Build: public move-in guide per property; appointments only if shared |
| LE03-09 | Prospect Privacy and Share Controls | LSG12 | Build: "shared by" marker, scope, expiry, revoke all, access log |
| LE03-10 | Leasing Team Contact and Callback Request | LSG12 | Build: contact and callback request; tied to the prospect only if the prospect opts in |
| LE03-11 | Family Notification Preferences | LSG12 | Build: the supporter's own preferences; a delivery log, nothing sent |
| LE03-12 | Verified Handoff to Campus Family | LSG12 | Build + Sim: separate Campus Family invitation after a confirmed relationship |

### LE04 Leasing consultant

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE04-01 | Unified Assigned Lead Inbox | LSG13 | Build: leads, tour bookings and questions at assigned properties in one queue |
| LE04-02 | Lead De-duplication and Ownership | LSG13 | Build: match on exact email; uncertain matches go to review; assignment with reason and audit |
| LE04-03 | Contact Preference and Context Card | LSG13 | Build: context card with stated facts and consent state |
| LE04-04 | Next-Best Follow-Up Queue | LSG13 | Build: ranked by stated rules (response target, tour time, age); the rule is shown |
| LE04-05 | Omnichannel Interaction Timeline | LSG13 | Sim: interaction timeline; outbound messages are recorded, not sent |
| LE04-06 | Availability and Pricing Share Cards | LSG13 | Build: share card with price basis and as-of time (LSG2 rules) |
| LE04-07 | Tour Scheduling Workbench | LSG13 | Build: scheduling over the LSG4 windows with host and party size |
| LE04-08 | Application Handoff Visibility | LSG13 | Build: application states from the hand-off; no screening detail |
| LE04-09 | Prospect-Specific Next-Step Plan | LSG13 | Build: one next action per lead with owner, due date and outcome |
| LE04-10 | Human Escalation from Leasing Concierge | LSG13 | Limited: hand-off of fixed-answer questions (LSG3, LSG7); no assistant conversation (D3) |
| LE04-11 | Source-System Activity Capture | LSG13 | Sim: the demonstration lead record is the source; saved means saved there |
| LE04-12 | Consultant Coaching and Quality View | LSG13 | Reuse: own response, follow-up and tour measures with volumes; no ranking |

### LE05 Tour coordinator

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE05-01 | Daily Tour Roster and Capacity Board | LSG14 | Build: day roster with host, party, meeting point, conflicts |
| LE05-02 | Visitor Check-In and Identity Match | LSG14 | Build: check-in by reference code or contact match; walk-in capture; no identity document |
| LE05-03 | Property-Specific Tour Route | LSG14 | Build: versioned route per property |
| LE05-04 | Tour Talking Points and Verified Feature Notes | LSG14 | Build: approved talking points; live facts marked "check before saying" |
| LE05-05 | Self-Guided Tour Credential Console | LSG14 | Sim: credential record with window, masked status and revocation; opens no door |
| LE05-06 | Tour Access and Entry Event Monitor | LSG14 | Sim: provider events; missing means unknown |
| LE05-07 | Model Unit and Property Readiness Check | LSG14 | Build: pre-tour readiness checklist; substitute a unit |
| LE05-08 | Tour Outcome Capture | LSG14 | Build: structured outcome; stated facts kept apart from impressions |
| LE05-09 | No-Show and Reschedule Workflow | LSG14 | Build: reschedule with contact limit and opt-out |
| LE05-10 | Tour Exception and Safety Escalation | LSG14 | Build: reasons, owner and escalation; emergencies follow the property procedure |
| LE05-11 | Tour-Day Communications | LSG14 | Sim: reminders and notices with a delivery log; nothing sent |
| LE05-12 | Tour Operations Closeout | LSG14 | Build: end-of-day closeout with owners |

### LE06 Leasing manager

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE06-01 | Leasing Funnel Command Center | LSG15 | Reuse: LEA measures and the LSG6 funnel, by property, term and cohort |
| LE06-02 | Inventory Coverage and Demand Fit | LSG15 | Reuse: inventory coverage against demand; forecasts labelled |
| LE06-03 | Stage Conversion and Leakage Analysis | LSG15 | Reuse: stage conversion (LEA-004, 005) and contributors |
| LE06-04 | Response-Time and Service-Level Monitor | LSG15 | Reuse + Build: first human response against a business-hours calendar (starting values) |
| LE06-05 | Leasing Staffing and Tour Capacity Planner | LSG15 | Build: tour demand against host hours; no staff schedule is changed |
| LE06-06 | Cancellation and Application Fallout Review | LSG15 | Reuse + Build: fallout and cancellation by stage with reason where recorded |
| LE06-07 | Concession and Offer Policy Guardrails | LSG15 | Reuse: concessions and effective rent (LEA-016..018) against the policy; flags only |
| LE06-08 | Marketing Source and Campaign Outcome View | LSG15 | Reuse: channel outcomes (MKT) with the attribution basis stated |
| LE06-09 | Property and Peer Cohort Benchmarking | LSG15 | Reuse: similar-property cohort (PeerCohort) with sample size |
| LE06-10 | Mycroft Leasing Exception Review | LSG15 | Reuse: Mycroft leasing findings in scope; acknowledge, assign, defer (D3) |
| LE06-11 | Recovery Plan and Outcome Tracking | LSG15 | Reuse: actions, targets and outcome checks (ActionTarget) |
| LE06-12 | Winston Leasing Review Brief | LSG15 | Limited: rules-based weekly brief, approved before sharing; no model (D3) |

### LE07 Marketing manager

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| LE07-01 | Property Content Publishing Workflow | LSG16 | Build: draft, review, publish, retire with owner and last-verified date; a second person publishes |
| LE07-02 | Campaign and Lead-Source Registry | LSG16 | Build: campaign and source registry; unknown values go to a queue |
| LE07-03 | Campaign Landing-Page Builder | LSG16 | Build: landing page from approved blocks; no custom scripts |
| LE07-04 | Demand Spend and Pacing View | LSG16 | Reuse + Sim: spend against plan from the seeded marketing source |
| LE07-05 | Qualified Lead Quality Scorecard | LSG16 | Build: quality by outcomes; no personal scoring |
| LE07-06 | Creative and Message Experiment Manager | LSG16 | Limited: variant definition and results with sample size; no price or legal text in a test |
| LE07-07 | Property Listing Quality Monitor | LSG16 | Build: listing quality rules with owners |
| LE07-08 | Referral and University Channel Toolkit | LSG16 | Build: referral links and codes with attribution; no prospect data to partners |
| LE07-09 | Reputation and Feedback Theme Monitor | LSG16 | Sim: seeded, labelled review and survey themes; replies human-written |
| LE07-10 | Audience and Message Preference Rules | LSG16 | Build: consent, suppression and frequency rules used by every send |
| LE07-11 | Campaign Calendar and Cross-Property Coordination | LSG16 | Build: campaign calendar with inventory and tour-capacity warnings |
| LE07-12 | Marketing Attribution and Executive Pack | LSG16 | Reuse: approved, versioned report over spend and outcomes (report approval rules) |

## 5. Phases

Each phase is one commit: schema and seed, API with OpenAPI and reference, client, tests, and the coverage row. It ends with a run list for you (database step, `dotnet build`, `dotnet test`).

- **LSG8** Domain, permission, roles, accounts, grants, catalogue rules, `GET /leasing/team/me` (with the assigned property names), the relationship check on prospect routes, menus and placeholder pages for all 72 features, preview rows removed. Done when each of the seven accounts signs in to Campus Leasing and sees only its own menu.
- **LSG9** LE01's gaps, first because the cost guide, shared shortlist and share cards build on the facts it adds.
- **LSG10 to LSG16** as in section 4. LSG10 comes before LSG13 because the consultant reads application states; LSG12 and LSG13 before LSG14 because the roster shows the tour party and the assigned host.
- **LSG17** A coverage document with a test that keeps its counts, accessibility pass, runbook, load-test profile.

### What shipped in LSG8, and changes from the plan

- As planned: the `LEASING_STAFF` domain, `LEASINGTEAM.USE`, four roles, seven accounts (seed `39-leasing-personas.sql`), catalogue version 2, `GET /leasing/team/me` with assigned property names, the relationship check on the eight prospect routes, menus and one placeholder page per feature (72), preview rows removed.
- Changed: staff get their own Home (role and properties, none of the public browsing pages), and Home shows a locked card only where it helps (a visitor sees Apply), since the app now has many personas' sections.
- Changed: a test that required every audience route to carry exactly one permission looked out of date against the public and staff routes already there, so it was rewritten by address (found by reading, not by running).

### What shipped in LSG9, and changes from the plan

- Tables `app.LeasingPropertyFact|LeasingPlanOffer|LeasingNearbyPlace`, new columns on the listing (reviewed date), saved place (label, note), tour window and booking (host, party size, access need) and prospect profile (marketing consent, preferred term); seed `40-leasing-discovery.sql`; `Domain/LeasingDiscoveryRules.cs`; routes `/leasing/me/tours|saved/{id}/note|preferences|forget`.
- Client: filters kept in the address with "why this matches", facts, nearby places and property answers on the property page, a device shortlist and a three-plan comparison (`/leasing/compare`), a working Availability and pricing page, party size, access need, host, calendar file and "Your tours", labels and notes, marketing consent and delete.
- Narrower than planned: the open-bed estimate exists only for the next Fall, so choosing Spring filters plans by lease length and says to ask a person. The calendar file is built on the device from what is on screen. Tours in "Your tours" are moved or cancelled with the reference and email form below it.
- Coverage: LE01-09 stays with LSG14 and LE01-12's two states with LSG10. Fixture notes: `docs/kpi-fixtures.md` section 67.

### What shipped in LSG10, and changes from the plan

- Tables `app.LeasingRequirement|LeasingApplication|LeasingDocument|LeasingApplicationEvent|LeasingApplicationMessage`, seed `41-leasing-applications.sql`, `Domain/LeasingApplicationRules.cs`, `Data/LeasingApplicationStore.cs`, `Services/LeasingApplicationService.cs`, routes under `/leasing/me/application-workspace` for the `APPLICANT` relationship only; client `features/constituent/ui/LeasingApplication.tsx` on eight of the twelve Application pages.
- The application is created with the hand-off (LSG5), so "one open application" and the link to the hand-off reference hold. The preferred term is carried over. The Apply page's simulated reports now also write the applicant's timeline.
- "Started" and "submitted" are separate states (LE01-12). Until the identity check says VERIFIED, only the property, reference, identity state and general explanations are returned.
- Simulated services are buttons: the identity service, the property's document review and the application system (awaiting third party, approved, declined, lease preparation; only after sending). A decision carries no reason.
- Narrower than planned: the floor plan and preferred bed are not bound, only a room preference, term and lease length (no bed identity is shown to an applicant). Guarantor, fee and signature tasks read "Blocked" until LSG11. A question is recorded on the application; no staff screen reads it until LSG13. The co-applicant's Application pages stay placeholders until LSG11 invites them.
- Fixture notes: `docs/kpi-fixtures.md` section 68.

### What shipped in LSG11, and changes from the plan

- Tables `app.LeasingParty|LeasingPartyDocument|LeasingPayment|LeasingSignature`, seed `42-leasing-parties.sql`, `Domain/LeasingPartyRules.cs`, `Data/LeasingPartyStore.cs`, `Services/LeasingPartyService.cs`, `Endpoints/LeasingPartyEndpoints.cs` and four more applicant routes; client `LeasingHandover.tsx`, `LeasingParty.tsx`, `LeasingInvite.tsx` (`/leasing/invite/:token`).
- Added: a `GUARANTOR` leasing relationship (catalogue version 3), since a guarantor is not one of the seven personas and "co-applicant" would have been the wrong name for one. It has no demonstration account: it is made by accepting an invitation.
- The application cannot be sent while a co-applicant is invited or unfinished, or before the application fee is paid. A guarantor does not hold up sending, only the signed lease.
- "Lease signed" is now reportable from the application timeline once everyone has finished and signed and the deposit is paid; it issues the Campus Living code (the LSG5 rule). The Apply page's older simulated report can still report a signed lease directly, as before.
- Narrower than planned: one code for the applicant only (a co-applicant gets a resident account from the property's own records), and no guarantor agreement text is shown before signing.
- Fixed while building: LSG10's `DocumentRow` and `EventRow` had the names of existing types, which would have stopped the build. They are `LeasingDocumentRow` and `LeasingEventRow`.
- Fixture notes: `docs/kpi-fixtures.md` section 69.

### What shipped in LSG12, and changes from the plan

- Tables `app.LeasingShare|LeasingShareProperty|LeasingShareAccess|LeasingCallback|LeasingSupporterPreference|LeasingMoveInGuide`, seed `43-leasing-support.sql`, `Domain/LeasingSupportRules.cs`, `Data/LeasingSupportStore.cs`, `Services/LeasingSupportService.cs`, routes `/leasing/me/shares*` (prospect) and `/leasing/support*` (`SUPPORTER` only); client `LeasingShare.tsx` (a new "Share with family" page under Apply) and `LeasingSupport.tsx` (all twelve LE03 pages).
- A share names the supporter's account email address rather than making a link: supporters have no sign-up, so only an existing supporter account at that address ever sees it, and creating a share reveals nothing about whether one exists.
- The estimate is worked out on the server from the published rent, one-time fees and chosen monthly extras; the deposit is shown apart.
- Narrower than planned: the FAQ and guarantor preview are fixed words in the client; notices are worked out on read and never sent; "Public news" can be chosen but nothing produces it yet; the party and arrival details are recorded for the tour staff, who get a screen in LSG14; callbacks reach staff in LSG13.
- Campus Family: the student confirms the relationship, and after a signed lease the status reads ready with a simulated reference. No Family invitation or account is created, because a Family relationship needs a resident record.
- Fixture notes: `docs/kpi-fixtures.md` section 70.

### LSG13 design (written before building)

- **A lead is one person at one property**: (property, email) across the public lead, tour bookings, questions and application hand-offs. Nothing is copied or merged. Its public id is that of its earliest record. Supporter callbacks are not leads; they sit in the hand-off queue.
- **Overlay tables** (`app.LeasingLeadWork|LeasingLeadHistory|LeasingInteraction|LeasingMatchReview|LeasingEscalationNote`): owner, one next step with a version, contacts recorded (never sent; a request id makes a retry safe), decisions on possible matches (same name or phone, different email) and replies to handed-off questions.
- **Rules** are pure in `Domain/LeasingDeskRules.cs`: cases, queue rank with its reason, allowed channels from the person's follow-up choice (none means no outbound contact), matches and own quality measures (no ranking of people).
- **Permission** `LEASINGTEAM.LEADS` (consultant only), scoped by `app.fnAllowedProperty`. Routes under `/leasing/team/*`. Seed `44-leasing-desk.sql` adds it, one colleague with no password (so ownership can conflict) and a little history.
- **Parts:** (a) schema, seed, rules and tests; (b) store, service, endpoints, OpenAPI, reference; (c) client, gates, About words, fixtures section 71.

### What shipped in LSG13, and changes from the plan

- As designed: tables `app.LeasingLeadWork|LeasingLeadHistory|LeasingInteraction|LeasingMatchReview|LeasingEscalationNote`, seed `44-leasing-desk.sql`, `Domain/LeasingDeskRules.cs`, `Data/LeasingDeskStore.cs`, `Services/LeasingDeskService.cs`, 16 routes under `/leasing/team` (`LEASINGTEAM.LEADS`), client `LeasingDesk.tsx` on all twelve LE04 pages.
- Narrower than planned: business-hour calendars wait for LSG15, so response time counts clock hours. A match decision is recorded and shown; the two leads are not linked or merged. Saved places are not shown to the consultant, being the prospect's private workspace. Application questions raise no escalation; they appear on the lead's timeline and are answered by a recorded contact.
- Tours reuse the public booking rules (moves left, day not yet come). Recording attended or no-show stays with LSG14.
- Fixture notes: `docs/kpi-fixtures.md` section 71.

### LSG14 design (written before building)

- **A tour is the LSG4 booking.** Nothing is copied. Overlay tables hold arrival and outcome, a simulated self-guided credential and its provider events, a readiness check per property and day, exceptions, recorded messages and the day's closeout. Attended or not attended is written to the booking itself, so the consultant and the funnel measures see it.
- **One read** (`GET /leasing/team/tour-day?date=`) feeds all twelve pages; every write answers with the refreshed day.
- **Route and talking points** are seeded, versioned and property-owned; no screen edits them. A live fact (price, availability) is marked "check before saying".
- **Credential:** the server issues it only when every eligibility check passes; only four digits are ever stored or shown; it opens nothing. No entry event means unknown.
- **Permission** `LEASINGTEAM.TOURS` (tour coordinator only), scoped by `app.fnAllowedProperty`. LE01-09 is the prospect's own read-only page (`GET /leasing/me/self-guided`). Seed `45-leasing-tour-day.sql`.

### What shipped in LSG14, and changes from the plan

- Tables `app.LeasingTourSite|Stop|Unit|Visit|Credential|AccessEvent|Readiness|Exception|Message|Closeout`, seed `45-leasing-tour-day.sql`, `Domain/LeasingTourDayRules.cs`, `Data/LeasingTourDayStore.cs`, `Services/LeasingTourDayService.cs`, 13 routes (`Endpoints/LeasingTourDayEndpoints.cs`), client `LeasingTourDay.tsx` on all twelve LE05 pages and the visitor's Self-guided tour page (LE01-09).
- Narrower than planned: route and talking points cover E-001 and E-002 and are not editable; there is one host per tour and hosts are the names on the tour windows; a visitor cannot choose self-guided themselves, the coordinator issues the credential; no entry events arrive beyond the seeded ones and issue and cancel; reminders are recorded by hand, not scheduled; an unrecorded tour older than 7 days leaves the roster, while its open exceptions stay.
- Fixture notes: `docs/kpi-fixtures.md` section 72.

### LSG15 design (written before building)

- **Three reads, one permission.** `LEASINGTEAM.MANAGE` (leasing manager only), scoped by `app.fnAllowedProperty`: `GET /leasing/team/manage/performance` (LE06-01 to 03 and 06 to 09), `/manage/operations` (04, 05) and `/manage/recovery` (10 to 12). Every write answers with the refreshed recovery read.
- **Measures are reused, never recomputed in the client:** the LSG6 funnel, the LEA leasing, funnel and cancellation services, marketing channels, rent realization, stage conversion and the peer cohort rule, all under the manager's own property scope. Two funnels are shown apart: Campus Leasing's own records and the warehouse's leasing figures.
- **New rules** are pure in `Domain/LeasingManagerRules.cs`: the business-hours calendar (Monday to Friday 09:00 to 18:00, Saturday 10:00 to 14:00, property time; 8 business hours; untuned), tour capacity and a what-if of extra places (nothing is scheduled), the fallout spike flag, offer-policy flags, recovery measures and verdict, and the weekly brief.
- **Change from section 4:** a recovery plan is Campus Leasing's own record (baseline read by the server, target, owner, milestones, tactics, check-ins), not an Insights action, because these accounts do not reach Insights. The verdict is about the measure, kept apart from the plan's status.
- **Findings:** Mycroft's leasing findings are read by property scope (not through the Insights audience); the manager's acknowledge, assign or defer is an overlay and never changes the finding.
- **Brief:** fixed rules, no model. A draft is a frozen snapshot visible to its author; approving it records that it may be shared. Nothing is sent.
- **Tables:** `app.LeasingOfferPolicy|LeasingFindingReview|LeasingRecoveryPlan|LeasingRecoveryMilestone|LeasingRecoveryCheck|LeasingBrief`, seed `46-leasing-manager.sql`.
- **Parts:** (a) schema, seed, rules and tests; (b) store, service, endpoints, OpenAPI, reference; (c) client, gates, About words, fixtures section 73.

### What shipped in LSG15, and changes from the plan

- As designed: six tables, seed `46-leasing-manager.sql`, `Domain/LeasingManagerRules.cs`, `Data/LeasingManagerStore.cs`, `Services/LeasingManagerService.cs`, 9 routes under `/leasing/team/manage` (`LEASINGTEAM.MANAGE`), client `LeasingManager.tsx` on all twelve LE06 pages.
- The nine measure pages come from one read as tables already worded by the server; the three reads of the design became two.
- Narrower than planned: coverage is by property, not bed type or move-in date (prospects record neither); no approval stage, drop-out reason or re-leasing trace; holidays are not excluded from business hours; attribution is first source only; the approved policy and hosts have no editing screen; a brief is visible to its author only.
- The manager's tables are plain read-only tables (an entry in `src/gates/tables.test.ts`), with no saved views or export.
- Fixture notes: `docs/kpi-fixtures.md` section 73.

### LSG16 design (written before building)

- **One permission, one read.** `LEASINGTEAM.MARKETING` (marketing role only), scoped by `app.fnAllowedProperty`: `GET /leasing/team/marketing` feeds all twelve pages; every write answers with the refreshed read. No lead name, email or number is ever returned: audiences and quality are counts.
- **Second person.** A second marketing account, `demo.leasing.reviewer` (same role, East region, seed 47), approves. Nobody publishes or approves their own content, landing page or pack.
- **Content** (LE07-01): versions of a listing's headline, summary and walking note (draft, in review, published, superseded, retired). Publishing writes `app.LeasingListing`, so the public pages change; earlier versions are kept. Words only: no photographs.
- **Sources** (LE07-02, 08): a campaign registry. A public lead may carry a campaign code (`?c=`); an unknown code is kept in a queue and mapped by hand. Referral and university campaigns give a link and code; no QR image.
- **Landing pages** (LE07-03, 06): fixed blocks over published listing content, at `/leasing/landing/{code}` (`GET /leasing/public/landing/{code}`). An experiment is a second hero title served at random, counting views and leads with the sample size; no prices or promises in either.
- **Rules** are pure in `Domain/LeasingMarketingRules.cs`: content and word checks, listing quality, spend pacing, lead quality, calendar warnings and message eligibility (marketing consent, at most 2 promotional messages in 30 days; untuned).
- **Simulated:** monthly spend, review and survey themes, and sends. Nothing is sent.
- **Pack** (LE07-12): a frozen period snapshot, submitted and approved by the second person. No export.
- **Tables:** `app.LeasingContentVersion|LeasingCampaign|LeasingCampaignSpend|LeasingCampaignAlias|LeasingLeadAttribution|LeasingLandingPage|LeasingExperiment|LeasingFeedback|LeasingPromoSend|LeasingMarketingPack`, seed `47-leasing-marketing.sql`.
- **Parts:** (a) schema, seed, rules and tests; (b) store, service, endpoints, lead capture, OpenAPI, reference; (c) client, gates, About words, fixtures section 74.

### What shipped in LSG16, and changes from the plan

- As designed: ten tables, seed `47-leasing-marketing.sql`, `Domain/LeasingMarketingRules.cs`, `Data/LeasingMarketingStore.cs`, `Services/LeasingMarketingService.cs`, 13 routes under `/leasing/team/marketing` (`LEASINGTEAM.MARKETING`), the anonymous `GET /leasing/public/landing/{code}`, client `LeasingMarketing.tsx` on all twelve LE07 pages and `LeasingLanding.tsx` at `/leasing/landing/:code`. Public interest forms keep a campaign code.
- Added: the account `demo.leasing.reviewer`, the second person.
- Narrower than planned: the channel figures of the warehouse stay on the leasing manager's pages, and marketing sees its own simulated spend beside the forms it received; words only, no photographs, links or image checks in the listing monitor; no device preview for a landing page; no QR image; one extra title per trial; marketing consent is the prospect's own setting, with no import from a provider and so nothing to reconcile; no export of the pack. Retiring words or a page needs no second person.

### Fixed during LSG16

- Seed 46 granted `LEASINGTEAM.MANAGE` to a role code that does not exist (`LSG_LEASING_MANAGER`; it is `LSG_MANAGER`), so the leasing manager's pages would have been refused. The tests' fake role had the same wrong name. Seed 46 can be run again on a loaded database to add the grant.

## 6. Risks

- **Personal data handling is the main one**, even on synthetic records: applicant, supporter and staff views of the same person must stay separate. Every new route gets a test that each other relationship is refused.
- **Size.** 84 features over nine phases. If a phase runs large it is split (LSG13a, LSG13b) and recorded here.
- **A second leasing manager.** `demo.leasing` (Campus Insights) and `demo.leasing.manager` (Campus Leasing) are different people in different domains; one sign-in across apps remains the proposed item it already is.
- **Simulated systems can look real.** Each simulated step says on the page that nothing was sent, charged, signed or unlocked.

## 7. Open decisions

Each has a default the work proceeds on unless you say otherwise.

| Id | Question | Default |
| --- | --- | --- |
| D1 | Should leasing staff sign in to Campus Leasing with their own accounts, or work in Campus Insights? | Their own accounts in Campus Leasing (`LEASING_STAFF`), as your request asks for real sign-ins per persona |
| D2 | Real document upload, with scanning and private storage? | No: a sample picker and reference code, as in Campus Living |
| D3 | Winston, the Leasing Concierge and Mycroft in Campus Leasing? | No conversational assistant. LSG15 lists existing Mycroft findings and builds the brief from fixed rules |
| D4 | Consultant and tour coordinator: one persona or two? | Two accounts, as the catalogue has two (LE04, LE05) |
