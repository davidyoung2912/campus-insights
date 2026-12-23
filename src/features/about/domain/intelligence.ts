import type { Capability } from './next'
import { appByName, bySection } from './appGroups'
import type { Point } from './content'
import { MONITORS, MYCROFT_AUTONOMY, MYCROFT_HUMAN, REGISTERED_MONITORS, WINSTON_TOOLS, type DetailBlock, type DetailTable, type Tile } from './engines'
import { TWO_PEOPLE } from './latest'

/**
 * The words of the About site's Intelligence page, as data: how Campus Insights uses software intelligence (procedural, static and generative),
 * how it is kept in a person's hands, and where it goes next. Describe only what is built; anything else is labelled in What's Next. The wording says
 * "intelligence", "generative" and "Winston", as CLAUDE.md asks of anything a person reads. Counts come from the engine data, so they cannot drift.
 * `src/gates/aboutEngines.test.ts` checks this file.
 */

export interface Kind { name: string; tag: string; text: string; used: readonly string[]; seen: string }

export const KINDS: readonly Kind[] = [
  {
    name: 'Procedural', tag: 'Rules and calculation',
    text: 'Ordinary, careful code. The same input always gives the same answer, so it can be tested line by line and checked by hand.',
    used: ['Every ratio, worked out once, as a ratio of sums', `${MONITORS.length} monitors that compare a figure with a threshold`, 'Whether the data behind a figure can be trusted', 'Baseline forecasts, with a backtest beside them'],
    seen: 'Every figure, every finding, every status label.',
  },
  {
    name: 'Static', tag: 'Knowledge people wrote down',
    text: 'What your experts know, kept as data: definitions, playbooks, page guides and rules of thumb. It changes when a person changes it, and nothing else changes it.',
    used: ['The definition of every measure', 'Playbooks of next steps, each labelled for how well the evidence supports it', 'Where to send you, from one registry that follows your permissions', 'Fixed help for every page and role'],
    seen: 'Suggested next steps, the glossary, page help, Winston’s starters.',
  },
  {
    name: 'Generative', tag: 'A model, where language is the job',
    text: 'A large model (a Claude model) used for what it is best at: understanding a question in plain words and putting an answer back into plain words. It works only through fixed tools, and everything it needs also works without it.',
    used: ['Understanding what you asked and choosing which fixed tool to use', 'Writing the answer from the numbers those tools returned', 'Rewording the order of suggested steps, without adding any'],
    seen: 'Winston’s answers, and the wording of a suggestion.',
  },
]

/** The intelligence at a glance. Each figure is exact, and src/gates/aboutEngines.test.ts checks it against the code. */
export interface Figure { value: string; label: string; note: string }
export const INTELLIGENCE_FIGURES: readonly Figure[] = [
  { value: String(MONITORS.length), label: 'monitors running', note: `of ${REGISTERED_MONITORS} in the register, each a rule you can read` },
  { value: String(WINSTON_TOOLS.rows.length), label: 'fixed tools', note: 'all read-only, with arguments chosen from lists' },
  { value: '105', label: 'certified measures', note: 'one definition each, one calculation each' },
  { value: '28', label: 'playbooks', note: 'written by people, never by a model' },
  { value: '138', label: 'pages with built-in help', note: 'Winston knows where you are' },
  { value: '1', label: 'place a model is used', note: 'Winston, in Campus Insights; none of the other ten apps calls one' },
  { value: '2', label: 'people for the weighty decisions', note: 'enforced by the server, not by policy' },
  { value: '0', label: 'things it does on its own', note: 'it prepares; a person confirms' },
]

export const LOOP: readonly Tile[] = [
  { title: 'Mycroft notices', text: 'A change in the data is captured, a rule checks it, and a finding is written with its evidence, but only if the data behind it can be trusted.' },
  { title: 'The right people hear', text: 'By role, scope and permission. Nobody is told about a property they cannot see, and nobody is told twice about the same condition.' },
  { title: 'Winston explains', text: 'Ask why, and he answers from certified measures, shows the table behind the answer and says how far to lean on it.' },
  { title: 'Winston prepares', text: 'He drafts the action with the evidence and a due date already filled in, as a proposal you can read, change or throw away.' },
  { title: 'You decide', text: 'Nothing is saved, sent or approved until a person confirms it. Some things also need a second person.' },
  { title: 'The result is checked', text: 'For a watched action, the measure is read again later and a verdict is recorded, apart from the action’s status.' },
]

