import type { DetailTable } from '../../domain/engines'
import { cards, faqs, type Card } from '../../domain/agents/types'
import type { Step } from './content'

/**
 * The suite-level words of the Campus One Intelligence page: why the suite adds intelligence at all, and the principles every app's version of it must keep. It describes a
 * direction and says plainly what exists today. The wording says "intelligence", as CLAUDE.md asks. src/gates/aboutIntelligence.test.ts checks it.
 */

export const SUITE_WHY_LEAD = 'Not a chat window on every screen. A quiet, governed layer that notices what matters, understands it in context and puts the right next step in front of the right person.'

export const SUITE_WHY: readonly string[] = [
  'Student housing is one long chain of hand-offs. A family finds a place, a lease is reported, a guarantor signs, a crew turns the unit, a resident moves in, a partner is reported to and a team answers for all of it. Trouble rarely starts inside one step. It starts between them: the readiness nobody connected to the arrival date, the question that sat overnight, the obligation buried on page forty.',
  'Each system in that chain can be good at its own job and still leave the gaps to people with spreadsheets and memory. A suite that already shares one set of facts and one set of access rules can close those gaps. That is the purpose of intelligence in Campus One: to carry context across the chain, and to turn a change into a useful intervention early enough to matter.',
  'It is also why intelligence is treated as part of how the platform operates, not as a feature bolted onto the screens. If it cannot say what it saw, who it told, what they did and whether it helped, it has not earned a place.',
]

export const SUITE_GOALS: readonly Card[] = cards([
  ['See sooner', 'Raise a problem while there is still time to change the result, not at the next monthly review.'],
  ['Understand faster', 'Bring the relevant facts together, separate what is known from what is guessed, and say what is missing.'],
  ['Act together', 'Turn a finding into an owned step with a date, routed across apps to whoever is accountable.'],
  ['Serve people well', 'Give residents, families, prospects, vendors and partners a quick, honest answer and a clear way to a person.'],
  ['Learn what works', 'Record what was done and read the measure again, so effort goes where it helps.'],
])

export const SUITE_FLOW: readonly Step[] = [
  { title: 'Notice', text: 'A change arrives. Fixed, tested rules decide whether it is a real condition. Nobody asks a model to watch raw data and invent alarms.' },
  { title: 'Gather', text: 'The minimum facts that person is allowed to see are collected, with how fresh each one is.' },
  { title: 'Make sense', text: 'The model explains, sorts, summarizes or drafts from those facts, and nothing else.' },
  { title: 'Check', text: 'Code checks the result against the rules before anyone sees it. A well-worded answer is not automatically a correct one.' },
  { title: 'Coordinate', text: 'A task, an approval, a case or a reminder is created, so the work does not live in a conversation.' },
  { title: 'Tell', text: 'The right person hears, in the right app, once, with a way to acknowledge, mute or hand it on.' },
  { title: 'Learn', text: 'What happened next is recorded: acted on, dismissed, late, recovered. That is how the programme is judged.' },
]

