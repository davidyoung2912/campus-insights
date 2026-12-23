import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

export const CREW_COLLAB: CollabPlan = {
  headline: 'Vendors and turn crews, in step with the property',
  lead: 'A vague job description costs a visit and a missing photo costs a dispute. Campus Crew keeps the offer, the question, the visit, the evidence and the review on one record shared with the property.',
  why: [
    'A vendor who cannot ask a question guesses, or drives out and leaves.',
    'Work finished on site is not finished until the property accepts it.',
    'Expiring certificates surface on the day, not before.',
    'What a crew sees on a unit rarely reaches the people who plan it.',
  ],
  principles: cards([
    ['Only your own jobs', 'A company sees its own work; a technician sees what they are assigned.'],
    ['Accept or decline, with a reason', 'Nobody has to chase an answer.'],
    ['Evidence, not argument', 'A checklist, hours and a sample picture code travel with the work.'],
    ['Reviews are explained', 'Rework and rejection carry a fixed reason.'],
    ['No worker is ranked', 'Scorecards describe the company.'],
  ]),
  moments: moments([
    ['A question about access', 'A call to whoever answers.', 'A fixed-topic question on the job with a reply from the property.'],
    ['A blocked visit', 'Found out when the resident calls.', 'The exception is recorded with a reason and reaches the property.'],
    ['A rework', 'A verbal complaint.', 'Sent back with a reason, at most twice.'],
    ['A lapsed certificate', 'Discovered on the morning of the work.', 'Flagged ahead, with the company’s state worked out from dates.'],
  ]),
  themes: [
    theme('offer', 'Agree the work', 'Before anyone drives anywhere.', [
      way('Offers and answers', 'Built', 'Offers expire, and you accept, decline with a reason or assign a worker.', ['A declined offer frees the property to act', 'Expiry means nothing waits for ever', 'A job with a visit cannot be quietly reassigned']),
      way('Ask a question', 'Built', 'A fixed topic and short note, answered by the property.', ['The thread sits on the job', 'Appears on the property team’s side', 'Contacts and links are not allowed in notes']),
      way('Company compliance', 'Built', 'Company and worker documents with their state.', ['Worked out from dates and a hand-set suspension', 'Expiry reaches the vendor manager', 'An ineligible company is not offered new work']),
    ]),
    theme('site', 'Do the work, show the work', 'A shared picture of the visit.', [
      way('On-site record', 'Built', 'Arrive, checklist, materials, hours, exceptions and complete.', ['The page lists what is missing before hand-over', 'Evidence is a sample code, never a file', 'A blocked visit reaches the property']),
      way('Record on the unit', 'Built', 'Say a unit was treated, needs something replaced, had a part used or a door repaired.', ['The office sees it and closes it', 'It reaches the condition review', 'The work order does not change']),
      way('Unit checks', 'Built', 'Pest, water and inspection checks as fixed answers.', ['Only after arrival', 'No photos, files or free text', 'Follow-up is owned by the property']),
    ]),
    theme('close', 'Close the loop', 'So it is done on both sides.', [
      way('Property review', 'Built', 'Accept, send back or reject with a reason.', ['At most two reworks', 'Every decision is audited', 'The crew sees the outcome']),
      way('Turn crews', 'Built', 'A lead’s day on one floor, in one phase, each unit done or for rework.', ['The turn board shows readiness to the property', 'Late units are seen early', 'A temporary channel may exist in simulated Slack']),
      way('Published notes and Updates', 'Built', 'Approved notes from the property appear with your messages, with a list of where your jobs have got to.', ['Only what was deliberately published', 'Withdrawal is possible', 'No internal talk']),
      way('A shared channel for one turn programme', 'Built', 'A simulated Slack Connect channel with one vendor, approved by a second person.', ['Only published notes are posted there', 'Internal cards are never routed to it', 'Nothing is sent to a real Slack']),
      way('Scorecards', 'Built', 'Seven measures, shared with the company.', ['No worker is named', 'A ratio with nothing behind it is shown as such', 'Starting values are untuned']),
    ]),
  ],
  walkthroughs: [
    walk('A repair, offer to acceptance', 'Both sides stay informed.', [
      ['Offered', 'With a window and an expiry.'],
      ['Ask', 'About access.'],
      ['Visit', 'Checklist and evidence.'],
      ['Review', 'Accepted, or sent back with a reason.'],
    ]),
    walk('Turn week', 'Many units, one picture.', [
      ['Plan by floor', 'A lead sees one floor and phase.'],
      ['Mark units', 'Done or for rework.'],
      ['Raise what you see', 'Record on the unit.'],
      ['Leasing is warned', 'When a signed bed is at risk.'],
    ]),
  ],
  links: links([
    ['Property facilities team', 'Jobs, questions, evidence, reviews', 'Shared job thread and review', 'Their internal talk and findings'],
    ['Campus Insights', 'Unit records, turn status, blocked visits', 'Reviews and alerts', 'Your pay or other vendors’ data is not shown to you'],
    ['Campus Living (residents)', 'Only that a job is under way', 'Through the office', 'Crew never contacts a resident'],
    ['Campus Leasing', 'Readiness of units', 'Through the property', 'No leasing data reaches Crew'],
  ]),
  people: cards([
    ['Vendor administrators', 'Company state, documents and scorecards.'],
    ['Dispatchers', 'Offers, assignment and questions in one queue.'],
    ['Technicians', 'Just their work, with a clear checklist.'],
    ['Turn crew leads', 'One floor at a time, shared with the property.'],
  ]),
  safeguards: [
    'A company sees only itself.',
    'No door credential and no file upload.',
    'Scorecards name no worker.',
    'Published text is deliberate; staff talk never reaches Crew.',
  ],
  next: next([
    ['Invoices and door credentials', 'Proposed', 'Not built.'],
    ['Longer question threads by default', 'Partly built', 'The job thread exists; the fixed-topic limits remain.'],
    ['Real delivery of notices', 'Partly built', 'Worked out and logged; nothing is sent.'],
  ]),
  faq: faqs([
    ['Can a technician see other jobs?', 'No.'],
    ['Is Slack connected?', 'No, the shared channel is simulated.'],
    ['Who decides if work is accepted?', 'The property team.'],
  ]),
}