export interface AppIntelligence { app: string; procedural: string; fixed: string; generative: string }

/** What each kind of intelligence does in each app today. Describes only what is built; src/gates/aboutEngines.test.ts checks the generative column against the code. */
export const APP_INTELLIGENCE: readonly AppIntelligence[] = [
  { app: 'Campus Insights', procedural: `Every measure, ${MONITORS.length} monitors, baseline forecasts with backtests, trust gates, outcome checks.`, fixed: 'Definitions, playbooks, page help, the registry of destinations.', generative: 'Winston explains, answers and drafts, through fourteen fixed read-only tools.' },
  { app: 'Campus Projects', procedural: 'Not built: a proposed app.', fixed: 'Introductions and placeholder pages only.', generative: 'None.' },
  { app: 'Campus Talent', procedural: 'Not built: a proposed app.', fixed: 'Introductions and placeholder pages only.', generative: 'None.' },
  { app: 'Campus Safety', procedural: 'Not built: a proposed app.', fixed: 'Introductions and placeholder pages only.', generative: 'None.' },
  { app: 'Campus Leasing', procedural: 'Open beds and their status, how recent the count is, the lead-to-tour funnel, the bookable tour times worked out from the property’s windows.', fixed: 'Fourteen approved answers, none allowed to promise anything, and the consent wording.', generative: 'None. The prospect assistant is a named place, not a built feature.' },
  { app: 'Campus Living', procedural: 'The lease-phase engine that decides what a resident sees, touchpoint states, move-in progress, the chore rota, bill shares that always add to the bill.', fixed: 'Notice and acknowledgement wording by version, the packing catalogue, the fixed topics of a household agreement.', generative: 'None. Hudson answers from fixed help text here, not from a model.' },
  { app: 'Campus Family', procedural: 'What each relationship may see, the status of a task or a charge, which notices an emergency contact receives.', fixed: 'Checklist items and notice categories.', generative: 'None.' },
  { app: 'Campus Marketplace', procedural: 'Not built: a proposed app.', fixed: 'Introductions and placeholder pages only.', generative: 'None.' },
  { app: 'Campus Crew', procedural: 'Seven performance measures, a rule for who may work a job, what is missing before hand-over, readiness of a turn, and seven monitors that Mycroft runs over the property’s view of crew work.', fixed: 'Checklist items, fixed reasons for a decline, a return or a rejection, sample pictures.', generative: 'None.' },
  { app: 'Campus Connect', procedural: 'The agreed scorecard, with a count under five never shown and a missing figure called No data rather than zero, obligation timing, review standing.', fixed: 'Definitions and source notes for each measure, fixed reasons for returning evidence.', generative: 'None.' },
  { app: 'Campus Capital', procedural: 'Not built: a proposed app.', fixed: 'Introductions and placeholder pages only.', generative: 'None.' },
]

export const APP_PROTECTIONS: readonly Tile[] = [
  { title: 'Words that promise nothing', text: 'Campus Leasing’s answers are fixed and approved, and a check refuses any that holds a promising word. A prospect is never told a price or a bed is guaranteed.' },
  { title: 'Counts that protect people', text: 'A partner never sees a figure built from fewer than five beds, and a figure that cannot be worked out is shown as No data, never as zero.' },
  { title: 'Unknown is not zero', text: 'If nobody has counted the beds at a property, the status is Unknown. The product does not guess an empty building.' },
  { title: 'A second person for bigger sends', text: 'A message to more than three residents needs a second person, and every send uses an approved template with no free text.' },
  { title: 'Moderation by rule', text: 'Two reports hold a board post, and the board never names an author. The rule is code, so it treats every resident alike.' },
  { title: 'Nothing moves money', text: 'Payments, signing and applications are simulated hand-offs that record a reference. No amount is accepted from the screen, and no card or bank field exists.' },
  { title: 'Only what a relationship allows', text: 'A guarantor, a payer and an emergency contact each see only what their own kind covers, and an emergency contact sees emergency notices only.' },
  { title: 'Nothing about people in a monitor', text: 'The crew monitors use counts, hours and shares by property. They name no company and no worker, and resident tables are kept out of capture altogether.' },
]

