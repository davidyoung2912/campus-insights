import type { Point } from './content'
import type { Capability } from './next'

/**
 * The words of the Mycroft, Winston and Charts About pages, as data (docs/mycroft-plan.md, docs/winston-everywhere-plan.md, docs/charts-action-engines-plan.md). Each page folds into
 * the same sub pages: Overview, Details and What's Next (Charts adds Examples). Describe only what is built; anything else is labelled in What's Next. Never name a real company.
 * `src/gates/aboutEngines.test.ts` keeps the quoted counts in step with the code.
 */

export interface Tile { title: string; text: string }
export interface DetailTable { caption: string; head: readonly string[]; rows: readonly (readonly string[])[] }

/** One section of a Details sub page. Any mix of the parts may be given; they draw in this order. */
export interface DetailBlock {
  id: string
  title: string
  lead?: string
  paragraphs?: readonly string[]
  steps?: readonly Tile[]
  tiles?: readonly Tile[]
  items?: readonly string[]
  table?: DetailTable
  faq?: readonly { q: string; a: string }[]
  note?: string
}

/* ============================== Mycroft ============================== */

export const MYCROFT_LOOP: readonly Tile[] = [
  { title: 'A change is captured', text: 'Someone or something changes a row the product depends on: an application moves stage, a work order opens, a lease snapshot lands, a feed goes late.' },
  { title: 'The event is normalised', text: 'The change becomes one plain event about a business entity. Anything that does not fit a known shape is quarantined, never guessed at.' },
  { title: 'The right rules are asked', text: 'A planner decides which rules care about the event and coalesces a burst into one check.' },
  { title: 'A rule decides, not a model', text: 'A deterministic check compares the figure with its threshold. Severity comes from the rule and never from a model.' },
  { title: 'The data is trusted, or the finding says so', text: 'If the data behind the figure is stale or partial, the finding is marked Qualified or held back, and the data owner is told instead.' },
  { title: 'A finding keeps the evidence', text: 'One finding per condition, with the figures, the threshold, the as-of date and the limits written down.' },
  { title: 'Only the right people are told', text: 'The finding reaches people by role, scope and permission. Dismissing it for yourself never closes it for anyone else.' },
  { title: 'Recovery is watched', text: 'A finding closes only after the figure stays clear for several checks, and it reopens if the problem returns.' },
]

export const MYCROFT_DOES: readonly { icon: 'bot' | 'data' | 'shield' | 'users' | 'flow' | 'badge' | 'chart' | 'key'; title: string; text: string }[] = [
  { icon: 'data', title: 'Watches the data', text: 'Nine important tables are watched for change as it happens, so a problem is found when it starts rather than at the next report.' },
  { icon: 'badge', title: 'Decides by rule', text: 'Nineteen monitors run today. Each is a documented check with a threshold, a window and a severity ladder you can read.' },
  { icon: 'chart', title: 'Keeps the evidence', text: 'A finding stores the numbers behind it: actual, threshold, unit, scope, as-of date, freshness and what the figure cannot tell you.' },
  { icon: 'users', title: 'Tells the right people', text: 'A leasing manager, a property manager and a regional manager each see what is theirs, limited to the properties they may see.' },
  { icon: 'shield', title: 'Knows when not to be sure', text: 'If a feed is late, findings that depend on it say so, and the data administrator hears about the feed first.' },
  { icon: 'flow', title: 'Watches itself', text: 'A stalled capture agent or a growing backlog is itself a finding, shown to the administrator only.' },
  { icon: 'bot', title: 'Works with Winston', text: 'Winston briefs you on findings, explains one in conversation and drafts the action. Mycroft detects, Winston explains, you decide.' },
  { icon: 'key', title: 'Can be demonstrated safely', text: 'A Simulator makes realistic changes to the demonstration data, and a reset puts everything back.' },
]

/** Monitors in the register, with or without an evaluator (checked against db/02-verify.sql by src/gates/aboutEngines.test.ts). */
export const REGISTERED_MONITORS = 40

export interface MonitorRow { code: string; name: string; watches: string; evaluator: string }

/** The monitors that have a working evaluator. LEAS-008 and LEAS-009 are one evaluator with the stage in its parameters. */
export const MONITORS: readonly MonitorRow[] = [
  { code: 'LEAS-001', name: 'Application stage aging', watches: 'Applications waiting in a stage past its service level.', evaluator: 'LEAS001_STAGE_AGING' },
  { code: 'LEAS-004', name: 'Leasing pace shortfall', watches: 'Net leased beds behind target for several snapshots in a row, so one bad day does not raise it.', evaluator: 'LEAS004_PACE_SHORTFALL' },
  { code: 'LEAS-008', name: 'Lead to application conversion', watches: 'A property whose conversion from lead to application sits below the scope’s ratio of sums.', evaluator: 'LEAS008_STAGE_CONVERSION' },
  { code: 'LEAS-009', name: 'Application to lease conversion', watches: 'The same check one stage later in the funnel.', evaluator: 'LEAS008_STAGE_CONVERSION' },
  { code: 'FIN-001', name: 'Actual against budget', watches: 'Spend running over budget for a property and month.', evaluator: 'FIN001_BUDGET_VARIANCE' },
  { code: 'FIN-003', name: 'NOI behind budget', watches: 'Net operating income below budget by more than a floor, with the bridge steps that lowered it.', evaluator: 'FIN003_NOI_BEHIND_BUDGET' },
  { code: 'OPS-001', name: 'Critical work order aging', watches: 'A critical work order left open past its target.', evaluator: 'OPS001_CRITICAL_WORK_ORDER' },
  { code: 'OPS-003', name: 'Unit turn readiness', watches: 'The share of unit turns that are late or at risk of missing move-in.', evaluator: 'OPS003_TURN_READINESS' },
  { code: 'OPS-005', name: 'Maintenance backlog age', watches: 'The share of open work orders that have aged past a band, against the scope’s own share.', evaluator: 'OPS005_BACKLOG_AGE' },
  { code: 'OPS-006', name: 'Campus Crew rework', watches: 'A property that sends reviewed crew jobs back for rework more often than the scope’s own share. Counts only; it names no company or worker.', evaluator: 'OPS006_CREW_REWORK' },
  { code: 'OPS-007', name: 'Campus Crew acceptance time', watches: 'A property whose crew job offers take longer to accept than the scope’s own average. Hours and counts only.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OPS-008', name: 'Campus Crew declines', watches: 'A property whose crew offers are declined more often than the scope’s own share.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OPS-009', name: 'Campus Crew first-time fix', watches: 'A property with a smaller share of crew jobs accepted without rework than the scope’s own.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OPS-010', name: 'Campus Crew late finishes', watches: 'A property whose crew visits finish after the booked day more often than the scope’s own share.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OPS-011', name: 'Campus Crew evidence completeness', watches: 'A property with a smaller share of crew visits handed over with complete evidence than the scope’s own.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OPS-012', name: 'Campus Crew document expiry', watches: 'A property whose approved crew companies have more documents ended or ending soon than the scope’s own share.', evaluator: 'OPS007_CREW_MEASURE' },
  { code: 'OCC-006', name: 'Peer outlier', watches: 'Leased occupancy far from similar properties: same region and rentable-bed band, among what you can see.', evaluator: 'OCC006_PEER_OUTLIER' },
  { code: 'DATA-001', name: 'Dataset freshness', watches: 'A dataset that has not refreshed when it should. Raised for the data owner and used to qualify other findings.', evaluator: 'DATA001_FRESHNESS' },
  { code: 'DATA-003', name: 'Capture lag', watches: 'Mycroft’s own capture falling behind or stalling. Seen by the data administrator only.', evaluator: 'DATA003_CAPTURE_LAG' },
]

