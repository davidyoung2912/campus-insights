import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

/** Proposed: none of this is built, and nothing is sent or received. It waits for the app to have accounts of its own. */
export const SAFETY_COLLAB: CollabPlan = {
  headline: 'Follow-up that nobody drops, never emergency dispatch',
  lead: 'If anyone is in immediate danger, call 911 or your local emergency service. Campus Safety is proposed for readiness and the coordination that follows: reports with an owner, checks that are seen and lessons that reach the next property.',
  why: ['A report is made and nobody owns it.', 'A missed check is discovered after it matters.', 'Messages differ between staff and residents.', 'The same hazard repeats at another site.'],
  principles: cards([
    ['Never emergency dispatch', 'Emergencies go to emergency services.'],
    ['One owner per report', 'With a response time.'],
    ['Verified words only', 'A second person approves what goes to residents.'],
    ['Protect the reporter', 'Access is narrow and recorded.'],
    ['Learn, do not blame', 'Reviews change checklists, not people’s records.'],
  ]),
  moments: moments([
    ['A broken light', 'Reported twice, fixed late.', 'One report, one owner, a date, and the reporter told.'],
    ['A missed drill', 'Nobody noticed.', 'Shown on the day board.'],
    ['A severe weather day', 'Phone calls.', 'Roles, situation reports and tasks, with approved notices.'],
    ['A repeat hazard', 'Fixed again elsewhere.', 'Seen before, and a change to the checklist.'],
  ]),
  themes: [
    theme('report', 'Report', 'Speaking up should be easy.', [
      way('Guided report with a reference', 'Proposed', 'A report would reach one owner with a safe contact preference.', ['Acknowledged', 'Response time', 'Restricted access']),
      way('Follow-up thread', 'Proposed', 'Questions to the reporter, apart from staff talk.', ['Contact preference honoured', 'Kept on record', 'Codes for sensitive items']),
      way('Updates to the reporter', 'Proposed', 'Plain status without internal names.', ['Dated', 'Minimal', 'Their own report only']),
    ]),
    theme('respond', 'Coordinate the response', 'After emergency services, the follow-up.', [
      way('Roles and situation reports', 'Proposed', 'Lead, operations, communications, records.', ['Hand-over accepted', 'Late reports flagged', 'Append-only log']),
      way('Reachable and safe to work', 'Proposed', 'An acknowledgement from staff on duty.', ['No location', 'No presence history', 'Not an alarm']),
      way('Approved notices', 'Proposed', 'Plain wording to residents and family within consent.', ['Two people', 'By place, not by person', 'Labelled as recorded when nothing is sent']),
    ]),
    theme('learn', 'Prevent and learn', 'Fewer repeats.', [
      way('After-action review', 'Proposed', 'Actions and a playbook change.', ['Owners and dates', 'Visible across properties', 'Reviewed later']),
      way('Missed checks on the day board', 'Proposed', 'So they are caught.', ['Owner named', 'Early warning', 'Coverage by property']),
    ]),
  ],
  walkthroughs: [
    walk('A hazard report', 'Illustrative.', [
    ['Reported', 'With a reference.'],
    ['Owned', 'With a time.'],
    ['Fixed', 'By a work order.'],
    ['Reporter told', 'And the lesson kept.'],
    ]),
    walk('A severe day', 'Illustrative.', [
    ['Declared', 'With roles.'],
    ['Reports on a rhythm', 'From the lead.'],
    ['Notice approved', 'Then shown.'],
    ['Review', 'Changes made.'],
    ]),
  ],
  links: links([
    ['Campus Living', 'Reports and approved notices', 'The resident’s own app', 'Investigation notes'],
    ['Campus Crew', 'Make-safe work', 'Jobs', 'Reporter identity'],
    ['Campus Family', 'Emergency notices within consent', 'In-app notices', 'Details of the report'],
    ['Campus Insights', 'Aggregate trends', 'Reviews', 'Sensitive free text'],
  ]),
  people: cards([
    ['Residents and staff', 'A safe way to say something.'],
    ['Safety leads', 'One queue with owners.'],
    ['Leaders', 'Verified status and lessons.'],
  ]),
  safeguards: ['Not dispatch, police, fire, medical, alarms or access control.', 'Sensitive reports are restricted and never posted to shared channels.', 'No location tracking.'],
  next: next([
    ['Governance and accounts first', 'Proposed', 'Information and preparedness before any urgent use.'],
    ['Report routing', 'Proposed', 'Would reuse owners and response times.'],
    ['Incident tools', 'Proposed', 'Would reuse the incident command built for staff.'],
  ]),
  faq: faqs([
    ['Is any of this built?', 'No. It is a proposal, and the app is a front-end preview with no accounts or server of its own.'],
    ['Can I report an emergency here?', 'No. Call 911 or your local emergency service.'],
    ['Who would see my report?', 'A small, named set of people, with access recorded.'],
  ]),
}
