# Campus Living: the resident side of Campus Insights

Plan for a second product mode, **Campus Living**, served from the same app and API as Campus Insights, for the person who lives in the building. A resident gets their own sign-in, their own frame and a navigation that follows where they are in their lease. It is a standalone demonstration over entirely fictional synthetic data, like everything else in the repo.

Sources: `docs/campus-living-100-features-blueprint.md`, `docs/campus-living-student-experience-strategy.md`, `docs/CampusLiving_Customer_Phases.md` and the request that started this plan. Format follows the other plans (`docs/tool-drawer-plan.md`).

## Status

| Phase | Scope | Status |
| --- | --- | --- |
| CL0 | This plan, decisions to confirm, art and asset list | Written, awaiting review |
| CL1 | Product mode, launcher page, brand plumbing, Hudson artwork (front end only) | Built, awaiting your check in a browser |
| CL2 | Resident identity, journey stage engine, six demo accounts (schema, seed, API) | Built, awaiting your database step and `dotnet` run |
| CL3 | Living shell, Living sign-in, Home and Me, one preview page per stage tab | Built, front end only, awaiting your check in a browser (needs the CL2 database step and `dotnet` run to sign in) |
| CL4 | Touchpoint framework: notices, status updates, requests, acknowledgements; Updates inbox | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build) |
| CL5 | First-sign-in introductions for the six phases and the phase-change moment | Built, front end only, awaiting your check in a browser (verified with test, lint, tsc, build) |
| CL6 | About Living (Learn More) | Built, front end only, awaiting your check in a browser (verified with test, lint, tsc, build) |
| CL7 | The Insights side of the loop: resident communications, exceptions, actions | Built; `dotnet` build and test and the SQL run passed |
| CL8 | Pre-arrival and move-in: readiness checklist, documents and insurance hand-offs, arrival slot, fast-pass, parking window, countdown, photo inspection, first 48 hours, keys and contacts | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build) |
| CL9 | Daily routine: balance and ledger, report, track and rate a repair, parcels, guest passes, amenity booking | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks); the QR generator is not built (see section 10) |
| CL10a | Community, first part: the household model with consent, roommate introductions, the household agreement and the chore rota | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CL10b | Community, rest: events and RSVP, announcements, the resident board and lost and found, clubs, the shared packing list, bill split | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CL11 | Renewal: the offer with countdown and early rate, stay, transfer, upgrade or leave, the household's progress, the exit reason, intentions in Insights | Built, awaiting your database step and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CL12 | Move-out | Built; database scripts run and `dotnet` build passed |
| CL13 | Parity close-out, accessibility, PWA, coverage and readiness documents | Built; database scripts run and `dotnet` build passed |

Out of scope here, by request: Mycroft, Winston and the Hudson concierge (a conversational Hudson). The plan leaves a named slot for each so the follow-up request has somewhere to land (section 4.12). Hudson's **artwork** is in scope.

Naming: the customer document calls the six stages "phases". This plan calls them **lease phases** (or "stage" in code: `PRE_ARRIVAL`, `MOVE_IN`, `DAILY`, `COMMUNITY`, `RENEWAL`, `MOVE_OUT`) and keeps "Phase CLn" for build phases, so the two never collide in commits.

## 1. Summary

1. **One app, two products, separated by URL.** Signed out, `/` shows a launcher with two cards. Everything Living lives under `/living/*` (sign-in, About, the app). Insights routes do not move. The URL carries the product, so QR codes, deep links, a separate install manifest and route guard tests all work without conditionals sprinkled through the Insights shell.
2. **Residents are a fifth access domain.** `RESIDENT` joins EMPLOYEE, INVESTOR, UNIVERSITY_PARTNER and PLATFORM_ADMIN (the mechanism from Phase 16 D). A resident token holds one permission family, `LIVING.*`, and can reach nothing else. A resident sees only their own record, resolved on the server from the token; no resident identifier is ever sent by the client.
3. **The lease phase decides the navigation.** A pure rule set turns the lease timeline and milestones into the current lease phase. The server returns the tabs for that phase (Home, up to three phase tabs, Me). When the resident moves on, the old phase's tabs go away and the new phase gets a one-time introduction.
4. **The interaction with Insights runs through one framework: touchpoints.** Every message to a resident is a typed record with a lifecycle: a **notice** (tells), a **status update** (follows a thing they care about), a **request** (asks them to do something by a date) or an **acknowledgement** (asks them to read and confirm, with a way to dispute). It records who sent it, what text version, when it was delivered, seen and answered, and what happens when they do not answer (reminders, then a staff task). This is the part of the proposal that makes Campus Living more than a second skin, so it is built early (CL4) and the staff side follows (CL7).
5. **Get it testable fast.** By the end of CL3 the user can launch either product, sign in as any of six residents, see six different navigations, and open Home, Me and a preview of every stage tab. Real features arrive afterwards, one lease phase at a time.

## 2. Thoughts on the two documents

What to keep: the journey framing (it is the right organising idea), the PMS boundary (Living never reimplements rent, ledgers or lease signing), the post-ticket pulse, the closed loop (resident signal to staff task and back), notification discipline (at most one promotional message a week, never mute the urgent), human escalation for anything emotional or safety-related, and capability detection (hide a feature a property cannot support).

What to change or watch:

1. **Real-company claims stay out of the product.** The blueprint quotes a named operator's review score, bed count, university count and P3 value. The product and its About pages must not repeat any of it (CLAUDE.md: nothing presented as a fact about a real company's own operations). Living uses the synthetic portfolio (16 properties, 11,000 beds, 9 campuses, 4 regions). The two documents stay as source material only.
2. **Review gating is a legal and policy risk.** Feature 66 and the strategy table "lock the public review prompt" for three stars and under and prompt only four and five stars. Prompting only happy residents is review gating; major review platforms prohibit selective solicitation and US regulators have gone after review suppression. Recommendation: the private service-recovery path is additive (every low rating opens a manager task) but the public-review invitation is offered the same way to everyone, or not at all. Needs the user's call and ideally legal review (decision D6).
3. **"Acknowledge" must mean something.** The blueprint uses acknowledgement loosely (freeze alerts, deposit itemisation, inspection reports). Section 4.6 defines it: versioned text, no default acceptance, always a dispute path, never a pre-ticked box, and a distinction between *seen*, *acknowledged* and *agreed* so an inspection report or a deposit deduction is never "accepted" by a read receipt.
4. **Anonymous features need a real anonymity rule.** Anonymous noise pings and "ask for backup" mediation (37, 38) promise that staff cannot see who raised them. Either the author is truly not stored (cannot be used for abuse control) or it is stored and the promise is wrong. Recommendation: store a salted, one-way token per author for rate limiting only; staff views never show it (D7). Deferred to CL10.
5. **Safety and wellbeing features carry duty-of-care.** Safe-walk timer, escort request, emergency mirror and the crisis resource hub (53, 60, 61, 63) imply a response nobody in a demo provides. Plan: crisis and wellbeing content is a static page of public resources with plain wording (no monitoring claim), the escort and safe-walk features are deferred past CL13, and nothing in the app says a person is watching.
6. **Passwordless sign-in is a production design.** Magic links and campus SSO (blueprint section 5) need real SMS, email and an identity provider. The demo keeps the in-API sign-in and shared demo password (ADR 003). A clearly labelled simulated magic-link screen can come later; nothing real is sent.
7. **No real delivery channels.** Push, SMS and email are modelled (channel preferences, a delivery log of what would be sent) but nothing leaves the system. The demo never connects to a company system (CLAUDE.md).
8. **100 features is a catalogue, not a first release.** The blueprint's six waves are ordered by what helps the operator's reputation first. The customer-phases document is ordered by what the resident needs when. This plan follows the resident's order (section 6) and records every one of the 100 as built-in-demo, partly built or a recorded decision in `docs/living-requirements-coverage.md` (CL13), as Phase 16 did for Insights.
9. **Hardware features are decisions, not builds.** Smart locks, thermostats, leak sensors, EV chargers, gym crowd meters, shuttle GPS and laundry status (3, 15, 21 to 27, 30, 45, 59) need devices. The demo can show a simulated, clearly labelled device state for a few, driven from seeded data. The rest are recorded decisions.
10. **Photos are the one new class of data.** Move-in inspection photos and deposit photo proof need file storage, size limits, content checks and EXIF removal, and carry legal weight for deposits. See D4.
11. **The boundary table needs one addition.** Alongside Core PMS and Living, add "Insights": staff see signals, never the resident's content beyond what the touchpoint and request records hold.

## 3. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Boot | Static Campus Insights splash in index.html, then the React `Splash` while the session restores | `index.html`, `src/shared/ui/Splash.tsx`, `src/app/App.tsx:30-35` |
| Routing, signed out | Any address except `about/*` renders the sign-in page | `src/app/App.tsx:99-103` |
| Routing, signed in | `about/*` beside the `Shell` route tree; `HomeAfterSignIn` sends a fresh sign-in to `/` | `src/app/App.tsx:38-46`, `src/app/HomeAfterSignIn.tsx` |
| Sign-in | One page, one list of sixteen demo accounts, logo and Learn More link to `/about` | `src/shared/ui/SignInScreen.tsx:81,104`, `src/shared/auth/demoAccounts.ts` |
| Brand | The name and logo are constants and one component; the top bar and rail link the logo to `/about` | `src/shared/ui/Logo.tsx`, `src/app/routes/tabs.ts:59`, `src/app/shell/Shell.tsx:145,166` |
| Frame | `Shell`: top bar, context bar, bottom tabs under 1024px, left rail above, tool drawer, Winston sheet, focus and scroll handling on each route change | `src/app/shell/Shell.tsx` |
| Navigation | Server returns tabs per persona from `WorkspaceCatalog`; the client maps a key to colour area and icon | `server/.../Domain/WorkspaceCatalog.cs:23`, `src/app/routes/tabs.ts` |
| First sign-in | `IntroGate` redirects to `/welcome` until the role is recorded as seen in device storage; one entry per role in data | `src/app/IntroGate.tsx`, `src/features/persona/domain/personaIntros.ts`, `src/shared/welcome/personaIntro.ts` |
| Tips | `TipCard` shows a page's six tips one at a time, keyed by route pattern; the picture is the owl | `src/shared/ui/TipCard.tsx:23`, `src/shared/tips/tipCatalogue.ts`, `tipRules.ts:55` |
| Mascot | 18 owl poses, one component, a test keeps the list in step with the folder | `src/shared/ui/Mascot.tsx`, `mascotUrls.ts`, `mascotPoses.ts` |
| Hudson art | Eleven WebP files already in the repo (320 px, transparent): campus-living (the round logo), celebrating, checklist, delivery, hudson, idea, maintenance, notification, thinking, thumbs-up, waving. Nothing uses them yet | `src/assets/hudson/` |
| Logos | Insights mark at 512 px and a 192 px small version; product logos (Mycroft, Winston, Insight Charts, Insights Engine) at 512 px | `src/assets/campus-insights*.webp`, `src/assets/logos/` |
| About site | `/about/*`, its own layout, pages as data, wording gate | `src/features/about/`, `src/gates/about.test.ts` |
| Home and Me | Home draws the persona cockpit with sections, board, quick tasks and briefing; Me lists profile, settings and about twenty links | `src/features/home/`, `src/features/me/ui/MeScreen.tsx` |
| Access domains | Four domains enforced by a trigger and a permission table | `server/.../Domain/AccessRules.cs:13`, `db/01-schema.sql:554,571,624,626` |
| Resident data | Resident accounts are codes and units, never names; charges and overlays live in `app` | `db/01-schema.sql:1954,1962`, `db/seed/03-pricing-collections.sql` |
| Device storage | One wrapper for browser storage; Reset Demonstration clears all of it | `src/shared/data/deviceStorage.ts:15` |