export const MYCROFT_SCENARIOS: DetailTable = {
  caption: 'The Simulator’s six scenario cards',
  head: ['Card', 'What changes', 'Monitor', 'What you should see'],
  rows: [
    ['1 Applications stall in review', 'A chosen number of applications at one property move to review, with their stage entry backdated past the service level.', 'LEAS-001', 'A finding for the leasing, property and regional managers. Recover moves them on, and the finding passes through monitoring to Recovered.'],
    ['2 A critical work order goes unattended', 'A critical work order is opened four days ago and left open.', 'OPS-001', 'A finding for facilities, the property manager and the regional manager. Recover completes the order.'],
    ['3 Leasing pace slips', 'The latest snapshots at one property drop in net leased beds and rise in cancellations.', 'LEAS-004', 'One finding with a view for each role. It needs a persistent gap, so it does not fire on a single snapshot.'],
    ['4 Utility invoices push expense over budget', 'Large expense postings land in one month for one property.', 'FIN-001', 'A finding for finance and the asset manager. Recover reverses the postings.'],
    ['5 The ledger feed goes stale', 'The actuals feed is moved to stale through the same data-operations path the Data health page uses.', 'DATA-001', 'The administrator is told, and scenario 4’s finding turns Qualified. Recover the feed and it is checked again.'],
    ['6 Capture stalls, then catches up', 'The simulated capture agent is paused while changes continue.', 'DATA-003', 'An administrator-only finding. Resume and the backlog drains with no duplicates.'],
  ],
}