export const BENEFITS: readonly Point[] = [
  { icon: 'chart', title: 'Problems found while they are small', text: 'A pace shortfall is raised when it starts, not at the next monthly review, with the evidence already attached.' },
  { icon: 'actions', title: 'Nothing slips', text: 'Every exception can become an owned action with a date, and a watched action is looked at again afterwards.' },
  { icon: 'flow', title: 'Time goes to deciding', text: 'Less hunting through screens, more reading a briefing in plain sentences and acting on it.' },
  { icon: 'badge', title: 'One set of numbers', text: 'The words, the charts and the answers all come from the same certified calculation, so they cannot disagree.' },
  { icon: 'users', title: 'Fits the role', text: 'A property manager, a regional manager and an executive are each shown what is theirs, from the same facts.' },
  { icon: 'shield', title: 'Safer than a spreadsheet', text: 'Scope is enforced by the server, every change leaves an audit trail, and a figure that is not trustworthy says so.' },
]

export const COMMITMENTS: readonly string[] = [
  'A person decides everything that matters: approving, publishing, sending, closing and changing.',
  'Code decides; a model only explains and suggests. A model never fires a rule, sets a severity or chooses who is told.',
  'Everything still works without a model. With no key, a built-in assistant answers from the same fixed tools.',
  'It sees only what you can see. It runs as you, through the same checks as every screen.',
  'It shows its working: the evidence, the as-of date, how fresh the data is and what the figure cannot tell you.',
  'It can be switched off in seconds by an administrator, whole or one part at a time.',
  'It leaves a trail: what was asked, what was prepared and who confirmed it.',
]

export const KINDS_TABLE: DetailTable = {
  caption: 'Who does what, and the person’s part',
  head: ['The job', 'Done by', 'How', 'The person'],
  rows: [
    ['Notice a leasing pace shortfall', 'Procedural', 'A monitor compares net leased beds with the target over several snapshots, so one bad day does not raise it.', 'Reads the finding'],
    ['Decide how serious it is', 'Procedural', 'A severity ladder written into the rule, which you can read.', 'Can disagree and say why'],
    ['Decide whether the data can be trusted', 'Procedural', 'A trust gate: stale or partial data makes the finding Qualified or holds it back.', 'Data owner is told first'],
    ['Work out a ratio', 'Procedural', 'Computed once, as a ratio of sums. Without a value it is Unavailable, never zero.', '-'],
    ['Project the term', 'Procedural', 'Pace-ratio and seasonal-drift baselines with a backtest, labelled as baselines.', 'Reviews and publishes, someone other than the author'],
    ['Say what a measure means', 'Static', 'The measure registry and glossary, with source and assumptions.', 'Experts maintain them'],
    ['Suggest next steps', 'Static', 'Playbooks written by people, labelled Known, Indicated, Possible or Unknown. Expected outcome is always left empty.', 'Chooses, edits or ignores'],
    ['Take you to the right place', 'Static', 'One registry of destinations, filtered by what you may open.', 'Clicks, or not'],
    ['Understand your question', 'Generative or built-in', 'Chooses among the fixed tools. Arguments are choices, not free text.', 'Asked it'],
    ['Put the answer in words', 'Generative or built-in', 'Words only what the tools returned. The evidence tables are built by the tools, not written by the model.', 'Reads, checks the table'],
    ['Reword suggested steps', 'Generative', 'May reorder and reword the chosen steps only. Anything added is refused whole and the written text shows.', 'Chooses'],
    ['Approve, publish, send, close', 'Person', 'Always.', 'Decides'],
  ],
}

export const PRINCIPLES: readonly Tile[] = [
  { title: 'Code decides, a model explains', text: 'The decision that matters (is this a problem, how serious, who is told, is the data good enough) is made by code a person can read and test.' },
  { title: 'Evidence or silence', text: 'A finding or an answer carries its numbers, its as-of date and its limits. If there is nothing to stand behind, there is nothing said.' },
  { title: 'Scope first', text: 'Access is worked out before anything is read. What a model is shown is limited to what that person already sees.' },
  { title: 'Prepared, never executed', text: 'The farthest it goes is a proposal for a person to review. A preview writes nothing, and confirming calls the same endpoint a person would.' },
  { title: 'Works without a model', text: 'Every generative step has a built-in equivalent, so the product is useful offline, without a key and during an outage.' },
  { title: 'Small, fixed tools', text: `${WINSTON_TOOLS.rows.length} read-only tools with arguments chosen from lists. There is no way to hand it a query, and a test fails the build if one ever could.` },
  { title: 'Reversible and audited', text: 'Every change is audited, a swipe waits for its Undo, and a draft is a draft until a person saves it.' },
  { title: 'Honest about itself', text: 'Starting values are flagged untuned, simulated parts say so on screen, and gaps are listed rather than hidden.' },
]