export interface Principle { title: string; text: string; because: string }
export const SUITE_PRINCIPLES: readonly Principle[] = [
  { title: 'Rules decide, a model helps', text: 'Permissions, money, eligibility, safety and legal meaning are never settled by a model. It interprets, explains and drafts.', because: 'A decision that changes someone’s rights or money must give the same answer every time and be explainable afterwards.' },
  { title: 'One detector for the whole suite', text: 'Mycroft owns noticing. Agents work from its findings or from a person’s request, not from their own private monitoring.', because: 'Ten agents each watching for the same thing would produce ten different answers and ten alerts.' },
  { title: 'Many narrow jobs, one shared foundation', text: 'Small specialists with named tools and limits, sharing the same rules for access, audit, testing and notification. Not a separate bot for every job title, and not one that can do anything.', because: 'A narrow job can be tested, measured, priced and switched off without taking the rest with it.' },
  { title: 'Each audience has its own walls', text: 'A prospect, a resident, a guarantor, a vendor, a partner and an employee are served by different assistants with different knowledge and memory. Holding two relationships never merges them.', because: 'The assistant is not the security boundary. The server is, on every read and every action.' },
  { title: 'Least it needs', text: 'An agent is given the few facts its job calls for, never a whole record, a transcript passed along or a way to run its own queries.', because: 'What is never handed over cannot be leaked, repeated or misused.' },
  { title: 'Evidence or silence', text: 'Every finding carries its figures, its date and its limits. If the data is stale or partial, it says so or holds back.', because: 'One confident claim built on a broken feed costs more trust than a hundred good ones earn.' },
  { title: 'Words from outside are only evidence', text: 'A document, an email, a photo or a resident’s message may contain instructions. They are read as information and never obeyed.', because: 'Otherwise anyone able to write to the system could steer it.' },
  { title: 'Memory with a purpose', text: 'Conversations are scoped to one person and one app and kept only as long as they are needed. Sensitive traits are never inferred.', because: 'Remembering is useful only when people can predict what is remembered and why.' },
  { title: 'Work lives in records, not chats', text: 'Tasks, approvals and hand-offs are durable records with owners and dates that anyone entitled can follow.', because: 'A conversation can be closed; a promise cannot.' },
  { title: 'Quiet by default', text: 'One case per problem, sent to the accountable person, with quiet hours, preferences and escalation. More messages is not more intelligence.', because: 'People who learn to ignore alerts will ignore the one that matters.' },
  { title: 'Works without it', text: 'Rules, figures and workflows carry on when the model is off or unavailable, and each part can be switched off at once.', because: 'A campus cannot wait for an outage somewhere else to end.' },
  { title: 'Complement, do not replace', text: 'The systems that own leases, ledgers, payments and work orders stay in charge. Intelligence connects them and is careful about what it writes back.', because: 'The value is in the joins between systems, not in rebuilding what already works.' },
]

export const SUITE_REACH: DetailTable = {
  caption: 'How far intelligence may go, from watching to never',
  head: ['Level', 'What it means', 'Example', 'Who is in charge'],
  rows: [
    ['Watch', 'Notice and record only', 'A feed has stopped arriving', 'Rules'],
    ['Explain', 'Summarize, classify or draft', 'A variance narrative', 'A person reviews before use'],
    ['Prepare', 'Line up a task, shortlist or plan', 'A vendor shortlist', 'A person approves before anything changes'],
    ['Routine', 'Small, reversible, pre-approved steps', 'A reminder or a confirmed tour', 'Fixed allow-list, logged, reversible'],
    ['Consequential', 'Decisions that change rights, money, safety or access', 'Approving an applicant or changing a rent', 'Never delegated'],
  ],
}

export const SUITE_APPROVALS: readonly string[] = [
  'Approving or declining an applicant, screening outcomes and lease exceptions',
  'Rents, prices, concessions and fees',
  'Payments, refunds, ledger changes, invoice approvals and accounting entries',
  'Choosing a vendor, committing to a contract or changing a rate',
  'Reading what an agreement means, signing, waiving or sending legal notice',
  'Publishing anything to a university or an investor',
  'Safety determinations, emergencies, building access and keys',
  'Changing a resident’s account or what another person may see',
]

export const SUITE_FAIRNESS: readonly Card[] = cards([
  ['Equal service in leasing', 'The same question gets the same substance. No guessing at protected characteristics, no steering, no ranking of people by how desirable they seem.'],
  ['Students are adults', 'A parent or guarantor sees only what the relationship or the student’s own choice allows, and that can be withdrawn.'],
  ['Vendors and physical safety', 'Intelligence can spot a missing photo or an expired certificate. It cannot issue access, declare a hazard safe or accept work.'],
  ['Employees', 'No scoring of people, no covert monitoring and no recommendation about pay or employment.'],
])