export const MYCROFT_DETAILS: readonly DetailBlock[] = [
  { id: 'my-what', title: 'What Mycroft is', lead: 'The always-on backend intelligence behind Winston. It looks at selected Campus Insights data, decides when a business condition exists and keeps a durable record of it.', paragraphs: [
    'The shortest description is a chain: a SQL change is captured as an event, the events that matter are matched to rules, a deterministic check decides, a finding with evidence is written, the authorised audience is told, and recovery is tracked. Nothing in that chain needs a language model to work.',
    'Mycroft watches, Winston helps and the person decides. Mycroft never changes business data and never approves anything. The badger in glasses appears only in the data administrator’s Mycroft area and on these About pages; on business screens you meet his work as a finding, a bell item or a line in Winston’s briefing.',
    'It is built inside the existing API as hosted workers with durable state in a `mycroft` schema, so it adds no separate service to run, and it keeps the same rules as the rest of the product: public identifiers only, scope applied in SQL, every change audited.',
  ] },
  { id: 'my-loop', title: 'The loop, step by step', lead: 'Each stage is its own worker with a heartbeat. If the API restarts, each picks up from a saved checkpoint and nothing is lost or counted twice.', steps: MYCROFT_LOOP },
  { id: 'my-capture', title: 'How changes are captured', lead: 'Capture sits behind one interface, so everything above it is identical whether the source is the demonstration’s simulation or real SQL Server change data capture.', table: {
    caption: 'What the simulated capture reproduces',
    head: ['Change data capture behaviour', 'How the demonstration reproduces it'],
    rows: [
      ['A change table per captured table', 'A table in a separate `cdcsim` schema with a log position, a sequence value, an operation code, an update mask and a capture time, holding only an allow-listed set of columns.'],
      ['Captured whoever wrote the row', 'Triggers on nine source tables, so the seed, the Simulator, the API or a query typed in a management tool are all seen.'],
      ['An update is a before and an after row', 'Two rows per update, paired into one event. The checkpoint never moves past half an update.'],
      ['Ordered positions, no half-visible transactions', 'Positions come from a row version, and reads stop below the lowest uncommitted one. A multi-table change becomes visible together.'],
      ['An asynchronous capture agent', 'An agent advances a watermark every second or two, so lag is real and measurable.'],
      ['A capture job that can stop', 'The Simulator can pause the agent. Writes continue and the lag grows until it is resumed.'],
      ['Cleanup and retention', 'Old rows are removed and the oldest valid position moves. A checkpoint older than that is a recognised gap.'],
    ],
  }, paragraphs: [
    'Nine tables are captured: applications and their stage events, leasing pace snapshots, work orders and their events, financial transactions, budget lines and the dataset refresh records. The columns copied are an allow-list. Free text, personal fields and anything about residents are never copied, and a test reads the capture script to keep it so.',
    'The real SQL Server provider is written against the documented functions but has not yet been run against a live instance, and every screen that reports it says so.',
  ], note: 'The simulation is not log-based: triggers add write cost, a trigger can be bypassed by a bulk load, and the positions are row versions rather than log positions. The product states this rather than hiding it.' },
  { id: 'my-monitors', title: 'The monitors running today', lead: 'Nineteen monitors across leasing, finance, operations, occupancy, Campus Crew work and data. A monitor is data plus a registered evaluator: the evaluator is the only place a check is computed.', table: {
    caption: 'Monitors with a working evaluator',
    head: ['Monitor', 'Name', 'What it watches'],
    rows: MONITORS.map((m) => [m.code, m.name, m.watches]),
  }, paragraphs: [
    'The register holds ' + REGISTERED_MONITORS + ' monitors in all. The other ' + (REGISTERED_MONITORS - MONITORS.length) + ' are registered with their owners and thresholds but have no evaluator yet, and they are marked that way rather than shown as healthy. Starting thresholds are named constants, flagged as untuned in the fixtures document.',
    'Every ratio is a ratio of sums over the scope, never an average of averages, and a figure that cannot be worked out is unavailable, never zero. A monitor that needs a minimum sample says so and stays quiet below it.',
  ] },
  { id: 'my-findings', title: 'What a finding is', lead: 'A finding is the durable record of one condition. It is not a notification, and closing a notification never closes it.', tiles: [
    { title: 'One per condition', text: 'The same problem found twice updates one finding. Worsening adds evidence; it does not raise a second alert.' },
    { title: 'Evidence, not a copy', text: 'Structured rows: the metric, the actual, the threshold, the unit, the scope, the as-of date, its freshness and its limits. Never a copy of a source row.' },
    { title: 'Severity from the rule', text: 'Informational to Critical, computed from the rule’s own ladder. Priority is personal and is never stored on the finding.' },
    { title: 'Recovery needs proof', text: 'Several clear observations in a row. A breach soon after recovery reopens the same finding and links to it.' },
    { title: 'Your own state', text: 'Seen, acknowledged, dismissed or snoozed per person. Dismissing for you never changes it for anyone else.' },
    { title: 'Comments and an owner', text: 'Colleagues can comment on a finding and assign it, and the action it leads to is tied back to it. An action being completed never closes the finding: only the data does.' },
  ], items: [
    'States in use: Active, Acknowledged, In progress, Monitoring recovery, Recovered, Qualified, Baselined and Suppressed.',
    'Baselined means it was already true when Mycroft started. It is visible to administrators and nobody is told.',
    'Qualified means the finding stands on data that is late or partial, and says how late.',
  ] },
  { id: 'my-trust', title: 'Data trust, the differentiator', lead: 'Most alerting tells you a number moved. Mycroft first asks whether the data behind the number can be believed.', paragraphs: [
    'Every monitor lists the datasets it depends on. Before a finding is created or made worse, the trust gate reads each dataset’s status. Current passes. Stale, partial, uncertified or unavailable either holds the finding back or creates it as Qualified, according to the rule, with wording such as “based on data that is two days late”.',
    'The late dataset raises its own finding for the data owner. When it recovers, every qualified finding that depended on it is checked again automatically. Scenario 5 in the Simulator shows exactly this: a finding appears, the feed goes stale, the finding is qualified, the feed recovers, the finding is confirmed.',
  ] },
  { id: 'my-audience', title: 'Who is told, and who is not', lead: 'Audience is worked out by code from policy, never typed onto a scenario card and never chosen by a model.', items: [
    'The rule’s audience policy names roles and a minimum severity.',
    'The person must be in scope for the property through the same scope function every dashboard uses, and through the project, agreement or vehicle grant for the restricted scopes.',
    'The person must hold the permission the evidence needs, and the Mycroft read permission.',
    'Access is checked again each time a finding or its evidence is read, so a revoked grant stops showing it at once.',
    'The first evaluation of a monitor is a baseline: conditions that already exist are kept as Baselined and nobody is told. Only what begins or worsens afterwards notifies.',
  ] },
  { id: 'my-live', title: 'How it reaches you', lead: 'You meet findings in four places, and none of them is the system of record.', tiles: [
    { title: 'The bell and Alerts', text: 'A finding becomes a bell item and appears in Alerts beside your other notifications.' },
    { title: 'Winston’s briefing', text: 'Findings are briefing items on Home, alongside exceptions, actions and approvals. Snooze or mute a kind and it stays quiet.' },
    { title: 'The finding page', text: 'Evidence, history, comments and assignment, with a “Found by Mycroft” chip wherever one is mentioned.' },
    { title: 'Charts', text: 'A chart for a watched measure carries a small radar mark, and Mycroft’s findings appear as marks on the chart itself.' },
  ], paragraphs: [
    'A live connection tells an open page that something changed. It carries a hint, a finding’s public identifier and a fixed kind, never data. The guarantee is a durable per-person change cursor: a missed hint, a closed laptop or an offline phone loses nothing, because the next request asks “what changed since this cursor”. Connections close when the sign-in token expires and when you sign out.',
  ] },
  { id: 'my-winston', title: 'How Mycroft and Winston fit together', lead: 'Three engines, one cycle: Mycroft detects, the charts show, Winston explains.', items: [
    'Winston has a read-only tool, finding lookup, so you can ask “why was this raised?” and get the evidence package in plain language, labelled as fact, interpretation or suggestion.',
    'A finding in a chart’s scope offers Suggest next steps. The steps come from playbooks held as data, each labelled Known, Indicated, Possible or Unknown, with the expected outcome always left empty.',
    'A step becomes a drafted action, pre-filled with the evidence and a due date. You review and save it in the usual New action dialog.',
    'For pace, a saved action can carry a watch: the hourly runner records one verdict (Recovered, Improving, No change, Worse or Unknown) under your scope, apart from the action’s status. Feedback on a verdict is a reason code, once.',
    'Winston does not decide whether a finding exists, set its severity, choose who sees it or resolve it. Those stay with deterministic code.',
  ] },
  { id: 'my-sim', title: 'The Simulator', lead: 'To make the demonstration real, the Simulator changes the same tables the dashboards read, so the ripple is real: the dashboard moves, a finding appears, the bell rings and Winston mentions it.', table: MYCROFT_SCENARIOS, paragraphs: [
    'It is the only way the API changes demonstration facts, and it does so through eight stored procedures that run as the database owner, so the API itself never gets a general write path to fact tables. Each card says what will change, who should hear and what you should see before you press it, and links to the dashboard and the finding afterwards. Parameters are chosen from lists, never typed.',
    'Every run is audited and can be recovered. A separate reset action undoes open runs, clears Mycroft’s state and re-baselines.',
  ] },
  { id: 'my-admin', title: 'The administrator’s console', lead: 'The data administrator has a Mycroft area and a Winston area in the left rail.', table: {
    caption: 'Screens in the Mycroft area',
    head: ['Screen', 'What it shows or lets you do'],
    rows: [
      ['Overview', 'Tiles for capture, workers, findings and the data-trust state, refreshed live.'],
      ['Sources and events', 'Each captured table, its checkpoint and lag, the events received and the quarantine.'],
      ['Findings', 'Every finding including baselined ones, with evidence, history and the rule version that raised it.'],
      ['Activity', 'A timeline of what Mycroft did and in what order.'],
      ['Rules', 'Each monitor, its versions, parameters, audience policy and trust policy.'],
      ['Configuration and delivery', 'Settings with where each value comes from, and what was delivered to whom.'],
      ['Simulator', 'The six scenario cards, recovery and the demonstration reset.'],
    ],
  }, paragraphs: [
    'Very little is editable, on purpose. An administrator can pause a stage (capture, planner, evaluator or delivery), switch Winston off or turn off a kind of Winston suggestion, and each change is audited. Everything else is shown with its source and cannot be changed from the screen. Replaying an event re-plans its checks and never writes a delivery, so a replay cannot message anyone.',
    'The demonstration reset runs the same scripts as the command-line reset, in the background. It is off unless enabled, needs a typed phrase, and is refused unless the database carries the demonstration mark.',
  ] },
  { id: 'my-rules', title: 'Guardrails that are tested', lead: 'Boundaries that a test enforces, not promises.', items: [
    'A model never fires a rule, sets severity, chooses an audience, decides trust, closes a finding, changes business data or writes SQL.',
    'The capture script never copies free text, personal fields, resident data or Mycroft’s own tables, and a test reads it to prove so.',
    'No internal key ever leaves the server: entities are addressed by public identifier or business code.',
    'Autonomy stops at preparing. Mycroft observes, recommends and prepares; a person confirms. Acting on its own is not planned.',
    'A change to a monitor’s settings is audited, and a monitor’s first run never floods anyone with old conditions.',
    'Every figure in a finding names its as-of date and its freshness.',
  ] },
  { id: 'my-tech', title: 'Technical design at a glance', lead: 'For the people who will ask how it is built.', table: {
    caption: 'Layers of the Mycroft design',
    head: ['Layer', 'Design'],
    rows: [
      ['Hosting', 'Hosted workers in the API process, one per stage, with leases, heartbeats and back-off. “Always on” means durable and self-healing: a checkpoint and catch-up on start, with idempotent replay, rather than an assumption that the process never stops.'],
      ['State', 'A `mycroft` schema of 31 tables. Every key is a BIGINT and every addressable row also has a public identifier.'],
      ['Capture seam', 'One interface with a simulated and a real SQL Server provider. Nothing above it knows which is live.'],
      ['Rules', 'Pure evaluators over the same metric services and SQL functions the dashboards use, with named, untuned parameters and a hand-calculated fixture each.'],
      ['Live updates', 'SignalR hints plus a durable change cursor; the cursor is the guarantee.'],
      ['Settings', 'Runtime settings laid over configuration with a short cache. A failing store keeps the last known values, so it can never switch anything off by failing.'],
      ['Claude', 'One client factory shared with Winston. The key comes from user secrets or the environment, and screens show where it came from, never the value.'],
    ],
  } },
  { id: 'my-ai', title: 'Where Claude fits (planned)', lead: 'The spine never needs a model. A model works around it in bounded roles, each with an offline equivalent, a kill switch, a budget and an audit row.', table: {
    caption: 'The planned roles of a model around Mycroft',
    head: ['Role', 'What it does', 'Its authority'],
    rows: [
      ['Narrate', 'Writes a headline, a “what happened and why now” and next-step phrases for each audience from the structured evidence.', 'None. Text replaces the template only after every number and the wording pass checks.'],
      ['Digest', 'Writes a briefing paragraph over several findings, grouped by property or theme.', 'None.'],
      ['Triage assist', 'Suggests that two findings may be related or duplicates, with a confidence band.', 'A suggestion. Only a deterministic policy may apply a “possibly related” link.'],
      ['Analyst', 'Looks across the registry for movements no rule covers and proposes a candidate finding.', 'Verified by code that recomputes the claim, capped at Moderate and promoted by a person before business roles see it.'],
      ['Rule drafter', 'Proposes a threshold or window change, or a new rule from approved templates, from feedback and recurrence.', 'Produces a Draft only. People move it through Testing and Shadow to Approved.'],
    ],
  }, items: [
    'Prompts are built from a typed evidence object, never from table text, and free-text columns are not selectable by the builder.',
    'Resident and applicant data is excluded from every prompt, and nothing is inferred about protected characteristics.',
    'After generation every number must appear in the evidence; causal words are rejected unless in a field labelled Possible explanation.',
    'Models are chosen by task, with a small fast one for narration and a larger one for the analyst. A bigger model is a configuration change.',
    'A daily token ceiling, a per-capability ceiling and a circuit breaker; over budget behaves like no key.',
  ] },
  { id: 'my-lifecycle', title: 'Rule lifecycle and quality (planned)', lead: 'A monitor earns its place before anyone is told by it.', steps: [
    { title: 'Draft and Testing', text: 'A new version is written and run against history with a hand-calculated fixture, below, at and above the threshold, with stale data, duplicates and recovery.' },
    { title: 'Shadow', text: 'It runs live, raising findings only administrators see, so its noise can be measured before anyone is told.' },
    { title: 'Approved and Active', text: 'A second person approves. A version is immutable once approved; a change is a new version.' },
    { title: 'Feedback and review', text: 'Useful, not useful and incorrect feedback feeds quality measures per rule. Nothing tunes itself from dismissals.' },
    { title: 'Paused and Deprecated', text: 'A rule can be paused or retired without losing its history.' },
  ] },
  { id: 'my-roadmap', title: 'The full register and what it covers (planned)', lead: 'The register grows in waves until all ' + REGISTERED_MONITORS + ' monitors are live, then beyond them as data allows.', items: [
    'Leasing: stage loops, hand-off delay, cancellation spikes, renewal offer coverage, concession pressure.',
    'Finance: expense run rate, forecast drift and bias, receivables ageing, cash application backlog.',
    'Operations: repeat work orders, ready inventory against demand.',
    'Capital and partners: milestone slippage, cost exposure, obligations due and evidence, marketing spend to funnel, vendor concentration.',
    'Across domains: one parent finding for concentrated risk, with children; important actions overdue.',
    'Data and governance: critical data-quality failures, a checkpoint behind retention, unexpected role or scope expansion.',
    'Opportunity intelligence: not only what is wrong but what is worth doing, in daily and weekly digests with quiet hours and escalation timers.',
  ] },
  { id: 'my-faq', title: 'Questions about Mycroft', faq: [
    { q: 'Is Mycroft a model?', a: 'No. The spine is deterministic code that needs no model and no key. A model is planned only around the spine, to explain, summarise and suggest, and never to decide.' },
    { q: 'Why does the demonstration say the capture is simulated?', a: 'Real change data capture needs a capable SQL Server and its agent, which the demonstration host cannot be assumed to have. The simulation reproduces what matters and says what it does not.' },
    { q: 'Could it overwhelm people with alerts?', a: 'It is designed not to: one finding per condition, hysteresis before recovery, a baseline on first run, a trust gate, per-person snooze and mute, and a minimum severity per audience.' },
    { q: 'Does it overlap the existing exception rules?', a: 'They coexist. The exception rules are a threshold per property per month. Mycroft findings are event-driven, carry evidence and track recovery.' },
    { q: 'Does it see resident data?', a: 'No. Campus Living tables are excluded from capture and from anything a model could be shown.' },
  ] },
]

