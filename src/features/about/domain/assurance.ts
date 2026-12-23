import type { Point } from './content'

/**
 * Words for the Trust, Security and Status pages that go beyond the first build: what Mycroft, the charts and Winston add to trust, the hardening and the deliberate
 * friction, and the honest status. Describe only what is built. The readiness rows quote docs/production-readiness-review.md, the open accessibility items quote
 * docs/accessibility-audit.md and the decisions group the table in docs/requirements-coverage.md; src/gates/aboutAssurance.test.ts keeps all three in step.
 */

export interface PointTab { label: string; lead: string; points: readonly Point[] }

/* ============================== Trust ============================== */

export const TRUST_INTELLIGENCE: readonly PointTab[] = [
  { label: 'Yardsticks', lead: 'A number with nothing to compare it to is only a number. Every card says what it is being held against.', points: [
    { icon: 'badge', title: 'One yardstick, named', text: 'A figure is compared with the approved target, else the standard, else the budget, else last year, else nothing. The card says which one, so “behind” always has a meaning.' },
    { icon: 'layers', title: 'Worst first', text: 'The scorecard on Home puts the measure furthest from its yardstick at the front, so the first thing you read is the thing that needs you.' },
    { icon: 'forecast', title: 'Forecasts are scored', text: 'A published forecast is compared with what actually happened, and the accuracy report shows how wrong it was, not just how it looked at the time.' },
    { icon: 'shield', title: 'Starting values are named', text: 'A threshold, a window or a floor that has not been tuned against real data is a named constant, flagged untuned in the documentation, and listed on the Status page.' },
  ] },
  { label: 'Watching the data', lead: 'Mycroft watches for change, but it is careful about what it is willing to claim.', points: [
    { icon: 'data', title: 'Stale data qualifies the finding', text: 'If the dataset behind a finding is late or partial, the finding says Qualified, or is held back, and the data owner is told before anyone is told about the symptom.' },
    { icon: 'flow', title: 'The first look is a baseline', text: 'When a monitor first runs, problems that already exist are recorded as the baseline and nobody is paged about them. Only a change from there is news.' },
    { icon: 'badge', title: 'One finding per condition', text: 'A condition is raised once, with its evidence: actual, threshold, unit, scope, as-of date, freshness and what the figure cannot tell you.' },
    { icon: 'key', title: 'Recovery has to be earned', text: 'A finding closes only after the figure stays clear for several checks, and it reopens if the problem returns. Dismissing it for yourself never closes it for anyone else.' },
    { icon: 'users', title: 'Only the right people hear', text: 'A finding reaches people by role, scope and permission. Severity comes from the rule, never from a model.' },
    { icon: 'layers', title: 'It can explain itself', text: 'A finding records which version of its rule raised it, so a past result can always be explained by the rule as it was.' },
  ] },
  { label: 'Suggestions and outcomes', lead: 'Charts and Winston can point and suggest. They are built not to overreach.', points: [
    { icon: 'chart', title: 'Nine questions under a chart', text: 'The insight card answers the same nine questions in the same order: what stands out, how significant, the evidence, an interpretation, a next step, an owner, an expected outcome, the caveats and the action state.' },
    { icon: 'shield', title: 'Never a cause or a promise', text: 'A suggestion is labelled as one. The card does not claim why something happened, does not promise a result and does not call a number good or bad.' },
    { icon: 'badge', title: 'Four honest labels', text: 'A recommended step is KNOWN, INDICATED, POSSIBLE or UNKNOWN, and its expected outcome is always left empty rather than invented.' },
    { icon: 'bot', title: 'Winston can only reword', text: 'He may reorder and reword the steps a playbook chose. A reply that adds, drops or repeats a step, or adds a cause, a promise or a figure, is refused whole and the playbook text shows.' },
    { icon: 'actions', title: 'Done is not fixed', text: 'When an action is complete, the figure is checked again later and gets its own verdict: recovered, improving, no change, worse or unknown. Closing the action never closes a finding.' },
    { icon: 'reports', title: 'Is it actually helping?', text: 'Counts of how often a suggestion was shown, watched, judged and found useful are kept, with the things still unmeasured listed, so the feature is held to account too.' },
  ] },
  { label: 'Privacy', lead: 'The product keeps as little as it can about anyone.', points: [
    { icon: 'lock', title: 'Counts, never questions', text: 'Winston’s usage is recorded as counts only. The question and the answer are not stored.' },
    { icon: 'key', title: 'Codes, not names', text: 'Resident accounts in the demonstration are codes and units, never names, and the resident app can never call a staff endpoint.' },
    { icon: 'data', title: 'An allow-list for change capture', text: 'Mycroft captures change from nine named tables, and a test keeps free text, personal data, resident data and its own tables out of that list.' },
    { icon: 'flow', title: 'Hints carry no data', text: 'The live connection sends “something changed” and a finding id. The data itself is always fetched through the normal, scoped API.' },
    { icon: 'phone', title: 'Nothing on the device', text: 'The installed app keeps its shell and display settings. No API response is stored, so a lost phone holds no figures.' },
    { icon: 'shield', title: 'Synthetic, and labelled', text: 'Every property, university, resident and figure is fictional, and says so.' },
  ] },
]