Two consequences. First, the Insights shell is deeply Insights (workspace, context bar, tools, Winston), so Living gets its own shell and provider rather than conditionals inside `Shell`. Second, the pieces worth sharing already exist as generic components: `PageHeader`, `Card`, `Button`, `Dialog`, `Banner`, `TipCard`, `SectionedPage`, `HelpSheet`, the settings screen, the theme tokens and the focus and scroll behaviour.

## 4. Design

### 4.1 Product and routes

| Address | Signed out | Signed in as a resident | Signed in as staff |
| --- | --- | --- | --- |
| `/` | Launcher | Redirect to `/living` | Insights Home (unchanged) |
| `/sign-in` | Insights sign-in (moved from "everywhere") | Redirect to `/living` | Redirect to `/` |
| `/about/*` | Insights About (unchanged) | Same | Same |
| `/living/sign-in` | Living sign-in | Redirect to `/living` | Redirect to `/` |
| `/living/about/*` | Living About | Same | Same |
| `/living`, `/living/...` | Redirect to `/living/sign-in` | Living app | Redirect to `/` |

- Signed-out unknown addresses go to the launcher (today they show sign-in). A stale deep link such as `/search` still ends at the right place after sign-in because `HomeAfterSignIn` already sends a fresh sign-in Home.
- A session restore skips the launcher: the person lands in their own product.
- The launcher is shown every time a signed-out person arrives, as asked. An optional "Remember my choice on this device" toggle is proposed, off by default (D2).
- Sign-out returns to the launcher. The access token and the product are independent: choosing a product never signs anyone in.
- A resident who opens an Insights address, or staff who open `/living`, is redirected (client convenience only). The server is the control: each side's endpoints reject the other's tokens (4.4).
- Living screens are lazy chunks created once at module level, as `screens.ts` does today, so Insights users never download Living code and the reverse. Living CSS (`styles/living.css`) is imported only by Living chunks.

### 4.2 The launcher

A new page, `features/launcher/`, between the splash and sign-in. Two cards side by side from 720 px, stacked on phones. Each card is **one link** (the whole card is the hit target, per "click anywhere"), named by its heading so a screen reader hears one clear destination. Hover and keyboard focus lift the card and deepen its shadow; the lift is off under reduced motion; the focus ring is the app's standard. Both cards pass contrast in all three themes.

Card content, as specified:

**Campus Insights**: the Insights logo prominently centred at the top, then
- CAMPUS INSIGHTS / THE INSIGHTS ENGINE / See More. Understand More. Do More.
- MYCROFT: Intelligence & Detection
- INSIGHT CHARTS: Analytics & Decisions
- WINSTON: Guidance & Assistance
- Detect what matters. Decide what’s next. Deliver results.

**Campus Living**: the Campus Living logo prominently centred at the top, then
- CAMPUS LIVING / YOUR PLACE, SIMPLIFIED / Tap. Solve. Relax.
- Settle in with ease. Sort what’s due. Stay connected.

The three product marks on the Insights card (`mycroft-logo`, `insight-charts-logo`, `winston-logo`) are already in `src/assets/logos/`; the plan uses them small beside each line. The Living logo exists at 320 px and needs a 512 px master (section 9). The page has one h1 (visually hidden: "Choose Campus Insights or Campus Living"), a one-line prompt ("Choose where you are headed."), and a footer line that says every person and figure is fictional. The Insights card goes to `/sign-in`, the Living card to `/living/sign-in`.

### 4.3 Brand plumbing and re-skin

A framework-free module `shared/product/product.ts` holds the one brand table (`insights`, `living`): name, short name, logo and small-logo URLs, tagline, slogan, About path, theme colour, manifest, companion. Components read it through `useProduct()`, derived from the URL (`/living` prefix) so it can never disagree with the page. `Logo`, `Splash`, `pageTitle`, the sign-in header and the About layout take the product; nothing else in the codebase hard-codes "Campus Insights" for a Living screen. A wording gate (4.15) enforces it.

"Re-skin all logos and references" means, for Living:
- Logo and name in the splash, sign-in, top bar, left rail, browser tab title, About and the introduction pages.
- The top-left mark links to `/living/about` (the Insights mark keeps linking to `/about`).
- `<html data-product="living">` plus `<meta name="theme-color">` and the manifest link are set at runtime. Colour: navy and warm gold from the logo and Hudson's bandana, in `themes.css` as token overrides for light, dark and high contrast, registered in `shared/design/palettes.ts` so `npm run contrast` checks every pair. Tab colour areas reuse the existing five (no new area CSS).
- Boot splash: `index.html` is static and the production CSP forbids inline scripts, so it cannot know the product. Recommendation: make the static boot splash brand-neutral (ring and bar, no name), and let the React splash carry the brand (D3).
- Install: a second manifest `public/living.webmanifest` (`id` and `scope` `/living/`, `start_url` `/living`, Living icons) linked by a runtime head hook only on Living screens, so "Add to Home Screen" from Living installs Campus Living. One service worker still serves both; the cache rules do not change (app shell only, no API response; `gates/pwa.test.ts` stays authoritative and gains the new manifest).

### 4.4 Identity, access and scope

- **Domain.** Add `RESIDENT` to `AccessRules.Domains` and to the three CHECK constraints (`AppUser`, `AppRole`, `AccessDomainPermission`); the existing trigger then forbids mixing. This is a schema change handled the way ADR 010 describes (re-runnable script; the user resets test databases).
- **Permissions.** `LIVING.USE` for every resident. Later: `LIVING.GUARDIAN` (guarantor view). Staff side: `RESIDENTCOMMS.READ` and `RESIDENTCOMMS.SEND` (CL7), held by employee roles only. `AccessDomainPermission` lists `LIVING.*` only for RESIDENT, and no `LIVING.*` for any other domain, so even a misconfigured role cannot cross over.
- **One role.** A single system role `RESIDENT`. The six demo accounts differ by their lease timeline, not by role, which is what lets one person move through phases.
- **Self scope.** `app.ResidentProfile` links one `AppUser` to one `dw.DimResidentAccount` (which already carries property, unit and lease). A function `app.fnResidentSelf(@userKey)` is the only way living stores read resident data, the way `app.fnAllowedProperty` scopes staff. No living route has a resident or account id; "me" is implied. Anything else the client names (a request, a touchpoint, a booking) is a public GUID, resolved to a BIGINT inside the store after the self check. This follows ADR 002 and the identifier gates.
- **Names.** Insights shows resident accounts as codes and units. Living needs a first name for greetings and roommates. Only fictional given names are seeded, on the demo `AppUser` rows; no surnames, phone numbers, email addresses or photographs of real people anywhere.
- **Boundary guard.** A server test enumerates every mapped endpoint and fails unless it either requires a `LIVING.*` permission (and nothing else), or is a shared identity endpoint (sign-in, refresh, sign-out, `/health`), or requires a permission no resident holds. A second test signs in as each demo resident and as each Insights demo persona and checks the other product's endpoints answer 403.
- **Sign-in.** Same endpoints and PBKDF2 hash (ADR 003). The response's user carries the access domain so the client can tell a resident signing in on the Insights page (or the reverse) "This account is for Campus Living. Use the Campus Living sign-in." and offer the link, without leaking anything.

### 4.5 Lease phases, stages and navigation

**Inputs** (all on the server, `Domain/LivingStageRules.cs`, pure and unit tested): the lease start and end, the move-in date, milestones (`SIGNED`, `READINESS_COMPLETE`, `KEYS_ISSUED`, `INSPECTION_SUBMITTED`, `RENEWAL_OFFERED`, `RENEWAL_DECIDED`, `MOVE_OUT_NOTICE`, `KEYS_RETURNED`, `DEPOSIT_SETTLED`) and today (`clock.Today`).

**Resolution** (priority order; every window is a named starting value in `LivingStageParameters`, untuned, listed in the docs):

| Order | Stage | Active when |
| --- | --- | --- |
| 1 | MOVE_OUT | From 30 days before lease end, or from a move-out notice, until the deposit is settled |
| 2 | RENEWAL | A renewal offer is open and undecided (the window opens from the offer date) |
| 3 | PRE_ARRIVAL | Before the move-in date |
| 4 | MOVE_IN | From move-in day for 7 days (stretched to 14 until the inspection is submitted) |
| 5 | DAILY | After move-in week, for the first 30 days |
| 6 | COMMUNITY | After that, until a higher stage applies |

Honest note on the customer document: it says the phases overlap (community is "ongoing", daily is "months 1 to 9", renewal is "months 3 to 6"). Real residents live in several at once. The plan resolves that with **one current stage that sets the navigation** and a deliberate safety valve so nothing the resident needs is ever unreachable: Home always carries quick actions for the essentials (pay, report a problem, packages, who to contact), and **Me, then All sections** lists every page the resident may use, past stages included. The navigation is focused, the app is not a maze (D1).

**Navigation per stage** (a catalogue, `Domain/LivingStageCatalog.cs`, pure and versioned like `WorkspaceCatalog`; at most Home, three tabs and Me so the phone bar never exceeds five). Pages marked * are the CL3 preview pages; the rest arrive in the feature phases.

| Stage | Tabs after Home | Pages under each tab | Colour |
| --- | --- | --- | --- |
| Pre-Arrival | **Get Ready**, **Roommates**, **Arrival** | Readiness checklist*, documents and signatures, insurance and guarantor status · Roommate introductions, shared packing list · Move-in slot, fast-pass, parking, countdown | gold, pink, teal |
| Move-In | **Inspect**, **Settle In**, **Access** | Photo inspection* · First 48 hours guide (Wi-Fi, trash, mail, amenities), "Settled in?" pulse · Keys and door access, building contacts | teal, gold, plum |
| Daily Routine | **Pay**, **Fix**, **Building** | Balance, ledger and pay hand-off* · Report a problem, track a request, rate it · Packages, guest passes, amenity booking | gold, teal, pink |
| Community | **Events**, **Roommates**, **Neighbours** | Events and RSVP* · Roommate agreement, chores, bill split · Announcements, board, clubs | pink, plum, teal |
| Renewal | **Offer**, **Group**, **Compare** | Your offer, countdown, accept or decline* · Roommate group sync · Stay, transfer or upgrade | gold, pink, teal |
| Move-Out | **Checklist**, **Deposit**, **Wrap Up** | Self-audit and key return* · Deposit tracker and forwarding address · Donation drop-off, final bills, farewell | plum, gold, teal |

