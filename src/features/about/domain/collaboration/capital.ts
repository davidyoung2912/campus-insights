import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

/** Proposed: none of this is built, and nothing is sent or received. It waits for the app to have accounts of its own. */
export const CAPITAL_COLLAB: CollabPlan = {
  headline: 'Partners and the teams who answer them, working from approved facts',
  lead: 'Capital conversations are disclosure-sensitive. Campus Capital is proposed to give each partner a place to ask, receive and acknowledge, and give the team one owner and one approved answer for each.',
  why: ['A partner question travels by email to whoever replied last time.', 'Packs are assembled from many hands and versions.', 'Notices are sent and nobody can tell who received them.', 'Covenant and consent dates depend on somebody remembering.'],
  principles: cards([
    ['One owner per question', 'Every inquiry reaches a named person with a date.'],
    ['Approved before it is sent', 'Partners see only versioned, approved snapshots.'],
    ['One partner at a time', 'Nothing about one partner is visible to another.'],
    ['Staff talk stays inside', 'Internal and partner conversations are separate.'],
    ['People decide', 'No recommendation or decision is made by the software.'],
  ]),
  moments: moments([
    ['A partner asks about a figure', 'It is forwarded around.', 'It is routed to an owner and answered on the figure, dated.'],
    ['A quarterly pack', 'Copied and pasted by hand.', 'Built from locked commentary, then approved by a second person.'],
    ['A consent is needed', 'Chased by email.', 'A decision request with options, a decider and a date.'],
    ['A team member leaves', 'Relationships go with them.', 'A hand-over pack passes open questions to the next person.'],
  ]),
  themes: [
    theme('partner', 'With partners', 'A governed door for people whose money is in the buildings.', [
      way('Inquiries with an owner', 'Proposed', 'A partner question would reach one named person with a response date.', ['Acknowledged on receipt', 'Answered in one place', 'Kept apart from staff talk']),
      way('Notices and acknowledgements', 'Proposed', 'Capital calls, distributions and notices would arrive and be acknowledged.', ['Who has seen it, by entity', 'Nothing sent without approval', 'A record kept']),
      way('Approved reporting', 'Proposed', 'Packs would be announced once, to those entitled to them.', ['Versioned and reproducible', 'Definitions beside measures', 'Withdrawal logged']),
    ]),
    theme('inside', 'Inside the team', 'Preparing the answer together.', [
      way('Commentary written once', 'Proposed', 'Property and asset commentary would feed the pack.', ['Draft, review and lock', 'Reviewer is not the author', 'Figures changed after review flagged']),
      way('Decision requests', 'Proposed', 'Consents and votes would be asked for with options and a date.', ['Consulted give views', 'The reason is recorded', 'No approval from a chat card']),
      way('Covenant horizon', 'Proposed', 'Coming obligations would be visible with owners.', ['Early warning by date', 'Cover when away', 'Worded as may affect, never a cause']),
    ]),
    theme('learn', 'Keeping the relationship', 'Memory that survives turnover.', [
      way('Saved answers', 'Proposed', 'Common questions would be answered consistently.', ['Owner and review date', 'Partner-specific limits', 'Only approved wording']),
      way('Hand-over', 'Proposed', 'Open items would move with the role.', ['Accepted by the new owner', 'Nothing dropped', 'History kept']),
    ]),
  ],
  walkthroughs: [
    walk('A question becomes an answer', 'Illustrative.', [
    ['A partner asks', 'Through their own door.'],
    ['An owner is named', 'With a date.'],
    ['Staff discuss internally', 'Out of the partner’s sight.'],
    ['A second person approves', 'Then the answer is published.'],
    ]),
    walk('A quarter-end pack', 'Illustrative.', [
    ['The cycle starts', 'Steps and owners.'],
    ['Commentary is locked', 'By property.'],
    ['The pack is approved', 'And announced to those entitled.'],
    ]),
  ],
  links: links([
    ['Campus Insights finance and asset teams', 'Approved measures and commentary', 'Snapshots', 'Working figures and internal talk'],
    ['Campus Projects', 'Milestones and cost position', 'Approved summaries', 'Contractor detail'],
    ['Campus Connect', 'Shared obligations where an agreement allows', 'Published items', 'Investor information'],
  ]),
  people: cards([
    ['Investors and partners', 'A place to ask and a clear answer.'],
    ['Investor relations', 'One queue with dates.'],
    ['Asset and finance teams', 'Write once, reused in every pack.'],
  ]),
  safeguards: ['Entity-level access, enforced by the server when built.', 'No money moves in the app.', 'Approval by a second person before anything outward.'],
  next: next([
    ['Accounts and audience of its own', 'Proposed', 'Needed before anything can be sent or received.'],
    ['Question and notice routing', 'Proposed', 'Would reuse the hub and inbox built for staff.'],
    ['Approved pack delivery', 'Proposed', 'Would reuse publishing outward.'],
  ]),
  faq: faqs([
    ['Is any of this built?', 'No. It is a proposal, and the app is a front-end preview with no accounts or server of its own.'],
    ['Would it make investment decisions?', 'No. It coordinates and records.'],
    ['Would partners see each other?', 'No.'],
  ]),
}