const cap = (key: string, title: string, status: Capability['status'], lead: string, items: readonly string[], today: string, missing: string): Capability => ({ key, title, status, lead, items, today, missing })

export const MYCROFT_NEXT: readonly Capability[] = [
  cap('M9', 'Findings in Winston’s own words', 'Proposed', 'A model would write the headline and a short “what happened and why now” for a finding, and a digest across several.', [
    'Written only from the structured evidence, never from table text', 'Every number in the text must appear in the evidence, and causal wording is rejected unless it is a labelled possible explanation', 'A budget, a circuit breaker and a kill switch; with no key the template text stands',
  ], 'Finding text comes from templates, and Winston already explains a finding in conversation.', 'The model step, its number checks and its audit record.'),
  cap('M10', 'Rule lifecycle and shadow mode', 'Proposed', 'Move a monitor safely from draft to live, and let people say whether a finding was useful.', [
    'Draft, Testing, Shadow, Approved, Active, Paused, Deprecated, with a second person approving a threshold change', 'Shadow findings that only administrators see, to prove a rule before anyone is told', 'Useful, not useful and incorrect feedback, and quality measures per rule',
  ], 'Rules have immutable versions, parameters and a pause per stage.', 'The lifecycle states, shadow findings and feedback. Nothing would tune itself from dismissals.'),
  cap('M11', 'More monitors', 'Partly built', 'Twenty-one further registered monitors across leasing, finance, operations and data, and one finding that groups related ones.', [
    'Cancellation spikes, concessions, receivables ageing, forecast drift, repeat work orders, ready inventory against demand', 'Cross-domain risk concentration as a parent finding with children', 'Audience policies for all sixteen roles and coordination with the older exception rules',
  ], MONITORS.length + ' of the ' + REGISTERED_MONITORS + ' monitors run.', 'The rest, and parent and child findings.'),
  cap('M12', 'An analyst, triage assist and a rule drafter', 'Proposed', 'The agentic step: a model looks across the metrics for movements no rule covers and proposes, and code verifies.', [
    'A candidate finding is recomputed by deterministic code and rejected if it does not match', 'Capped at Moderate and shown first to administrators as “suggested, verified”, then promoted by a person', 'A drafter that proposes a threshold change as a Draft only, never activating it',
  ], 'The tools it would use already exist as Winston’s read-only tools.', 'The analyst, the verifier, the promotion step and the drafter.'),
  cap('M13', 'Opportunities, digests and preferences', 'Proposed', 'Not only problems: a daily or weekly digest, quiet hours and escalation timers, and opportunities worth acting on.', [
    'Digests grouped by property or theme', 'Quiet hours and per-kind preferences', 'Escalation when a high finding sits unacknowledged',
  ], 'Winston’s briefing shows findings, with snooze and mute.', 'Digests, quiet hours and escalation timers.'),
  cap('M14', 'Domain events, replay and more sources', 'Partly built', 'Capture what the application itself completes, tools to replay, and monitors over projects, partnerships, vendors and access.', [
    'An outbox of completed domain operations', 'Retention clean-up, and a recognised checkpoint-behind-retention scenario', 'Capital, partnership, marketing, vendor and access monitors as the data allows',
  ], 'An administrator can replay an event to re-plan its checks, safely.', 'The outbox, retention tooling and the further monitors.'),
  cap('M15', 'The production path', 'Partly built', 'Run the real SQL Server change data capture on a capable instance.', [
    'The enable script, retention sizing and a load and soak test', 'An accessibility audit and a readiness review of the Mycroft screens', 'Runbook drills for capture stalls and re-baselining',
  ], 'The real provider is written and unit-tested against recorded results, and there are runbooks.', 'A first run against a live log. Until then every screen says it has not been verified there.'),
]

export const MYCROFT_AUTONOMY: DetailTable = {
  caption: 'How much freedom Mycroft and Winston have',
  head: ['Level', 'What it means', 'Status'],
  rows: [
    ['0 Observe', 'Watch the data and keep findings.', 'Built'],
    ['1 Recommend', 'Suggest next steps from playbooks, clearly labelled.', 'Built'],
    ['2 Prepare', 'Draft an action or a note for a person to review and confirm.', 'Built'],
    ['3 Act on its own', 'Change records without a person confirming.', 'Not planned'],
  ],
}

export const MYCROFT_HUMAN: readonly string[] = [
  'Approving, publishing or deciding anything.',
  'Closing a finding: only recovered data does that.',
  'Changing a rule’s threshold: a second person approves.',
  'Choosing who sees a finding: policy and access do.',
  'Anything touching a resident or an applicant as a person.',
]

/* ============================== Winston ============================== */

