import type { ProductId } from '../../../../shared/product/product'
import { future, type Future } from './types'

export const SUITE_SCOPE_FUTURE: Future = future('DataScope is built over named datasets with server-side scope. That foundation leaves room to grow without giving anyone a query language. These are design thoughts, in the order we would weigh them.', [
  ['NEXT', 'A finding in plain words', 'Winston writes a short account of the result on screen, each sentence tied to a figure the server returned, labelled as a draft.', 'Anyone can carry a finding into a meeting correctly.', 'Evaluation cases that check no cause or promise is ever stated.'],
  ['NEXT', 'Notebooks of questions', 'A page of saved analyses with commentary between them that refreshes each period.', 'The monthly review writes itself from current figures.', 'Rules for figures that changed after someone commented on them.'],
  ['LATER', 'Follow a question across datasets', 'Approved joins, such as repairs beside renewals for the same properties, with the grain stated on screen.', 'Questions that now take two analyses and a guess take one.', 'Careful definitions, so a join never double counts.'],
  ['LATER', 'Watches that notice the unusual', 'Beside a fixed limit, a watch says when a figure is far from its own seasonal history.', 'Problems found before someone thinks to set a limit.', 'Enough history, a stated method and a low false-alarm rate.'],
  ['LATER', 'A map view', 'Portfolio figures placed geographically.', 'Market patterns that a table hides.', 'Coordinates, which the demonstration data does not have.'],
  ['BEYOND', 'What might help', 'Past actions and their later figures shown beside a similar finding.', 'Teams learn from each other’s attempts.', 'Strong care: what followed is not proof of what caused it.'],
  ['BEYOND', 'Questions across organisations', 'A partner and the operator explore one agreed dataset together.', 'One conversation about one number.', 'Agreements, small-group protection across queries and an independent review.'],
])