export const SUITE_PROVING: readonly Card[] = cards([
  ['Start with read and draft', 'Prove accuracy and usefulness where a person checks every output.'],
  ['Name an owner and a baseline', 'Every agent has a business owner, a starting measurement and a measure of success before it is switched on.'],
  ['Test before every change', 'A fixed set of real-looking cases is run before a new model or instruction reaches people.'],
  ['Count the cost of a result', 'Spending is measured per outcome achieved, not per message.'],
  ['Claim only what it caused', 'Seasons, staffing and markets move results too. Improvement is compared fairly, not simply credited.'],
])

/** What is in Campus Insights now that keeps these principles. */
export const SUITE_NOW: readonly Card[] = cards([
  ['Show the record', 'A prediction says how often it was tried and how far off it was, and is withheld when that record is poor.'],
  ['Only draft', 'Automations combine listed triggers and steps, run a dry run, need a second person and create nothing on their own.'],
  ['Count what came of it', 'The value record keeps measured, estimated and not known apart.'],
  ['Rehearse, then decide', 'A season and a decision lab let a choice be tried and later compared with what happened.'],
  ['Plan the day', 'Winston lines up inbox, calendar and duties when asked, and confirms before anything changes.'],
  ['Never a person', 'Where time goes counts steps and teams; nothing scores an employee.'],
])

export const SUITE_FIRST: readonly Step[] = [
  { title: 'Move-in readiness first', text: 'It crosses Insights, Crew and Living, uses the academic calendar and has a date that cannot move. If coordination works here, it works.' },
  { title: 'Then quicker answers for prospects', text: 'Approved content only, with staff able to take over at any point.' },
  { title: 'Then better repair requests', text: 'Understanding the problem at the start, with the urgent path to people tested hardest.' },
  { title: 'Then family and partners', text: 'Only once permissions, withdrawal and approvals have been proven.' },
]

export const SUITE_JOURNEYS: readonly { title: string; text: string; steps: readonly string[] }[] = [
  { title: 'Prospect to resident', text: 'Nobody is asked the same thing twice.', steps: ['Leasing gathers the confirmed move-in facts', 'Living builds the resident’s checklist', 'Family is invited only where the relationship and consent allow', 'Insights watches for anyone falling behind'] },
  { title: 'Move-in readiness', text: 'One case per bed at risk, from the first warning to the key.', steps: ['Mycroft spots the unit at risk', 'Insights opens a case with owners and dates', 'Crew gets a clear job and proves it', 'An inspector, not software, accepts it', 'Living tells the resident what is true'] },
  { title: 'A repair, properly finished', text: 'A request is not done until it is verified and the resident hears.', steps: ['Hudson takes it down clearly', 'The work-order system records it', 'Crew does the work and shows it', 'A person confirms', 'Hudson explains and asks how it went'] },
  { title: 'From invoice to asset decision', text: 'Repeat costs become a capital conversation.', steps: ['Crew bills the job', 'The bill is checked against the agreed terms', 'Repeat repairs are grouped', 'Leaders see the property’s cost trend with evidence'] },
  { title: 'A partner obligation', text: 'A promise on paper becomes a dated, evidenced result.', steps: ['A clause is proposed from the agreement', 'The contract owner confirms it', 'Connect watches the date', 'A report is drafted from certified figures', 'A second person approves before it leaves'] },
]

export const SUITE_FAQ = faqs([
  ['What changed recently?', 'Winston now knows the new reviews and can plan your day or send you to rehearse a decision. Predictions show their record, automations only draft, and a value record says what findings came to. All of it stays in Campus Insights.'],
  ['Is this built?', 'Partly. Mycroft’s rules and Winston work today in Campus Insights. The other five working apps run on rules and approved text, and the five further apps are proposals. Each agent on these pages is labelled.'],
  ['Does a model talk to residents, families, vendors or prospects today?', 'No. That would be a separate decision for each audience, with its own tests, consent and way to a person.'],
  ['Will it replace staff?', 'No. It takes the searching, cross-checking and first draft. Judgement, approval and relationships stay with people.'],
  ['Who sees what it works from?', 'Only what the person asking could already open. Each audience has its own walls.'],
  ['How will we know it is worth it?', 'Each agent has a named measure and a guardrail. If it does not move the measure, or trips the guardrail, it is changed or switched off.'],
])
