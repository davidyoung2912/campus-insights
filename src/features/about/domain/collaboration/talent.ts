import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

/** Proposed: none of this is built, and nothing is sent or received. It waits for the app to have accounts of its own. */
export const TALENT_COLLAB: CollabPlan = {
  headline: 'Coverage, learning and hand-overs that people can see',
  lead: 'Operations depend on the person who is meant to be there. Campus Talent is proposed to make vacancies, due training and hand-overs visible to the people who plan the day, without scoring anyone.',
  why: ['A vacant duty is found when it is needed.', 'Training expires quietly.', 'A new starter waits for access and a buddy.', 'When someone leaves, their open work leaves with them.'],
  principles: cards([
    ['People first', 'Support, not surveillance.'],
    ['Coverage by property, never ranking by person', 'Measures describe places.'],
    ['A named backup', 'Every duty has one.'],
    ['Private by default', 'Personal development stays with the person and their manager.'],
    ['A person decides', 'No automated judgement about anyone.'],
  ]),
  moments: moments([
    ['A vacancy', 'Discovered on a busy day.', 'Shown on the property day board and responsibility map.'],
    ['A new starter', 'Chases access.', 'A joining checklist with owners and dates.'],
    ['Training falls due', 'Missed.', 'Asked for and confirmed, coverage by property.'],
    ['Someone leaves', 'Work is lost.', 'A hand-over pack accepted by the next person.'],
  ]),
  themes: [
    theme('cover', 'Coverage', 'So the day is staffed.', [
      way('Vacant duties on the day board', 'Proposed', 'A gap would be visible where the work is planned.', ['Named backup', 'Cover while away', 'Early warning']),
      way('Cover requests', 'Proposed', 'Asking for cover would reach one named manager.', ['Response time', 'Accept or decline with reason', 'Recorded']),
      way('Load by team', 'Proposed', 'Counts of items by team and week.', ['Never judgements about people', 'Helps plan hiring', 'Aggregated']),
    ]),
    theme('grow', 'Joining and learning', 'Ready to do the work.', [
      way('Joining checklist', 'Proposed', 'Tasks with owners across teams.', ['IT, keys, training', 'Due dates', 'Missed items shown']),
      way('Required learning', 'Proposed', 'Courses asked for and confirmed.', ['Read and confirm', 'Coverage by property', 'Reminders to the outstanding']),
      way('Questions and saved answers', 'Proposed', 'How we do this, at the moment of need.', ['Owner and review date', 'Follows access', 'Built from real questions']),
    ]),
    theme('move', 'Moving on', 'No cliff edge.', [
      way('Hand-over packs', 'Proposed', 'Open work and responsibilities move together.', ['Accepted by the new owner', 'Nothing stalls', 'History kept']),
      way('Role changes', 'Proposed', 'Access and places follow the role.', ['Leaving a role leaves its places', 'Channels updated', 'Audited']),
    ]),
  ],
  walkthroughs: [
    walk('A starter’s first week', 'Illustrative.', [
    ['Checklist opens', 'With owners.'],
    ['A buddy is named', 'And told.'],
    ['Training is confirmed', 'By property.'],
    ]),
    walk('A departure', 'Illustrative.', [
    ['Pack assembled', 'From open work.'],
    ['Accepted', 'By the successor.'],
    ['Duties updated', 'No gaps.'],
    ]),
  ],
  links: links([
    ['Campus Insights', 'Coverage and vacancies', 'Responsibility map and day board', 'Performance conversations'],
    ['Campus Safety', 'Training that safety relies on', 'Coverage by property', 'Health information'],
    ['Campus Crew', 'Vendor competence stays with vendor', 'Company documents', 'Staff records'],
  ]),
  people: cards([
    ['Staff', 'Clear tasks and fair cover.'],
    ['Managers', 'Gaps before they hurt.'],
    ['People teams', 'Hand-overs that hold.'],
  ]),
  safeguards: ['No rankings or activity tracking.', 'Sensitive records take codes, not free text.', 'Nothing personal goes to a shared channel.'],
  next: next([
    ['Server, accounts and data', 'Proposed', 'Needed first.'],
    ['Joining and hand-over events', 'Proposed', 'Reserved, not used yet.'],
    ['Coverage on the day board', 'Proposed', 'Would reuse the day view built for staff.'],
  ]),
  faq: faqs([
    ['Is any of this built?', 'No. It is a proposal, and the app is a front-end preview with no accounts or server of its own.'],
    ['Would it monitor staff?', 'No.'],
    ['Who would see a person’s development notes?', 'The person and their manager, within their access.'],
  ]),
}