export const WINSTON_TOOLS: DetailTable = {
  caption: 'Winston’s fourteen fixed tools',
  head: ['Tool', 'What it reads', 'Takes'],
  rows: [
    ['Metric lookup', 'Any measure in the registry, including finance and the leased-occupancy forecast, for the properties you can see.', 'A measure code and a scope, as choices'],
    ['Variance contributors', 'Which properties or steps explain a gap: NOI against budget, pace against target.', 'A measure and a scope, as choices'],
    ['Property comparison', 'A ranking of properties on a measure, or against similar properties in the same region and size band.', 'A measure, a cohort choice'],
    ['Exception summary', 'Your open exceptions, grouped by severity.', 'Choices only'],
    ['Page snapshot', 'The headline figures of the page you are on.', 'A page code from the catalogue'],
    ['Glossary lookup', 'A measure’s definition, source and assumptions.', 'A measure code'],
    ['How do I', 'The fixed help for a task on a page.', 'A page and a task code'],
    ['Work queue', 'Your actions and what is due.', 'Choices only'],
    ['Finding lookup', 'The evidence package for a Mycroft finding you may see.', 'A finding’s public identifier'],
    ['Waiting on', 'What is waiting on you, or what you are waiting for from others, as your inbox lists it.', 'A side, as a choice'],
    ['Case catch-up', 'Where the open cases you can see stand: stage, lead, next date and blocker count. Nothing people wrote.', 'Choices only'],
    ['Who handles', 'The primary and backup for each duty at a property.', 'A property'],
    ['Saved answers', 'The titles and review dates of saved answers you can read.', 'Choices only'],
    ['Draft note', 'A short handover or status note built from record counts and titles. Nothing is sent or saved.', 'A kind and a property'],
  ],
}

export const WINSTON_STARTS: readonly Tile[] = [
  { title: 'Top-bar sheet', text: 'Open Winston from any page. The sheet opens with what he can do there: starters for the page and your role, the page’s top suggestions and any prepared steps.' },
  { title: 'Docked panel', text: 'From 1024 pixels wide he docks beside your work and stays open as you move between pages.' },
  { title: 'Explain and Ask', text: 'Press Explain on a figure, Why on a ranking row or Ask Winston on a chart. The question is written for you, with the chart’s own selection as context.' },
  { title: 'The full screen', text: 'A full page at /me/winston for longer exchanges and the evidence tables.' },
  { title: 'Briefing on Home', text: 'Winston’s briefing lists what needs you today, on every Home variant and as an inbox on Alerts.' },
  { title: 'Help without asking', text: 'Every page has fixed help and starters, available even without permission to ask, and a page walk-through that outlines the part it names.' },
]

export const WINSTON_CONTEXT: readonly Tile[] = [
  { title: 'The page and the section', text: 'Which page you are on and which section is in view, as codes from a catalogue that a test keeps in step with the routes.' },
  { title: 'What you set', text: 'The term type, the comparison and the trend window you chose, and the table’s sort, filter and columns.' },
  { title: 'The chart in your hand', text: 'The selected point, the comparison, the subject and the comparator, as display text and a registry measure code only.' },
  { title: 'Where you have been', text: 'The last five pages, held in memory only, and your previous question and property so “and the next one?” works.' },
]

export const WINSTON_BRIEFING: readonly string[] = [
  'Critical and high exceptions, overdue actions and actions due within three days.',
  'Approvals waiting for you, stale or failed data, and access that is expiring.',
  'Leasing pace and NOI behind plan, and Mycroft findings.',
  'Amounts at risk by a date on the opportunity board, and recent field checks with something flagged.',
  'By role: obligations due, project milestones and gates, work orders, ownership vehicles and measures that are behind.',
  'At most five items. A quiet day says so honestly.',
  'Dismiss, snooze or mute a kind. A kind you decline three times in a row moves behind the others.',
]

export const WINSTON_DETAILS: readonly DetailBlock[] = [
  { id: 'wn-what', title: 'What Winston is today', lead: 'A governed assistant that is on every page, knows what you are looking at and prepares the next step. He explains and prepares; he never decides.', paragraphs: [
    'He reaches data only through fourteen fixed tools that call the same scoped services you use, as you. He cannot see a property, project or vehicle you cannot. There is no raw SQL, from you or from him, and no tool takes free text.',
    'Answers are labelled line by line as Fact, Interpretation or Suggestion, with the evidence, the as-of date and the data status, so you can open the same view and check it. When the fuller mode is unavailable, the plain mode answers from the same tools and says so.',
  ] },
  { id: 'wn-where', title: 'Where he appears', lead: 'He is a feature of every page rather than a separate destination.', tiles: WINSTON_STARTS },
  { id: 'wn-tools', title: 'The fourteen tools', lead: 'The list is fixed. A test fails the build if a tool ever takes free text, a query or a write path.', table: WINSTON_TOOLS, note: 'Investor and legal pages are deliberately not readable by Winston, and he does not read documents: retrieval over documents needs a governed document store, and the decision is recorded.' },
  { id: 'wn-context', title: 'What he knows about where you are', lead: 'Context makes a short question enough, and it is validated before it is used.', tiles: WINSTON_CONTEXT, paragraphs: [
    'Context carries display text and codes only, never a figure from the screen and never an internal key. An unknown value is refused with a validation error rather than guessed at. Nothing about your trail or your last question is stored on the server.',
  ] },
  { id: 'wn-answers', title: 'What an answer contains', lead: 'An answer is a small, checkable package rather than a paragraph to take on trust.', items: [
    'Lines labelled Fact, Interpretation or Suggestion; a suggestion is marked as a draft for your review.',
    'Evidence tables built by the tools themselves, with the as-of date and the data status.',
    'Next steps of three fixed kinds: open a view, open an exception, or draft an action. The kind and the route are never chosen by the model.',
    'Links to places in the app, written by the model as markers and turned into real routes by one registry that filters by your permissions, so he cannot send you somewhere you cannot go.',
    'Follow-up questions that remember only your last standalone question and property.',
  ] },
  { id: 'wn-briefing', title: 'The briefing and the starters', lead: 'He looks out for you, from fixed rules over what you can already see. No model and no key are involved.', items: WINSTON_BRIEFING, paragraphs: [
    'Starter questions are concrete: rules over your briefing fill in the property and the measure, and fixed text fills the rest. Whether you accept or decline a kind of suggestion is counted, as counts and days only.',
  ] },
  { id: 'wn-prepare', title: 'Steps he prepares', lead: 'This is how he takes action without taking control.', steps: [
    { title: 'You choose or type the step', text: 'Pick a prepared step or type a command such as “save this view”. The words are read in the browser, and the structured step is checked on the server.' },
    { title: 'Review says what will and will not happen', text: 'The preview writes nothing. It checks the record is reachable for you and shows the effect. Some steps only open a page, and approvals are navigation only.' },
    { title: 'You confirm', text: 'Confirm calls the existing endpoint the screen itself uses, so every rule on that endpoint, including separation of duties, still applies. Close it and nothing has changed.' },
    { title: 'It is recorded', text: 'The audit trail notes that Winston prepared the change. Usage is stored as counts only.' },
  ], items: [
    'Create an action, or up to ten from selected exceptions; update or comment on an action; update an exception; add a note to a figure.',
    'Save a view or a what-if scenario; set up a table with a structured view that is checked against that table’s own columns, and can be undone.',
    'Download a table; draft, submit or schedule a report; ask for a recipient.',
    'Add a meeting item or record a meeting; create a forecast version; raise a partner issue or add gate evidence.',
    'Mark notifications read; reset Home.',
  ] },
  { id: 'wn-recs', title: 'Next steps on a chart', lead: 'Winston is the voice of the chart recommendations, and only the voice.', paragraphs: [
    'On a chart that Mycroft watches, Suggest next steps chooses steps from playbooks held as data. Winston may reorder and reword the chosen steps. If a proposal adds, drops or repeats a step, or adds a cause, a promise or a figure, the whole proposal is refused and the playbook text shows instead.',
  ] },
  { id: 'wn-roles', title: 'For every role', lead: 'The same deterministic layer serves all sixteen roles, with a persona pack for each.', items: [
    'Starters, jobs and the kinds of step offered differ by role, and only what a role can reach is offered.',
    'Each role’s first-sign-in introduction lists the Winston features that role has, and only those.',
    'Help needs no permission to ask. Asking needs the Winston permission.',
  ] },
  { id: 'wn-gov', title: 'Governance and measurement', lead: 'Designed so a wrong answer is harmless.', items: [
    'Every request is checked against an approved use case, then against a per-person and system budget.',
    'Switches turn Winston off or turn off a kind of suggestion at runtime, without a release.',
    'The data administrator’s Winston area shows use, the briefing and the evaluation set. Use is counts: offered, accepted, dismissed. The question and the answer are never stored.',
    'An evaluation set of 85 test questions runs with the build and needs no key: ordinary questions reach the right tool, forbidden requests make no call, and hostile text never becomes a tool argument.',
    'Plain mode and fuller mode share the same tools, so the demonstration never depends on a network.',
  ] },
  { id: 'wn-plan', title: 'The finished design (planned)', lead: 'The remaining parts of the plan complete the same idea: Winston is on every page, reads everything a person may read, prepares everything a person may do and decides nothing.', items: [
    'Reads for restricted scopes (asset, development, partnerships, investor, legal) where the person holds the grant of that type.',
    'Findings narrated in his voice, digests over several findings and a daily digest notification with quiet hours.',
    'Guided tours for each role’s first job, and field help on every form.',
    'Filter and display preferences by command, with the same review step.',
    'A full evaluation set per page and per kind, a use report with an estimate of time saved (flagged untuned), and a recorded accessibility pass with a screen reader.',
    'Reading governed policy documents with citations, once a governed document store exists.',
  ] },
  { id: 'wn-faq', title: 'Questions about Winston', faq: [
    { q: 'Can he approve a report or publish a forecast?', a: 'No. Approving, publishing and deciding stay with people, and the approver is never the author.' },
    { q: 'Can I tell what he used?', a: 'Yes. Every answer shows its evidence, the as-of date and the data status, and the same view is one click away.' },
    { q: 'Does he remember me?', a: 'Only your last standalone question and property, to make a follow-up work. There are no standing instructions and no stored conversation.' },
    { q: 'What is the difference between Winston and Mycroft?', a: 'Mycroft watches the data and decides when a condition exists. Winston explains it, guides you and prepares the next step. You decide.' },
  ] },
]