export const GUARDRAILS: readonly string[] = [
  `Fixed tools only: ${WINSTON_TOOLS.rows.length}, all read-only, with arguments taken from lists. A test fails if a tool takes free text, a query or a write path.`,
  'It runs as the signed-in person, through the same services and permission checks as the screens. It cannot read what you cannot.',
  'No raw SQL from a person or a model, ever.',
  'A page or chart context sent with a question is validated: display text and a registry code only, and anything else is refused.',
  'The kind and the route of a next step are never chosen by the model. Links come from one registry that filters by permission.',
  'A reworded list of steps that adds, drops or repeats a step, or adds a cause, a promise or a figure, is refused whole.',
  'A usage budget, and switches an administrator can use at once: Winston as a whole, any kind of output, or one Mycroft stage.',
  'Usage is recorded as counts, not content, and the key is never shown on any screen.',
  'Campus Living resident tables are kept out of capture and out of anything a model could be shown.',
  'Every answer is labelled for how far to lean on it, and a change made from a proposal is marked in the audit trail as coming through Winston.',
]

export const DATA_PROMISES: readonly string[] = [
  'Personal details are kept out of what it reads. Residents are account codes and unit labels, staffing is by role, and risk records are codes, dates and amounts.',
  'Company-internal material stays inside the company. The legal register holds dates, owners and statuses, never document content, so there is nothing to send.',
  'Secrets are not data. Passwords, tokens, keys and connection strings live in protected configuration, and no tool can read them.',
  'The model is given the answer’s figures, not your tables. It has no tool that reads a table, a file or a database.',
  'It only ever sees what the person asking can already see, and only for that one request.',
  'You can see what it was based on: the evidence table beside every answer is the data it was given.',
  'If a customer’s data is involved, a model does not touch it until that use is approved in writing with the customer and the data’s source.',
]

export const DATA_TABLE: DetailTable = {
  caption: 'What can and cannot reach the model',
  head: ['Kind of information', 'Does it reach the model?', 'Why'],
  rows: [
    ['Names and contact details of residents, applicants and staff', 'No', 'They are not in the data Winston reads: residents are codes, staffing is by role. A request for personal details is refused.'],
    ['Passwords, tokens, keys, connection strings', 'No', 'They are held in protected configuration, not in any table a tool reads, and no screen shows a key.'],
    ['Internal database identifiers', 'No', 'Only public references leave the server, and none is given to the model.'],
    ['Company documents, contracts and legal text', 'No', 'The product stores dates, owners, statuses and reference codes for these, never their content.'],
    ['Whole tables, files or database access', 'No', 'No tool reads a table or a view, and there is no way to run a query.'],
    ['Campus Living resident tables', 'No', 'They are excluded from capture and from anything a model could be shown.'],
    ['Another person’s scope', 'No', 'Every tool runs as the person asking, so it cannot return what they cannot see.'],
    ['Customer system data, such as from Entrata', 'Not until approved in writing', 'Calculations and rules run first with no model. A generative step waits for written approval of the use, the provider and what is retained.'],
    ['Figures and property names in an answer', 'Yes, for that request', 'The numbers a tool returns are what the model uses to write the answer, and no more.'],
    ['The question you type', 'Yes', 'It is how the model knows what to look up. Ask about the business, and do not paste anything confidential.'],
  ],
}

export const PROOF: readonly Tile[] = [
  { title: 'Hand-calculated fixtures', text: 'Every measure has a worked example calculated by hand, and a check that the code returns the same.' },
  { title: 'Backtests and scoring', text: 'Baseline forecasts are backtested, and published versions are scored against what actually happened.' },
  { title: 'Outcome verdicts', text: 'A watched action is read again later and marked Recovered, Improving, No change, Worse or Unknown, with a reason code if you disagree.' },
  { title: 'An evaluation set', text: 'A fixed set of questions with expected behaviour runs as tests against Winston’s routing and his refusals.' },
  { title: 'Guard tests', text: 'Tests read the whole source tree and fail the build if the rules above are broken, so a later change cannot quietly loosen them.' },
  { title: 'Loop counts', text: 'Data health shows how often suggestions were shown, watched, given a verdict and given feedback, and lists what is not yet measured.' },
]

