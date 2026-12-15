# Campus Ecosystem: four more sub-apps beside Insights and Living

Plan for adding **Campus Family**, **Campus Crew**, **Campus Leasing** and **Campus Connect** to the app family, served from the same app and API as Campus Insights and Campus Living. Like everything here it is a standalone demonstration over entirely fictional synthetic data. Format follows the other plans (`docs/campus-living-plan.md`).

Sources: `docs/Campus_Ecosystem_Constituent_Audience_Expansion_Proposal.md` (the proposal; section numbers below are its) and the request that started this plan (names, taglines, slogans and closing lines, quoted in section 3).

## Status

| Phase | Scope | Status |
| --- | --- | --- |
| CE0 | This plan | Written, awaiting review |
| CE1 | Product registry grown from two products to six; the choose-your-app page shows six cards; each product has its address space, install manifest, theme hook and placeholder art (front end only) | Built, front end only, awaiting your check in a browser (verified with test, lint, tsc, build, contrast) |
| CE2 | Placeholder apps: one shared constituent shell, a preview sign-in with demonstration profiles, a Home and one placeholder page per tab for each of the four (front end only) | Built, front end only, awaiting your check in a browser (test, lint, tsc and build pass) |
| CE3 | Polish and handover: install check, About "Campus ecosystem" page, art swap checklist, gates and coverage table (front end only) | Built, front end only, awaiting your check in a browser (test, lint, tsc and build pass) |
| CE4 | Constituent identity foundation: access domains, organizations, relationships, invitations, audience policy, real sign-in replacing the preview (schema, seed, API) | Built (front end checked with test, lint, tsc, build, api and db checks; awaiting your database step and `dotnet` run) |
| FAM1 | Campus Family invitation and activation (section 6) | Built (front end checked with test, lint, tsc, build, api and db checks; awaiting your database step and `dotnet` run) |
| FAM2 | Guarantor task centre (section 6) | Built (same checks; awaiting your database step and `dotnet` run) |
| FAM3 | Money (section 6) | Built (same checks; awaiting your database step and `dotnet` run) |
| FAM4 | Move-in support and notices (section 6) | Built, awaiting your schema re-run, seed 19 and `dotnet` run |
| CRW1 | Vendor directory and identity (section 7) | Built, awaiting your schema re-run, seed 20 and `dotnet` run |
| CRW2 | Work queue (section 7) | Built, awaiting your schema re-run, seed 21 and `dotnet` run |
| CRW3 | Field execution (section 7) | Built, awaiting your schema re-run, seed 22 and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CRW4 | Completion review and rework (section 7) | Built, awaiting your schema re-run, seed 23 and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CRW5 | Turn crews (section 7) | Built, awaiting your schema re-run, seed 24 and `dotnet` run (front end checked with test, lint, tsc, build, api and db checks) |
| CRW6 | Campus Crew, step by step (section 7) | CRW6a built, awaiting your `dotnet` run; CRW6b built (registry entries CRW-001..007 and monitor OPS-006) and CRW6c built (monitors OPS-007..012, CRW-004 chart and playbooks, vendor directory screen), awaiting your database step and `dotnet` run |
| CRW7 | Campus Crew, step by step (section 7) | Not started |
| LSG1 | Campus Leasing public property content and lead capture (section 8) | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your schema re-run, seed 25 and `dotnet` run |
| LSG2 | Campus Leasing availability and rent with freshness (section 8) | Built (front end checked with test, lint, tsc, build, api checks), awaiting your `dotnet` run; no database step |
| LSG3 | Campus Leasing approved answers and hand-off to a person (section 8) | Built, awaiting your schema re-run and `dotnet` run |
| LSG4 | Campus Leasing staffed tours (section 8) | Built, awaiting your schema re-run, seed 26 and `dotnet` run |
| LSG5 | Campus Leasing prospect verification, saved choices, application hand-off and Campus Living invitation (section 8) | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your schema re-run, seed 27 and `dotnet` run |
| LSG6 | Campus Leasing funnel measures and staff records (section 8); roommate exploration stays Planned | Built (front end checked with test, lint, tsc, api and db checks), awaiting your schema re-run, seed 28 and `dotnet` run |
| CON1 to CON6 | Campus Connect, step by step (section 9) | Not started |
| CE5 | Ecosystem close-out: requirements coverage, accessibility, readiness | Not started |