export const WINSTON_NEXT: readonly Capability[] = [
  cap('W1', 'Findings written in his voice', 'Proposed', 'Mycroft’s findings narrated by Winston from structured evidence, with every number checked against it.', [
    'A headline, what happened and why now, per audience', 'Daily and weekly digests over several findings', 'Template text always stands behind it',
  ], 'He already explains a finding in conversation, and findings appear in the briefing.', 'The narration step, its checks and the digest.'),
  cap('W2', 'Restricted-scope reading', 'Proposed', 'Reading the investor and legal pages, which are deliberately closed to him today.', [
    'Tools that respect a vehicle or an obligation grant', 'Confidential names shown as Restricted without the right permission',
  ], 'Those pages are not readable by him, by design.', 'Restricted-scope tools and the decision on who may ask.'),
  cap('W3', 'Reading governed documents', 'Proposed', 'Answering from policy and lease documents.', [
    'A governed document store with its own access rules', 'Citations to the passage used',
  ], 'Winston is tools-only; the decision is recorded.', 'The document store and retrieval.'),
  cap('W4', 'A daily digest notification', 'Partly built', 'Today the digest is a once-a-day line on Home rather than a stored notification.', [
    'A real notification with quiet hours', 'Report schedules due as a briefing item',
  ], 'The briefing, its snooze and mute, and a daily line.', 'A stored digest notification and the remaining briefing kinds.'),
  cap('W5', 'Display preferences by command', 'Proposed', 'Filter and display preferences are left to the context bar and Settings today.', [
    'Set a filter or a theme by command, with the same review step',
  ], 'Table setup by command works.', 'Filters and display preferences as proposal kinds.'),
  cap('W6', 'An accessibility pass in a browser and with a screen reader', 'Proposed', 'The newer Winston surfaces have been checked by tests and lint, not yet by a person with a screen reader.', [
    'Keyboard and screen-reader walkthrough of the sheet, the docked panel and the review step',
  ], 'Focus trapping, Escape to close and reduced motion are built.', 'The walkthrough and its recorded findings.'),
  cap('W7', 'An analyst that proposes, code that verifies', 'Proposed', 'Looks across the measures for movements no rule covers, with Mycroft’s verification and an administrator’s promotion before anyone else sees it.', [
    'Capped severity and a visible label', 'Nothing is shown to business roles until a person promotes it',
  ], 'The read-only tools it would use exist.', 'The analyst and its verifier (Mycroft M12).'),
]

/* ============================== Charts ============================== */

export const CHART_OVERVIEW: readonly Point[] = [
  { icon: 'chart', title: 'Fifty-five views, offered only when honest', text: 'A chart offers just the views that read truthfully for its data: no donut of a time series, no stacked percentages, no funnel across unlike cohorts.' },
  { icon: 'flow', title: 'Read it, then act on it', text: 'Point to read a value, pin a point to compare, press Show me for what stands out, and get suggested next steps that are never a claim about cause.' },
  { icon: 'bot', title: 'Watched by Mycroft', text: 'Charts for the measures Mycroft monitors carry a mark, and his findings appear on the chart.' },
  { icon: 'users', title: 'Explained by Winston', text: 'Ask about the point you selected. The question is written from the chart’s own context.' },
  { icon: 'reports', title: 'Take it into the room', text: 'Present a whole page, save a chart as an image, copy it as a table or export it through the server.' },
  { icon: 'key', title: 'Readable without the picture', text: 'Every chart has a table that says the same thing, and works by keyboard, in three themes and with reduced motion.' },
]

export const CHART_GROUPS: DetailTable = {
  caption: 'The fifty-five chart views, by what they answer',
  head: ['Group', 'Views', 'Best for'],
  rows: [
    ['Over time', 'Line, area, columns, stacked columns, stacked area, small charts, calendar, expected band, spread, timeline', 'Is this term ahead or behind at the same point, and what shape did the year have?'],
    ['Comparing', 'Bars, scatter, against target, slope, profile, grid, pareto', 'Which properties lead and trail, and who sits off the pack?'],
    ['Parts of a whole', 'Donut, treemap, flow, stack plan, bridge', 'What makes up the total, and how do the parts add up?'],
    ['Plans and status', 'Funnel (as a table), heat map, status', 'Where is work stuck, and what stage is each thing in?'],
    ['Spread and rank', 'Survival, box plot, histogram, dumbbell, either side, rank, tornado, strip', 'How are values spread, and what moved?'],
    ['Size, mix and timing', 'Size and mix, bubbles, punch card, waffle, horizon, uptime', 'How big is it, what is it made of and when does it happen?'],
    ['Places and paths', 'Site plan, room board, critical path, process map, metric tree, schedule', 'Where is it, what waits for what and who is booked?'],
    ['Depth pictures', 'Skyline, building, terrain, river, flow map, stairs, day view, dial, gauge, swimlanes', 'The same figures as shapes to explore, with a flat view one press away'],
  ],
}