export const INTELLIGENCE_DETAILS: readonly DetailBlock[] = [
  { id: 'in-principles', title: 'How it was designed', lead: 'Eight principles, applied in the same way to every part.', tiles: PRINCIPLES },
  { id: 'in-kinds', title: 'Three kinds, each where it is strongest', lead: 'A good tool for each job, rather than one tool for every job.', paragraphs: [
    'Procedural intelligence is the spine. It is what decides, and it is the part that is the same on every run and can be proved correct. Static intelligence is judgement your own experts wrote down, kept where they can read and change it. Generative intelligence sits on the outside, handling the one thing code is poor at: reading a question in everyday words and answering in everyday words.',
    'This is also why the product is dependable. The decisions that matter never depend on a model’s mood that day. The model’s share is the explanation.',
  ], table: KINDS_TABLE },
  { id: 'in-mycroft', title: 'Mycroft: the part that watches', lead: 'Always on, deterministic, and quiet unless there is something worth saying.', items: [
    `${MONITORS.length} monitors run today, each a documented check with a threshold, a window and a severity ladder.`,
    'A first run is a baseline: existing breaches are kept quietly, so nobody is flooded on day one.',
    'One finding per condition, and a recovery needs several clear checks, so it does not flap.',
    'It tells people by role, scope and permission, with snooze and mute for each person.',
    'It watches itself: a stalled feed or capture agent is a finding for the administrator.',
  ], note: 'The full account is on the Mycroft page.' },
  { id: 'in-winston', title: 'Winston: the part that helps', lead: 'On every page, in plain words, and unable to do more than you can.', items: [
    'Explains a figure, a chart or a finding, and shows the table behind the answer.',
    'Briefs you each day from rules over your own exceptions and actions. This needs no model.',
    'Drafts an action, a note, a saved view or a report as a proposal you review. Preview writes nothing.',
    'Takes you to the right page and the right section, from a registry that respects your permissions.',
    'Follows a conversation, and a follow-up question keeps only the last standalone question and property.',
  ], note: 'The full account is on the Winston page.' },
  { id: 'in-apps', title: 'Across all eleven apps', lead: 'Intelligence is not only in the analytics product. The six working apps use the procedural and fixed kinds, the five proposed apps are not built yet, and the generative kind is used in exactly one place, on purpose.', table: {
    caption: 'What each kind does in each app today',
    head: ['Group', 'App', 'Procedural', 'Fixed knowledge', 'Generative'],
    rows: bySection(APP_INTELLIGENCE, (a) => appByName(a.app)).flatMap((g) => g.items.map((a) => [g.title, a.app, a.procedural, a.fixed, a.generative])),
  }, paragraphs: [
    'This is deliberate. Residents, families, vendors, prospects and partners are the people the product should be most careful with, so the parts of the product that face them run on rules that can be read, tested and explained, and a test keeps a model out of them.',
    'It also means those apps work the same with the model off, with no key, or during an outage.',
  ] },
  { id: 'in-protect', title: 'Rules that protect people in the other apps', lead: 'Where the intelligence faces residents, families, crews, prospects and partners, the protections are written as code, not left to judgement.', tiles: APP_PROTECTIONS },
  { id: 'in-control', title: 'The person is in control', lead: 'How much freedom the intelligence has is a short list, and the top of it is not planned.', table: MYCROFT_AUTONOMY, paragraphs: [
    'The farthest the intelligence goes is level 2: it prepares a step for a person to confirm. Level 3, acting on its own, is not built and is not planned. The product is designed so that raising it would be a separate decision, separately authorised, tested and audited.',
  ] },
  { id: 'in-never', title: 'What it will never do on its own', items: [
    ...MYCROFT_HUMAN,
    'Run a rule, set a severity, choose an audience, decide trust, close a finding, change business data or write SQL: a model never does any of these.',
  ] },
  { id: 'in-two', title: 'Where a second person is needed', lead: 'For the decisions that carry the most weight, one person is not enough, and the server enforces it.', tiles: TWO_PEOPLE.map((p) => ({ title: p.title, text: p.text })) },
  { id: 'in-guardrails', title: 'Guardrails around the generative part', lead: 'Because a model is capable, it is kept on a short, well-lit path.', items: GUARDRAILS },
  { id: 'in-data', title: 'Your data stays yours', lead: 'Personal details, company-internal material and secrets are kept away from the model by how the product is built, not by a promise.', paragraphs: [
    'The strongest protection is not sending what is not needed. The model works from the small set of figures a fixed tool returns for the person asking, so personal details, internal documents and credentials are not in what it is given in the first place.',
    'Where something typed or returned could be sensitive, the design errs toward less: a refusal list for requests about credentials and personal details, tools whose arguments are choices rather than text, and no route from a question to a table.',
  ], table: DATA_TABLE, items: DATA_PROMISES },
  { id: 'in-proof', title: 'How we know it is working', lead: 'Trust is earned by checking, and the checks are part of the product.', tiles: PROOF },
  { id: 'in-faq', title: 'Questions people ask', faq: [
    { q: 'Does a model talk to residents, families, vendors or prospects?', a: 'No. Winston is available to the staff of Campus Insights only. The other five working apps run on rules and approved text, and a guard test fails the build if a model call appears in them.' },
    { q: 'Will it replace people?', a: 'No. It takes the searching, the cross-checking and the first draft, and leaves the judgement, the approval and the relationships with people. Its design stops at preparing a step.' },
    { q: 'Can it change my data?', a: 'No. Its tools only read. A change goes through a proposal that you review and confirm, and then through the same endpoint, with the same permission check, as if you had made it yourself.' },
    { q: 'What if the model gets it wrong?', a: 'The numbers do not come from the model: they come from the fixed tools and are shown in a table beside the words. Wording that adds anything is refused. And you decide what happens next.' },
    { q: 'What if I want it off?', a: 'An administrator can switch Winston off, or one kind of output, or pause one stage of Mycroft, and it takes effect in seconds. The rules, charts and figures carry on.' },
    { q: 'Does it work without a model?', a: 'Yes. The briefing, the starters, the help and the findings need none, and with no key a built-in assistant answers from the same tools.' },
    { q: 'What does the model see?', a: 'Only what the fixed tools return for what you can already see, plus the question. In this demonstration every property, person and figure is fictional.' },
    { q: 'Does personal data about residents or staff go to the model?', a: 'No. It is not in the data Winston reads: residents appear as account codes and unit labels, staffing is by role, and a request for personal details is refused.' },
    { q: 'What about company-internal data and secrets?', a: 'Secrets are held in protected configuration, and no tool can read them. Company documents are held as dates, owners and reference codes, never content. Nothing the model is given is a whole table or file.' },
    { q: 'Could someone paste something confidential into a question?', a: 'They could type anything, which is why the guidance is to ask about the business and not to paste. A screening step for typed questions is on the list in What’s Next.' },
    { q: 'How do you know what was shared?', a: 'The evidence table beside an answer is built from the tool results the answer was based on, and usage is recorded as counts, with no question text.' },
    { q: 'Will it tune itself over time?', a: 'No. Feedback is recorded for people to act on. A threshold changes only when a person changes it, and a second person approves.' },
  ] },
  { id: 'in-honest', title: 'Where it is honest about itself', items: [
    'Starting thresholds and bands are untuned and flagged as such in the documents.',
    'The demonstration’s change capture is a simulation of SQL Server change data capture, and every screen says so.',
    'Findings are about what the data shows, never a claim about cause. Suggestions are labelled as suggestions.',
    'Some things are measured only partly. The loop counts list what is not measured yet.',
  ] },
]