On a phone a tab opens its landing page, and its sub-pages are a row of chips under the header (the "sub-navigation" pattern the project already uses). From 1024 px the left rail shows the active tab's sub-pages indented beneath it. Tab and route keys are a contract between the server catalogue and the client's icon map, as `tabs.ts` does now; `src/gates/living.test.ts` checks every catalogue route is registered and has a tip entry.

**Phase change.** When a stage changes, the next `GET /living/me` returns the new tabs and a `phaseChanged` flag; the next load shows the new phase's introduction once (CL5), with Hudson celebrating. Stages never go backwards except RENEWAL returning to COMMUNITY or DAILY when the offer is decided or lapses, and a renewed resident whose new term begins (an edge, D8).

**Demo residents and time.** The six demo accounts must stay in their phase however long the demo database sits. Their lease and milestone dates are stored as **day offsets from today** (`app.ResidentProfile.IsDemo`, a `TimelineOffsetDays` set), resolved by one pure function, so the stage rules are the same code real data would use and a demo never drifts out of its phase. Me, then Demonstration, offers **Move to the next phase** (audited, enabled by `Living:DemoControls`, off in any non-demo configuration), which shifts the offsets so the next stage's rules fire. The existing time machine (`DemoDate`) continues to govern `clock.Today` for business dates, as the rules require.

### 4.6 Touchpoints: how Campus Insights talks to a resident

One model for everything the product says to a resident or asks of them.

| Kind | Purpose | Resident can | Completion |
| --- | --- | --- | --- |
| NOTICE | Tell (event, outage, policy, announcement) | Read, dismiss, mute that category if allowed | Seen |
| STATUS_UPDATE | Follow a record they care about (a request moving through stages, a package, a deposit step) | Read, open the subject | Seen; closes with the subject |
| REQUEST | Ask them to do something by a date (upload insurance, pick a move-in slot, confirm a forwarding address) | Do it, ask for more time, say they cannot | Resident action, or staff verification where evidence is needed |
| ACKNOWLEDGEMENT | Ask them to read and confirm specific text (inspection report, a charge, move-out terms) | Acknowledge, or dispute with a reason | Acknowledged, disputed or expired |
| PULSE | One-tap rating after an interaction | Rate, skip | Answered or skipped |

**Lifecycle** (`Domain/TouchpointLifecycle.cs`, pure): CREATED, DELIVERED, SEEN, then one of ACTIONED, ACKNOWLEDGED, DISPUTED, DECLINED, then CLOSED; or EXPIRED, WITHDRAWN. Every transition is an event row (`app.ResidentTouchpointEvent`) with a time, a channel and an actor kind (RESIDENT, STAFF, SYSTEM) and writes an `audit.AuditEvent`.

**Rules that make acknowledgement honest** (tested):
1. The text shown is versioned (`AckCatalog` entry plus a version code stored on the record), so what was confirmed can be shown later exactly.
2. No default acceptance, no pre-ticked box, no acknowledgement by merely opening.
3. Every acknowledgement has a Dispute path with a reason; a dispute opens a staff task and keeps the item open.
4. Seen, acknowledged and agreed are different states; only the last two are resident decisions, and only an acknowledgement with explicit confirmation counts.
5. Silence has a defined outcome per template (reminder, escalate, expire), never an implied yes.

**Catalogue and cadence** (`Domain/TouchpointCatalog.cs`, versioned data like `ToolCatalog`): each template names its kind, category, the lease phases it applies to, who may send it (system rule, or a staff permission), the fields it takes, the due-date rule, the reminder ladder (for example due minus 7, 3 and 1 days and the day) and the escalation (a staff task or an exception). Residents never see raw free text from staff in the first release: staff pick a template and fill fields. A free-text notice, if wanted, is a later, approved-broadcast feature.