export const CHART_DETAILS: readonly DetailBlock[] = [
  { id: 'ch-what', title: 'What the charts are', lead: 'The app’s own charts, drawn in the browser as scalable graphics over data the server has already calculated.', paragraphs: [
    'Charts do presentation only. Every figure comes from the server’s metric layer, so a chart can never disagree with the number beside it. Layout-only helper modules are loaded in their own lazy chunks, and each chart has its own table.',
    'Because nothing is calculated in the browser, the same view serves the dashboard, the presentation, the export and the answer Winston gives.',
  ] },
  { id: 'ch-honest', title: 'Honest views', lead: 'A chart is offered a view only when that view reads truthfully for the data it holds.', table: CHART_GROUPS, items: [
    'Against target needs targets, slope needs exactly two series, small charts need several series and calendar needs a daily axis.',
    'A funnel across stages with different cohorts is shown as a table, because a funnel shape would suggest a share that is not true.',
    'Region tiles are not a geographic map: the data has no coordinates, and the tiles say so.',
    'A ratio is never averaged across properties; a figure that cannot be worked out is drawn as missing, not as zero.',
  ] },
  { id: 'ch-read', title: 'Reading a chart', lead: 'Everything you can do with a chart before you leave it.', tiles: [
    { title: 'Point, tap or arrow', text: 'A readout for any point, from a mouse, a finger or the arrow keys. Drag across to read a range.' },
    { title: 'Pin and compare', text: 'Pin a point and the readout shows the difference to it, and the gap to target where one exists.' },
    { title: 'Target and last year', text: 'Ghost lines for the target and the same point last year, with end labels, and peak and low flags.' },
    { title: 'Solo a series', text: 'Click a legend entry to look at one series on its own.' },
    { title: 'Linked across the page', text: 'Highlight a property in one chart and it is highlighted in every chart on the page.' },
    { title: 'Zoom the window', text: 'Last six or twelve points, with the chosen window passed to Winston as context.' },
  ] },
  { id: 'ch-show', title: 'Show me, and the insight card', lead: 'The chart will point things out, using fixed rules over the numbers drawn.', paragraphs: [
    'Show me lists what stands out: a peak, a low, a gap to target, a change since the previous point. An observation opens a drill-down and up to three suggested next steps. These are labelled as suggestions and never claim a cause, a promise or a verdict about good and bad.',
    'Under every chart that offers next steps, one insight card answers the same nine questions in the same order: the observation, why it is significant, the evidence, an interpretation, a next step, who owns it, the expected outcome, the caveats and the state of any action.',
  ] },
  { id: 'ch-tables', title: 'Tables that match', lead: 'Every table is shaped by the person using it.', items: [
    'Reorder, hide, filter and sort columns, remembered on your device.',
    'Up to five named views per table, with one that opens first, saved with your preferences.',
    'A header link to the measure’s own page, and emphasis on status columns that never relies on colour alone.',
    'Exports are built by the server, never in the browser, so an export never shows more than the page does.',
    'Set up a table by asking Winston: the structured view is checked against that table’s own columns and can be undone.',
  ] },
  { id: 'ch-special', title: 'Special charts', lead: 'Some views belong to one question.', tiles: [
    { title: 'Scorecard', text: 'Home’s strip of measures, worst first, each judged against a stated yardstick: an approved target, a standard, the budget, last year, or none.' },
    { title: 'Forecast with its range', text: 'A fan chart whose band is how far off the forecast could reasonably be.' },
    { title: 'Inventory rings', text: 'Beds by building and then by floor plan.' },
    { title: 'Region tiles', text: 'Leased occupancy by property, grouped by region.' },
    { title: 'NOI bridge', text: 'The steps from budget to actual, adding up to the total.' },
    { title: 'Heat maps', text: 'Late turns and aged work orders by property and stage.' },
  ] },
  { id: 'ch-take', title: 'Taking it with you', lead: 'Charts leave the screen in ways that keep what they said.', items: [
    'The chart menu: save as an image (SVG or PNG) of what is on screen, copy as a table, or full screen.',
    'Present this page: every chart on a page in a full-screen presentation, one at a time.',
    'Freeze what you saw into a dated snapshot, approved by someone else, that no later refresh can change.',
    'Add a chart’s table to a report, which is checked and delivered inside the app.',
  ] },
  { id: 'ch-mycroft', title: 'Mycroft on the chart', lead: 'The charts and Mycroft are connected by the measure, not by a screenshot.', items: [
    'A radar mark in a chart’s header means the measure is watched by Mycroft, next steps come from playbooks, and (where it applies) an outcome check follows. It appears only where that is true.',
    'Mycroft’s findings appear as marks on the chart in its scope, and open the finding.',
    'A finding qualified by late data says so on the chart that shows the figure.',
  ] },
  { id: 'ch-winston', title: 'Winston on the chart', lead: 'Ask from the chart you are looking at.', items: [
    'Ask Winston from a chart: the point you selected, the comparison, the subject and the comparator travel as context.',
    'Fixed question templates mean the wording is never typed into a URL, and nothing is stored.',
    'The answer can include an evidence table built by the tool and a typed next step that opens a view, opens an exception or drafts an action.',
  ] },
  { id: 'ch-loop', title: 'From chart to action to outcome', lead: 'Where a chart is an action engine, the loop closes.', table: {
    caption: 'Charts that suggest steps, and what sits behind them',
    head: ['Chart', 'Watched by', 'Next steps', 'Outcome check'],
    rows: [
      ['Leasing pace against target', 'LEAS-004 pace shortfall', 'Yes', 'Yes'],
      ['Conversion by stage (lead and lease)', 'LEAS-008 and LEAS-009', 'Yes', 'No'],
      ['Unit turn heat map', 'OPS-003 turn readiness', 'Yes', 'No'],
      ['Backlog age heat map', 'OPS-005 backlog age', 'Yes', 'No'],
      ['NOI variance bridge', 'FIN-003 NOI behind budget', 'Yes', 'No'],
      ['Marketing channel scatter', 'Not yet watched', 'Yes', 'No'],
      ['Vendor value scatter', 'Not yet watched', 'Yes', 'No'],
      ['Leased occupancy against peers', 'OCC-006 peer outlier', 'Marks only', 'No'],
    ],
  }, paragraphs: [
    'A step chosen from a playbook is labelled Known, Indicated, Possible or Unknown, and the expected outcome is always left empty. Saving a drafted action with the watch ticked records a baseline, and the hourly runner later records one verdict under your scope. Counts of what was shown, watched, judged and given feedback are kept, and nothing else.',
  ] },
  { id: 'ch-access', title: 'Accessible by design', lead: 'Aim: WCAG 2.2 AA.', items: [
    'Every chart has a table with the same content and works by keyboard.',
    'Three themes (light, dark, high contrast), each contrast-checked pair by pair.',
    'Colour is never the only carrier of meaning: words and shapes are drawn as well.',
    'Motion is reduced when the device setting or the Reduce motion setting is on.',
    'Dialogs trap focus and close on Escape.',
  ] },
  { id: 'ch-plan', title: 'The finished design (planned)', lead: 'The charts, Mycroft and Winston are meant to close one loop on every measure that has a decision attached.', items: [
    'Every decision chart carries its watch, its playbook and its outcome check, not only the pace gap.',
    'Each finding is narrated beside its mark, with every number checked against the evidence.',
    'Verdicts appear beside the action that caused the check, with feedback by reason code.',
    'A recorded browser and screen-reader pass for every view.',
    'Chart packs scheduled for delivery inside the app, approved by a second person for any recipient.',
  ] },
  { id: 'ch-faq', title: 'Questions about the charts', faq: [
    { q: 'Do the charts call a service of their own?', a: 'No. They draw what the server’s metric layer returns. A chart can never disagree with the number next to it.' },
    { q: 'Why is there no geographic map?', a: 'The data holds no coordinates. Region tiles group properties by region and say that they are not a map.' },
    { q: 'Do suggested steps say why something happened?', a: 'Never. They say what the figures show, and offer steps from a playbook labelled for how sure it is.' },
    { q: 'Can I trust that the chart was not changed in my browser?', a: 'Nothing is calculated there. The browser draws; the server decides.' },
  ] },
]

export const CHARTS_NEXT: readonly Capability[] = [
  cap('C1', 'A browser and screen-reader pass of the newer views', 'Proposed', 'The linked highlight, the new views and the presentation mode have passed tests and lint but not been walked through in a browser by a person.', [
    'Keyboard and screen-reader checks of each new view', 'Findings recorded in the accessibility audit',
  ], 'Tables, keyboard reading and reduced motion are built.', 'The recorded walkthrough.'),
  cap('C2', 'Monitors behind the scatter charts', 'Proposed', 'Marketing channels and vendor value suggest steps today but are not watched.', [
    'A monitor for each, with a finding and a chart mark', 'An audience policy by role',
  ], 'Both charts suggest playbook steps.', 'The monitors.'),
  cap('C3', 'Outcome checks for more measures', 'Partly built', 'Only the pace gap can be followed after an action is saved.', [
    'Conversion, turns, backlog and NOI with their own verdicts', 'Verdicts shown beside the action',
  ], 'Pace gap outcome verdicts and feedback.', 'The other measures.'),
  cap('C4', 'A geographic map', 'Proposed', 'Needs coordinates for each property, which the data does not hold.', [
    'Locations added to property structure', 'A map that respects the same scope',
  ], 'Region tiles.', 'Coordinates and the map.'),
  cap('C5', 'Findings narrated on the chart', 'Proposed', 'Mycroft’s marks written in Winston’s voice, with every number checked against the evidence.', [
    'A line of text on the mark', 'Falls back to the template wording',
  ], 'Marks and the insight card.', 'The narration (Mycroft M9).'),
  cap('C6', 'Scheduled chart packs', 'Proposed', 'A page of charts delivered on a schedule inside the app.', [
    'A schedule per pack with a second-person approval for recipients',
  ], 'Present this page and frozen snapshots.', 'Schedules for chart packs.'),
]

