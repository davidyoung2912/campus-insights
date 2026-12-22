import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const SAFETY_PLAN: AppPlan = {
  headline: 'Better prepared, clearer follow-up, never dispatch',
  lead: 'If anyone is in immediate danger, call 911 or your local emergency service. Campus Safety is proposed, and its intelligence would help with readiness, routine reports and learning.',
  why: [
    'After an incident the hard part is accurate records, clear messages and making sure the fix happens. Before one, it is keeping guidance current.',
    'The stakes rule out judgement by software: it never weighs credibility or blame, never predicts whether a person is dangerous and never stands between someone and emergency help.',
  ],
  tailored: cards([['Emergency first', 'Any sign of danger shows emergency instructions before anything else.'], ['Facts kept apart', 'Verified facts, reports and unknowns are labelled separately.'], ['Need-to-know', 'Sensitive cases and reporter identity are tightly restricted.'], ['Never suppresses', 'No report is filtered out or down-ranked into silence.']]),
  moments: moments([['A worried resident', 'Unsure whom to tell or what happens next.', 'A guided report with a safe contact choice, a reference and what to expect.'], ['After a drill', 'Findings are filed and forgotten.', 'Actions with owners and dates, followed to verification.']]),
  agents: [
    agent('intake', 'Guided Report Helper', 'Proposed', 'Makes reporting a concern simple and calm.', 'Residents and staff', 'A report begins.', ['Shows emergency instructions first', 'Asks neutral follow-up questions', 'Gives a reference and expectations'], 'A structured report for a person to triage.', 'Handles routine steps', 'Judges credibility, blame or urgency alone.', 'More reports, better detail.'),
    agent('message', 'Verified Message Drafter', 'Proposed', 'Helps write clear updates under pressure.', 'Authorized communicators', 'An approved need to communicate.', ['Separates facts, instructions and unknowns', 'States when the next update comes', 'Uses approved templates'], 'A draft for the approver.', 'Explains and drafts', 'Sends an emergency message.', 'Faster, calmer, consistent words.'),
    agent('actions', 'Corrective Action Keeper', 'Proposed', 'Makes sure the fix actually happens.', 'Safety and facilities owners', 'An action is due or unverified.', ['Tracks owners and dates', 'Reminds and escalates by rule', 'Requests independent verification'], 'An action list.', 'Handles routine steps', 'Closes an action unverified.', 'Fewer repeat hazards.'),
    agent('learning', 'Pattern and Readiness Summarizer', 'Proposed', 'Shows what keeps happening and what is out of date.', 'Safety leads', 'A review period or stale plan.', ['Summarizes recurring hazard types in aggregate', 'Flags overdue plan reviews and drills', 'States coverage and confidence'], 'A prevention brief.', 'Explains and drafts', 'Predicts or profiles a person.', 'Effort goes where it prevents harm.'),
  ],
  connects: cards([['With Crew', 'A facilities hazard becomes a task without exposing the case.'], ['With Living', 'Approved guidance reaches residents.']]),
  never: ['Act as emergency dispatch', 'Use facial recognition or surveil residents', 'Score people or predict violence', 'Send an emergency message without its approver'],
  rollout: cards([['1. Governance', 'Owners, policies and legal review before anything.'], ['2. Readiness', 'Current guidance and drill follow-up.'], ['3. Intake and drafting', 'Only with proven round-the-clock ownership.']]),
  measures: measures([['Follow-through', 'Corrective actions closed and verified', 'Privacy incidents'], ['Readiness', 'Plans reviewed on time', 'Any emergency routed only through software, which must be zero']]),
  faq: faqs([['Can I use it in an emergency?', 'No. Call 911 or your local emergency service.'], ['Is any of this built?', 'No. It is a proposal.']]),
}