**Notification discipline** (the strategy document's guardrails, enforced in `Domain/NotificationRules.cs`): categories URGENT, SERVICE, ACTION, COMMUNITY, PROMOTION. Urgent cannot be muted and ignores quiet hours; promotion is capped at one a week and off by default; community has a weekly cap; quiet hours default 22:00 to 07:00; a person sets channel preferences per category (in-app always on; push, SMS and email are simulated). A delivery log shows what *would* have been sent; nothing is sent anywhere.

**Closing the loop into Insights** (CL7): overdue requests, disputed acknowledgements, low pulses and unanswered urgent items become **exceptions** through the existing rules engine (`Domain/ExceptionRules.cs`; rules are data), which staff can turn into **actions** with owners (Phase 7a). A property manager sees resident-facing work in the Work tab; a "Resident communications" page shows counts by status, answer times and acknowledgement rates, by property and by lease phase, as ratios of sums. Staff send templated notices and requests to one resident, a unit, a building or a lease phase; a broadcast to more than a set number of residents needs a second person to approve (the project's usual separation of duties).

**What a resident's request is.** A resident-originated request (a repair, an amenity booking) is its own record in `app` (`app.ResidentServiceRequest` and its events), never a write to `dw.FactWorkOrder` (the API writes `app` only). Insights reads those records as a separate source of resident signals; facilities counts are unchanged until a deliberate, documented link exists (D9).

### 4.7 The six demo residents

All fictional, all in the same synthetic property to start (a catalogue property such as E-001 Harborstone), each seeded with a believable story and open touchpoints so every page has something to show. Same public demo password as the rest (`docs/demo-accounts.md`).

| User name | Resident | Lease phase | The story the data tells |
| --- | --- | --- | --- |
| `demo.living.prearrival` | Maya | Pre-Arrival | Move-in in 12 days; three of six readiness items done; insurance upload and guarantor approval are open requests; one roommate has not replied |
| `demo.living.movein` | Jordan | Move-In | Day 2; keys issued; inspection half done with two defects logged; Wi-Fi guide unread; "Settled in?" pulse due |
| `demo.living.daily` | Priya | Daily Routine | Rent due in 4 days; one repair in progress (parts ordered) with a permission-to-enter question; a package arrived |
| `demo.living.community` | Mateo | Community | Roommate agreement half done; two events to RSVP; a building notice to acknowledge (fire-alarm test) |
| `demo.living.renewal` | Chloe | Renewal | An early-bird offer closes in 9 days; two of three roommates have decided; one asked to compare a transfer |
| `demo.living.moveout` | Sam | Move-Out | 18 days to lease end; self-audit 60 percent; key return unscheduled; deposit tracker at "inspection booked"; a charge to acknowledge or dispute |

Maya and Sam also exercise the guarantor and forwarding-address requests; a guarantor companion account is a later extension (D10), not one of the six.

### 4.8 First-sign-in introductions

`shared/living/livingIntros.ts`, one entry per lease phase (the same shape as `PersonaIntro`: name, subtext, pose, intro, "what is happening in this phase", goals, needs, features each with where to find it). `LivingIntroGate` wraps Living Home, redirects to `/living/welcome` until the **phase** is recorded as seen on this device (key `campus-living:phase-intro-seen`), so a resident who moves on sees the next phase's introduction once. Only features that exist for that phase are listed (a gate checks each `where` against the route table), so early phases list less and grow with CL8 to CL12. Reset Demonstration clears the flags. Outline of each:

1. **Pre-Arrival, "Almost home".** Hudson waving. Mindset: excited and anxious about deadlines and paperwork. Shows: one readiness bar, what is still needed and by when, who you are living with, how to book your arrival. Features: readiness checklist, documents and signatures (hand-off), roommate introductions and packing list, arrival slot and fast-pass.
2. **Move-In, "Welcome in".** Hudson with the checklist. Mindset: tired, disorganised. Shows: do the inspection once and your photos protect your deposit; the first-48-hours guide; your keys and who to call. Features: photo inspection, quick-start guide, access status, the "Settled in?" pulse.
3. **Daily Routine, "Tap. Solve. Relax."** Hudson with the delivery. Mindset: busy, wants it invisible. Shows: balance and pay, a repair you can follow like a delivery, packages and guests. Features: ledger and pay hand-off, report and track a problem with your permission to enter, packages, guest passes, amenity booking.
4. **Community, "Find your people".** Hudson with the idea bulb. Mindset: wants to belong. Shows: events with one-tap RSVP, a roommate agreement that is not a lawsuit, building news. Features: events, roommate agreement and chores, announcements, board and clubs.
5. **Renewal, "Stay, switch or go".** Hudson thinking. Mindset: weighing price against the hassle of moving. Shows: your offer, the deadline, what your roommates chose. Features: offer and rate lock, group sync, transfer or upgrade request, one-tap decision.
6. **Move-Out, "Leave it right".** Hudson celebrating. Mindset: stressed, finals, afraid of charges. Shows: a self-audit that shows what costs what, key return, a deposit tracker with every deduction explained and a way to dispute. Features: checklist, deposit tracker, forwarding address, donation drop-off, farewell.

### 4.9 Home and Me: parity with Campus Insights

"As complete as Campus Insights" is read as: the same *capabilities of the page*, not the same content. Mapping:

| Insights capability | Living Home or Me | Notes |
| --- | --- | --- |
| Persona cockpit built from server widgets | Home built from a server `GET /living/home` payload: greeting with Hudson, the phase card (countdown or progress), **Needs you** (open requests and acknowledgements, soonest first), **Latest** (status updates), **Quick actions** (the essentials), the phase's highlights | Figures such as days to move-in and checklist progress are computed on the server, not the client |
| Sections with jump bar, collapse, order, reset | Reuse `SectionedPage` and `useSectionPrefs`; a Living plan per page; saved in `/me/preferences` | Check that endpoint's permission for residents in CL3 |
| Home board and widget arrangement | A small catalogue of Home cards the resident can reorder and hide | CL13 if CL3 stays lean |
| Quick tasks, pins | Quick actions with pins | Role defaults become phase defaults |
| Briefing and alerts bell | Updates inbox and a bell with the unread count; notification preferences | The touchpoint framework (CL4) |
| Tips card | Six or more tips per page, Hudson's thumbs-up, Got It! progress | Section 4.10 |
| Help sheet | Reuse with Living help text per page | |
| Search and command bar | Search over the resident's own pages, requests, touchpoints and help topics; Ctrl+K | Own-record scope only (CL13) |
| First-sign-in introduction | Section 4.8 | |
| Me: profile, display settings, role introduction, glossary, reports and exports, snapshots, sign out, reset | Me: profile and lease summary, **Notification preferences**, **Display settings** (shared screen), **My phase introduction** (replay), **All sections**, **Help and contact**, **Words we use** (glossary), **My records** (lease, receipts, inspection reports, acknowledgements log), **Privacy and my data** (what is held; download as CSV), **Demonstration** (move to next phase, reset), sign out | Insights-only items (reports, exports of portfolio data, team, meetings, tools, Winston, context bar) have no Living counterpart |

### 4.10 Tips

`features/living/domain/livingTips.ts`, the same shape as `TIP_CATALOGUE`: six or more tips for every page that exists, written for a resident, describing only what the page does today. `TipCard` is shared; the picture comes from the product's companion (Hudson, thumbs-up). The `tipRules` route matcher gets the `/living` patterns; a test (as for Insights) requires every registered Living page to have at least six tips and every tip to be non-empty. Progress is kept per device in the existing tips store (routes differ, so keys cannot collide).

### 4.11 Hudson

`shared/ui/Companion.tsx` is the one place the picture is chosen: it reads the product and a **semantic pose** (`wave`, `thumbs-up`, `thinking`, `idea`, `checklist`, `celebrate`, `notify`, `delivery`, `maintenance`, `hello`) and returns the owl or Hudson. `Mascot` keeps working untouched. A `HudsonPose` list and URL map (from the folder, as `mascotUrls.ts` does) with a test that keeps the list in step with `src/assets/hudson/`. Where it replaces the owl: tips, introductions, empty and error states, loading, the launcher's Living card hover, About, the phase-change moment. Alt text is empty (decorative) unless the picture says something the text does not.

Poses not yet in the folder that the plan would use (section 9): keys, a moving box, a sleeping or relaxed pose, a sorry pose for service recovery, a calendar. Until they exist, the closest current pose is used; the pose map is data, so a new picture is one entry.

### 4.12 Slots reserved for the follow-up request

Not built, not stubbed with fake behaviour: the top bar keeps an empty named slot where a Hudson concierge button will go; `LivingStageCatalog` and the touchpoint catalogue are the structured sources a concierge and detection engine would read; touchpoint categories already include the signals Mycroft would consume (late requests, low pulses, disputes). The follow-up should not need to re-shape anything here.

### 4.13 About Living (Learn More)

`/living/about/*`, outside the Living frame like the Insights About site, signed in or out, no API data. `SiteLayout` is parameterised (brand, logo, page list, base path, call to action, footer) so both sites share one layout; the Insights site's behaviour and tests are unchanged. The Learn More button on the Living sign-in page and the top-left mark in the app both go to `/living/about`. Pages, as data in `features/about/living/domain/content.ts` (the folder sits in `about` because features may not import each other):

| Page | Purpose |
| --- | --- |
| Overview | "Your place, simplified": what it is, who it is for, Tap. Solve. Relax. |
| Your journey | The six lease phases, each with what the app does for you and what you see |
| Fix it fast | Reporting and following a repair like a delivery, permission to enter, rate it |
| Always in the loop | Touchpoints: how and when you are told things, what you are asked, how acknowledgements work, notification limits, quiet hours |
| Community | Events, roommates, neighbours |
| Renew and move out | Offers, groups, deposit transparency |
| Parents and guarantors | What a guarantor can see and do (described as planned until built) |
| Privacy | What is kept, what staff can see, what never leaves, data you can download |
| Try it | The six demo residents, one tap to the sign-in page (a "Try as" carry as in `shared/auth/chosenAccount.ts`) |
| Status | What is built and what is planned |

Everything on these pages describes only what is built or is plainly labelled planned (CLAUDE.md: describe only what is built). A gate (`src/gates/livingAbout.test.ts`, like `about.test.ts`) keeps counts, role lists and the demo account list in step with the code.

### 4.14 Source layout

```
src/
  shared/product/        product.ts (brand table, pure), useProduct.ts, useProductHead.ts
  shared/ui/Companion.tsx, hudsonPoses.ts, hudsonUrls.ts
  features/launcher/     LauncherScreen.tsx, domain/launcher.ts (card content as data)
  features/living/
    shell/               LivingShell.tsx, LivingTabs (icon map), LivingSubNav.tsx
    domain/              livingIntros.ts, livingTips.ts, livingCopy.ts (framework-free)
    hooks/               useLivingMe, useLivingHome, useTouchpoints
    ui/                  Home, Me, stage landing pages, Updates, per-feature screens
    about/               domain/ + ui/ (About Living)
  app/                   LivingApp.tsx (routes), screens.ts additions (lazy)
  styles/living.css
server/CampusInsights.Api/
  Domain/                LivingStageRules.cs, LivingStageCatalog.cs, TouchpointLifecycle.cs,
                         TouchpointCatalog.cs, NotificationRules.cs, AckCatalog.cs
  Data/                  LivingStore.cs, TouchpointStore.cs
  Services/              LivingService.cs, TouchpointService.cs
  Endpoints/             LivingEndpoints.cs, TouchpointEndpoints.cs, ResidentCommsEndpoints.cs (CL7)
db/                      01-schema.sql additions; seed/09-living.sql; fixtures/living-fixture.sql
```

Shell code that both products need (focus the page, set the title, announce it, restore scroll on a route change, about 50 lines in `Shell.tsx`) moves into `shared/hooks/useRouteFocus.ts` in CL3 and both shells use it, with a test. Nothing else in `Shell` is refactored.

### 4.15 Guards and tests added

- `src/gates/living.test.ts`: Living code never imports an Insights feature and vice versa (both may import `shared/` and `domain/`); Living user-facing strings never contain Insights words (Campus Insights, portfolio, Mycroft, Winston, KPI, NOI) or the real-company names and figures from the source documents; every Living route is under `/living`; every catalogue route has a page and at least six tips; every page's introduction `where` exists.
- `src/gates/livingAbout.test.ts`: the About counts match the code.
- Hudson pose list matches the folder; product table and manifest consistent; the launcher card text equals the specified text (a test on `launcher.ts`).
- Server: `LivingStageRulesTests` (every window and the priority order, with edge dates), `LivingStageCatalogTests` (at most five tabs, routes under `/living`), `TouchpointLifecycleTests` (legal and illegal transitions, the five acknowledgement rules), `NotificationRulesTests` (caps, quiet hours, urgent always through), `LivingBoundaryTests` (4.4), and `IdentifierExposureTests` extended to the living DTOs.
- Fixtures: `docs/kpi-fixtures.md` gains sections for acknowledgement rate and answer time (CL7) and the checklist progress rule (CL8), each hand-calculated, with `db/fixtures/living-fixture.sql`.
- OpenAPI: every living operation in `CampusInsights_API_OpenAPI_3.1.yaml`, `npm run api:check` and `api:gen:check` pass; the API reference, data classification and demo accounts documents updated in the same commit as each endpoint, as CLAUDE.md requires.

### 4.16 The 100 features

All 100 are recorded in `docs/living-requirements-coverage.md` (created in CL13). Placement by phase, in the resident's order:

| Phase | Features (blueprint numbers) |
| --- | --- |
| CL4 touchpoints | 16 outage broadcasts, 61 emergency notice (notice only), 62 freeze checklist (as an acknowledgement), 66 to 68, 73 pulses (the mechanism; the specific pulses land with their phase) |
| CL8 pre-arrival and move-in | 1, 2, 3 (as a guide, not pairing), 4, 5, 6, 7, 8, 9, 10, 40, 77 (insurance record, reference code only) |
| CL9 daily | 11 to 14, 18, 20, 28, 29, 31, 34, 44, 64, 74, 75, 78 (view only) |
| CL10 community | 36 to 39, 41, 43, 46 to 51, 69, 71 |
| CL11 renewal | 42, 81 to 90 |
| CL12 move-out | 91 to 100, 17 and 19 as notices |
| Decisions, not built | 15, 21 to 27, 30, 32, 33, 35, 45, 52 to 60, 63, 65, 70 (human escalation is a contact, not a feature), 72, 76, 79, 80, 86 to 88 where they need partners, devices, money movement or duty of care; each gets one line of reasoning. Any of them can be promoted with a short follow-up plan |

## 5. Phases

Each build phase ends with one commit, "Phase CLn: ...", and a short "run this" list for the user (this repo's rule: Claude never runs `dotnet` or the SQL scripts). Front-end phases are verified with `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`. No browser testing by Claude.

### CL0. Plan and decisions
This document, the decisions in section 8, and the asset list in section 9. Add the Campus Living paragraph to CLAUDE.md (once it is agreed). New ADR 014 "Two products, one app, separated by URL and access domain" (supersedes nothing; extends ADR 006 for standalone data and ADR 009 for UX).

### CL1. Product mode and the launcher (front end only)
- `shared/product/` brand table, `useProduct`, `useProductHead` (title, theme colour, manifest, `data-product`).
- `features/launcher/` and the signed-out route table of 4.1 (launcher at `/`, Insights sign-in at `/sign-in`, Living sign-in placeholder at `/living/sign-in`); signed-out unknown addresses to the launcher; sign-out to the launcher.
- Brand-aware `Logo`, `Splash`, `pageTitle`; Insights unchanged in every rendering.
- Hudson: `hudsonPoses.ts`, `hudsonUrls.ts`, `Companion`, pose-list test.
- Living colour tokens in `themes.css` and `palettes.ts`; `living.css`; `public/living.webmanifest`; `pwa.test.ts` updated.
- Neutral boot splash (if D3 is accepted).
- Tests: product table, launcher text, route table (pure function over the signed-out/in and product matrix), contrast.
- User-visible result: the launcher, Insights sign-in exactly as today, a Living sign-in page that says it is waiting for the server (the six persona buttons are present and disabled until CL2).

### CL2. Resident identity and the stage engine (backend and database)
- Schema: `RESIDENT` domain in the three constraints and the trigger; `app.ResidentProfile`, `app.ResidentMilestone`, `LIVING.USE`, the `RESIDENT` role and its domain permission; `app.fnResidentSelf`.
- Seed `09-living.sql`: six users with fictional given names, profiles linked to existing resident accounts, offsets and milestones for each story, the demo password hash.
- `LivingStageRules`, `LivingStageParameters`, `LivingStageCatalog`, `LivingStore`, `LivingService`; `GET /api/v1/living/me` (profile, stage, tabs, `phaseChanged`, demo-controls flag); `POST /living/demo/next-phase` behind `Living:DemoControls`, audited.
- OpenAPI, API reference, `docs/demo-accounts.md`, `docs/data-classification.md` (a resident-record class), `db/02-verify.sql` checks, `npm run db:gen` and `db:check`.
- Tests: stage rules, catalogue, boundary, identifier exposure.
- Run list for the user: `npm run db:check`; reset and run `db/01-schema.sql`, `seed/01` to `09`, `02-verify.sql`, `03-roles.sql`; `dotnet build` and `dotnet test`.

### CL3. The Living shell, sign-in, Home and Me (first full testing round)
- `LivingShell` (top bar with the Living mark linking to `/living/about`, bell placeholder wired in CL4, help, Me; tabs and left rail from the server catalogue; sub-navigation chips and indented rail items; reserved concierge slot) and `useRouteFocus` shared with `Shell`.
- Living sign-in: logo, tagline, six demonstration residents (name, phase, one line of story), the form, Learn More to `/living/about` (the page itself arrives in CL6, so until then the link opens a short placeholder), Reset Demonstration. Product and account mismatch message (4.4).
- `LivingProvider` over `GET /living/me`; account domain redirects.
- **Home v0**: greeting and Hudson, phase card, quick actions, highlights from the stage; **Me v0**: profile and lease summary, display settings (shared), All sections, Demonstration (next phase, reset), sign out.
- One **preview page per stage tab** (the pages marked * in 4.5): read-only, rendered from seeded, server-provided data, each labelled as a preview of what comes in a later phase. No placeholder ever shows made-up behaviour.
- Tips (six or more per existing page) and `livingTips.ts`; the TipCard companion.
- Tests: tab icon map, route table, tips completeness, the shell hook, wording gate.
- Checkpoint for the user: sign in as each of the six, confirm six different navigations, the launcher, the install prompt, and the look in all three themes.

### CL4. Touchpoints: notices, status updates, requests, acknowledgements
- Schema `app.ResidentTouchpoint`, `app.ResidentTouchpointEvent`, `app.ResidentNotificationPref`, `app.ResidentDeliveryLog`; `TouchpointLifecycle`, `TouchpointCatalog`, `AckCatalog`, `NotificationRules`.
- API: list and detail, seen, acknowledge, dispute, complete a request, ask for more time, preferences get and put, delivery log.
- Client: **Updates** (inbox with filters by kind and status), detail views for a request and an acknowledgement (the full text, the version, Acknowledge and Dispute), the top-bar bell with count, **Needs you** on Home, **Notification preferences** in Me, an in-page "what would be sent" delivery log.
- Seed: touchpoints for the six residents covering every kind and state.
- Tests: lifecycle, the five acknowledgement rules, discipline caps and quiet hours, scope (a resident cannot reach another's touchpoint, a GUID from another resident answers not found).
- Fixture: acknowledgement-rate and answer-time definitions, hand-calculated (the metric itself is read in CL7).

### CL5. First-sign-in introductions
- `livingIntros.ts` (six entries from 4.8), `/living/welcome`, `LivingIntroGate`, the seen flags, Reset Demonstration, the phase-change moment (Hudson celebrating, "You are now in ...").
- Tests: every intro's `where` exists; only existing features are listed; seen flags per phase.

### CL6. About Living
- Parameterise `SiteLayout` and the page-path helpers; `features/living/about`, the ten pages of 4.13, `/living/about/*` in both route tables, the Learn More button and top-left mark.
- Gate tests and a print stylesheet check as for Insights.

### CL7. The Insights side of the loop
- Permissions `RESIDENTCOMMS.READ` and `.SEND`; `Resident communications` page for property and regional managers and leasing (counts by status, acknowledgement rate and answer time by property and lease phase, the oldest open requests); send a templated notice or request to a resident, unit, building or lease phase, with second-person approval over a set audience size; withdraw a touchpoint.
- Exception rules for overdue requests, disputes, low pulses and unanswered urgent items; actions with owners; notifications to the owner; an `audit.AuditEvent` on every send.
- Insights Home board widget (`WidgetCatalog`) for resident communications; `src/gates/widgets.test.ts` and `sections.test.ts` kept in step.
- Fixtures and tests as in 4.15.

### CL8. Pre-arrival and move-in
Readiness checklist as requests and acknowledgements with a server-computed progress rule; documents and signatures as a clearly labelled **hand-off** to a simulated payments and leasing portal (a page that says it stands in for the property management system, with no real link); insurance and guarantor status (reference codes, no document content); roommate introductions and shared packing list; arrival slot booking with capacity and a fast-pass QR (D5 for the QR approach); parking and loading-zone timer. Move-in: the photo inspection (D4), defect routing to a request, the first-48-hours guide, the "Settled in?" pulse, a simulated access status.

### CL9. Daily routine
**Carried from CL8:** a small self-contained QR generator in the client (decision D5: the code encoded is a business code, never an internal key), built here because guest passes need it, then used to draw the CL8 fast-pass as a QR beside its code. Fix also reads the defects a resident recorded at inspection (CL8) as its starting point (D9 keeps the source separate from Insights facilities counts).

Balance and ledger from `app.ResidentCharge` with a plain-English line explainer and a labelled pay hand-off; report a problem with category, description, photos (D4) and permission to enter and pets; the live tracker with stages and an estimated window driven by seeded progress; rate it (a pulse, with the private recovery path of D6); packages with a pick-up code; guest passes; amenity and study-room booking with capacity and release after no-show.

### CL10. Community
**Carried from CL8:** a roommate data model first (who shares a unit, each person's consent to be shown to the others, first names only), built before the roommate agreement because it also serves two pre-arrival pages that CL8 left planned: roommate introductions and the shared packing list (`/living/pre-arrival/roommates` and `/packing`). Those two pages go live in this phase.

Events and RSVP with dietary tags; roommate agreement (a versioned acknowledgement each roommate confirms), chore rota, shared expenses (non-binding, shares only); building announcements; a moderated resident board and a lost and found; clubs; quiet-hours ping and anonymous mediation request under D7.

**CL10a as built.** `Domain/CommunityRules.cs` (pure: `HouseholdRules`, untuned `CommunityParameters`), `Data/CommunityStore.cs`, `Services/CommunityService.cs`, `Endpoints/CommunityEndpoints.cs` (`/living/household`, `/me`, `/agreement`, `/agreement/confirm`, `/agreement/demo-confirm`, `/chores`, `/chores/{code}/done`, all `LIVING.USE`, no resident or roommate identifier anywhere). Tables `app.ResidentHousehold|HouseholdMember|HouseholdAgreementVersion|HouseholdAgreementConfirm|HouseholdChoreDone`, seed `35-living-community.sql`. Live pages: `introductions` (Pre-Arrival), `agreement` and `chores` (Community); `features/living/ui/LivingHousehold.tsx`, `domain/community.ts`.
- **Consent.** A roommate who has not shared is "Roommate N" everywhere and only counted on the introductions page; their intro and interests are never sent. Sharing is a first name, an intro of at most 120 plain characters and up to 4 interests from a fixed list.
- **Agreement.** Fixed topics and options (quiet hours, overnight guests, shared spaces, food), never free text. A new version is confirmed by its proposer and asks everyone else again; in force only when all have confirmed. It says it is the household's own understanding, not a lease term. Roommates without an account confirm through a demonstration control.
- **Chores.** The rota is worked out (the Monday of the week and the member order turn it one place each week); only a done mark is stored. A resident marks only their own turn.
- **Not built, recorded.** Chore swaps and reminders, the roommate group chat, anonymous quiet-hours ping and mediation (D7: not shipped until a rule is chosen), roommate pairing (Pre-Arrival shows who you share with, it does not match you). Packing list and bill split move to CL10b with events, announcements, the board and clubs.

**CL10b as built.** `Domain/CommunityLifeRules.cs` (pure: untuned `CommunityLifeParameters`, event status, plain-text post check, report hold, club limit, packing catalogue, bill shares in cents and settle-up), `Data/CommunityLifeStore.cs`, `Services/CommunityLifeService.cs`, `Endpoints/CommunityLifeEndpoints.cs` (`/living/community/events|announcements|board|clubs` and `/living/household/packing|bills`, all `LIVING.USE`, rows by public id, packing items by code, no resident identifier). Tables `app.CommunityEvent|CommunityRsvp|PropertyAnnouncement|BoardPost|BoardReport|Club|ClubMember|HouseholdPackingClaim|HouseholdBill`, seed `36-living-community-life.sql`. Live pages: `events`, `announcements`, `board`, `clubs` (Community) and `packing` (Pre-Arrival), `bills` (Community); client `features/living/ui/LivingEvents|LivingNeighbours|LivingShared.tsx`, `domain/communityLife.ts`.
- **Events.** At the resident's property only; places left counts neighbours without accounts (`SeedGoing`); dietary needs are kept for the host and returned only to their owner. Events on campus are not shown.
- **Board and lost and found.** Lost and found are two board categories with one filter. A post is pending until the property team approves it; that moderation screen is **not built** in Insights, so a demonstration control approves the resident's own post. Two reports hold a post. The author is never named.
- **Bill split.** Shares only: nothing is collected, no payment link, no ledger entry. Cents are split so shares add to the bill; the settle-up list is the largest debt to the largest credit.
- **Not built, recorded.** Property-team moderation of the board and reports, adding events and announcements from Insights (the seed stands in), RSVP waitlists and reminders, club chat, anonymous quiet-hours ping and mediation (D7). Fixture: `docs/kpi-fixtures.md` section 44d.

### CL11. Renewal
The offer with countdown and rate lock, drawn from the existing renewal and pricing models (`Metrics/Renewal*.cs`, `PricingPosition.cs`); roommate group sync (each member decides; the group's state is shown, individuals' reasons are not); stay, transfer and upgrade requests; a decision recorded as an acknowledgement; the exit-intent pulse. Insights sees the intent signals in the renewal views.

**CL11 as built.** `Domain/LivingRenewalRules.cs` (pure), `Data/LivingRenewalStore.cs`, `Services/LivingRenewalService.cs`, `Endpoints/LivingRenewalEndpoints.cs` (`GET /living/renewal/offer`, `POST /living/renewal/decision`, `GET /living/renewal/group`, all `LIVING.USE`; `GET /analytics/renewals/intentions`, `LEASING.READ`). Tables `app.ResidentRenewalOffer|ResidentRenewalDecision|HouseholdRenewalMark`, seed `37-living-renewal.sql`. Live pages `your-offer`, `sync`, `options`; client `features/living/ui/LivingRenewal.tsx`, `domain/renewal.ts`; the intentions card under Renewals and rent in Insights. Fixture: `docs/kpi-fixtures.md` section 44e.

Changed from the plan:
- **Offers are seeded, not taken from the pricing models.** Nothing in the data holds a per-resident offer, so each is worked out in the seed from the lease's monthly rent with untuned uplifts. No rate card or `Metrics/Renewal*` value is read.
- **The decision is its own record, not a touchpoint acknowledgement.** It keeps the same rules (explicit tick, wording version, nothing by default) and marks the "decide on your offer" request done.
- **The group shows only who has answered**, as the seeded status update already promised; no answer is shown to a roommate.
- **The resident stays in the renewal phase until the offer closes**, and may change the answer until then (RENEWAL_DECIDED is dated the day after).
- **Not built, recorded:** transfer and upgrade requests are answers for the property team to follow up, with no staff queue; inviting a replacement roommate; signing; reminders; a lapsed offer stays on the page as closed.

### CL12. Move-out
Self-audit checklist with a price sheet; schedule the inspection and key return; deposit tracker with itemised deductions, evidence references, and acknowledge or dispute for each item; forwarding address; donation and bulk-trash drop-off locator; utility final-bill reminders; farewell card and the alumni pulse; the move-out stage's effect on the Insights turn board.

### CL13. Parity close-out
Home arrangement and pins, search and Ctrl+K, help text per page, glossary, accessibility pass (the audit document gains a Living section, keyboard and screen-reader walk-through of the launcher, sign-in and each phase), print, offline behaviour of the Living shell, a load test profile for the resident endpoints (`scripts/load-test.mjs`), runbook additions, `docs/living-requirements-coverage.md`, a production-readiness addendum. Move any Living guard test that proves general rules into `src/gates/` permanently.

**CL13 in parts** (written 2026-12-21, after reading the code; a fresh session can resume from here).

Already in place: Search and Help in the top bar (`shared/helper/SearchAndHelp.tsx`, over the fixed help topics of `features/living/domain/livingHelpTopics.ts`), Hudson, the tool drawer, the offline and update notes (`features/living/shell/LivingShell.tsx`), per-page help and tips. `/me/preferences` and `useSectionPrefs` are staff-only, so anything a resident arranges is kept on the device.

| Part | Scope | Status |
| --- | --- | --- |
| CL13a | Front end only: Ctrl+K search that also finds the resident's own updates and requests; Words we use; arrange Home (order, hide, pins); print | Built (test, lint, tsc pass). Print and the offline note needed no change |
| CL13b | My records (lease, confirmations, move-in record, requests, read from existing endpoints) and Privacy and my data, with a CSV the server builds (`GET /living/my-data`) | Built; `dotnet` build passed |
| CL13c | Load test `--profile living`, resident runbook, `docs/living-requirements-coverage.md`, accessibility and readiness sections, CLAUDE.md, "What shipped" | Built (the load test has not been run) |

## 6. Risks

| Risk | Mitigation |
| --- | --- |
| A resident reaching staff data, or the reverse | Separate domain with a trigger, permission table and per-endpoint guard tests (4.4); no identifier in any living route |
| Real-company claims leaking into the product | Wording gate; synthetic figures only; documents stay sources |
| Review gating | D6; additive private recovery only |
| Acknowledgement treated as legal consent | Five rules in 4.6; copy reviewed; the demo labels it a demonstration |
| Anonymous reports that are not anonymous | D7; do not ship the promise until the rule is chosen |
| Photos: storage, privacy, EXIF, deposits | D4; size and type limits, EXIF removal, retention, tamper-evident hash, no real faces |
| Shell duplication drifts from `Shell` | One shared hook now; a rule-of-three extraction after a third frame appears |
| Phone tab bar overload | Catalogue test caps at five tabs; sub-pages are chips |
| Two products, one service worker, one origin | Separate manifest and scope; app shell only; pwa gate |
| Boot splash shows the wrong name | Neutral static splash (D3) |
| Demo residents drift out of their phase | Day offsets resolved by the same pure rules (4.5) |
| Touchpoint overload (the strategy's own fatigue warning) | Caps and quiet hours as code, tested; promotions off by default |
| Scope creep from 100 features | Resident-order phases, a coverage document, decisions recorded |
| Winston and Mycroft added later force re-work | Reserved slot and shared catalogues (4.12) |

## 7. Not in this plan

Mycroft and Winston behaviour, a conversational Hudson, a guarantor companion account, real sign-in by magic link or campus SSO, real push, SMS or email, device integrations, financial movement of any kind (rent and deposits are displayed and handed off, never processed), shuttle and location features, a native app.

## 8. Decisions to confirm

| # | Decision | Recommendation |
| --- | --- | --- |
| D1 | Navigation: only the current lease phase's tabs (plus Home, Me), with essentials on Home and All sections in Me, or additive tabs per active phase | Current phase only, as requested, with the two safety valves |
| D2 | Launcher: always ask, or remember the choice | Always ask; offer an off-by-default "remember on this device" |
| D3 | Static boot splash | Make it brand-neutral; the React splash carries the brand |
| D4 | Inspection and maintenance photos | Start with a bundled sample-photo picker and simulated capture; real upload later behind a flag with limits and EXIF removal |
| D5 | QR codes (fast-pass, guest pass, unit QR) | A small self-contained QR generator in the client, a code that is a business code, never an internal key |
| D6 | Post-ticket pulse and public reviews | Private recovery for low ratings; the public-review invitation the same for everyone, or omitted; legal review before any real use |
| D7 | Anonymous reports | One-way author token for rate limiting only, never shown; ship the feature only with this rule |
| D8 | A renewed resident's new term | Returns to Daily Routine on the new lease; a transfer starts at Move-In |
| D9 | Do resident requests feed the Insights facilities counts | Separate source first; a documented link later |
| D10 | Guarantor companion | A seventh, later account in the RESIDENT domain with `LIVING.GUARDIAN`; not in this release |
| D11 | Stage names and tab labels | As in 4.5; easy to change, they are data |
| D12 | Branch and naming of build phases | "Phase CLn"; the plan merges to `main` before CL1 starts |

## 9. Art and assets needed

Delivered (WebP, in `src/assets/`): `campus-living-512.webp` and `campus-living-small.webp` (192 px), and Hudson poses `keys`, `moving-box`, `relaxed`, `sorry` and `calendar` in `src/assets/hudson/` (320 px). Still needed: the maskable 512 px PWA icon, the Apple touch icon (PNG) and the Living favicon; the first two items below are otherwise met.

- Campus Living logo at **512 px** (the repo has 320 px) plus a 192 px small version, a maskable 512 px PWA icon and an Apple touch icon, all WebP or PNG with transparency, from the same artwork as `src/assets/hudson/campus-living.webp`.
- Optional extra Hudson poses (keys, moving box, relaxed, sorry, calendar), 320 px WebP, transparent. Not blocking.
- Living favicon (SVG).
- Confirmation that the three Insights product marks may sit small on the launcher card (they are already in the repo).
- Colour: confirm navy and gold as the Living accent family, or supply a brand palette.

## 10. What shipped

**CL13 (parity close-out; built, awaiting your `dotnet` run, no database step; `npm run test`, `lint`, `npx tsc -b`, `build`, `api:check`, `api:gen:check`, `db:check` and `secrets:check` pass; nothing .NET compiled or run by Claude; not checked in a browser).**
Built: Ctrl+K search (shared with Family, Crew, Leasing and Connect) that in Living also finds the resident's own updates and repairs; Words we use; Arrange Home (order, hide, up to four pins, kept on the device; Needs you can never be hidden); My records (printable); Privacy and my data with a server-built CSV (`GET /living/my-data`, `Services/LivingRecordsService.cs`, no codes or identifiers, audited by row count); load test `--profile living`; `docs/runbooks/campus-living.md`; `docs/living-requirements-coverage.md` (all 100, with a gate on the counts); accessibility and readiness sections; stale Planned labels on the Living About site corrected.
Changed from the plan:
- **Already there, so unchanged:** search and Help buttons, per-page help and tips, print styles, the offline note and the guard tests in `src/gates/`.
- **Home arrangement is per device**, not in `/me/preferences`, which stays staff-only.
- **All sections still lists the current phase only** (decision D1); the open item from CL3 is closed as that.
- **Not built:** sections with a jump bar on Living pages, a glossary inside Help, CSV of anything but the resident's own record.
- Checkpoint for you: run the API, sign in as Sam and Priya; download my data, press Ctrl+K and search a word from one of your updates, arrange Home and pin a page, print My records. Then `npm run load:test -- --profile living` if you want the numbers.


**CL12 (move-out; built, awaiting your database step and `dotnet` run; nothing .NET compiled or SQL run by Claude).**
Built: a self-audit with a price sheet, inspection and key-return booking, a deposit tracker with each deduction explained beside the move-in record, a forwarding address, drop-off points, a final-bill list, a farewell page with a check-in, a list of resident move-outs on the turn board, and filter and pest notices staff can send (features 17 and 19). Rules in `Domain/MoveOutRules.cs`; `Data/MoveOutStore.cs`, `Services/MoveOutService.cs`, `Endpoints/MoveOutEndpoints.cs`; four tables; seed `38-living-moveout.sql`; client `LivingMoveOut.tsx`, `domain/moveOut.ts`, `features/turns/ui/MoveOutsCard.tsx`. All 37 Living pages now work.
Changed from the plan:
- **A deduction is its acknowledgement.** Its status is the touchpoint's, so it is confirmed or disputed on the update, with the existing wording, audit and dispute exceptions. A disputed or unanswered amount is on hold, never agreed.
- **The turn board is told, not moved.** It lists units with booked times and returned keys; no turn stage changes (feature 97's automatic flip is not built).
- **Keys and the refund are demonstration controls.** Nothing moves money. Staff cannot yet resolve a dispute or add a deduction.
- **Not built:** move-out photos (the move-in record is shown beside a deduction instead), the maintenance amnesty window (93), elevator booking separate from the time slots, the alumni referral invite and discount code.
- Checkpoint for you: run `01-schema.sql` and seed 38, run the API, sign in as Sam: self-audit 6 of 10, inspection booked, book the key return, confirm the kitchen charge, save a made-up address, hand keys back and return the deposit with the demonstration button. As staff, open the turn board for E-001.

**CL9 (daily routine; built, awaiting your database step and `dotnet` run; `npm run test`, `lint`, `npx tsc -b`, `api:check`, `api:gen:check`, `db:check` and `secrets:check` pass; nothing .NET compiled or run by Claude).**
Built: balance and ledger (`GET /living/balance`, read only, from `app.ResidentCharge`; paying is a labelled hand-off), report a problem with a category, a plain description, permission to enter, pets and a sample photo, the tracker with stages and an estimated window, the rating with a private follow-up for 2 or less (D6), parcels with a pickup code, guest passes and amenity booking with room and a 15-minute release. Rules are pure (`Domain/DailyRules.cs`); `Data/DailyStore.cs`, `Services/DailyService.cs`, `Endpoints/DailyEndpoints.cs`; tables `app.ResidentRequest|ResidentPackage|GuestPass|Amenity|AmenityBooking`; seed `34-living-daily.sql`; client `LivingBalance|LivingFix|LivingBuilding.tsx`, `domain/daily.ts`, `hooks/useDaily.ts`. Seven pages are now LIVE (19 in all; the Pay page is no longer a preview).
Changed from the plan:
- **No QR generator.** D5 asked for a small self-contained generator, but no decoder is available here to prove one correct, so a wrong code could ship unnoticed. The fast-pass and guest pass stay business codes shown as text. The generator waits for a way to verify it.
- **Requests are kept apart** (D9): `app.ResidentRequest` is not a work order and feeds no Insights count. Inspection defects are offered as a starting point (a "Report this" button), not routed.
- **"Move along (demonstration)"** advances a request a stage for demonstration residents only (`Living:DemoControls`), standing in for the property team; staff handling of requests and a follow-up queue are not built.
- **Collecting a parcel and amenity check-in** stand in for the desk. Check-in has no screen, so only seeded bookings are checked in; a booking shows as released 15 minutes after its start.
- Not built from the CL9 list: the unit QR, public reviews (omitted, D6), and feature 78 (view only) beyond the ledger.
- Checkpoint for you: reset the database (new schema and seed 34), run the API, sign in as Priya (balance, two parcels one flagged, a repair to rate, a guest pass, a study room booking), Mateo (rated 2 shows the private follow-up note) and Jordan (two inspection suggestions on Report a problem).

**CL8 (pre-arrival and move-in; built, awaiting your database step and `dotnet` run; `npm run test`, `lint`, `npx tsc -b`, `build`, `contrast`, `db:check`, `api:check`, `api:gen:check` and `secrets:check` pass; nothing .NET compiled or run by Claude).**
Scope built in this part: the readiness checklist with a server-computed progress rule (`Domain/MoveInRules.cs`: required items done over required items, no value when nothing is required), documents and signatures as a labelled hand-off to a simulated portal, insurance and guarantor as reference codes only, arrival slot booking with capacity, a fast-pass code, the loading-zone window and the countdown, the photo inspection (bundled sample-photo picker, D4) that records the INSPECTION_SUBMITTED milestone, and the first 48 hours, settled-in pulse, keys (simulated) and building contacts pages. Tables: `app.ResidentChecklist`, `app.MoveInSlot`, `app.MoveInBooking`, `app.ResidentInspection`; seed `db/seed/12-move-in.sql`; endpoints `/living/readiness`, `/living/arrival`, `/living/inspection` (all `LIVING.USE`, no resident id; slots carry a public id). A page the resident can use is reported as `LIVE`.
Changed from the plan:
- **Seven required checklist items, eight in all** (the enrolment letter is optional); progress is required done over required, no value when nothing is required. When every required item is done the READINESS_COMPLETE milestone is recorded (and removed again if one is undone).
- **Slot days are offsets from today** in the demonstration (like the residents' own dates) so the demo never runs out of future slots; the table also takes a real date. A slot is offered as a 60-minute window and the loading zone is held 30 minutes from its start (`MoveInParameters`, untuned).
- **`LIVE` is a new page availability** beside PREVIEW and PLANNED. The readiness and inspection landing pages are no longer previews (`PREVIEWS` and the About counts changed to 12 live, 4 preview, 21 planned).
- **Defects are kept, not routed.** Submitting records the milestone; the Fix flow in CL9 will read them (D9).
- **Keys are simulated:** the page reads the lease phase and says so; no door is involved. Building contacts and the 48-hour guide are fixed, fictional text.
- **Boundary:** every new route is `LIVING.USE`, so the existing guards keep staff out and residents off Insights routes; `MoveInApiTests` checks staff are refused and no internal key is in a payload.
- Checkpoint for you: reset the database (new schema and seed 12), run the API, sign in as Maya (checklist 29%, book a slot, see the code and window), Jordan (finish and submit the inspection) and Priya (everything done), and check the six navigations still match.

Not built in CL8 (stay PLANNED, recorded): roommate introductions and the shared packing list (need a roommate data model and consent rules), a rendered QR (D5: the fast-pass is a business code until the generator is added), defect routing into a maintenance request (arrives with Fix in CL9; D9 keeps the source separate), reminders for open checklist items (with the CL7 job work).

**CL6 (front end only; verified with `npm run test`, `lint`, `npx tsc -b`, `npm run build`; not checked in a browser; no API change).**
- `SiteLayout` takes a `SiteConfig` (`features/about/domain/siteConfig.ts`: name, base path, tagline, page list, end page, menu group label, calls to action, footer, note) and a menu icon map; the Insights site passes nothing and is unchanged. `nextPage` takes the page list and end page. `Hero` takes an optional `art` (Hudson instead of the owl).
- The Living site is `features/about/living/` (not `features/living/about/` as 4.14 said): features may not import each other, so it sits inside `about`, and the data it shares with the Living app moved to `shared/living/` (`livingAccounts.ts`, `livingIntros.ts`, new `livingChosen.ts`). `domain/content.ts` holds the ten pages, the Working/Preview/Planned items, notification and confirmation rules; `ui/LivingPages.tsx` the pages; `ui/LivingAboutSite.tsx` the routes (`LivingAbout` in `screens.ts` now points at it; the CL3 stand-in is gone).
- Honest by construction: every feature on a page carries a status. Only the first page of each phase is a preview (6 of 37 pages); the rest are Planned. Fix it fast, Community, Renew and move out and Parents and guarantors say they are plans. Updates, notification choices, introductions, themes and the phase-change demonstration button are Working.
- "Try as" for residents: the About Try it page links to the Living sign-in with the resident in router state (`chosenLivingState`); the sign-in marks that resident and still needs the button.
- Gate `src/gates/livingAbout.test.ts`: catalogue counts, the six preview routes, every introduction route exists, demo residents are seeded, notification caps and quiet hours match `NotificationRules.cs`, page count and routes, no real company names. Unit tests in `features/about/living/domain/content.test.ts`.
- Changed from plan: the privacy page says guarantor access, paying and signing are planned; the print stylesheet is the shared `marketing.css` one (no Living-specific print rules were needed).

**CL5 (front end only; verified with `npm run test`, `lint`, `npx tsc -b`, `npm run build`; not checked in a browser; no API change).**
- `shared/living/livingIntros.ts` (six introductions: intro, what is happening, goals, needs, features), `ui/LivingWelcome.tsx` at `/living/welcome`, `ui/LivingIntroGate.tsx` (wraps Home), `shared/welcome/livingIntro.ts` (seen flags per phase, key `campus-living:phase-intro-seen`).
- When the phase has just changed (`phaseChanged`) the page opens "You are now in ..." with Hudson celebrating; Continue records the phase as seen on the device and calls `POST /living/me/phase-seen`. Me has **My phase introduction** to replay it; Reset Demonstration clears the flags (it clears the device store) and says so.
- Tests: `src/gates/livingIntros.test.ts` (one per phase in server order; every feature route and label exists in `LivingStageCatalog.cs` for that phase; no company names), `src/shared/welcome/livingIntro.test.ts`.

Changed from the plan:
- **Features are listed with their real status.** Almost every phase page is a preview or planned, so each feature links to its page and shows a Preview or Planned badge read from the server's navigation. The text and the plan's wording about capabilities (for example "one-tap decision") are kept to what the page description says.
- **The gate looks at the device flag only.** A phase already seen on this device (for example Renewal back to Community) does not show again; `phaseChanged` only changes the wording and Hudson's pose, so a failed `phase-seen` call can never trap the resident in a redirect.
- Not changed: the introduction has no "fit" or tools blocks (there are no tools or Winston in Living).
- Checkpoint for you: sign in as each of the six residents, confirm the introduction shows once, Continue goes Home and it does not return, Move to the next phase shows the next one with "You are now in", Me replays it, and Reset Demonstration brings it back.

**CL4 (touchpoints; backend, database and front end; nothing .NET compiled or run by Claude; `npm run test`, `lint`, `npx tsc -b`, `build`, `contrast`, `db:check`, `api:check` and `api:gen:check` pass).**
- Schema (`db/01-schema.sql`): `app.ResidentTouchpoint` (public id, template, kind, category, phase, the title and body as sent, the acknowledgement's code and version, status, issue and due as dates or day offsets, extension count, the resident's reason or rating), `app.ResidentTouchpointEvent`, `app.ResidentNotificationPref` and `app.ResidentNotificationSetting`. CHECKs tie status to kind (only an acknowledgement can be ACKNOWLEDGED or DISPUTED, and so on) and an acknowledgement to its wording version. Seed `db/seed/10-touchpoints.sql`: 33 touchpoints with their events for the six residents, covering every kind and every status a resident can reach. `02-verify.sql` checks it.
- Pure rules: `Domain/TouchpointLifecycle.cs` (statuses, the legal step for each action, `Allowed`, `NeedsYou`, the acknowledgement checks, `SilenceStep`, `ReminderDue`), `Domain/TouchpointCatalog.cs` (25 templates), `Domain/AckCatalog.cs` (versioned wording) and `Domain/NotificationRules.cs` (categories, channels, locked settings, quiet hours across midnight, weekly caps, the delivery plan).
- `Data/TouchpointStore.cs`, `Services/TouchpointService.cs`, `Endpoints/TouchpointEndpoints.cs`, `Contracts/TouchpointContracts.cs`: `GET /living/touchpoints`, `/touchpoints/summary`, `/touchpoints/{touchpointId}`, `POST /touchpoints/{touchpointId}/respond`, `GET|PUT /notification-preferences`, `GET /delivery-log`. Everything goes through `app.fnResidentSelf`; another resident's id is a 404. A change is applied only while the item is still in the status the resident saw (two taps cannot both win), writes its event in the same transaction and an audit event with no free text. `ShiftDemoAsync` now shifts touchpoint offsets with the lease.
- Client: Updates (`/living/updates`, filters in the address), one update (`/living/updates/:touchpointId`: opening only marks it seen; acknowledging needs an unticked-by-default box and the wording version; dispute and decline take a reason; ask for more time once; one-tap pulse; dismiss), How you are told (`/living/me/notifications`: the category by channel table, quiet hours and the delivery log), the bell with the unopened count in the top bar and **Needs you** on Home. All Living tips, help lines and the All sections list are updated.
- Tests: `TouchpointTests.cs` (lifecycle, the five acknowledgement rules, catalogue, notification rules), `TouchpointApiTests.cs` (scope, the full acknowledge, dispute, request and pulse paths, preferences, delivery log, staff refused), `LivingApiTests` (the only identifier a Living route may carry is a touchpoint's guid), `touchpointView.test.ts`, `src/gates/touchpoints.test.ts` (seed, catalogue, schema, contract and client words agree).
- Docs: OpenAPI (7 operations), API reference, data classification, `docs/kpi-fixtures.md` section 42 (acknowledgement rate and answer time, definitions and a hand calculation; the metric is read in CL7).

Changed from the plan:
- **No `app.ResidentDeliveryLog` table.** The log is worked out on read from the touchpoints and the resident's current choices, so changing a choice changes the log at once and nothing is stored twice. Plan section 4.6 still describes it correctly.
- **One respond route** (`POST .../respond` with an action) instead of a route per action, to keep the contract small; the lifecycle decides what is allowed and the response says (`allowed`).
- **"Ask for more time" is granted at once** (7 days, once) and recorded as an event; staff approval of extensions arrives with the staff side (CL7). A dispute keeps the item open and records the reason; the staff task it opens is also CL7.
- **Nothing generates reminders or expiry yet.** `SilenceStep` and `ReminderDue` are tested rules; the job that applies them belongs with the staff side (CL7). Seeded expired and withdrawn items show the end states.
- **After "Move to the next phase" a demonstration resident has no touchpoints for the new phase** until CL5 (the phase-change moment) or CL7 (sending) issues them; the old ones remain and their dates move with the lease.
- Event times in the seed are the seed time moved by the issue offset, so they drift as the database ages. Quiet-hours outcomes in the log use each template's fixed send hour (not the server's clock), so the log is the same on every run.
- Bell count is the unopened count (the number of things that need the resident is on Home and in the bell's spoken label).
- Checkpoint for you: run the list below, sign in as each resident and open Updates; confirm the dispute (Sam), expired (Mateo) and withdrawn (Priya) items, the unticked box and Confirm turning on, and that quiet hours and the log change when you save.

**CL3 (front end only; verified with `npm run test`, `lint`, `npx tsc -b`, `npm run build`, `npm run contrast`; not checked in a browser; no API change).**
- Sign-in: the Living page signs residents in (form plus six one-tap demonstration residents) through the same endpoint. `Credentials.product` makes the provider turn away an account from the other product: it logs the session out again before anything is stored and throws `wrongProduct`, so the page says so and links to the right sign-in without the app switching underneath. `SessionUser.accessDomain` is now on the client session. The Insights page does the same for a resident account.
- `App.tsx` mounts `app/LivingApp.tsx` for a `RESIDENT` session: no `WorkspaceProvider`, no Insights shell, no Insights call (the server refuses them all). One lazy chunk (`features/living/ui/LivingRoot.tsx`: `LivingProvider` over `GET /living/me`, then `LivingShell`).
- `LivingShell`: top bar (the mark to About, Help, Me), tabs from the server (bottom bar on a phone, left rail from 1024px with the active tab's pages indented), chip row of a tab's pages on phone and tablet, offline and update notes. `shared/hooks/useRouteFocus.ts` is the focus, title, announce and scroll-memory code taken out of `Shell` and used by both (`scrollMemory` moved to `shared/hooks` so shared code does not import the app).
- Pages: Home (greeting, phase card with the one sentence from the server's dates, a card per tab), Me (details, lease dates, Demonstration card with Move to the next phase and Reset, All sections, Display settings, Sign out), All sections, Display settings (`shared/ui/DisplayControls.tsx`, now also used by the Insights settings page), and `LivingTabPage` for every tab and page the server names: the six PREVIEW pages show what they will do plus the resident's own dates, every PLANNED page says it is not built yet.
- Tips: `shared/tips/livingTips.ts` (six each for Home, Me, Settings, All sections and the six preview tabs); `TipCard` and `PageHeader` follow the product (Hudson, Living ids namespaced `living:`, Back falls back to `/living`). `dismissTip` takes the page's tip count.
- Tests: `livingNav.test.ts`, `livingCopy.test.ts`, `livingTips.test.ts`, `signIn.test.ts`, `product.test.ts`, and `src/gates/living.test.ts`, which reads `LivingStageCatalog.cs` and checks icons, phase names, page descriptions, previews and tips against it, and that the Living client makes no Insights call.

Changed from the plan:
- **No bell, no concierge slot yet.** A bell with nothing behind it would be a placeholder showing made-up behaviour; it arrives with the touchpoints in CL4.
- **Preview data is the profile only.** `GET /living/me` is the only Living read, so previews show the resident's home and lease dates and no balance, event or offer. No server preview endpoint was added.
- **All sections lists the current phase only.** The server sends the navigation for the current phase, so earlier phases cannot be listed until a catalogue read is added (open item for CL5 or CL13).
- **Sign-out returns to the Living sign-in page**, not the launcher (the signed-out route table sends `/living/*` there); it has a Choose another app link.
- **Quick actions on Home are the phase's tabs and All sections** until the essential pages (pay, report, packages, contacts) exist.
- Tips for the tab pages are keyed by tab key (`<phase>-<tab>`), because a preview's page key cannot be known from the address alone; `useRouteFocus` has no hook test (the project tests in a node environment); its parts are covered by `scrollMemory.test.ts`.
- Checkpoint for you: reset the database (CL2 seed), run the API, sign in as each of the six, confirm six different navigations, the sign-in mismatch message with a staff account, the install prompt and the look in all three themes.

**CL2 (backend and database; nothing compiled or run by Claude; `npm run db:check`, `api:check` and `api:gen:check` pass).**
- Schema (`db/01-schema.sql`): `RESIDENT` in the three domain checks (an existing database has them widened in place when the script is run again), `app.ResidentProfile` (one user, one resident account, demo offsets or real dates, last-seen phase), `app.ResidentMilestone`, `app.fnResidentSelf`. The profile has no `PublicId`: no route addresses it.
- Seed `db/seed/09-living.sql` (also in `run-all.sql` and `reset-db.ps1`): `LIVING.USE`, the `RESIDENT` role, its domain permission (the only one the domain holds, and no other domain holds it), six residents (Maya, Jordan, Priya, Mateo, Chloe, Sam) on Harborstone accounts `RA-E-001-00001` to `00006`, timelines as day offsets from today. `02-verify.sql` checks six residents, no `LIVING.*` outside the domain, no other permission inside it, timelines in order and all six phases covered.
- Server: `Domain/LivingStageRules.cs` (pure: `Resolve`, `PlanNext`, `Apply`; `LivingStageParameters` are untuned starting values), `Domain/LivingStageCatalog.cs` (tabs and pages per phase, catalogue version 1), `Data/LivingStore.cs`, `Services/LivingService.cs`, `Endpoints/LivingEndpoints.cs`, `Contracts/LivingContracts.cs`.
- Endpoints (all `LIVING.USE`, none takes an identifier): `GET /living/me`, `POST /living/me/phase-seen`, `POST /living/demo/next-phase` (`Living:DemoControls`, audited as `LIVING_DEMO_NEXT_PHASE`; 404 when off, 403 for a non-demo resident, 409 in the last phase). Sign-in now returns `user.accessDomain` so a sign-in page can send someone to the right product.
- The boundary: `PermissionFilter` now loads the caller and refuses a resident on every endpoint that is not all `LIVING.*` (including the "any signed-in person" ones) and refuses anyone else on a `LIVING.*` endpoint, on top of the domain permission table. When CL3 needs a shared endpoint for residents (for example `/me/preferences`) it is marked explicitly.
- Tests: `LivingStageTests.cs` (rules, boundaries, every seeded timeline walked to move-out, catalogue shape), `LivingApiTests.cs` (sign-in domain, own record, phase change flag, a resident refused on eight Insights routes, staff refused on all three Living routes, route-table guards), `FakeLivingStore.cs`.

Changed from the plan:
- `POST /living/me/phase-seen` was added. "Phase changed" needs somewhere to remember what the resident last saw; CL5 calls it after the introduction.
- Pages carry `availability` (PREVIEW or PLANNED) so the navigation contract is complete before the pages exist. Routes are `/living/<phase>/<tab>[/<page>]` (for example `/living/daily/pay`), because two phases each have a Roommates tab. Tab keys are `<phase>-<tab>`.
- Move-out stays the phase after the deposit is settled (nothing follows it); the plan's "until the deposit is settled" is read as "no later phase". Move-out and renewal apply only once the resident has moved in. `Living:DemoControls` is on in `appsettings.json` because the shipped configuration is the demonstration; a real deployment sets it to false.
- Documents: OpenAPI, API reference, `docs/demo-accounts.md` and a resident-records section in `docs/data-classification.md` are updated. No `docs/kpi-fixtures.md` entry is needed (no metric).

**CL1 (front end only; verified with `npm run test`, `lint`, `npx tsc -b`, `npm run build`; not checked in a browser).**
- `shared/product/`: the brand table (`product.ts`, `productForPath`), `productLogos.ts`, `useProduct`, `useProductHead` and `ProductHead` (sets `data-product`, theme colour and the manifest link from the address).
- `Logo`, `Splash` and `pageTitle` take the product; Insights renders as before.
- Hudson: `hudsonPoses.ts`, `hudsonUrls.ts`, `companionPoses.ts` (15 semantic poses mapped to Hudson and to the owl) and `Companion`; `hudsonPoses.test.ts` keeps the list in step with the folder. The round logo `campus-living.webp` is not a pose.
- `features/launcher/` (`domain/launcher.ts` holds the specified words, a test keeps them exact; `ui/Launcher.tsx`; `styles/launcher.css`). The launcher is statically imported, not lazy, because it is the first page.
- Route table: `app/routes/productRoutes.ts` (`signedOutRoute`, `signedInRedirect`, tested), `SignedOutPage`, `ProductRedirect`. Signed out: `/` launcher, `/sign-in` Insights sign-in, `/living/sign-in`, any unknown Living address to Living sign-in, any other to the launcher; both About sites stay open. The About site's sign-in buttons and Try as now lead to `/sign-in`. A signed-in person on a sign-in page or the other product's address is redirected.
- Living placeholders: `features/living/ui/LivingSignIn.tsx` (six disabled demonstration residents from `domain/livingAccounts.ts`, Learn More, Reset Demonstration) and `LivingAbout.tsx` (a short stand-in until CL6).
- Colour: navy overrides under `data-product='living'` in `themes.css`, standard contrast only (high contrast is already pure navy in both products); `resolvePalette` takes the product and `contrast.test.ts` checks every pair for Living in light and dark.
- Install: `public/living.webmanifest` (scope and id `/living/`), icons `public/living-icon-192|512.webp`, precached through `pwa.config.ts`; `gates/pwa.test.ts` checks it.
- Boot splash made brand-neutral (a ring and the bars), as D3 recommended.

Changed from the plan: the Living manifest uses the WebP marks because the maskable PNG icon and the Apple touch icon are still not delivered (section 9). "Remember my choice" (D2) is not built; the launcher always asks. Two route-scanning tests (`winston.test.ts`, `tipRules.test.ts`) now skip the sign-in and Living redirect routes, which are not pages.

**CL7 (built; front end verified with `npm run test`, `lint`, `npx tsc -b`; nothing .NET compiled or SQL run by Claude).**

- Permissions `RESIDENTCOMMS.READ` (property, regional and leasing managers, COO, executive) and `.SEND` (property and regional managers, COO). Page `/resident-comms` (`features/residentcomms/`), `GET /resident-comms`, preview, send, decision, withdraw, `/dashboards/resident-comms`, Home board widgets, Winston page, tips and quick task.
- Four exception rules (`RESIDENT_REQUESTS_OVERDUE_ABOVE`, `RESIDENT_DISPUTES_ABOVE`, `RESIDENT_LOW_PULSES_ABOVE`, `RESIDENT_URGENT_UNANSWERED_ABOVE`), seeded as `RULE-RESCOM-001..004`; `app.ResidentBroadcast` and `db/seed/11-resident-comms.sql`. Fixture: `docs/kpi-fixtures.md` section 43.
- **Changed from the plan:** no third approval permission (the approver is another `.SEND` holder who is not the requester); the rules raise exceptions of type OTHER; staff send only notice, request and acknowledgement templates, and a notice may carry one day; every send, including direct ones, is recorded in `app.ResidentBroadcast`, with no stored link from a touchpoint to its broadcast.
- **Not built:** the reminder and expiry job (`SilenceStep`, `ReminderDue` stay unapplied), staff approval of extension requests (still granted at once), and a SQL fixture file.
