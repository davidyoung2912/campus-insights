import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

export const LEASING_COLLAB: CollabPlan = {
  headline: 'Prospects, families and the leasing team, without the dropped ball',
  lead: 'A prospect who waits two days for a reply has usually toured somewhere else. Campus Leasing keeps every question, tour and application message with a person who answers it, and tells the team what other teams know.',
  why: [
    'Questions arrive at all hours and go to whoever sees them, or to nobody.',
    'Tour, application and follow-up messages end up in separate inboxes.',
    'Leasing keeps selling beds that facilities already knows will not be ready.',
    'Applications involve more than one person: co-applicants and family.',
  ],
  principles: cards([
    ['A person behind every handover', 'Where an approved answer is not enough, a question goes to a person with your consent.'],
    ['Nothing promised that was not checked', 'Availability carries the date it was checked, and an unknown is never zero.'],
    ['One thread per conversation', 'Application and tour messages stay with the record.'],
    ['Staff see only their properties', 'Assignment decides what a consultant or coordinator sees.'],
    ['No account, no pressure', 'A visitor browses, asks and books a tour without signing in.'],
  ]),
  moments: moments([
    ['A late-night question', 'It waits in a shared mailbox.', 'An approved answer, or a hand-off to a person.'],
    ['A move-in date slips', 'Leasing hears from an unhappy family.', 'A knock-on alert names the signed beds that may be affected.'],
    ['A tour needs moving', 'Phone tag.', 'Find it by reference and move it; the property holds the same booking.'],
    ['Someone is out sick', 'Their leads go cold.', 'A hand-off moves the work to a named person, who accepts it or returns it.'],
  ]),
  themes: [
    theme('prospect', 'With prospects and families', 'Clear, honest, answered.', [
      way('Approved answers and hand-off', 'Built', 'Fourteen approved answers, then a person when they are not enough.', ['The hand-off needs your consent', 'An answer never promises a price or place', 'The team sees the question in their work']),
      way('Staffed tours', 'Built', 'Book, move twice at most or cancel by reference.', ['You and the property hold the same booking', 'Tour messages sit on the tour’s thread', 'Reminders are worked out, never sent']),
      way('Application messages', 'Built', 'A shared thread on the application, with the leasing team answering.', ['Staff see it beside their internal thread, clearly labelled', 'You only read what was written to you', 'The application itself stays in the system that owns it']),
      way('Co-applicants', 'Built', 'Invite a co-applicant who follows their own part.', ['Each sees only their own part', 'The applicant’s own timeline shows progress', 'Status moves only when the application system reports it']),
      way('Group and summer enquiries', 'Built', 'Ask for 1 to 500 beds; the team sees it in their review.', ['Nothing is held or priced until the team answers', 'The enquiry reaches the right people', 'No spreadsheet hand-over']),
    ]),
    theme('team', 'Inside the leasing team', 'Nobody drops a lead.', [
      way('Team inbox and hand-offs', 'Built', 'One list for the leasing team, with duty hand-offs that are accepted or returned.', ['Needs me, waiting, coming up and information', 'Act from the row', 'Nothing passed on is lost: it is accepted or returned']),
      way('Internal threads on leads and tours', 'Built', 'Staff talk about an application without the applicant seeing it.', ['Separate from the shared side', 'Mentions only offer people who can see the record', 'History is kept']),
      way('Announcements and the day', 'Built', 'Team announcements and a day view with tours, deadlines and cover.', ['Read and confirm for the team', 'Coverage by property', 'A second person for anything outward']),
      way('Why a lead was lost', 'Built', 'Record one of six reasons so the next person learns.', ['Reasons add up for the manager', 'No names in the totals', 'Not a score of the consultant']),
    ]),
    theme('across', 'With the other teams', 'Leasing hears early.', [
      way('Turn and opening warnings', 'Built', 'Signed beds in units that may not be ready reach the leasing manager, with heads-ups from any staff member.', ['Worded as “may affect”', 'Comes before the move date', 'Leads to a case or an action']),
      way('Lease to Campus Living', 'Built', 'A reported signed lease issues an invitation so the resident starts with their details.', ['No resident account is made', 'The application stays in its own system', 'Family members are invited by the property team']),
      way('Lead and renewal reminders in simulated Slack', 'Built', 'Counts of overdue follow-ups and approaching renewals reach the duty channel.', ['Counts only, no names', 'Told once a week for a place', 'Nothing is sent to a real Slack']),
    ]),
  ],
  walkthroughs: [
    walk('A question that becomes a tour', 'From a visitor to a conversation.', [
      ['Browse and ask', 'An approved answer covers the basics.'],
      ['Hand off to a person', 'With consent.'],
      ['Book a tour', 'At a free time.'],
      ['Apply', 'Messages stay on the application.'],
      ['Move to Campus Living', 'An invitation when a lease is reported.'],
    ]),
    walk('A unit that will not be ready', 'Before it becomes a complaint.', [
      ['A turn slips', 'Facilities or Crew records it.'],
      ['Leasing is told', 'With the beds that may be affected.'],
      ['The manager decides', 'Reassign, offer or tell the family, in their own words.'],
    ]),
  ],
  links: links([
    ['Campus Insights', 'Lead outcomes, group enquiries, pace and knock-ons', 'Reviews, shared threads and alerts', 'Staff-only analysis never reaches a prospect'],
    ['Campus Living', 'Invitation after a reported lease', 'An invitation code', 'Application detail beyond name, property and source'],
    ['Campus Family', 'Supporters and guarantors invited by the property team', 'Invitations', 'Family sees no lead history'],
    ['Campus Crew and facilities', 'Unit readiness', 'Turn status and heads-ups', 'Vendor records never reach prospects'],
  ]),
  people: cards([
    ['Prospects and applicants', 'Answers, a booking they can change and one place for messages.'],
    ['Consultants and coordinators', 'Their properties only, one list, and hand-offs that are acknowledged.'],
    ['Leasing managers', 'Lost reasons, late openings and a team view without chasing.'],
    ['Marketing managers', 'Announcements and fee updates that the team confirms.'],
  ]),
  safeguards: [
    'A repeat and a new lead get the same words, so nobody learns whether an address was seen.',
    'Shared and internal threads are separate, and no message moves across.',
    'Availability is dated; rent is the rate card, with monthly fees beside it.',
    'Verification codes, applications and reminders are simulated.',
  ],
  next: next([
    ['Real reminders and messages', 'Partly built', 'Worked out and logged; nothing is sent.'],
    ['Roommate exploration', 'Proposed', 'Not built.'],
    ['Self-guided tours with a shared plan', 'Proposed', 'Not built.'],
  ]),
  faq: faqs([
    ['Can a prospect see internal notes?', 'No. Only the shared side of a thread.'],
    ['Does a hand-off share my details?', 'Only with your consent, and only with the team answering.'],
    ['Is anything sent?', 'No. Messages and reminders are simulated.'],
  ]),
}