/* ============== Ideas not yet in any plan: each is Proposed and would start only after the planned parts ============== */

const idea = (key: string, title: string, lead: string, items: readonly string[], missing = 'Nothing exists yet.'): Capability => ({ key, title, status: 'Proposed', lead, items, today: '', missing })

export const MYCROFT_FUTURE: readonly Capability[] = [
  idea('F1', 'Early warning from forecasts', 'Today a monitor fires when a figure crosses a line. These would fire when a forecast says it is about to.', ['Monitors over the leasing and occupancy baselines and their ranges', 'A finding that says “on this track the term ends below target”, with the range', 'Checked afterwards against what happened']),
  idea('F2', 'Backtesting a rule before it goes live', 'Replay a draft rule over the history to show what it would have raised and when.', ['A “what would have fired” report with hits, misses and noise', 'Compare two versions side by side', 'Evidence attached to the approval']),
  idea('F3', 'Why did it not fire?', 'Explain silence as clearly as an alert.', ['Pick a property and a date and see each monitor’s reading and why it stayed quiet', 'Shows suppression by trust, baseline, below-sample or hysteresis']),
  idea('F4', 'Seasonality-aware thresholds, approved by people', 'Student housing is seasonal. A fixed threshold is wrong half the year.', ['Proposed seasonal bands per property from history', 'A person approves each; nothing adapts silently', 'Bands visible on the chart']),
  idea('F5', 'Incident rooms', 'Group related findings into one working space when something big goes wrong.', ['A shared timeline, owners and a decision log', 'Findings, actions and chart snapshots in one place', 'A review when it closes']),
  idea('F6', 'Escalation ladders and on-call', 'Say who is told next, and when, if nobody acknowledges.', ['Per-role ladders with timers and quiet hours', 'Out-of-office cover from the delegation rules']),
  idea('F7', 'Push to the phone', 'Reach a person who is not in the app, with only a title and a link, never figures.', ['Opt-in, per kind, with quiet hours', 'The finding opens under the person’s own access']),
  idea('F8', 'Real sources', 'Replace the synthetic feeds with a live connector layer behind the same capture seam.', ['Contract tests per source and a freshness class', 'Mapping, schema drift detection and quarantine as first-class screens']),
  idea('F9', 'External signals', 'Context that explains movement without claiming cause.', ['Academic calendars, enrolment announcements and local events as labelled context', 'Never used to set severity']),
  idea('F10', 'Benchmarks across the portfolio', 'Rank a property against similar ones for every monitored measure, not just occupancy.', ['Peer cohorts by region, size and age', 'Outlier findings for any measure with enough data']),
  idea('F11', 'Rule authoring by conversation', 'Describe a rule in words and get a Draft to test.', ['Winston turns the wording into a Draft from approved templates', 'It never activates; people review in Testing and Shadow']),
  idea('F12', 'Measuring Mycroft itself', 'A scorecard of the system’s own usefulness.', ['Precision and noise per rule from feedback', 'Time from change to finding to action to recovery', 'Cost of model use per finding']),
]

export const WINSTON_FUTURE: readonly Capability[] = [
  idea('F1', 'Meeting copilot', 'Prepare the pack, run the meeting and draft the minutes.', ['A pre-read of what changed since the last meeting', 'Decisions and actions proposed from the discussion for confirmation', 'Minutes drafted and labelled for review']),
  idea('F2', 'Guided month-end and term-end workflows', 'Walk a person through a recurring process step by step.', ['Close checks, variance notes and approvals in order', 'Each step prepares and the person confirms', 'Resumes where you left off']),
  idea('F3', 'Ask in a sentence, get a report', 'Turn a request into a governed report draft.', ['Uses only approved measures and filters', 'Opens in the report builder for review']),
  idea('F4', 'Explain a forecast', 'Say what is driving a forecast, in the language of the measures.', ['Contribution of pace, seasonality and cancellations', 'The range and its backtest']),
  idea('F5', 'What-if by conversation', 'Ask “what if we lower the rate by one percent” and see a labelled hypothetical.', ['Uses the scenario calculators; never changes data', 'Saved as a scenario only on confirm']),
  idea('F6', 'Team playbooks and saved prompts', 'Share what works.', ['A team’s favourite questions and steps', 'Approved by someone else before they are shared']),
  idea('F7', 'Opt-in memory', 'Remember preferences you choose to give.', ['Which properties you care about, how you like figures shown', 'Visible, editable and erasable; never inferred silently']),
  idea('F8', 'Voice and hands-free on a phone', 'Ask while walking a site.', ['Dictation to the same governed tools', 'Read-aloud of an answer with its labels']),
  idea('F9', 'Calendar and email as places to deliver, not to read', 'Put a briefing where people already are.', ['A morning briefing by delivery inside the app first, then by agreed channel', 'No mailbox reading']),
  idea('F10', 'Learning from what you accept', 'Rank suggestions better from your own accept and decline counts.', ['Counts only, no text', 'Explained to the person and switchable off']),
  idea('F11', 'Delegation assistant', 'Help a person hand work over before leave.', ['Proposes temporary access and a handover note for approval', 'The approver is never the requester']),
  idea('F12', 'Quality scorecard for Winston', 'Measure helpfulness honestly.', ['Answer checks passed, steps accepted and edited, questions with no tool match', 'Reviewed by the data administrator']),
]

export const CHARTS_FUTURE: readonly Capability[] = [
  idea('F1', 'Create a chart by describing it', 'Ask for a view and get a governed one.', ['Measures and filters only from the registry', 'Shown with its table and basis line']),
  idea('F2', 'Story mode', 'Turn a page into a short narrative for a meeting.', ['A sequence of charts with fixed captions and a Winston-drafted talking point, labelled', 'Exports as a pack']),
  idea('F3', 'Board packs', 'A dated, approved pack of the same charts.', ['PDF and slides built by the server', 'Frozen figures with approval by another person']),
  idea('F4', 'Drill through to records', 'From a point to the list behind it.', ['Applications, work orders or postings by business code', 'Scope applied in SQL; no personal data']),
  idea('F5', 'Make a monitor from a chart', 'Drag a threshold on a chart and propose a monitor.', ['Becomes a Draft rule that people test and approve', 'Shows how often it would have fired']),
  idea('F6', 'A forecast on every time chart', 'Show the baseline and its range where it is honest.', ['Fan band on any trend with enough history', 'Backtest shown on demand']),
  idea('F7', 'Direct what-if', 'Drag a target or a rate on the chart and watch the labelled hypothetical move.', ['Never saved unless confirmed', 'Clearly marked on the picture']),
  idea('F8', 'Governed custom measures', 'Let an analyst define a measure once.', ['A definition, owner and certification like any other', 'Approved by someone else before it appears on a dashboard']),
  idea('F9', 'A real map', 'Place properties on a map.', ['Needs coordinates in property structure', 'Same scope and colour rules']),
  idea('F10', 'Shared annotation layers', 'Notes pinned to a point for a team.', ['Visible to named recipients only', 'Kept with frozen snapshots']),
  idea('F11', 'Time travel', 'See a chart as it stood on an earlier date.', ['Uses the as-of date and data status of the time', 'Differences shown against today']),
  idea('F12', 'Sound and touch alternatives', 'Another way to read a trend.', ['A tonal trace for a series', 'A keyboard tour that reads the shape, peak and low']),
]