/* ============================== Security ============================== */

export const SECURITY_EDGES: readonly Point[] = [
  { icon: 'lock', title: 'Closed by default', text: 'A fallback policy requires a signed-in person on every endpoint that does not explicitly say otherwise. Only sign-in and health are open.' },
  { icon: 'shield', title: 'Rate limits', text: 'A per-person limit on every request, and a tighter per-address limit on sign-in. A refused call gets a clear 429 and no detail.' },
  { icon: 'key', title: 'Lockout', text: 'Failed sign-ins are counted, and an account locks for a while. Sessions can be invalidated on the server, not just forgotten by the browser.' },
  { icon: 'layers', title: 'Headers that say no', text: 'Every response is nosniff and no-referrer. API responses are never cached. Transport security is on in production, and framing is refused except for the API’s own documentation.' },
  { icon: 'data', title: 'A strict content policy', text: 'The web app loads scripts, styles and images from its own origin only, and its only network destination is its own API.' },
  { icon: 'badge', title: 'Errors that reveal nothing', text: 'A failure becomes a plain problem body with a stable code and a correlation id. A stack trace never leaves. Unknown and out of scope are the same 404.' },
  { icon: 'flow', title: 'Every request traceable', text: 'A correlation id is created or accepted, echoed in the response and every error, and written on the audit row, so a complaint can be followed to the exact call.' },
  { icon: 'bot', title: 'A model with no write path', text: 'Winston has fourteen fixed, read-only tools with enumerated arguments. What he prepares is previewed without writing anything and saved only when a person confirms, through the same endpoint a click would use.' },
]

export const SECURITY_DATABASE: readonly Point[] = [
  { icon: 'users', title: 'Three database roles', text: 'The API role can read the warehouse and write only the application tables it needs. A loading role cannot touch application or audit data. A migration role is used only to apply a numbered script.' },
  { icon: 'lock', title: 'The API cannot change facts', text: 'Warehouse facts and dimensions are read-only to the API. A person’s change is an overlay in an application table, so the data of record is never quietly altered.' },
  { icon: 'shield', title: 'Immutable by trigger', text: 'A published forecast, a frozen page snapshot and a person’s access domain are guarded by triggers that refuse the change, whatever the caller.' },
  { icon: 'key', title: 'Parameterised SQL only', text: 'Every query is hand-written and parameterised. There is no ORM and no way to build a query from text a person or a model typed.' },
  { icon: 'badge', title: 'Scope joined in the query', text: 'The list of properties a person may see is joined into the SQL itself, so a row outside their scope is never read.' },
  { icon: 'data', title: 'Scripts that refuse the wrong target', text: 'The schema and reset scripts check they are in the right database and stop if not. The database itself is never created or dropped by a script.' },
]