const cap = (key: string, title: string, status: Capability['status'], lead: string, items: readonly string[], today: string, missing: string): Capability => ({ key, title, status, lead, items, today, missing })
const idea = (key: string, title: string, lead: string, items: readonly string[]): Capability => cap(key, title, 'Proposed', lead, items, '', 'Nothing exists yet.')

export const INTELLIGENCE_NEXT: readonly Capability[] = [
  cap('I1', 'Findings in Winston’s own words', 'Proposed', 'A model would write the headline and a short “what happened and why now” for a finding, and a digest across several.', [
    'Written only from the structured evidence', 'Every number in the text must appear in the evidence, and causal wording is rejected', 'A budget, a circuit breaker and a kill switch, with the template text always behind it',
  ], 'Finding text comes from templates, and Winston already explains a finding when asked.', 'The narration step, its number checks and its audit record.'),
  cap('I2', 'Digests and opportunities', 'Proposed', 'Not only problems: a daily or weekly digest, quiet hours and escalation timers, and things worth acting on.', [
    'Grouped by property or theme', 'Quiet hours and per-kind preferences', 'Escalation when a high finding sits unacknowledged',
  ], 'A briefing with snooze and mute, and a daily line on Home.', 'Stored digests, quiet hours and escalation timers.'),
  cap('I3', 'A second pair of eyes on the numbers', 'Proposed', 'A model looks across the measures for movements no rule covers and proposes; code verifies.', [
    'A candidate is recomputed by deterministic code and rejected if it does not match', 'Shown first to administrators as “suggested, verified”, and promoted only by a person', 'Capped below the top severity',
  ], 'The tools it would use already exist.', 'The analyst, the verifier and the promotion step.'),
  cap('I4', 'Rules that move safely to live', 'Proposed', 'Draft, test, shadow, approve and activate a rule, with a second person approving a threshold change.', [
    'Shadow findings only administrators see, to prove a rule before anyone is told', 'Useful, not useful and incorrect feedback per finding', 'Precision and noise per rule',
  ], 'Rules have versions, parameters and a pause per stage.', 'The lifecycle states, shadow mode and the feedback measures.'),
  cap('I5a', 'Screening typed questions', 'Proposed', 'A check on what is typed before it is sent, so a pasted secret or personal detail is caught on the person’s side.', [
    'Spot likely credentials, card numbers and personal identifiers', 'Tell the person and remove them, rather than send them', 'Counted, without keeping what was caught',
  ], 'A refusal list for requests about credentials and personal details.', 'The screening of the typed text itself.'),
  cap('I5', 'More monitors', 'Partly built', 'Further monitors across leasing, finance, operations and data, and a parent finding that groups related ones.', [
    'Cancellations, concessions, receivables ageing, forecast drift and repeat work orders', 'Cross-domain risk as one parent with children',
  ], `${MONITORS.length} monitors run today.`, 'The remaining monitors and parent findings.'),
  cap('I6', 'The production path', 'Partly built', 'Run the real SQL Server change data capture on a capable instance.', [
    'The enable script, retention sizing and a soak test', 'Runbook drills for stalls and re-baselining',
  ], 'The real provider is written and tested against recorded results, and there are runbooks.', 'A first run against a live log.'),
]

