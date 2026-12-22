import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const PROJECTS_PLAN: AppPlan = {
  headline: 'Late surprises become early conversations',
  lead: 'Campus Projects is proposed. Its intelligence would connect a slow reply, a long lead time and a waiting approval before they become a missed opening.',
  why: [
    'A student-housing opening is tied to an academic year. Delay is rarely one large event; it is several small ones in different tools that nobody joined up.',
    'Money and acceptance are consequential, so intelligence points and prepares while approvers decide and the baseline changes only through approval.',
  ],
  tailored: cards([
    ['Deadline-aware', 'Risk is judged against the term opening, not only the schedule line.'],
    ['Cause, not blame', 'It shows linked items and avoids declaring fault.'],
    ['Company walls', 'A contractor sees only its own material.'],
    ['Continuity to operations', 'Handover gaps are followed into warranty and into the live property.'],
  ]),
  moments: moments([['A quiet slip', 'A late answer to a question holds an order that holds a floor.', 'The chain is shown in one warning while there is still slack.'], ['Handover', 'Manuals and warranties are chased for months.', 'A gap list is kept current and checked before acceptance.']]),
  agents: [
    agent('delay', 'Delay Early Warning', 'Proposed', 'Joins small slips into one clear warning.', 'Project managers', 'A late question, submittal, delivery or approval.', ['Follows dependencies computed by rules', 'Explains what is exposed and by when', 'Suggests whom to ask'], 'A risk note.', 'Prepares for approval', 'Changes the schedule of record.', 'Weeks of notice instead of days.'),
    agent('change', 'Change Request Summarizer', 'Proposed', 'Sets out cause, cost, time and alternatives.', 'Approvers', 'A change is submitted.', ['Summarizes documents', 'Checks required evidence is present', 'Shows effect on baseline figures computed by code'], 'A review sheet.', 'Explains and drafts', 'Approves a change or pay application.', 'Faster, better-informed approvals.'),
    agent('documents', 'Drawing and Request Finder', 'Proposed', 'Gets people to the current version.', 'Field and design teams', 'A question or a new revision.', ['Finds current documents', 'Flags superseded references', 'Links issue to affected work'], 'A cited answer.', 'Explains and drafts', 'Treats an old revision as current.', 'Less rework.'),
    agent('handover', 'Handover Completeness Checker', 'Proposed', 'Makes sure operations can actually run what was built.', 'Operations and project teams', 'Acceptance approaches.', ['Compares the package with the required list', 'Tracks open defects', 'Prepares the acceptance review'], 'A gap list.', 'Prepares for approval', 'Accepts the building.', 'Fewer early-life failures.', 'Campus Insights has development screens this could build on.'),
  ],
  connects: cards([['To Insights', 'Approved operating assumptions arrive with the asset.'], ['To Leasing', 'Verified opening dates and inventory.'], ['To Crew and Living', 'Assets, warranties and readiness.']]),
  never: ['Approve money, a contract, a baseline or completion', 'Let the party who fixed a defect verify it', 'Track people’s location without an agreed policy', 'Replace the scheduling or accounting record'],
  rollout: cards([['1. Find and summarize', 'Documents and change summaries.'], ['2. Warn', 'Delay signals once dependency data is reliable.'], ['3. Hand over', 'Completeness checks and early-life learning.']]),
  measures: measures([['On-time delivery', 'Milestones on baseline', 'False alarms'], ['Clean handover', 'First-pass completeness', 'Unapproved baseline changes, which should be zero']]),
  faq: faqs([['Is any of this built?', 'No. Only the development measures in Campus Insights exist today.']]),
}
