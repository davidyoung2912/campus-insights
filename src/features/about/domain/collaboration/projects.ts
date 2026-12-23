import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

/** Proposed: none of this is built, and nothing is sent or received. It waits for the app to have accounts of its own. */
export const PROJECTS_COLLAB: CollabPlan = {
  headline: 'From capital decision to a building operations can run',
  lead: 'Projects fail in the hand-offs: a slow approval, a long lead item, a defect nobody owns. Campus Projects is proposed to keep each waiting step, its owner and its conversation on the project.',
  why: ['A gate waits on someone and nobody says who.', 'A slip reaches the property after it has sold beds.', 'Drawings and decisions live in separate mailboxes.', 'Handover leaves operations without documents.'],
  principles: cards([
    ['Who it is waiting on', 'Every gate names a person.'],
    ['One baseline', 'Changes are approved, never silently applied.'],
    ['Early word beats late news', 'A slip is shared with those it affects.'],
    ['Operations join early', 'Handover starts before the end.'],
    ['Contractors see only their part', 'Staff talk stays inside.'],
  ]),
  moments: moments([
    ['A stage gate stalls', 'Found at the next meeting.', 'It names who it waits on and tells them.'],
    ['A milestone moves', 'Leasing hears later.', 'A knock-on alert reaches leasing and partnership.'],
    ['A change order', 'Approved in a thread of email.', 'Asked as a decision with options and recorded.'],
    ['Practical completion', 'A box of files.', 'A handover pack accepted by the property.'],
  ]),
  themes: [
    theme('govern', 'Govern', 'Decisions that stay decided.', [
      way('Stage gates with owners', 'Proposed', 'Each gate would name its approver and what it waits on.', ['Response time', 'Escalation to one named person', 'Decision log']),
      way('Decision requests', 'Proposed', 'Options, recommendation and needed-by date.', ['Consulted give views', 'Reason kept', 'Review date']),
      way('Project place page', 'Proposed', 'Titled conversations on the project.', ['Members follow access', 'Closes with the project', 'Searchable afterwards']),
    ]),
    theme('deliver', 'Deliver', 'One picture of progress.', [
      way('Blockers', 'Proposed', 'What each task waits on, and who owns it.', ['The blocker is told', 'Chain shown', 'Clearing is announced']),
      way('Early warning', 'Proposed', 'Long lead items and expiring approvals on a horizon.', ['14, 30 and 90 days', 'Worded as may affect', 'Anyone can raise a heads-up']),
      way('Contractor questions', 'Proposed', 'A question thread per package.', ['Apart from staff talk', 'Answered in one place', 'Kept on record']),
    ]),
    theme('hand', 'Hand over', 'Finished means operations can run it.', [
      way('Defects with owners', 'Proposed', 'Every deficiency would have one owner and a date.', ['Evidence codes', 'Accept or return', 'Visible to operations']),
      way('Handover pack', 'Proposed', 'Documents, warranties and open items pass to the property.', ['Accepted by name', 'Warranties on a horizon', 'Nothing lost in the move']),
    ]),
  ],
  walkthroughs: [
    walk('A late item', 'Illustrative.', [
    ['It is raised', 'As a blocker with an owner.'],
    ['Leasing is warned', 'Where signed beds depend on it.'],
    ['A decision is asked', 'Options and a date.'],
    ['The plan changes', 'Only with approval.'],
    ]),
    walk('Opening day', 'Illustrative.', [
    ['Defects close', 'Each with an owner.'],
    ['Pack accepted', 'By the property.'],
    ['Operations begin', 'With history attached.'],
    ]),
  ],
  links: links([
    ['Campus Insights development', 'Portfolio view of projects', 'Shared records', 'Contractor-only discussion'],
    ['Campus Leasing', 'Opening date risk', 'Knock-on alerts', 'Cost detail'],
    ['Campus Crew', 'Vendors on punch work', 'Job threads', 'Project finance'],
    ['Campus Capital', 'Milestones for reporting', 'Approved summaries', 'Draft positions'],
  ]),
  people: cards([
    ['Project managers', 'One list of what waits on whom.'],
    ['Approvers', 'Requests with options, not chasing.'],
    ['Property teams', 'A real handover.'],
  ]),
  safeguards: ['Money and acceptance stay with approvers.', 'Contractors see only their packages.', 'The baseline changes only through approval.'],
  next: next([
    ['Server, accounts and data', 'Proposed', 'Needed first. Insights already has development screens to start from.'],
    ['Project events and duties', 'Proposed', 'Reserved in the catalogue, not used yet.'],
    ['Contractor threads', 'Proposed', 'Would reuse the shared thread model.'],
  ]),
  faq: faqs([
    ['Is any of this built?', 'No. It is a proposal, and the app is a front-end preview with no accounts or server of its own.'],
    ['Would it replace a scheduling tool?', 'Not decided; it coordinates approvals, blockers and handover.'],
    ['Would contractors see our internal discussion?', 'No. They would read their own thread only.'],
  ]),
}