**The order of work is by your instruction: CE1 to CE3 stand all four up with placeholders first, then CE4, then each app one at a time.** CE1 to CE3 are front end only, so they are checked with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build`; no `dotnet` run and no SQL are needed until CE4.

Out of scope, as with Campus Living: Mycroft, Winston and Hudson as conversational assistants. Each app has a named slot for them (section 11). Hudson's and the owl's **artwork** is in scope. Also out of scope because the request does not name it: the proposal's Campus Living Staff Mode (CAs and RAs). It stays a recorded later wave (section 12).

## 1. Summary

1. **Four products, each under its own address.** `/family/*`, `/crew/*`, `/leasing/*`, `/connect/*`, exactly the way `/living/*` works today. The URL carries the product, so a QR code, a deep link, an install manifest and a route test all work with no conditionals sprinkled through the Insights shell. Insights routes do not move (a test checks none of them starts with a new prefix).
2. **Stand up first, with the real structure.** The first three phases build the part that is the same for every app (registry, launcher, shell, sign-in page, About stub, install manifest) and put a clearly labelled placeholder behind every tab, so you can walk the flow: choose app, sign in as a demonstration profile, land on Home, tap every tab, come back to the chooser.
3. **Placeholders are honest.** A placeholder page says what the page will do, which proposal section it comes from, and which phase builds it. It carries a **Preview** or **Planned** label, like the Living pages that are not built. It holds no fake figures that look real.
4. **Preview sign-in, no server yet.** Until CE4, signing in to one of the four is a client-only "demonstration profile" walk-through: no token, no API call, no data (section 4). CE4 swaps it for real accounts behind the same page.
5. **Share the code, separate the audience.** The apps share the design system, a generic constituent shell and the sign-in form. Each gets its own navigation, permissions family, install scope and (from CE4) token audience. This is the proposal's central rule (sections 1.3 and 3.3): never one SPA hiding menu items by role.
6. **Placeholder art is Campus Living's.** Every new product uses the Living marks and Hudson poses until your replacements arrive (section 5 lists every file and size to swap).

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Product registry | A union of two ids and one table: name, tagline, slogan, about, sign-in and home paths, theme colour, manifest, companion | `src/shared/product/product.ts` |
| Which product an address belongs to | `/living` and below is Living, everything else is Insights | `productForPath` in `product.ts` |
| Which product an account belongs to | `RESIDENT` domain is Living, every other domain is Insights | `productForDomain` in `product.ts`; the sign-in check `src/shared/auth/httpProvider.ts:103-108` is a two-way comparison |
| Marks | One 512 px and one 192 px image per product, chosen in one table | `src/shared/product/productLogos.ts`, `src/shared/ui/Logo.tsx` |
| Head, theme colour, manifest | `data-product` on the html element (Living only), `theme-color`, manifest link swapped | `src/shared/product/useProductHead.ts`, `public/living.webmanifest` |
| Colour | Living tokens under `:root[data-product='living']`; the contrast test resolves them by product | `src/styles/themes.css:199-213`, `src/shared/design/palettes.ts:26-31` |
| Companion | Owl for Insights, Hudson for Living, semantic poses | `src/shared/ui/Companion.tsx`, `companionPoses.ts`, `hudsonUrls.ts` |
| Choose-your-app page | Two cards from a data table (words fixed by a test), signed out at `/` | `src/features/launcher/domain/launcher.ts`, `ui/Launcher.tsx`, `src/styles/launcher.css` |
| Signed-out routes | `/` launcher, `/sign-in`, `/living/sign-in`; any other `/living/*` goes to Living sign-in, anything else to the launcher | `src/app/routes/productRoutes.ts`, `SignedOutPage.tsx` |
| Signed-in routes | A resident gets `LivingApp`; everyone else gets the Insights shell; About sites sit beside both | `src/app/App.tsx:40-60`, `LivingApp.tsx` |
| Living sign-in | Mark, form, six one-tap demonstration residents, Learn More, Reset Demonstration | `src/features/living/ui/LivingSignIn.tsx`, `src/shared/living/livingAccounts.ts` |
| Living frame | Top bar, bottom tabs, desktop rail, route focus, display controls, help | `src/features/living/shell/LivingShell.tsx`, `src/shared/hooks/useRouteFocus.ts`, `src/shared/ui/DisplayControls.tsx` |
| Living About site | One layout drawing both sites from a `SiteConfig` | `src/features/about/domain/siteConfig.ts`, `features/about/living/` |
| Access domains (server) | EMPLOYEE, INVESTOR, UNIVERSITY_PARTNER, PLATFORM_ADMIN, RESIDENT; a trigger and `app.AccessDomainPermission` keep each domain to its own permissions; `PermissionFilter` keeps residents off non-`LIVING.*` endpoints | `app.trgUserRoleDomain`, `Domain/AccessRules.cs`, `Domain/LivingStageCatalog.cs` |
| Assets | Living marks `campus-living-512.webp` and `campus-living-small.webp`; install icons `public/living-icon-192.webp` and `-512.webp`; 16 Hudson poses in `src/assets/hudson/`; About logos including `parents-guarantors-logo.webp`, `maintenance-logo.webp`, `move-in-logo.webp` | `src/assets/`, `public/` |

What this means: the registry, route table, sign-in check, head hook, palettes and companion all assume exactly two products. CE1 turns each of those from a two-way test into a lookup, which is the real infrastructure work. The pages are then cheap.

## 3. The four products (names and words as you gave them)

| | Campus Family | Campus Crew | Campus Leasing | Campus Connect |
| --- | --- | --- | --- | --- |
| Id and address | `family`, `/family` | `crew`, `/crew` | `leasing`, `/leasing` | `connect`, `/connect` |
| Tagline | PEACE OF MIND, SIMPLIFIED | PROPERTY OPS, SIMPLIFIED | FINDING YOUR PLACE, SIMPLIFIED | PARTNER INSIGHT, SIMPLIFIED |
| Slogan | Connected. Informed. Assured. | Tap. Complete. Done. | Browse. Tour. Apply. | Align. Govern. Report. |
| Closing line | From move-in day to milestones. From milestones to peace of mind. From peace of mind to home. | From walk-throughs to work orders. From work orders to fixes. From fixes to five-star living. | From live availability to tours. From tours to your application. From application to home. | From shared metrics to clarity. From clarity to alignment. From alignment to student success. |
| Who | Guarantors, authorized payers, family (proposal 5) | Vendors, contractors, turn crews (6) | Prospects, applicants, touring families (8) | University and P3 partners (7) |
| Relationship to Living | A contained expansion: Living's design and, later, its resident link (proposal 1.2, 1.4) | Separate field app | Public-first funnel that converts into Living onboarding | Separate partner portal over curated Insights data |
| Companion (placeholder) | Hudson, waving | Hudson, maintenance | Hudson, keys | Hudson, calendar |
| First-version scope (proposal 14) | Guarantor tasks and move-in (section 6) | Dispatch and turn execution for a narrow cohort, no invoices or door credentials (section 7) | Discovery, availability, tour and application hand-off (section 8) | Aggregate scorecards, obligations, evidence; no resident-level data (section 9) |

Two things to confirm, because the words and the proposal pull slightly apart (decisions D3 and D4):

- **Campus Leasing's words were revised by you** to a prospect's view (FINDING YOUR PLACE, SIMPLIFIED; Browse. Tour. Apply.), which settles decision D3: it is the prospect app.
- **Campus Family is a card of its own on the chooser, but a Living workspace in the proposal** (section 1.2). I treat it as its own address and brand over Living's shared design and, in CE4, a link to the resident's record through an explicit relationship. It is not a role flag inside Living.

### What changed from the plan in CE1

- The chooser has no group headings. Each card carries a small audience label instead ("For families and guarantors") plus a **Preview** badge; the grid is 1, 2 or 3 columns by width.
- `productForDomain` maps FAMILY, VENDOR and PROSPECT now (no such accounts exist yet) but **not** UNIVERSITY_PARTNER, so existing partner accounts still sign in to Insights until decision D6 is settled.
- Every address under `/family`, `/crew`, `/leasing` and `/connect` (including `/X/sign-in`) shows one shared start page (`features/constituent/ui/ProductStart.tsx`: mark, words, Preview banner, Choose another app). CE2 replaces it with the placeholder app. The four are mounted in `app/PreviewProductRoutes.tsx`, beside the About sites in all three router branches.
- Guard: `src/gates/ecosystem.test.ts`. The brand table has `preview` and `placeholderArt` flags per product. Art lives in `productLogos.ts` (swap the Family, Crew, Leasing and Connect entries and the `public/<id>.webmanifest` icons; then clear `placeholderArt`).

### What was built in CE2

- `features/constituent/`: `domain/apps.ts` (the four apps as data: tabs, pages, profiles, words), `domain/preview.ts` (the preview session, session storage only), `shell/ConstituentShell.tsx`, `ui/ConstituentApp.tsx` (one lazy chunk for all four, routes `sign-in`, `about`, Home, `me`, `:tab`, `:tab/:page`), `ConstituentSignIn`, `ConstituentAbout`, `ConstituentHome`, `ConstituentMe`, `ConstituentTabPage`, `PagePlan`. The CE1 start page is gone.
- A tab the profile cannot reach shows on Home as a locked card and opens a "Not available to you" page that says why (Family emergency contact, Crew technician, Connect facilities representative, Leasing visitor on Apply).
- Campus Leasing opens without sign-in as a Visitor; Verified prospect is the second profile. Leasing's Home tab is labelled Browse (words revised to "FINDING YOUR PLACE, SIMPLIFIED", "Browse. Tour. Apply.").
- Tests: `apps.test.ts` (data integrity, relationship rules, no real names), `preview.test.ts`, and the ecosystem gate now scans the whole constituent folder for API, auth and direct storage use.
- Not done, by design: first-visit introductions and the About "ecosystem" page (CE3).

### What was built in CE3

- First-visit introduction at `/<app>/welcome` for a chosen profile (`ConstituentWelcome`, `ConstituentIntroGate`, seen flags per app and profile in `shared/welcome/constituentIntro.ts`, device storage, cleared by Reset Demonstration). Leasing's default visitor is never interrupted.
- About "Ecosystem" page at `/about/ecosystem` (between Roles and What's Next): `domain/ecosystem.ts`, `ui/EcosystemPages.tsx`, `ecosystem.test.ts`. Each app carries a Build label (the four are Partly built: placeholder pages only).
- Art swap check: the ecosystem gate now requires a product's `placeholderArt` flag to be true exactly while it uses Campus Living's marks, so replacing art without clearing the flag (or the reverse) fails the test. To swap: edit the product's entry in `productLogos.ts`, its `public/<id>.webmanifest` icons, then clear `placeholderArt` in `product.ts`.
- Install check: the gate already verifies each manifest's name, scope, id, start URL and icon files.
- `docs/ecosystem-coverage.md`: every proposal capability against its phase, and the Appendix C list per app (none ticked yet).
- Not done: the About page is a single page, not a full site per app (a fuller About site follows when each app is built).

## 4. How the placeholder phase works (CE1 to CE3)

### 4.1 Sign-in without a server: demonstration profiles

Each app has a sign-in page built from the Living one (one shared form component, one list of demonstration profiles per app). Choosing a profile enters a **preview session**:

- It is a small in-memory store (a `Set` of the product ids entered, with the chosen profile code), kept for the browser tab through `deviceStorage` session storage so a refresh does not throw you out while you are looking around. It is never a token, never sent anywhere and cannot reach an API. It is not `useSession()`.
- A page in preview says so in the top bar ("Preview: placeholder pages") with a Leave preview button that returns to the chooser.
- The four apps are mounted **beside** the About sites in every router branch (signed out, Insights and Living), so you can open them from the chooser and from an Insights session without signing out. A guard test checks the constituent code imports no API client and no `fetch`.
- Is this the "in-browser mock API" CLAUDE.md forbids? No: nothing is stored or calculated, there is no data layer, and it is the same kind of made-up, labelled content the About pages already hold. It is temporary scaffolding that CE4 deletes (decision D1).

Demonstration profiles (the codes are used again by the CE4 seed):

| App | Profiles |
| --- | --- |
| Family | Guarantor; Authorized payer only; Emergency contact only (this one deliberately sees almost nothing, to show "a relationship, not a label") |
| Crew | Vendor administrator; Dispatcher; Field technician |
| Leasing | Visitor (no account; the app works without signing in); Verified prospect |
| Connect | Housing director; Facilities representative |

### 4.2 The shared constituent shell

One `ConstituentShell` draws every one of the four, driven by a typed per-app definition (`features/constituent/domain/apps.ts`, framework-free): tabs, each tab's pages, the profiles, the placeholder words. A new app or tab is data. It copies Living's frame (top bar with the mark, bottom tab bar on phones, left rail from 1024px, route focus, Display controls, Help) and reuses `useRouteFocus`, `DisplayControls` and `Companion`. Before building, read `LivingShell.tsx` and follow its pattern, as CLAUDE.md asks.

Routes for each app `X`: `/X` (Home), `/X/sign-in`, `/X/welcome` (short introduction, in CE3), `/X/:tab`, `/X/:tab/:page`, `/X/me`, `/X/about/*` (one-page Learn More in CE2, a full site later), `/X/*` not found.

### 4.3 The placeholder page

One component, `PlaceholderPage`, draws every unbuilt page: title, one sentence on what the page is for, a short "Will let you" list (from the proposal), a Companion pose, the label (**Preview** or **Planned**), the build phase that delivers it (for example "FAM2") and a link to the proposal section in the About ecosystem page. A test fails if a page in an app definition lacks any of these. Some pages are more than blank: Home shows the tab cards, and Me shows the profile, workspace, Display controls and Leave preview, because those are real shell parts that do not change when data arrives.

### 4.4 What each app shows (the walk you will do)

**Campus Family** (tabs: Home, Money, Documents, Move-in, Me). Home: the relationship banner ("You are a guarantor for one resident"), then task cards. Money: charge and payment hand-off placeholder. Documents: guaranty status, insurance upload placeholder, sign placeholder. Move-in: arrival instructions, parking, checklist, emergency notices. Me: relationship and permissions explained, communication preferences placeholder. The emergency-contact profile sees only Home, Move-in notices and Me, and the missing tabs show why (relationship-specific access).

**Campus Crew** (tabs: Home, Jobs, Turns, Invoices, Me). Home: today's jobs and a compliance banner. Jobs: queue, job detail with accept or decline, checklist, evidence, exception reasons. Turns: crew batches, day schedule, rework. Invoices: planned only, labelled "not in the first version". Me: worker, company, compliance documents. Technician profile does not see Invoices or company pages.

**Campus Leasing** (tabs: Explore, Tour, Ask, Apply, Me). Opens without signing in. Explore: search by university and move-in date, property and floor-plan placeholders with an "as of" line. Tour: booking placeholder, self-guided tour shown as Planned. Ask: Q&A placeholder with a human hand-off button. Apply: saved choices and hand-off. Me: asks to verify (this is where "Verified prospect" differs from "Visitor").

**Campus Connect** (tabs: Overview, Obligations, Projects, Reports, Me). Overview: agreement and scorecard placeholders. Obligations: register, calendar, evidence. Projects: milestones and decision log. Reports: evidence room, published packs. Me: organization, agreement scope and access review date. It uses the wider desktop layouts first, since partners work at a desk, and still works on a phone.

## 5. Placeholder art and the swap list

Placeholder rule: every new product reuses Living files, **referenced from one table each**, so tomorrow's replacements are file drops plus, at most, one line.

| Use | Placeholder (existing file) | Replacement you will provide | Where it is wired |
| --- | --- | --- | --- |
| Product mark, page size | `src/assets/campus-living-512.webp` | `campus-family-512.webp`, `campus-crew-512.webp`, `campus-leasing-512.webp`, `campus-connect-512.webp` | `src/shared/product/productLogos.ts` |
| Product mark, corner size | `src/assets/campus-living-small.webp` | `<app>-small.webp` (192 px) | same table |
| Install icons | `public/living-icon-192.webp`, `-512.webp` | `public/<app>-icon-192.webp`, `-512.webp` (and a maskable one if wanted) | `public/<app>.webmanifest`, `pwa.config.ts` includeAssets |
| Companion poses | Hudson poses (`waving`, `maintenance`, `keys`, `calendar`) | A companion set per app, or Hudson kept | `src/shared/ui/companionPoses.ts`, a per-product table in `Companion.tsx` |
| Chooser card art | The product mark above | Same file | `launcher.ts` / `Launcher.tsx` |
| About logos | Existing `parents-guarantors-logo.webp` and `maintenance-logo.webp` are available but unused until you decide | n/a | `features/about/` |

The registry carries a `placeholderArt: true` flag per product; CE3's check lists every product still on it, so nothing ships on borrowed art unnoticed. Replacing art does not change a size or a name, only the file (web format, transparent, as the existing marks).

Colour: the four use the Living tokens for now (`:root[data-product='family']` and the others are added to the same selector list in `themes.css`, so the contrast test covers them). Each can take its own accent later without touching a screen (decision D5).

## 6. Campus Family: step by step (proposal section 5)

Principle: **permission is a relationship, not a label** (2.3, 5.5). A guarantor sees guarantor things; an authorized payer sees charges; an emergency contact sees emergency notices; none of them sees the resident's service history, messages or community. Resident privacy is the default.

| Phase | Scope |
| --- | --- |
| FAM1 | **Invitation and activation.** A guarantor relationship (seeded as coming from the lease record) produces an invitation; the invitee verifies (simulated email and phone, nothing sent), makes their own account (never the student's), reviews the exact relationship and permissions, accepts. Revoke and expiry. Support view for authorized staff (audited). Needs CE4 |
| FAM2 | **Guarantor task centre.** Obligations and deadlines per relationship; document and insurance status; upload of proof of insurance for those allowed; "sign" only for a designated signer, shown as a simulated e-sign hand-off (the demo never connects to a provider) |
| FAM3 | **Money.** The charges the person may see and a **simulated hosted payment hand-off**; confirmation shown from the (seeded) authority; plain-language statement explainer; no shadow ledger and no card or bank fields anywhere |
| FAM4 | **Move-in support and notices.** Arrival instructions, parking and loading, appointment where the resident has shared it, guarantor checklist, property emergency notices; separate notification preferences (financial, document, move-in, emergency), with a delivery log of what would be sent. Resident-controlled sharing of selected updates (5.4 D) is a recorded decision first, not built here (needs resident research and privacy review, 5.11) |

Insights side (5.8): Mycroft-style exceptions for guarantor tasks near a deadline and failed invitations, aggregate task completion on a dashboard, and an audited staff support view. Family contact details and payment status are shown only to authorized finance and leasing roles. Success measures are in 5.9; the demo records counts only.

Data: `app.GuarantorRelationship` is a kind of `app.Relationship` (CE4); `app.FamilyTask`, `app.FamilyDocument` (a reference code and status, never the document), `app.FamilyNotificationPref`. Resident accounts are codes and units, never names.

## 7. Campus Crew: step by step (proposal section 6)

Principle: a separate mobile-first field app, **not** a vendor persona inside Insights. A vendor company has one relationship; each worker sees only assigned jobs and windows. No resident names or phone numbers by default.

| Phase | Scope |
| --- | --- |
| CRW1 | **Vendor directory and identity.** Organizations, categories, approved property coverage, worker roster, vendor roles (administrator, dispatcher, supervisor, technician, invoice submitter), suspended and expired states that block new assignments. Needs CE4 |
| CRW2 | **Work queue.** Assigned jobs from a seeded work-order overlay (work orders are read from `dw`, assignments and acceptance are `app.*`, as `app.WorkOrderTriage` does today); accept or decline with reason; clarification messages with the property team |
| CRW3 | **Field execution.** Job detail, checklist, arrival and completion, exception reasons (no access, wrong scope, parts delay, unsafe), materials and labour lines, **evidence as a sample picker** (as Living's photo inspection, decision D4 there) |
| CRW4 | **Completion review and rework.** The property reviews in Insights (a new queue in Facilities) and accepts, rejects or asks for rework; status changes by overlay, never by writing `dw`. **Built:** `app.CrewJobReview` (one row per decision, with a fixed reason; history kept), `Domain/CrewReviewRules.cs`, `Data/CrewReviewStore.cs`, `Services/CrewReviewService.cs`, `GET /facilities/crew-reviews` (`OPERATIONS.READ`) and `POST /facilities/crew-reviews/{jobId}/decision` (also `TURNS.WORK`), scoped by `app.fnAllowedProperty`; a rework puts the visit back on site and the vendor hands it over again (at most two sends back, then accept or reject); the vendor's job shows the property's decision in plain words; client `features/facilities/ui/CrewReviewScreen.tsx` at `/crew-review` (linked from Facilities). Changed from the plan: no new status on the visit (a rework reuses ARRIVED), and no vendor-visible reviewer or comment text (fixed reasons only). |
| CRW5 | **Turn crews.** Batches by property, building, floor, phase; crew lead; day schedule; unit readiness and rework queue; capacity and progress; ties to the existing turn board (`Metrics/TurnRisk.cs`, OCC-010) **Built:** `app.CrewBatch` (one crew lead, one floor of one building at one property, one phase of REPAIR, PAINT, CLEAN or FURNISH, one day) and `app.CrewBatchUnit` (PENDING, DONE or REWORK with a fixed reason), `Domain/CrewBatchRules.cs` (pure; untuned limits of 12 units a batch, 8 a day for a lead, 14 days ahead), `Data/CrewBatchStore.cs`, `Services/CrewBatchService.cs`, `Endpoints/CrewBatchEndpoints.cs` (`GET|POST /crew/batches`, `PUT /crew/batches/{batchId}/units/{turnId}`, `CREW.USE`; `GET /facilities/crew-batches`, `OPERATIONS.READ`); only a dispatcher, supervisor or administrator plans, the lead or a manager marks units, a technician sees the batch they lead (the Technician profile now reaches Turns, Day schedule only); readiness is read from the turn board (`app.TurnBoardItem`) and a batch never moves a turn; client `features/constituent/ui/CrewBatches.tsx` (Crew Turns) and `features/facilities/ui/TurnCrewsCard.tsx` (on Crew review, no worker named); seed `24-crew-batches.sql`; fixtures section 54e. Changed from the plan: no sign-off step (the property's stage, not a crew's), and capacity is the lead's day, not a stored batch size. |
| CRW6 | **Insights value.** Vendor scorecards, first-time-fix, rework, SLA breaches, acceptance time, evidence completeness, compliance expiry as KPI-dictionary entries with fixtures, and monitor rules (the existing Mycroft framework). Vendor sees only their own metrics **Partly built (CRW6a):** `Metrics/CrewPerformance.cs` (pure; CRW-001..007: acceptance time, decline rate, first-time fix, rework rate, late finish, evidence completeness, compliance expiry; ratios of sums, UNAVAILABLE never 0; untuned 90-day window, 30-day expiry warning, 5-job small sample), `Data/CrewPerformanceStore.cs`, `Services/CrewPerformanceService.cs`, `Endpoints/CrewPerformanceEndpoints.cs` (`GET /analytics/crew/performance`, `OPERATIONS.READ`, scoped by `app.fnAllowedProperty`; `GET /crew/performance`, `CREW.USE`, own company, manager roles only); client `shared/ui/CrewScorecards.tsx`, `features/facilities/ui/CrewPerformanceCard.tsx` (Crew review) and `features/constituent/ui/CrewOwnPerformance.tsx` (vendor Me); fixtures section 54f. **Built (CRW6b):** CRW-001..007 are in `MetricRegistry`, the KPI dictionary and seed 01 (domain FACILITIES, owner FACILITIES), and monitor OPS-006 (`Mycroft/Rules/CrewRework.cs`, `OPS006_CREW_REWORK`, Mycroft metric `CREW_REWORK_SHARE`, linked to CRW-004) flags a property whose share of reviewed crew jobs sent back for rework is well above the scope's ratio of sums (untuned ladder 15/25/40 points, at least 8 reviewed jobs; counts only, no company or worker named); fixture section 54g. **Built (CRW6c, awaiting your database step and `dotnet` run):** monitors OPS-007..012 for CRW-001, 002, 003, 005, 006 and 007 (one evaluator `OPS007_CREW_MEASURE`, `Mycroft/Rules/CrewMeasures.cs`, Mycroft metric `CREW_MEASURE_GAP`; each compares a property with the scope's ratio of sums), the `crew-rework-heat` chart on Facilities carrying CRW-004, condition kind `CREW_REWORK` with three playbooks (seed 14) and the Campus Crew companies and workers directory on the Access screen (`features/access/ui/VendorDirectory.tsx`; suspend or reinstate, audited); fixtures section 54h. **Still not built:** an outcome check for OPS-006 (`CanWatch` stays pace-gap only, and the chart says so); SLA breach is the booked day, not a contract term; monitors compare properties with their scope, not with a contract. |
| CRW7 | **Later, only when earlier waves are proven (14.7):** invoice submission and AP status (a submission never approves or pays), time-bound access credentials from a simulated access provider (no permanent unit PINs), manual fallback always visible |

The first version excludes invoices and door credentials, as the proposal advises. Both are shown as Planned in the placeholder app.

## 8. Campus Leasing: step by step (proposal section 8)

Principle: **a prospect is not a resident**. Public-first funnel with its own identity (a lead, verified when it saves or submits), not a resident app with hidden menus.

| Phase | Scope |
| --- | --- |
| LSG1 | **Public property content and lead capture.** Properties, floor plans, amenities from the synthetic portfolio, with no sign-in; lead form with consent and follow-up preference; rate limits and a bot check (simulated); duplicate lead rule **Built:** `app.LeasingListing`, `app.LeasingAmenity` (13 fixed codes) and `app.LeasingLead`, seed `25-leasing-content.sql`; `Domain/LeasingLeadRules.cs` (pure: validation, consent version `LSG-CONSENT-1`, the simulated bot check `LeadChallenge` = a signed time token held 3 seconds to 30 minutes plus an empty hidden field, 5 leads a day per email, same email and property within 90 days is one lead), `Data/LeasingPublicStore.cs` (the duplicate and cap rules and the insert in one serializable transaction), `Services/LeasingPublicService.cs`, `Endpoints/LeasingPublicEndpoints.cs` (`GET /leasing/public/properties|properties/{id}|lead-challenge`, `POST /leasing/public/leads`, all anonymous behind the sign-in rate limiter); client `features/constituent/ui/LeasingBrowse.tsx` (Browse: Find a place and Property and floor plans, now live pages) and `domain/leasingBrowse.ts`; fixtures section 55. Changed from the plan: the visitor gets the same words for a new and a repeated lead (so the form never says whether an address was seen), no rent or availability is returned (LSG2), the Me page's verification stays as CE4 built it, and the challenge key is made at start-up unless `Leasing:ChallengeKey` is set. Nothing is sent: it is a demonstration |
| LSG2 | **Availability and pricing with freshness.** Beds by property, floor plan, term and move-in date from the approved availability view, with "as of" and a confidence label; stated as an estimate unless the source says otherwise; never an "all-in" price built from partial parts; waitlist or inquiry when availability is missing. Revenue assumptions never shown | **Built:** `Domain/LeasingAvailabilityRules.cs` (pure, tested: open beds = rentable less signed, never below zero; status OPEN, FEW (1 to 3, untuned), NONE, UNKNOWN; confidence RECENT within 35 days (untuned), OLDER, NO_COUNT; a plan with no beds or no count is UNKNOWN, never 0; property status never says none while a plan is unknown), `LeasingPublicStore.AvailabilityAsync` (read only, no new table: next Fall term of the year after the one in progress, as the pricing page reads it, as of `clock.Today`), `availabilityStatus` on the list and `availability` on the detail (term, "as of" count date, confidence label, per floor plan status, optional count and published rate, rate basis, ASK or WAITLIST); client `LeasingBrowse.tsx` and `leasingBrowse.ts` (an "only places that look open" filter, dated open beds and rent per floor plan, a waitlist heading); fixtures section 56. Changed from the plan: availability is for the next Fall term only (a choice of term or move-in date is not built), the waitlist is the same lead with a different heading (a stored waitlist position needs a schema and stays for LSG5), and rent is the published rate card alone, with no concession, comparison or approved-change rate
| LSG3 | **Questions with a human hand-off.** Fixed approved answers first; a Hudson-derived prospect assistant is a **follow-up request** (like Living's), with the named slot. No promises about availability, discounts or lease terms | **Built:** `Domain/LeasingAnswerRules.cs` (pure, tested: 14 fixed answers under `LSG-ANSWERS-1`, nine topics, a test that no answer holds a promising word; the hand-off check reuses the lead rules and adds a topic and a note of at most 300 plain characters with no email address; untuned 5 questions a day per email), `LeasingPublicStore.AddQuestionAsync` (cap and insert in one serializable transaction), `GET /leasing/public/answers` and `POST /leasing/public/questions` (anonymous, same rate limiter and simulated bot check as a lead), `app.LeasingQuestion` (no seed); client `features/constituent/ui/LeasingAsk.tsx` and `domain/leasingAsk.ts` (Ask tab: Ask a question, Talk to a person, both live); fixtures section 57. Changed from the plan: no search over free text on the server (the client filters the fixed answers by topic and typed words), an answer points to a page by name and never a route, the assistant slot is a named sentence and a `false` flag only, and a question is a separate record from a lead (no merge, no duplicate rule). Nothing is sent and no reply time is promised |
| LSG4 | **Tours.** Staffed tour booking against seeded slots; reminders recorded not sent; no-show; staffed fallback. Self-guided tours stay Planned (needs access-control infrastructure, safety procedure and staff fallback, 8.3 D) | **Built:** `Domain/LeasingTourRules.cs` (pure, tested: weekly windows per property, the bookable times worked out for the 14 days from tomorrow less booked tours, a time is a date plus a property-local "HH:mm" with no slot id, reminders worked out on read from the follow-up choice, a booking changes only while BOOKED and before its day, at most 2 reschedules, 3 bookings a day per email, all untuned), `LeasingPublicStore` (the window, places and daily-cap checks plus the insert or move in one serializable transaction), `LeasingPublicService`, five more anonymous routes (`GET /leasing/public/properties/{id}/tour-slots`, `POST /leasing/public/tours`, `.../tours/{reference}/find|reschedule|cancel`); `app.LeasingTourWindow`, `app.LeasingTourBooking`, seed `26-leasing-tours.sql`; client `features/constituent/ui/LeasingTour.tsx` and `domain/leasingTour.ts` (Tour tab: Book a tour live, Self-guided tour still a plan) and a "Book a staffed tour" link on a property; fixtures section 58. Changed from the plan: times are worked out from weekly windows instead of stored dated slots (so they follow the demonstration date and never run out), a booking is held by its reference and the email it was made with (no account and no verification; that stays with LSG5), reminders are shown and not stored, and **no-show cannot be recorded yet**: the status exists (ATTENDED, NO_SHOW) and a passed BOOKED tour reads as "the time has passed", but no staff screen sets it (it comes with the LSG6 funnel measures). S-004 has no windows on purpose, to show the staffed fallback (ask a person about a visit) |
| LSG5 | **Application hand-off and onboarding bridge.** Includes the Me page's contact choices and simulated verification deferred from LSG1 (see the note below this table). Saved choices, source attribution kept, a simulated hand-off to the application system; when a lease and resident record exist the bridge issues a Campus Living invitation without re-entering the profile | **Built:** `Domain/LeasingProspectRules.cs` (pure, tested: simulated email or phone verification with a six-digit code shown on screen and only a hash kept, 15 minutes, 5 tries, 5 codes a channel a day; contact choices need consent at `LSG-CONSENT-1`; 5 saved places; one open application; the application system's reports HANDED_OFF to IN_REVIEW, LEASE_SIGNED or WITHDRAWN; source attribution from the oldest linked lead, else DIRECT; all untuned), `Data/LeasingProspectStore.cs` (each write in one serializable transaction), `Services/LeasingProspectService.cs` (audited with codes only), `Endpoints/LeasingProspectEndpoints.cs` (`/leasing/me/prospect|verification|verification/confirm|contact|saved/{propertyId}|application|application/{applicationId}/report`, `LEASING.USE`); `app.LeasingProspectProfile|LeasingVerification|LeasingSavedPlace|LeasingHandoff|LeasingLivingInvitation`, seed `27-leasing-prospect.sql`; client `features/constituent/ui/LeasingProspect.tsx` (a verify card on Me, Apply tab pages Saved choices and Apply, a Save this place button on a property) and `domain/leasingProspect.ts`; fixtures section 59. Changed from the plan: an earlier lead is linked only after the email is verified and is never changed; the simulated application system is a set of buttons on the Apply page (no real system, screening, lease or payment); a lease report issues an invitation **code** that carries first name, property and source, but creates no resident account (that needs a lease and a resident record in the property's own systems, so Campus Living recognising the code is not built); saved places and the choice can be changed but "delete your saved details" is not built; phone verification is offered after the email is verified. LSG6 will count hand-offs against leads and tours |
| LSG6 | **Insights value and optional roommate exploration.** Funnel measures (lead response time, lead to tour, tour to application, availability accuracy, duplicate rate) as KPIs and rules, reusing the existing leasing funnel measures; roommate discovery only after legal and privacy review (8.9) | **Built (funnel measures and staff records only):** `Metrics/LeasingFunnel.cs` (pure, tested: LPF-001 lead response within 24 hours, LPF-002 lead to tour, LPF-003 lead to application, LPF-004 tour to application, LPF-005 tour no-show, LPF-006 duplicate rate, LPF-007 availability freshness; every ratio a ratio of sums, UNAVAILABLE with nothing to divide; untuned `LeasingFunnelParameters`), `Domain/LeasingFunnelRules.cs`, `Data/LeasingFunnelStore.cs` (scope through `app.fnAllowedProperty`; the two writes check scope and state in one statement), `Services/LeasingFunnelService.cs`, `Endpoints/LeasingFunnelEndpoints.cs` (`GET /analytics/leasing/prospect-funnel` `LEASING.READ`; `GET /leasing/funnel/work`, `POST /leasing/funnel/leads/{leadId}/contacted`, `POST /leasing/funnel/tours/{bookingId}/outcome` `LEASING.MANAGE`); new column `app.LeasingLead.ContactedAtUtc`, new permission `LEASING.MANAGE` (employee domain; property manager and leasing manager), seed `28-leasing-funnel.sql`; client `features/performance/ui/ProspectFunnelCard.tsx` in the Funnel section of the leasing view of Performance, `domain/leasingFunnel.ts`; fixtures section 60. **Changed from the plan:** (1) the measures have their own LPF codes and are **not** registry metrics (they read the prospect side's records, not the warehouse), so there is no KPI page, scorecard card, monitor or exception rule for them yet; (2) **availability accuracy is not built**: nothing records how many beds were truly open, so LPF-007 measures freshness of the count and says so; (3) lead response is a share answered within 24 hours (a ratio of sums), not an average time; (4) no-show recording, which LSG4 left out, is now a staff action on the waiting list, and a passed tour is never turned into a no-show by the clock; (5) roommate exploration is **not built** (it waits for the legal and privacy review in 8.9); (6) Mycroft monitors and playbooks for these measures are a follow-up, as CRW6c was for CRW6a.

**Deferred from LSG1 (decision, recorded 15 Dec 2026): the Me page's contact choices and verification.** The plan's app description (section 4.4) has Me ask a prospect to verify, which is what separates a "Verified prospect" from a "Visitor". LSG1 does not build it: its lead form is anonymous and creates no account, so there is nothing for a verification to attach to, and a verification flow plus a link from a lead to a prospect account is a design of its own. It belongs to **LSG5** (saved choices, source attribution and the hand-off), the first step where a prospect saves or submits. At that step: add a simulated email and phone verification (the message shown, nothing sent, as in section 11's FAM1 note), link an earlier lead to the verified prospect by the same email address, and show the follow-up choice and consent version the lead was made under on the Me page. Until then the Me page stays as CE4 built it. The LSG5 row above carries this too.

## 9. Campus Connect: step by step (proposal section 7)

Principle: a **curated partner workspace over approved data products**, not Insights with a filter. It is the most sensitive audience, so its first version is aggregate only and the plan stops for review after CON3.

| Phase | Scope |
| --- | --- |
| CON1 | **Partner, agreement and entitlement model.** Organization, agreement, properties and projects, permitted data products and actions, access review and expiry. Builds on the existing partnership model (`sem.fnPartnershipObligations`, `app.fnAllowedAgreement`) and must not break the Insights Partnerships screens (decision D6) |
| CON2 | **Partner sign-in and a read-only property summary** at the agreed aggregation level; small-number suppression rule (a pure rule with tests) so a small group never identifies a person |
| CON3 | **Scorecards and reporting packages.** Agreed measures with definitions, source notes and refresh dates; packages come from the existing report approval path (`Domain/ReportApproval.cs`), so nothing reaches a partner before a second person approves. **Stop for review here** |
| CON4 | **Obligations and milestones.** Register, reporting calendar, evidence submission, minutes, decisions, remediation, with Campus and partner owners (reuses P3-001 and the partner issues, commitments and packs of Phase 16 E5) |
| CON5 | **Resource and calendar links** shown in Living and Family, from approved links only; **emergency notices relayed** with source, issue time and freshness, always distinct from a service notice; the designated system stays the originator |
| CON6 | **Evidence room, comments and audit.** Approved packs, partner comments and responses, publication and access audit, periodic access review |

Excluded by default, and enforced by a gate test that scans the Connect contracts for them (7.5): conduct logs, wellness or counselling data, academic or disciplinary records, resident rosters, internal financials outside the agreement, internal commentary or assistant conversations, free-text work-order notes. Wording avoids any blanket legal-compliance claim (7.5).

## 10. CE1 to CE3 in detail

### CE1: registry, chooser and plumbing (front end only)

1. **`ProductId`** becomes `'insights' | 'living' | 'family' | 'crew' | 'leasing' | 'connect'`. `Product` gains `kind: 'staff' | 'resident' | 'external'`, `placeholderArt`, and `preview: boolean` (true for the four until CE4). Entries for the four use the words in section 3, `aboutPath: /X/about`, `signInPath: /X/sign-in`, `homePath: /X`, manifest `/X.webmanifest`, theme colour from Living for now.
2. **`productForPath`** becomes a table of prefixes (`/living`, `/family`, `/crew`, `/leasing`, `/connect`), matched on a whole path segment, so `/leasingx` and `/crewing` are Insights. Tests extend `product.test.ts`; add a test that no Insights route starts with a reserved prefix, read from the route table.
3. **`productForDomain`** keeps its meaning (RESIDENT is Living) and gains the four mapping entries for CE4 (FAMILY, VENDOR, PROSPECT, UNIVERSITY_PARTNER). The sign-in check at `httpProvider.ts:103` changes from a two-way comparison to `productForDomain(domain) !== c.product`; `signInErrorMessage` names the right product.
4. **`signedOutRoute`** and `signedInRedirect` become table-driven: each product's sign-in is shown, an unknown address under a product goes to that product's start, and the four preview apps are left alone for everyone (they are not session apps until CE4; CE4 flips them).
5. **`useProductHead`**: `data-product` set for every non-Insights product, manifest link `/<id>.webmanifest`. `themes.css` and `palettes.ts` accept the new ids (Living tokens for all four; the contrast test covers each). `Companion` picks the pose table per product. `Logo`, `Splash` and `productLogos` already key on the id.
6. **Manifests**: `public/family.webmanifest`, `crew.webmanifest`, `leasing.webmanifest`, `connect.webmanifest` (scope and start URL `/X/`, Living icons), `pwa.config.ts` includeAssets, and a check that the service worker's navigation fallback and the `vercel.json` rewrites let `/X/*` reach the app (read both files first; change only what the Living rewrite already shows is needed).
7. **Chooser**: `LAUNCHER_CARDS` grows to six, in the order Insights, Leasing, Living, Family, Crew, Connect (changed after CE3: Leasing second, `LAUNCHER_ORDER`), grouped by a small heading each ("For the team", "For residents and families", "For partners and the field"). Layout: one column on phones, two from tablet, three from desktop width, equal card height; the long Insights and Living cards keep their product lines and the four new ones show name, tagline, slogan, closing line and a **Preview** badge. Each whole card is still one link named by its heading. `launcher.test.ts` keeps the words exact; add a test that every card's `to` is that product's `signInPath`.
8. **Gates**: `src/gates/ecosystem.test.ts` checks the registry, launcher, manifests, icons, palettes and route prefixes agree, and that the constituent code makes no API call.

Done when: six cards on `/`, each leads to a sign-in page (the placeholder one from CE2 until then a stub), an install manifest per product, and tests, lint, tsc and build pass.

### CE2: placeholder apps (front end only)

- **CE2a** the shared parts: `features/constituent/` (`domain/apps.ts`, `domain/preview.ts` for the preview session, `shell/ConstituentShell.tsx`, `ui/ConstituentSignIn.tsx`, `ui/PlaceholderPage.tsx`, `ui/ConstituentHome.tsx`, `ui/ConstituentMe.tsx`, `ui/ConstituentAbout.tsx`), `styles/constituent.css`, lazy screens in `app/screens.ts` (one chunk for the constituent shell, per-app definitions loaded on demand), routes mounted beside the About sites in `App.tsx`. Campus Family goes through it first, end to end.
- **CE2b to CE2d** one definition file each for Crew, Leasing and Connect, then their profiles and page words. Leasing opens its Explore tab without signing in.
- A **tab never leads nowhere**: every tab and sub-page in a definition renders `PlaceholderPage`; a test walks each definition and fails on a page without its words.
- **Accessibility from the start**: skip link, route focus, labelled navigation, keyboard use, reduced motion, the contrast test, no information by colour alone, and `Button` and `LinkButton` with icons from `shared/ui/icons.ts` (with a movement in `styles/motion.css` for each new icon).

Done when you can: pick each app on the chooser, sign in as each profile, see a different navigation per profile, open every tab, leave preview and return to the chooser, on a phone width and a desktop width.

### CE3: polish and handover (front end only)

Install check per app (manifest, icons, scope, theme colour), first-visit `/X/welcome` introduction (one screen per app, same pattern as Living's, seen flag in `deviceStorage`), an **About "Campus ecosystem" page** in the Insights About site (the four apps, who each is for, what is built and what is proposed, labelled Built, Partly built or Proposed like the What's Next pages, and naming no real company or person; `domain/ecosystem.ts` plus a test), the swap list from section 5 as a runnable check, and a short `docs/ecosystem-coverage.md` table of every proposal capability against its phase.

## 11. CE4: constituent identity foundation (schema, seed, API)

The proposal's biggest investment (1.3, 14.1, section 4). Scope for the foundation wave:

- **Access domains** added to the Phase 16 D mechanism: FAMILY, VENDOR, PROSPECT. UNIVERSITY_PARTNER is reused for Connect (decision D6). `app.AccessDomainPermission` and the trigger keep each domain to its own permission family: `FAMILY.*`, `CREW.*`, `LEASING.*` (verified prospect only), `CONNECT.*`. `PermissionFilter` generalises from "residents reach only `LIVING.*`" to "each domain reaches only its own family".
- **A person holds relationships, not one type** (2.2, 4.1): `app.Organization` (vendor company, university), `app.Relationship` (person, kind, scope type and scope, start, end, status, source, granted by), `app.Invitation` (token hashed, expiry, state), `app.ConsentGrant` (resident-given sharing, granular and revocable). All have BIGINT keys and a PublicId; no BIGINT leaves the server (guard: `IdentifierExposureTests.cs`, `src/gates/identifiers.test.ts`).
- **Server-enforced scope**: a new `app.fnAllowed*` family per relationship kind, the way `fnAllowedAgreement` and `fnAllowedVehicle` work today: a record is reached only through a grant of its own type.
- **Token audience**: the access token carries the product audience; each endpoint group requires its own; a Crew token cannot call an Insights or Family endpoint even on the same host (2.5, 4.6). Cookie scope stays per path.
- **Workspace switching** (4.3): `GET /me/workspaces` lists the person's active relationships; switching re-evaluates server-side, shows a clear mode indicator and writes an audit event.
- **Sign-in**: the in-API sign-in (ADR 003) stays; the four preview profiles become seeded accounts with the same codes; the preview store is deleted and the apps become session apps (`signedInRedirect` flips for them). A simulated invitation screen replaces email and SMS; nothing leaves the system.
- **Audit and review**: every grant, activation, access and revoke writes `audit.AuditEvent`; the access review screen (Phase 16 D) covers the new domains.
- **Mycroft, Winston and Hudson slots**: audience-aware routing (proposal 12.4) is the named slot; nothing is built.

### What shipped in CE4, and what changed from the plan

- **Four new access domains, not three.** FAMILY, VENDOR (Crew), PROSPECT (Leasing) and a new **CONNECT** domain. UNIVERSITY_PARTNER is **not** reused (this settles D6 safely): those accounts keep signing in to Insights and its Partnerships screens, and Campus Connect gets its own accounts. `db/01-schema.sql` widens the three domain checks in place (re-runnable, no reset needed).
- **One permission per audience**, held by one domain only: `FAMILY.USE`, `CREW.USE`, `LEASING.USE`, `CONNECT.USE` (`PermissionCodes`). `LEASING.READ` stays an ordinary staff permission, so the audience rule matches the four `USE` codes exactly and Living by its `LIVING.` prefix (`AccessRules.AudienceOf`). `PermissionFilter` now asks `AccessRules.AudienceAllows(domain, codes)`: an audience's accounts reach only their own endpoints, staff reach none, and an endpoint with no listed permission is staff-only (unit-tested in `AudienceRulesTests.cs`).
- **Tables:** `app.Organization`, `app.Relationship` (user, product, relationship code, organization or resident profile, start, end, status, source, granted by; a check keeps family tied to a resident, crew and connect to an organization, leasing to neither), `app.Invitation` and `app.ConsentGrant`. The last two are created but have no endpoints yet: invitation and consent belong to FAM1 and FAM4, as is the audited workspace switch.
- **API:** `GET /family/me`, `/crew/me`, `/leasing/me`, `/connect/me` (each needs its own permission; optional `relationshipId`, a public id, picks among several, one not held is 404). The tabs and pages come from `Domain/ConstituentCatalog.cs` (pure, versioned); the client draws them (`profileFromServer`). A relationship the catalogue does not list gives no access.
- **Seed `15-constituents.sql`:** two fictional organizations, nine demonstration accounts (docs/demo-accounts.md) and their nine relationships; Campus Family's are about the pre-arrival resident of seed 09.
- **Client:** real sign-in on each app's page (form plus one-tap demonstration accounts), the preview store deleted (`domain/preview.ts`, `hooks/usePreview.ts`; a test fails if they return), `ConstituentApp` loads `/X/me` for a signed-in account of that app and shows the visitor profile only in Campus Leasing. A person of another product is sent to their own home. `src/gates/constituents.test.ts` keeps the client's profiles in step with the server catalogue and the seeded accounts.
- **Still true:** every page behind the sign-in is a placeholder, so the four stay marked Preview.
- **Not built in CE4 (moved):** invitation and consent endpoints and the support view (FAM1), vendor roster and suspension (CRW1), the audited workspace switch (FAM1), `app.fnAllowed*` functions per relationship kind (added by the first app step that reads data).

### What shipped in FAM1, and what changed from the plan

- **Invitation and activation.** `Domain/FamilyInvitationRules.cs` (pure: token and hash, 14-day lifetime, effective state, plain-language permissions, acceptance checks), `Data/FamilyInvitationStore.cs` (acceptance creates the invitee's own FAMILY account, role and relationship and marks the invitation in one transaction), `Services/FamilyInvitationService.cs`, `Endpoints/FamilyInvitationEndpoints.cs`: `GET /family/invitations/{token}` and `POST .../accept` are anonymous and rate limited (the token names no person; an unknown one is 404, a used, revoked or expired one 409); `GET|POST /family/invitations` and `POST /family/invitations/{id}/revoke` need `ADMIN.ACCESS`.
- **Simulated verification.** The invitation page shows the message that would be sent (code 246810); nothing is emailed. Accepting does not sign anyone in.
- **Revoke.** A pending invitation is withdrawn; an accepted one ends the relationship and invalidates the invitee's sessions (`SessionsValidFromUtc`).
- **Audit.** Offer, view of the support list, accept and revoke each write an `audit.AuditEvent` with no token, password or key.
- **Changed from the plan:** the staff side is the platform administrator's (`ADMIN.ACCESS`, on the Access screen) rather than a new permission, so leasing staff cannot yet offer one; recorded here as a decision to revisit. Emails are masked in the support view. The audited workspace switch is not built (a person with several relationships can already switch through `relationshipId`).
- **Seed `16-family-invitations.sql`**, client `features/constituent/ui/FamilyInvite.tsx` at `/family/invite/:token`, `features/access/ui/FamilyInvitations.tsx`. Fixture notes: `docs/kpi-fixtures.md` section 53b.
- **Also in this commit:** the launcher cards no longer list Mycroft, Insight Charts, Winston or Hudson, so all six are the same height, and the Preview note bar is gone from the four new apps.

Run list after FAM1: `db/01-schema.sql` is unchanged by FAM1, so on an existing database run `db/seed/16-family-invitations.sql` without a drop (after seed 15); a full reset runs it from the manifest. Then `dotnet build` and `dotnet test` (new: `FamilyInvitationRulesTests`).

### What shipped in FAM2, and what changed from the plan

- **Guarantor task centre.** `Domain/FamilyTaskRules.cs` (pure: plain words, deadline state, who may sign, who may give proof, proof checks), `Data/FamilyWorkStore.cs`, `Services/FamilyWorkService.cs`, `Endpoints/FamilyWorkEndpoints.cs`: `GET /family/tasks`, `POST /family/documents/{id}/sign` and `/proof`, all `FAMILY.USE`. The person is the token; the optional `relationshipId` is a public id. The service refuses (403) a relationship whose catalogue row has no Documents tab, and each UPDATE repeats the ownership and state test, so a second request cannot slip through.
- **Documents are a status and a reference code.** `app.FamilyDocument` (GUARANTY, INSURANCE_PROOF; the designated signer is a relationship) and `app.FamilyTask` (a deadline per relationship). Signing is a simulated hand-off dialog; the reference is "SIM-" plus part of the document's public id. Proof is a certificate reference and an end date; the certificate is never uploaded. Completing either finishes its task in the same transaction, and each is audited with no reference or key.
- **Changed from the plan:** "upload of proof of insurance" is a reference code plus end date (matching the plan's rule that documents are never held), and review of a submitted proof by the property team is not built, so it stays SUBMITTED ("waiting for review"). A new first page, Tasks and deadlines, leads the Documents tab; Guaranty and signing and Proof of insurance now draw real data (`isLivePage`).
- **Client:** `features/constituent/ui/FamilyDocuments.tsx`, `domain/familyTasks.ts`, `hooks/useFamilyTasks.ts`, `shared/api/familyWorkEndpoints.ts`. Seed `17-family-tasks.sql`; fixtures section 53c. Insights-side exceptions for tasks near a deadline and the aggregate task dashboard are not built yet (they join the exception rules engine with FAM4).

Run list after FAM2: `db/01-schema.sql` changed (adds `app.FamilyDocument` and `app.FamilyTask`), so run it again on an existing database, then `db/seed/17-family-tasks.sql` (after seeds 09 and 15), or do the full reset from the manifest. Then `dotnet build` and `dotnet test` (new: `FamilyTaskRulesTests`).

### What shipped in FAM3, and what changed from the plan

- **Money.** `Domain/FamilyMoneyRules.cs` (pure: plain words per charge, the state of a due date, who may pay, the balance, the simulated payment reference), `Data/FamilyMoneyStore.cs`, `Services/FamilyMoneyService.cs`, `Endpoints/FamilyMoneyEndpoints.cs`: `GET /family/charges` and `POST /family/charges/{id}/pay`, both `FAMILY.USE`. The person is the token; the optional `relationshipId` is a public id. The service refuses (403) a relationship whose catalogue row has no Money tab, so an emergency contact reaches none of it.
- **Only your own charges.** `app.FamilyCharge` rows are raised for one kind of relationship (GUARANTOR or PAYER), so a payer never sees the guarantor's deposit and the reverse. The table is the simulated authority's record, read here; it is not a ledger, and the app computes only the unpaid balance.
- **Simulated hosted payment.** The amount is never in a request. Confirming the simulated page records the authority's reference ("PAY-" plus part of the charge's public id) and who paid, in one UPDATE that repeats the ownership and state test, so a second request answers 409. No card or bank field exists in the schema, contract or client. Audited with the charge code only.
- **Statement explainer.** Each line carries a plain-words explanation from the rules.
- **Changed from the plan:** autopay is not built (the page says so; it needs a payment mandate), and "confirmation shown from the authority" is a seeded reference, since no authority exists. Insights-side exceptions for overdue family charges join the exception rules engine with FAM4.
- **Client:** `features/constituent/ui/FamilyMoney.tsx`, `domain/familyMoney.ts`, `hooks/useFamilyMoney.ts`, `shared/api/familyMoneyEndpoints.ts`; the Money tab's Charges and Pay pages are live (`LIVE_PAGES`). Seed `18-family-money.sql`; fixtures section 53d.

Run list after FAM3: `db/01-schema.sql` changed (adds `app.FamilyCharge`), so run it again on an existing database, then `db/seed/18-family-money.sql` (after seeds 09 and 15), or do the full reset from the manifest. Then `dotnet build` and `dotnet test` (new: `FamilyMoneyRulesTests`).

Backend run list after CE4 (given, not run by me): the database reset steps in `db/README.md` order, then `dotnet build` and `dotnet test`. Fixtures go in `docs/kpi-fixtures.md` and `db/fixtures/`.

## 12. Later waves recorded, not planned in detail

Campus Living **Staff Mode** for CAs and RAs (proposal 9, wave 3), advanced automation (14.7), and every Mycroft, Winston or Hudson capability for these audiences. They keep the proposal's rule: AI explains and prepares, a person decides.

## 13. Cross-cutting rules for every phase

- **Real-company claims**: Entrata, payment, e-signature, insurance, access-control and accounting systems are named by role, never as a claim about any company's operations. Every connection is Proposed, and the demonstration never connects to one. No real university, vendor or person appears; all are synthetic.
- **Minimum data** (2.6): each page lists its fields and their source in its definition; the proposal's Appendix C acceptance list (15 items) is copied into `docs/ecosystem-coverage.md` as a checklist per app and must be ticked before an app leaves Preview.
- **Human accountability** (2.7): nothing consequential is done by the product alone (lease, payments, refunds, vendor commitments, partner disclosures, door access).
- **Identifiers**: public GUIDs only in routes and JSON; resolution after authorization in the data layer.
- **Wording**: English only; Winston wording as elsewhere; no "AI" or "language model" in screens.
- **Verification**: front-end phases by `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`; no browser testing by me. Backend phases end with a run list for you.
- **Commits**: one per phase or part, "Phase CE1: ...". Only when you ask. Branch from `main`.

## 14. Risks

| Risk | Control |
| --- | --- |
| A two-product assumption survives somewhere (a ternary on `'living'`) | CE1 greps every `'living'` and `'insights'` literal; the ecosystem gate fails on a new one outside the registry |
| Preview feels real and gets mistaken for finished | Visible Preview label in every bar, a Leave preview button, `placeholderArt` and `preview` flags checked in CE3, plan and About page say so |
| Six identical-looking cards on borrowed art | Names, taglines and the group headings carry the difference now; art swaps tomorrow with no code change |
| Preview code is left behind after CE4 | The preview store is one module with one importer list; CE4's definition of done includes deleting it, and a test fails if it still exists |
| Family over-sharing and Connect data leakage, the two sensitive audiences | Relationship-scoped grants (FAM1), exclusion gate test (CON), second-person approval before partner publication |
| Route prefixes collide with a future Insights page | Reserved-prefix test against the route table |
| Install scope: the service worker or host rewrites do not cover `/X/*` | Checked in CE1 against `pwa.config.ts` and `vercel.json` (the Living rewrite is the model) |

## 15. Open decisions

| Id | Decision | Recommendation |
| --- | --- | --- |
| D1 | Preview sign-in with no server until CE4 | Yes, labelled, deleted at CE4. The alternative (real accounts first) delays seeing anything behind a database step |
| D2 | Are the four apps in one install scope or four? | Four manifests, one per address, as Living has |
| D3 | Campus Leasing's audience: prospects or leasing staff | Settled: prospects (your revised words) |
| D4 | Campus Family as its own address and brand over Living, rather than a mode inside Living | Own address (your chooser card implies it), Living design shared, resident link via an explicit relationship |
| D5 | Per-app accent colours | Living tokens for now; pick accents when art arrives |
| D6 | Campus Connect and the existing UNIVERSITY_PARTNER accounts that use the Insights Partnerships screens | Check how they sign in today before CON1; keep Insights Partnerships working; Connect reads curated data products only |
| D7 | Companion per app (Hudson everywhere, or one each) | Hudson for now |
| D8 | Order after CE3 | Family, Crew, Leasing, Connect, as you listed and as the proposal sequences (14.8); Connect last because it needs data-sharing agreements |
| D9 | Staff Mode (CAs and RAs) | Recorded for later; not requested here |
| D10 | Leasing and Family guarantor wording that touches money or legal status needs a human read before real use | Mark as untuned wording in the coverage document |

## 16. Phase order and what you see after each

1. **CE1**: six cards on the chooser; each leads to its sign-in page; install manifests.
2. **CE2a**: Campus Family walk-through end to end. **CE2b, CE2c, CE2d**: Crew, Leasing, Connect.
3. **CE3**: introductions, About page, art swap check. This is the point to drop in tomorrow's artwork.
4. **CE4**: real accounts and relationships behind the same pages (needs your database step and `dotnet` run).
5. **FAM1 to FAM4**, **CRW1 to CRW7**, **LSG1 to LSG6**, **CON1 to CON6**, then **CE5**.

Per the working rules I will run CE1 to CE3 back to back and stop only when I need you (a decision, your check in a browser, or from CE4 a database step and `dotnet` run).

### What shipped in FAM4, and what changed from the plan

- **Move-in support.** `Domain/FamilyMoveInRules.cs` (pure: checklist words, notice kinds, who sees which page, who may tick an item, notification categories per relationship, the "would be sent" log), `Data/FamilyMoveInStore.cs`, `Services/FamilyMoveInService.cs`, `Endpoints/FamilyMoveInEndpoints.cs`: `GET /family/move-in`, `POST /family/move-in/checklist/{itemCode}/done`, `GET /family/notifications`, `PUT /family/notifications/{category}`, all `FAMILY.USE`. The person is the token; the optional `relationshipId` is a public id.
- **Pages by relationship.** The service needs the Move-in tab and then the catalogue's page list: a guarantor sees arrival, checklist and notices; an emergency contact sees emergency notices only (the server filters, not the client); an authorized payer has no Move-in tab and gets 403.
- **Property notices** (`app.FamilyPropertyNotice`) are the property team's own text: arrival, parking, loading, service and emergency, with a posting and an end time. Arrival, parking and loading make the Arrival page; service and emergency make Building notices. **The checklist** (`app.FamilyChecklistItem`) is the guarantor's own; ticking it repeats the ownership and state test in its UPDATE and is audited with the item code.
- **Notification choices** (`app.FamilyNotificationPref`) are one row per relationship and category, apart from the resident's. A guarantor chooses about money, documents, move-in and emergencies; a payer about money; an emergency contact about emergencies. Emergencies cannot be turned off (service and a check constraint). Choices live on the Me page (a payer has no Move-in tab).
- **Delivery log.** Worked out on each read from the person's own charges, tasks, checklist and emergency notices, then filtered by their choices; a held-back line says why. Nothing is stored or sent.
- **Changed from the plan:** resident-controlled sharing (5.4 D) stays a recorded decision, so no appointment is shown and the page says so. The notification log has no delivery channel (no email, text or push exists). Insights-side exceptions for family tasks near a deadline, overdue charges and failed invitations are still not built: they need the exception rules engine to read `app.Family*`, and are the next FAM follow-up.
- **Client:** `features/constituent/ui/FamilyMoveIn.tsx` (Arrival, Checklist, Notices), `FamilyNotifications.tsx` (on Me), `domain/familyMoveIn.ts`, `hooks/useFamilyMoveIn.ts`, `shared/api/familyMoveInEndpoints.ts`. Seed `19-family-movein.sql`; fixtures section 53e.

Run list after FAM4: `db/01-schema.sql` changed (adds `app.FamilyPropertyNotice`, `app.FamilyChecklistItem` and `app.FamilyNotificationPref`), so run it again on an existing database, then `db/seed/19-family-movein.sql` (after seeds 09 and 15), or do the full reset from the manifest. Then `dotnet build` and `dotnet test` (new: `FamilyMoveInRulesTests`).
