import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const CAPITAL_PLAN: AppPlan = {
  headline: 'Investors get answers that can be traced',
  lead: 'Campus Capital is itself proposed. Its intelligence would help capital teams answer precisely and consistently, and never make or recommend the decision.',
  why: [
    'Partners ask the same questions in different words and expect the same numbers every time. Reporting is assembled under deadline, and a figure that cannot be traced damages confidence.',
    'This is the most disclosure-sensitive audience in the suite, so intelligence works only from approved, versioned snapshots, for one partner at a time.',
  ],
  tailored: cards([
    ['Snapshot-bound', 'Answers come from the published snapshot, so the same question gets the same figure later.'],
    ['Partner isolation', 'One partner’s question can never draw on another’s material.'],
    ['Unlike values stay unlike', 'Actual, budget, forecast and scenario are never blended in a sentence.'],
    ['People conclude', 'It assembles evidence; investment and legal judgements stay with named people.'],
  ]),
  moments: moments([
    ['An investor question', 'An analyst hunts through old decks to answer consistently.', 'A drafted reply cites the report line and earlier answers, ready for approval.'],
    ['A covenant approaching', 'Noticed when the certificate is being prepared.', 'Flagged early, clearly labelled approaching, missing data or confirmed.'],
  ]),
  agents: [
    agent('inquiry', 'Investor Inquiry Drafter', 'Proposed', 'Prepares a consistent reply to a partner’s question.', 'Capital relations', 'A new inquiry.', ['Finds the related report line and past answers', 'Drafts a reply with citations', 'Routes to an owner with the response clock'], 'A draft reply.', 'Explains and drafts', 'Sends anything unapproved.', 'Quicker, consistent answers.'),
    agent('covenant', 'Covenant Early Warning Explainer', 'Proposed', 'Says which of four states a covenant is in, and what would change it.', 'Investment managers and lenders’ liaisons', 'New certified data or a due date.', ['Reads thresholds and results computed by rules', 'Explains the margin and missing inputs', 'Opens an owned review'], 'A status brief.', 'Prepares for approval', 'Declares a breach from missing data.', 'Time to act before a threshold.'),
    agent('pack', 'Reporting Pack Assembler', 'Proposed', 'Drafts the narrative around an approved snapshot.', 'Capital accounting and relations', 'The reporting calendar.', ['Checks inputs and reconciliation', 'Drafts commentary tied to measures', 'Lists what blocks publication'], 'A draft pack with a checklist.', 'Explains and drafts', 'Publishes or alters a frozen pack.', 'Shorter cycles and fewer restatements.'),
    agent('decision', 'Decision Brief Preparer', 'Proposed', 'Puts assumptions, alternatives and risks on one page.', 'Investment committee', 'A decision is scheduled.', ['Gathers current against approved thesis', 'Lists alternatives and unknowns', 'Keeps hypothetical values labelled'], 'A brief.', 'Explains and drafts', 'Recommends the final decision.', 'Better-informed meetings and a record of why.'),
  ],
  connects: cards([['From Insights', 'Approved measures and their definitions.'], ['From Projects', 'Capital project status and variance.'], ['To partners', 'Published, permitted material only.']]),
  never: ['Make or recommend an investment decision', 'Execute a call, distribution or payment', 'Put sensitive partner information in a notification preview', 'Cross partner boundaries'],
  rollout: cards([['1. Internal drafting', 'Help the team, with nothing partner-facing.'], ['2. Early warning', 'Covenant and reporting readiness.'], ['3. Partner help', 'Only after disclosure controls are proven.']]),
  measures: measures([['Timely reporting', 'On-time publication and hours per cycle', 'Post-publication corrections'], ['Responsive service', 'Age of open inquiries', 'Cross-partner disclosure, which must be zero']]),
  faq: faqs([['Is any of this built?', 'No. Campus Capital is a proposal and so is its intelligence.']]),
}