export const SECURITY_FRICTION: readonly string[] = [
  'A bulk message to more than three residents needs a second person. Messages are templates only, never free text.',
  'Resetting the demonstration database needs typed phrases, is off unless switched on, and is refused unless the database is the expected one. While it runs, every request but health is answered 503.',
  'Re-baselining Mycroft needs a typed word, and replaying an event is audited and sends nothing itself.',
  'The Simulator’s changes go through a short list of procedures that are the only way the API alters demonstration facts, and each can be recovered.',
  'Pausing Mycroft’s stages or Winston is an audited change, and a failing settings store keeps the last known values rather than switching anything off.',
  'Winston’s prepared steps are previewed first and confirmed by the person; steps that only navigate never change anything.',
  'Access administration belongs to the platform administrator alone, and temporary delegation lasts at most thirty days.',
]

export const SECURITY_GAPS: readonly Point[] = [
  { icon: 'key', title: 'No single sign-on or MFA', text: 'The demonstration signs in inside the API by decision. A production system would use the organisation’s identity provider.' },
  { icon: 'shield', title: 'No formal threat model or penetration test', text: 'There are guard tests, scans and an incident runbook, but no independent review. None has been claimed.' },
  { icon: 'layers', title: 'The documentation is public', text: 'The API’s Swagger page is open in the demonstration because everything behind it is synthetic. A production system would put it behind sign-in.' },
  { icon: 'data', title: 'Classification is drafted, not approved', text: 'A data classification and retention policy exists in the repository and has not been signed off by an owner.' },
]

/* ============================== Status ============================== */

export interface ReadinessRow { gate: string; status: string; note: string }

/** Gates quoted from docs/production-readiness-review.md, with a plain note. The gate and status must match the document. */
export const READINESS_ROWS: readonly ReadinessRow[] = [
  { gate: 'Development identity chosen, production IdP configurable', status: 'PARTLY', note: 'Sign-in is inside the API by decision. A production identity provider is open.' },
  { gate: 'Real source system and data owner matrix', status: 'N/A', note: 'The data is synthetic, so there is no real source to map.' },
  { gate: 'Real accounting, KPI and business definitions approved', status: 'OPEN', note: 'The definitions are documented assumptions, and starting values are named constants flagged untuned.' },
  { gate: 'Security/privacy/retention classifications approved', status: 'PARTLY', note: 'Drafted, not approved.' },
  { gate: 'Identity/SSO, hosting, networking, DR, support model', status: 'OPEN', note: 'Needs a platform decision.' },
  { gate: 'Lineage/reconciliation and data quality controls', status: 'PARTLY', note: 'Quality rules, the finance bridge and Data health exist. Reconciliation to a real source is open.' },
  { gate: 'Performance tests at realistic enterprise volumes', status: 'PARTLY', note: 'A scripted load test exists against an 11,000-bed database. A realistic-volume run is open.' },
  { gate: 'Threat model, penetration review, incident response plan', status: 'PARTLY', note: 'Secure-by-default auth, rate limits, headers, scans and one incident runbook. No formal threat model or penetration test.' },
  { gate: 'Accessibility validation', status: 'PARTLY', note: 'Automated checks pass. The manual passes are open.' },
  { gate: 'Forecast and AI governance approved', status: 'PARTLY', note: 'A tools-only design, budgets, labelling, an evaluation set and second-person publishing. No formal approval.' },
  { gate: 'Runbooks, monitoring, backups, restore tests, release process', status: 'PARTLY', note: 'Runbooks and a restore drill exist. Alert routing and monitoring services are open.' },
  { gate: 'Change capture', status: 'PARTLY', note: 'The simulated capture is the demonstration’s. The real SQL Server provider has never run against a live instance.' },
  { gate: 'Rule thresholds tuned against real data', status: 'OPEN', note: 'Every Mycroft threshold is an untuned starting point.' },
  { gate: 'Rule lifecycle, shadow mode and 4-eyes threshold edits', status: 'OPEN', note: 'Thresholds are read-only today.' },
  { gate: 'Load, soak and retention sizing with real CDC', status: 'OPEN', note: 'Planned.' },
]

