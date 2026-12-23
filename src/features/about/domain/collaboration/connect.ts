import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

export const CONNECT_COLLAB: CollabPlan = {
  headline: 'A partnership that works from one agreed set of facts',
  lead: 'University and partnership representatives need the same numbers the operator uses, at the level their agreement allows, and a place to raise a question that will be answered.',
  why: [
    'Numbers quoted by email drift between versions.',
    'A comment gets one reply and then stops.',
    'Obligations fall due with nobody clearly responsible.',
    'Partners must never see a resident, even by accident.',
  ],
  principles: cards([
    ['Agreement decides', 'What a role may view, comment on or submit is set by the agreement.'],
    ['Approved before it is seen', 'A second person signs off reporting packages.'],
    ['Small groups hidden', 'A count under five beds is never shown.'],
    ['Publish, never leak', 'Staff text reaches a partner only when someone publishes it.'],
    ['Access leaves a trail', 'Openings and comments are recorded by role and time.'],
  ]),
  moments: moments([
    ['A figure is questioned', 'Two spreadsheets disagree.', 'One definition, source and refresh beside each measure.'],
    ['A comment', 'Lost in an inbox.', 'Answered in the evidence room, and the team is told.'],
    ['An obligation', 'Missed at renewal.', 'Evidence recorded as title and reference, and late ones flagged inside.'],
    ['A new fact to share', 'Forwarded by hand.', 'Published with a preview and withdrawable.'],
  ]),
  themes: [
    theme('align', 'Agree', 'One version of the facts.', [
      way('Agreements and roles', 'Built', 'What each partner role may view, comment on or submit.', ['Only agreements you are party to', 'Roles differ by duty', 'The server enforces them']),
      way('Agreed scorecard', 'Built', 'Bed-count measures with definition and source.', ['A small-number rule', 'Refresh date shown', 'No resident-level data']),
      way('Approved packages', 'Built', 'Reporting packages signed off by a second person.', ['A partner sees them only once approved', 'Commentary blocks may be chosen for packs', 'Reproducible']),
    ]),
    theme('work', 'Work together', 'Obligations and questions.', [
      way('Obligations and evidence', 'Built', 'Obligations with evidence as a title and reference code.', ['Never a link or a file', 'Due dates visible', 'Late ones reach the internal partner team']),
      way('Evidence room comments', 'Built', 'Short comments that staff answer once, shown in the team’s thread.', ['Internal notes stay apart', 'Every opening recorded', 'Both sides see the answer']),
      way('Published updates', 'Built', 'The property team publishes what it chooses, with a preview.', ['Appears in the evidence room', 'Withdrawal is logged', 'Nothing by default']),
    ]),
    theme('reach', 'Staying in touch', 'Without opening a side door.', [
      way('A plain Updates list', 'Built', 'Where each agreement has got to and when it is next reviewed.', ['Your own agreements only', 'No staff names', 'Dated']),
      way('Internal alerts when you comment', 'Built', 'The partner team is told in their channel.', ['Short cards with no free text', 'Partnership milestones too', 'Simulated only']),
      way('A shared channel for one university', 'Built', 'A simulated Slack Connect channel approved by two people.', ['Only publications post', 'Nothing internal is routed there', 'Nothing reaches a real Slack']),
    ]),
  ],
  walkthroughs: [
    walk('A comment on a measure', 'Question to answer.', [
      ['Read the scorecard', 'With definition and date.'],
      ['Comment', 'A short note in the evidence room.'],
      ['The team is told', 'And answers once.'],
      ['It is on record', 'Who opened it and when.'],
    ]),
    walk('A package for the board', 'Approved before it is seen.', [
      ['Staff write commentary', 'By property.'],
      ['Choose blocks', 'For the partner pack.'],
      ['A second person approves', 'Then it appears.'],
    ]),
  ],
  links: links([
    ['Partnership team (Campus Insights)', 'Packages, comments, obligations, publications', 'Evidence room and published items', 'Internal threads and findings'],
    ['Development and projects', 'Milestones agreed in the agreement', 'Approved reports', 'Cost detail'],
    ['Campus Living (residents)', 'Nothing', 'Nothing', 'Any resident record'],
    ['Simulated Slack Connect', 'Published items only', 'One approved channel', 'Internal cards'],
  ]),
  people: cards([
    ['Housing directors', 'Agreed measures and reports.'],
    ['Facilities representatives', 'Project milestones and building condition summaries.'],
    ['Partner administrators', 'Who may comment or submit.'],
  ]),
  safeguards: [
    'No resident-level records, ever.',
    'Groups too small to be anonymous are hidden.',
    'Two people for anything outward.',
    'No files or links, only reference codes.',
  ],
  next: next([
    ['Partner results linked to project and asset performance', 'Partly built', 'Agreements, scorecards and obligations exist; the link does not.'],
    ['Retention and removal of shared threads', 'Proposed', 'No schedule removes them.'],
    ['A real connection to a partner’s tools', 'Proposed', 'Nothing connects outside the demonstration.'],
  ]),
  faq: faqs([
    ['Can we see residents?', 'No.'],
    ['Can we see internal discussion?', 'No, only what is published.'],
    ['Is Slack live?', 'No, it is simulated.'],
  ]),
}