/** Campus Family has none: families do not have DataScope. */
export const SCOPE_FUTURE: Readonly<Record<Exclude<ProductId, 'family'>, Future>> = {
  insights: future('Where the staff workbench could go next.', [
    ['NEXT', 'Peer groups you define', 'Save a comparison set, such as similar towers near large campuses, and compare against it anywhere.', 'Fairer comparisons than a portfolio median.', 'Who may publish a shared peer group.'],
    ['NEXT', 'Figures on the case', 'Attach a live analysis to a case so everyone sees it under their own access.', 'Evidence stays with the problem.', 'A clear message when a reader sees less.'],
    ['LATER', 'Goal tracking', 'Set where a figure should be by a date and see the path against it.', 'Plans checked while there is time.', 'Ownership of targets.'],
    ['LATER', 'Guided investigations', 'A method sequence for common problems, such as expense variance, that a new analyst can follow.', 'Good practice spreads.', 'Agreed playbooks.'],
  ]),
  leasing: future('Where the leasing team’s exploring could grow.', [
    ['NEXT', 'Speed-to-reply analysis', 'Hours to first contact beside tour and lease rates.', 'Shows where quick replies go with results, without claiming cause.', 'Contact times recorded consistently.'],
    ['NEXT', 'Pace for my property', 'The pace curve with last year and target in Campus Leasing.', 'Managers see the gap daily.', 'A decision to open the method to this audience.'],
    ['LATER', 'Budget what-if', 'Move spend between sources and see the historical range that followed similar mixes.', 'A better budget talk.', 'Wording that never promises leases.'],
    ['LATER', 'Watch a source', 'A draft follow-up when a source dries up.', 'Caught in days.', 'Watches for team screens and a second-person switch-on.'],
  ]),
  living: future('Where the community team’s exploring could grow.', [
    ['NEXT', 'Before and after', 'Mark when something changed, such as new study hours, and compare periods.', 'Shows whether a change was followed by a difference.', 'Honest wording about other things that changed.'],
    ['NEXT', 'Room planning grid', 'Amenity use by weekday and hour with suggested hours to add.', 'Rooms open when wanted.', 'Finer time data, still as totals.'],
    ['LATER', 'Themes of requests', 'Group requests by coded theme over a term.', 'Guidance written for the real questions.', 'Coding at intake; reading free text needs a decision.'],
    ['BEYOND', 'Community digest for residents', 'A few safe totals residents are shown about their own building.', 'Openness about what was fixed.', 'Residents have no DataScope today, so this would be a designed page, not access.'],
  ]),
  crew: future('Where a vendor’s own exploring could grow.', [
    ['NEXT', 'Time to complete and first-time fix', 'Days and repeat visits for your own jobs by trade.', 'A crew can show its quality.', 'A two-sided definition of rework.'],
    ['NEXT', 'Capacity against offers', 'Your availability beside what was offered.', 'Fewer declines from clashes.', 'Availability kept up to date.'],
    ['LATER', 'Season planner', 'Last year’s turn-season shape to staff the next one.', 'Hire in time.', 'A year of history.'],
    ['BEYOND', 'Fair benchmark', 'Where you stand against an anonymous middle.', 'A reason to improve.', 'Enough vendors that nobody can be identified, and consent.'],
  ]),
  connect: future('Where a partner’s exploring could grow.', [
    ['NEXT', 'Term-on-term view', 'Occupancy and obligations across academic terms.', 'Reviews discuss direction, not one number.', 'Several terms of approved packages.'],
    ['NEXT', 'Comment on a figure', 'Ask about a cell and get an answer in the evidence room.', 'Questions stay with the number.', 'Publication rules for the answer.'],
    ['LATER', 'Partner’s own enrolment beside supply', 'The university supplies a figure and sees it next to available beds.', 'Planning next year together.', 'An agreed data exchange and its checks.'],
    ['BEYOND', 'Scheduled partner report', 'A saved view assembled each term for approval.', 'Less hand work on both sides.', 'Approval before anything is sent.'],
  ]),
  capital: future('What DataScope could do for Campus Capital once it exists. Nothing is built for this app.', [
    ['NEXT', 'Returns by vintage and market', 'Explore approved, released figures by fund, property and period.', 'Investors answer follow-ups without a request.', 'Only released figures, entity-level entitlement.'],
    ['NEXT', 'Covenant headroom view', 'Headroom over time with the definition beside it.', 'Risk seen early.', 'Agreed formulas.'],
    ['LATER', 'Scenario sheet for hold or sell', 'Labelled assumptions and ranges.', 'Better committee talk.', 'Never presented as advice.'],
  ]),
  projects: future('What DataScope could do for Campus Projects once it has its own accounts. Capital project datasets exist in Campus Insights today.', [
    ['NEXT', 'Change orders by cause', 'Count, cost and days by cause and contractor.', 'Patterns before the next contract.', 'Coded causes.'],
    ['NEXT', 'Schedule confidence', 'Slippage history by milestone type.', 'More realistic dates.', 'Enough completed projects.'],
    ['LATER', 'Cash-flow curve explorer', 'Planned against actual draw.', 'Funding surprises reduced.', 'A cost plan by period.'],
  ]),
  talent: future('What DataScope could do for Campus Talent once it exists. Nothing is built for this app.', [
    ['NEXT', 'Training currency', 'Overdue required learning by property and role.', 'Gaps closed before audits or move-in.', 'Minimum group size and no individual view here.'],
    ['NEXT', 'Coverage against season', 'Required beside confirmed by week.', 'Hiring starts in time.', 'A coverage standard.'],
    ['LATER', 'Time to productivity', 'Cohorts of starters followed to readiness.', 'Onboarding improves from evidence.', 'Aggregate only, never a person.'],
  ]),
  marketplace: future('What DataScope could do for Campus Marketplace once it exists. Nothing is built for this app.', [
    ['NEXT', 'Fulfilment and issues', 'On-time share and issue rate by service and provider.', 'Weak services fixed or dropped.', 'Order states recorded.'],
    ['NEXT', 'Demand by week', 'What is ordered around move-in.', 'Providers staff for it.', 'Totals only.'],
    ['LATER', 'A provider’s own screen', 'Its own orders, as Campus Crew has for jobs.', 'Partners improve themselves.', 'Company-level scope inside the database.'],
  ]),
  safety: future('What DataScope could do for Campus Safety once it has its own accounts. Coded incident and inspection datasets exist in Campus Insights today.', [
    ['NEXT', 'Repeat hazards', 'Where a coded hazard returns after a fix.', 'Fix the cause.', 'Location codes and minimum group size.'],
    ['NEXT', 'Corrective actions on time', 'Due, done and late by site.', 'Nothing quietly expires.', 'Actions linked to hazards.'],
    ['LATER', 'Drill participation', 'Totals by building and term.', 'Practice where it is thin.', 'No tracking of individuals or location.'],
  ]),
}