export const INTELLIGENCE_FUTURE: readonly Capability[] = [
  idea('F1', 'What it did for me', 'A personal ledger of what the intelligence caught, drafted and checked for you this month.', ['Findings you saw early, actions drafted and what became of them', 'Counts you can verify against the records, never an estimate of hours']),
  idea('F1a', 'See what was shared', 'For any answer, open exactly what the model was given and nothing else.', ['The tool results and the question, in one view', 'The same view for a person and an auditor']),
  idea('F2', 'An autonomy dial, turned down only', 'Let an administrator set how far the intelligence goes for each role.', ['Observe, recommend or prepare, per role', 'Never past prepare, and every change audited']),
  idea('F3', 'Show the working', 'Open any finding or answer and replay how it was reached, step by step.', ['Which rule, which figures, which tools and which checks', 'The same trace for a person and an auditor']),
  idea('F4', 'Rules by conversation', 'Describe a rule in words and get a draft to test.', ['Winston turns the wording into a draft from approved templates', 'It never activates; people review it in testing and shadow']),
  idea('F5', 'Backtest a rule before it goes live', 'Replay a draft over the history to show what it would have raised and when.', ['Hits, misses and noise, side by side for two versions', 'Evidence attached to the approval']),
  idea('F6', 'Seasonal thresholds, approved by people', 'Student housing is seasonal, so a fixed line is wrong for part of the year.', ['Proposed bands per property from history', 'A person approves each; nothing adapts silently']),
  idea('F7', 'Learning from feedback, with approval', 'Turn the reasons people give into proposed changes.', ['A proposed threshold change with the evidence behind it', 'A second person approves; nothing tunes itself']),
  idea('F8', 'Why did it stay quiet?', 'Explain silence as clearly as an alert.', ['Pick a property and a date and see each monitor’s reading', 'Shows suppression by trust, baseline or hysteresis']),
  idea('F9', 'The right model for each job', 'Choose models by task, with the cost visible.', ['A small fast one for wording and a larger one for analysis', 'A switch to change either, with the offline path always behind it']),
  idea('F10', 'Measuring the intelligence itself', 'A scorecard of how useful it is.', ['Precision and noise per rule, from feedback', 'Time from change to finding to action to recovery']),
]
