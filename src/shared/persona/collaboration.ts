import type { Together } from './WorkingTogether'

/**
 * How each staff persona works with others, keyed by role code. Only what is built and what that role can reach: see the Collaboration page
 * (features/about/domain/collaboration/insights.ts). Slack is always called simulated.
 */
export const PERSONA_TOGETHER: Readonly<Record<string, Together>> = {
  EXECUTIVE: [
    ['Regional and finance leaders', 'Commentary is written once, reviewed by someone else and read in your briefing and packs, so you are not chasing an explanation.'],
    ['Whoever needs a decision', 'A request arrives with options, a recommendation and a date needed by. The record keeps the views, your choice and the reason.'],
    ['Problem owners', 'Early warnings and cases show one named person, whose turn it is and the next date. Ask about any figure and the answer stays on it.'],
  ],
  COO: [
    ['Regional and property managers', 'Every exception has one owner with a response time, and a missed one moves to the backup. You can set who answers for each duty.'],
    ['Facilities and leasing', 'Blockers say what work waits on, knock-on alerts show who else is affected, and roll-outs carry one change across properties.'],
    ['Everyone in an incident', 'Declare one with roles, situation reports, tasks and a log. It coordinates staff and is not an alarm system.'],
  ],
  FINANCE: [
    ['Property and regional managers', 'Ask about a figure and it goes to the person answering for that duty, with the metric, property and period attached.'],
    ['Month-end contributors', 'The close cycle opens each step when what it depends on is done, and shows what a late step holds up.'],
    ['Leadership and owners', 'Commentary is submitted, reviewed by someone else and locked before a regional view or pack draws on it.'],
  ],
  ASSET_MANAGER: [
    ['Property and regional teams', 'Comment on an exception, a chart point or a review row, and ask a question with a person and a date.'],
    ['Leasing and facilities', 'Knock-on alerts tell you when a change may affect income or supply.'],
    ['Finance and owner reporting', 'Packs draw the locked commentary blocks, and nothing leaves before approval.'],
  ],
  REGIONAL_MANAGER: [
    ['Your property managers', 'One inbox of what needs you and what you are waiting on. You can set who answers for each duty and see gaps with nobody named.'],
    ['Leasing and facilities', 'Cases put exceptions, actions, questions and decisions on one timeline, with one lead and a hand-over that is accepted.'],
    ['Your meetings', 'Unfinished topics and actions start the next meeting, and a captured action needs an owner and a date.'],
  ],
  PROPERTY_MANAGER: [
    ['Your site team', 'Each item has an owner and a date. Blockers, the day board and cover while away keep it moving.'],
    ['Regional manager and support functions', 'Raise a heads-up in under a minute, ask a question on a record, or open a case that several roles share.'],
    ['Residents and vendors', 'Shared threads on requests and jobs are labelled apart from staff talk. What staff say is never moved to the shared side.'],
  ],
  LEASING_MANAGER: [
    ['Your leasing team', 'Duty hand-offs from the leasing app are accepted or returned by name.'],
    ['Facilities and turns', 'A knock-on alert says which signed beds may be affected when a turn or opening runs late.'],
    ['Applicants', 'Messages on an application appear in a shared thread. Staff talk stays on the internal side.'],
  ],
  ANALYST: [
    ['People asking about figures', 'Questions arrive with the metric, property and period as codes, and your answer stays on the figure, dated.'],
    ['Teams reading a chart', 'A comment on a chart point is shown wherever that series and period appear.'],
    ['Whoever comes next', 'Save an answer as how we do this, with an owner and a review date.'],
  ],
  MARKETING: [
    ['Leasing managers', 'Talk about funnel and campaign questions on the record, and mention only people who can already see it.'],
    ['Teams and properties', 'Titled threads on a property or region page keep a topic in one place.'],
    ['Meetings and decisions', 'Add a topic to a meeting you are invited to, and give your view before a decision is made.'],
  ],
  UNIVERSITY_PARTNERSHIP: [
    ['University partners', 'Nothing staff say reaches them unless someone publishes it, with a preview and a logged withdrawal. Their evidence-room comments get a staff reply.'],
    ['Operations and finance', 'A slipped milestone raises a knock-on alert, and obligations have named owners.'],
    ['A shared channel', 'One approved channel per university in simulated Slack Connect, carrying published items only.'],
  ],
  FACILITIES: [
    ['Vendors', 'Questions and completion review run on the job thread, apart from internal talk.'],
    ['Property managers and leasing', 'A blocker names the part or person work waits on, and late turns warn the people with signed beds.'],
    ['Incident teams', 'Take a role, work the task board and add to the log. It is not an alarm system.'],
  ],
  PROCUREMENT: [
    ['Facilities teams', 'See which orders are holding which work, through the blocker that names them.'],
    ['Vendor owners', 'Questions and follow-up stay on the record, with a person and a date.'],
    ['Approvers', 'A request for a decision carries options, a recommendation and a date needed by.'],
  ],
  DEVELOPMENT: [
    ['Leasing and operations', 'A slipping opening raises a knock-on alert to the teams it may affect.'],
    ['Gate approvers', 'A second person approves, and approvals show their age, due date and what waits.'],
    ['Partners and finance', 'A case or meeting keeps views, choice and reason together.'],
  ],
  INVESTOR_REPORTING: [
    ['Finance and asset managers', 'Draw locked commentary blocks into a pack instead of copying them.'],
    ['Approvers', 'A pack needs approval before anyone outside sees it.'],
    ['Outside readers', 'Publishing shows a preview as they will see it, and withdrawal is logged.'],
  ],
  DATA_ADMIN: [
    ['Every team', 'Keep the responsibility map current, so nothing is addressed to nobody.'],
    ['People asking about data', 'Questions on figures stay on the figure with a dated answer.'],
    ['Channel owners', 'Set up simulated Slack channels. A channel shared outside needs a second person to approve.'],
  ],
  LEGAL_RISK: [
    ['Property and regional managers', 'Sensitive records take codes rather than free text, and some are never sent to the simulated Slack at all.'],
    ['Partnership teams', 'Outside questions are on the record, with an evidence chain.'],
    ['Cases and reviews', 'Join a case by role. A link never widens what you may see.'],
  ],
}
