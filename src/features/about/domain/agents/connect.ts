import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const CONNECT_PLAN: AppPlan = {
  headline: 'Promises in agreements become dates somebody owns',
  lead: 'Partnerships run on documents, milestones and trust. The proposal reads the agreement, watches the dates and drafts the report, with people approving every word that leaves.',
  why: [
    'A university or public-private agreement holds obligations that last years and outlive the people who negotiated them. They are easy to miss because they sit in pages of text, and a missed notice or a late report costs trust that is slow to rebuild.',
    'What a partner sees is also sensitive. The intelligence works from an agreement’s own entitlements, keeps small counts hidden and never turns an extracted clause into a fact until the contract owner has confirmed it.',
  ],
  tailored: cards([
    ['Cites the page', 'Every proposed obligation points to the words it came from, so a lawyer can check it in seconds.'],
    ['Draft until confirmed', 'Nothing extracted starts a reminder or a disclosure before a person validates it.'],
    ['Agreement-scoped', 'Each partner sees only what their agreement allows, and never resident-level records.'],
    ['Disclosure checked by rule', 'Small-number suppression and recipient checks run before anything is assembled.'],
    ['Formal and neutral', 'Summaries separate evidence from interpretation of the relationship.'],
  ]),
  moments: moments([
    ['A new amendment', 'Someone reads it once and the new notice period is forgotten.', 'Draft obligations with page references appear for legal review, then become tracked dates.'],
    ['Quarterly report', 'Days of gathering figures and chasing sources.', 'A draft with each figure traced to its certified measure and a list of what is still missing.'],
    ['After a partner meeting', 'Actions live in someone’s notebook.', 'Proposed decisions and owners to confirm while memories are fresh.'],
  ]),
  agents: [
    agent('obligations', 'Obligation Reader', 'Proposed', 'Turns contract language into a reviewable list of duties.', 'Partnership managers and legal reviewers', 'An agreement or amendment is added, or a scheduled review.',
      ['Finds dates, deliverables, owners and notice windows', 'Cites the clause for each', 'Marks uncertain readings'], 'A draft obligation register.', 'Explains and drafts', 'Decides what a contract means.', 'Fewer missed duties and hours saved on reading.', 'Obligations with evidence are recorded by people today. No document is read.'),
    agent('milestones', 'Milestone Watch', 'Partly built', 'Warns early when a deadline is at risk.', 'Partnership owners', 'A due date nears, evidence is missing or work is blocked.',
      ['Tracks timers from confirmed obligations', 'Summarizes what is blocking', 'Proposes actions'], 'A risk case with owners.', 'Prepares for approval', 'Sends a partner notice without approval.', 'On-time delivery and a calmer relationship.', 'Obligation timing is shown today. Early risk summaries are new.'),
    agent('report', 'Partner Report Assembler', 'Partly built', 'Builds the first draft of the report from approved data.', 'Reporting coordinators and approvers', 'The reporting calendar or a partner request.',
      ['Collects only what the agreement permits', 'Runs disclosure checks', 'Drafts commentary and lists gaps'], 'A draft report with its evidence list.', 'Explains and drafts', 'Publishes. A second person always approves.', 'Faster reporting with stronger provenance.', 'Scorecards and two-person approved packages work today. Drafting is new.'),
    agent('liaison', 'University Operations Liaison', 'Proposed', 'Keeps move-in, outages and calendars in step with the university.', 'Campus liaisons and university offices', 'A calendar change, an operational notice or a request.',
      ['Drafts the message', 'Summarizes who is affected', 'Names the approval path'], 'A draft notice and action record.', 'Prepares for approval', 'Contacts a partner on its own.', 'Fewer surprises between organizations.', 'Relayed notices and resource links exist today.'),
    agent('handover', 'Project and Handover Watcher', 'Proposed', 'Keeps capital work and its handover visible.', 'Project owners and facilities liaisons', 'A milestone, change or defect.',
      ['Summarizes schedule and cost risks from the source records', 'Lists missing handover evidence', 'Links to the agreement duty'], 'A project brief and gap list.', 'Prepares for approval', 'Accepts a change or a building.', 'Smoother handovers and fewer late defects.', 'Project measures sit in Campus Insights; the link to agreements is not built.'),
    agent('actions', 'Meeting and Action Keeper', 'Proposed', 'Turns a discussion into commitments.', 'Both partnership teams', 'Notes are added or a partner raises an issue.',
      ['Drafts decisions, owners and dates', 'Flags anything uncertain', 'Tracks confirmation'], 'A summary and draft actions.', 'Prepares for approval', 'Assigns someone who has not agreed.', 'Better follow-through with less administration.', 'Comments and replies in the evidence room exist today.'),
    agent('renewal', 'Partnership Health and Renewal Brief', 'Proposed', 'Prepares leaders for the review that matters.', 'Executives, legal and finance', 'A quarterly review, a renewal window or a material risk.',
      ['Gathers performance, open duties and issues', 'Separates evidence from judgement', 'Drafts an agenda'], 'A brief and review agenda.', 'Explains and drafts', 'Recommends ending or signing an agreement.', 'Renewals start informed and early.', 'Scorecards and obligations provide the raw material.'),
  ],
  connects: cards([
    ['From Insights', 'Certified measures feed reports, never a separate calculation.'],
    ['From Crew and Living', 'Operational facts arrive only as aggregates an agreement allows.'],
    ['To the university', 'Approved, traceable documents, delivered with a record of who approved them.'],
  ]),
  never: ['Show a partner resident-level information or a count small enough to identify anyone', 'Publish or send without a second person', 'State a legal interpretation as fact', 'Mix one partner’s documents with another’s'],
  rollout: cards([
    ['1. Legal comfort', 'Confirm which documents may be processed and how.'],
    ['2. Read and review', 'Obligation drafts, validated by the contract owner.'],
    ['3. Watch and report', 'Milestone risk and report drafts.'],
    ['4. Coordinate', 'Meetings, notices and renewal briefs.'],
  ]),
  measures: measures([
    ['Nothing missed', 'Deliverables on time', 'Unvalidated obligations acted on, which should be zero'],
    ['Lighter reporting', 'Hours per reporting cycle and corrections after publication', 'Wrong recipient or over-disclosure'],
  ]),
  faq: faqs([
    ['Can it be trusted with a contract?', 'As a reader that shows its source, yes. As the authority on meaning, no.'],
    ['Does the partner see the drafts?', 'No. Only what has been approved.'],
  ]),
}