export interface DecisionGroup { title: string; text: string; ids: readonly string[] }

/** The 24 requirements recorded as decisions in docs/requirements-coverage.md, grouped by why. */
export const DECISION_GROUPS: readonly DecisionGroup[] = [
  { title: 'Single sign-on and step-up sign-in', text: 'The demonstration signs in inside the API. Enterprise single sign-on, MFA and step-up are production items.', ids: ['IAM-001', 'IAM-008'] },
  { title: 'No ingestion layer', text: 'The portfolio is loaded by script, so there is nothing to ingest, quarantine, reconcile to source totals or detect drift in.', ids: ['INT-002', 'INT-003', 'INT-004', 'INT-005', 'DAT-005', 'DAT-007'] },
  { title: 'Documents', text: 'Winston is tools-only by design. Retrieval with citations needs a governed document store.', ids: ['AI-008'] },
  { title: 'Needs an approved outside source', text: 'Review themes need an approved review source with privacy controls.', ids: ['MKT-007'] },
  { title: 'Nothing leaves the app', text: 'Portals, expiring links and outside delivery are not built. Packs and reports are approved and delivered inside the app.', ids: ['INV-004', 'P3-006', 'P3-008', 'REP-009'] },
  { title: 'Bonus analyses and connectors', text: 'Optimisation, benchmarks, hold-sell scenarios, geographic overlays and further connectors, listed so each omission is a decision and not an oversight.', ids: ['ACT-008', 'AST-007', 'AST-008', 'DAT-010', 'DEV-008', 'ENT-010', 'GOV-006', 'INT-006', 'MKT-008', 'POR-010'] },
]

export const UNTUNED: readonly Point[] = [
  { icon: 'chart', title: 'Leasing and forecast windows', text: 'Pace windows, forecast baselines and their backtest horizons, and the cash collections forecast.' },
  { icon: 'badge', title: 'Yardstick and peer bands', text: 'The standards used when no target exists, and the rentable-bed bands that decide who counts as a similar property.' },
  { icon: 'flow', title: 'Mycroft thresholds', text: 'Every monitor’s threshold, window and severity ladder, and the minimum sizes that stop a tiny sample raising a finding (for example 20 work orders, 30 prospects, a 50,000 budget floor).' },
  { icon: 'actions', title: 'Outcome verdicts', text: 'The margins that separate recovered, improving, no change and worse.' },
  { icon: 'layers', title: 'Review pages', text: 'The parameters behind the eight review pages, from supply and growth to workforce and risk.' },
  { icon: 'key', title: 'Where to find them', text: 'Each one is a named constant in code, and the KPI fixtures document flags it as untuned.' },
]

export const A11Y_AUTOMATED: readonly string[] = [
  'Accessibility lint rules on every change.',
  'A contrast check over every declared colour pair, in light, dark and high contrast.',
  'Source-tree rules: alternative text, no click handlers on non-controls, no positive tab order, a visible focus style and a reduced-motion rule.',
  'Dialogs trap focus and close on Escape, through one shared, tested hook.',
  'Tables carry captions and header scopes; status is never colour alone.',
]

export const A11Y_OPEN: readonly string[] = [
  'A screen reader pass on sign-in, a dashboard, a table, Winston and a dialog.',
  'A keyboard-only walk of every route, including the tab bar, rail and context bar.',
  'Zoom to 200% and 400% and reflow at 320 pixels wide, with text spacing changed.',
  'Target size of the smallest controls on the phone layout.',
  'Hand-built charts: a text alternative or table for each, and tooltips reachable by keyboard.',
  'Reduced-motion and high-contrast settings in a real operating system.',
  'Session timeout and sign-in again behaviour.',
]
