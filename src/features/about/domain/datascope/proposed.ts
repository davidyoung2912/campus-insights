import { cards, faqs, moments } from '../agents/types'
import { next, theme, walk, way } from '../collaboration/types'
import { data, type ScopeData, type ScopePlan } from './types'

/** The five proposed apps. Nothing is built for them beyond a preview page naming two questions, so every capability here is Proposed. */
interface Spec {
  headline: string
  lead: string
  why: readonly string[]
  questions: readonly string[]
  moments: readonly (readonly [string, string, string])[]
  datasets: readonly ScopeData[]
  people: readonly (readonly [string, string])[]
  safeguards: readonly string[]
  walk: readonly [string, readonly (readonly [string, string])[]]
  second: readonly [string, readonly (readonly [string, string])[]]
}

const proposed = (app: string, s: Spec): ScopePlan => ({
  headline: s.headline,
  lead: s.lead,
  stats: [{ value: String(s.datasets.length), label: 'proposed datasets' }, { value: String(s.questions.length), label: 'questions to answer' }, { value: '0', label: 'built today' }],
  why: s.why,
  principles: cards([
    ['Same engine, own door', 'It would use the governed engine Campus Insights uses, with its own datasets and permissions.'],
    ['Audience first', 'Each dataset is designed around what that audience may know.'],
    ['Figures from the server', 'Definitions would be named once and computed once.'],
    ['Small groups protected', 'Where results are about people, small groups would be hidden.'],
  ]),
  moments: moments(s.moments),
  questions: s.questions,
  demos: [],
  themes: [
    theme('ask', 'Ask', 'Start from a question.', [
      way('Ready questions', 'Proposed', 'Questions written for ' + app + ', each opening a finished view.', ['Chosen with the people who would use it', 'No blank grid', 'Only what the role may run']),
      way('Ask in words', 'Proposed', 'Type a question and see how it was read.', ['Built in Campus Insights today', 'Would need this app’s own words', 'Always shown and editable']),
      way('Break Down', 'Proposed', 'From a figure on a page to its analysis.', ['Place and period carried over', 'Same definition on both', 'Only for those who may see it']),
    ]),
    theme('explore', 'Explore', 'Turn it round.', [
      way('Live pivot and charts', 'Proposed', 'Rows, columns, figures and filters with honest chart views.', ['Phone friendly', 'Keyboard friendly', 'Limited to approved fields']),
      way('Compare and trend', 'Proposed', 'Against plan, peers or the period before.', ['Only where comparison is fair', 'Periods lined up', 'Labelled clearly']),
      way('Explain and X-ray', 'Proposed', 'Where a change sits and what a figure is made of.', ['Where, never why', 'Definition and date shown', 'Records only where allowed']),
    ]),
    theme('act', 'Keep and act', 'Turn a finding into work.', [
      way('Save and share', 'Proposed', 'Keep the arrangement and share it under the reader’s access.', ['No stored figures', 'No widening of access', 'Audited']),
      way('Story and export', 'Proposed', 'Present or download what the audience may take away.', ['Hidden groups stay hidden', 'Scope applied again', 'Only where the audience should export']),
      way('Actions and watches', 'Proposed', 'Draft follow-up from a result.', ['A person confirms', 'A named owner', 'Nothing sent on its own']),
    ]),
  ],
  walkthroughs: [walk(s.walk[0], 'How it could go, on fictional data.', s.walk[1]), walk(s.second[0], 'A second example.', s.second[1])],
  datasets: s.datasets,
  people: cards(s.people),
  safeguards: s.safeguards,
  next: next([
    ['A preview page', 'Built', 'The app has a “DataScope preview” page naming two questions, with no figures.'],
    ['Accounts and a server for the app', 'Proposed', 'Needed before any data can be explored.'],
    ['The first dataset', 'Proposed', 'Chosen with its audience, permissions and small-group rules.'],
  ]),
  faq: faqs([['Can I use it today?', 'No. There is a preview page only, with no figures.'], ['Would it show individuals?', 'Only where the role already sees that record; otherwise totals, with small groups hidden.'], ['Is it a separate tool?', 'No. It would be the same DataScope, with this app’s data.']]),
})

export const CAPITAL_SCOPE = proposed('Campus Capital', {
  headline: 'Investors who can ask the next question of released figures',
  lead: 'Partners read reports and then ask follow-ups by email. DataScope could let them explore exactly what has been approved and released to them.',
  why: ['Every report leads to the same follow-ups.', 'Different investors cut the same figures differently.', 'Staff rebuild the answer by hand.', 'An unapproved figure must never slip out.'],
  questions: ['How does each fund’s income compare by vintage?', 'Which covenants have the least headroom?', 'How have distributions moved by quarter?'],
  moments: [['A follow-up question', 'An email and a week.', 'Answered from released figures.'], ['A covenant review', 'A static table.', 'Headroom over time beside its definition.'], ['A new investor', 'A bespoke deck.', 'The same governed view, their entitlement.']],
  datasets: data([['Released performance', 'Income and returns by fund.', 'Fund, property, quarter', 'Entitled investors'], ['Covenants', 'Headroom against agreed limits.', 'Covenant, entity, period', 'Investors and asset managers'], ['Capital activity', 'Calls and distributions.', 'Fund, type, quarter', 'Entitled investors']]),
  people: [['Investor', 'Only the entities they are entitled to.'], ['Investor relations', 'Fewer hand-built answers.'], ['Asset manager', 'The same figures the investor sees.']],
  safeguards: ['Only approved, released figures.', 'Entitlement by entity, checked on the server.', 'No property-level resident data.', 'Never investment advice.'],
  walk: ['A quarter’s follow-ups', [['Open a report', 'The released figures.'], ['Break down', 'By property and quarter.'], ['Compare', 'Against the quarter before.'], ['Ask', 'A question stays with the figure.']]],
  second: ['Covenant watch', [['Headroom view', 'Lowest first.'], ['Trend', 'Is it narrowing?'], ['Raise it', 'With the asset team early.']]],
})

export const PROJECTS_SCOPE = proposed('Campus Projects', {
  headline: 'Which project is slipping, and what it takes with it',
  lead: 'Campus Insights already explores capital projects and milestones for its own staff. DataScope in Campus Projects could put that, and more, in front of the delivery team.',
  why: ['Slippage shows up milestone by milestone.', 'Change orders add up quietly.', 'Cost and schedule are read apart.', 'Opening dates matter to leasing.'],
  questions: ['Which projects have milestones furthest past baseline?', 'What are change orders costing, by cause?', 'Where is spend running ahead of progress?'],
  moments: [['A monthly review', 'Slides made by hand.', 'A live view by project and milestone.'], ['A cost surprise', 'Found at invoice time.', 'Committed beside budget, early.'], ['A date slips', 'Leasing hears late.', 'Slippage visible with what depends on it.']],
  datasets: data([['Projects', 'Budget, spent and committed.', 'Project, type, status', 'Delivery and finance'], ['Milestones', 'Done, on time and days moved.', 'Project, milestone, critical', 'Delivery team'], ['Change orders', 'Count, cost and days.', 'Cause, contractor', 'Delivery and finance']]),
  people: [['Project manager', 'Their projects, down to milestones.'], ['Capital director', 'The programme at a glance.'], ['Leasing liaison', 'Opening dates at risk, without cost detail.']],
  safeguards: ['Project access decides which projects appear.', 'Contractor detail only for those who may see it.', 'A slip is stated, not blamed.', 'No payments are made from a result.'],
  walk: ['Before the board meets', [['Milestones past baseline', 'Sorted by days.'], ['Critical only', 'Filter to what moves the opening.'], ['Change orders', 'By cause.'], ['Story', 'Three steps for the meeting.']]],
  second: ['Cost check', [['Spend against budget', 'By project.'], ['Committed', 'Add what is promised.'], ['Act', 'Draft an action for the owner.']]],
})

export const TALENT_SCOPE = proposed('Campus Talent', {
  headline: 'Readiness before move-in, without watching individuals',
  lead: 'DataScope could show where training and coverage fall short across properties, always as groups large enough to protect people.',
  why: ['Peak weeks arrive with gaps.', 'Overdue learning hides in individual records.', 'Hiring is slow to plan.', 'People data needs more care than most.'],
  questions: ['Which roles have required learning overdue, by property?', 'Where does coverage fall short before move-in?', 'How long to productivity, by role?'],
  moments: [['Season planning', 'Spreadsheets from each manager.', 'Required beside confirmed, by week.'], ['An audit', 'A scramble.', 'Training currency at a glance.'], ['A retention worry', 'A hunch.', 'Aggregate trend by role.']],
  datasets: data([['Learning currency', 'Required learning done and overdue.', 'Role, property, course', 'Managers and HR'], ['Coverage', 'Required beside confirmed.', 'Role, property, week', 'Planners and managers'], ['Hiring and readiness', 'Time to fill and to productivity.', 'Role, source, cohort', 'HR and leaders']]),
  people: [['Property manager', 'Their team’s gaps.'], ['Workforce planner', 'Peaks across properties.'], ['Strategy leader', 'Aggregates only, never a person.']],
  safeguards: ['Minimum group size on every people measure.', 'No coaching notes, pay or performance records.', 'No ranking of individuals.', 'Purpose limits on who may ask.'],
  walk: ['Ready for August', [['Coverage', 'By week and property.'], ['Where short', 'Sort the gaps.'], ['Learning', 'Who is not yet current, as counts.'], ['Plan', 'Draft the actions.']]],
  second: ['Onboarding check', [['Starters by month', 'As cohorts.'], ['Time to ready', 'By role.'], ['Improve', 'Change the path, watch the next cohort.']]],
})

export const MARKETPLACE_SCOPE = proposed('Campus Marketplace', {
  headline: 'Which services delight residents, and which let them down',
  lead: 'DataScope could show staff and providers how services are ordered and fulfilled, with each provider seeing only its own.',
  why: ['Orders peak around move-in.', 'Issues cluster by service.', 'Providers lack feedback in figures.', 'Residents’ choices are private.'],
  questions: ['Which services are delivered on time?', 'Where do issues cluster?', 'When does demand peak?'],
  moments: [['Choosing providers', 'Memory and complaints.', 'On time and issues by provider.'], ['Move-in week', 'Surprises.', 'Last year’s demand by week.'], ['A provider review', 'Anecdote.', 'Their own figures, agreed definitions.']],
  datasets: data([['Orders', 'Ordered and fulfilled.', 'Service, provider, property, week', 'Programme staff'], ['Issues', 'Raised and resolved in time.', 'Service, kind', 'Programme staff'], ['A provider’s own orders', 'The same for one company.', 'Service, week', 'That provider']]),
  people: [['Programme manager', 'All services and providers.'], ['Provider', 'Only its own orders.'], ['Residents', 'Would not have DataScope.']],
  safeguards: ['No resident’s purchases shown by name.', 'Each provider scoped inside the database.', 'No payment data.', 'Ratings only as totals.'],
  walk: ['Before move-in', [['Demand by week', 'Last year’s shape.'], ['By service', 'Where the peak is.'], ['Share', 'With the providers, their part only.']]],
  second: ['Fix a weak service', [['Issues by service', 'Find the cluster.'], ['By provider', 'Where it sits.'], ['Follow up', 'With an owner and date.']]],
})

export const SAFETY_SCOPE = proposed('Campus Safety', {
  headline: 'Learn where hazards return, and whether fixes hold',
  lead: 'Campus Insights already explores coded incidents and inspections for those with risk access. DataScope in Campus Safety could give the safety team its own prevention view. It is not an emergency service.',
  why: ['The same hazard returns after a fix.', 'Inspections fall overdue quietly.', 'Corrective actions are tracked in lists.', 'Incident data is sensitive.'],
  questions: ['Where do hazards recur?', 'Are corrective actions closing on time?', 'Which inspections are overdue, by building?'],
  moments: [['A repeat hazard', 'Treated as new.', 'Seen as a return, by category and place.'], ['A review', 'A list of open items.', 'On time against late, by site.'], ['A drill plan', 'Same every term.', 'Aimed where coverage is thin.']],
  datasets: data([['Hazards', 'Reported and recurring.', 'Category, building, term', 'Safety team'], ['Corrective actions', 'Due, done and late.', 'Site, category', 'Safety and facilities'], ['Inspections and drills', 'Due, passed, held.', 'Type, building', 'Safety team']]),
  people: [['Safety coordinator', 'Prevention figures for their sites.'], ['Facilities', 'The actions that are theirs.'], ['Leadership', 'Aggregates only.']],
  safeguards: ['Small groups hidden.', 'No names, narratives or locations of people.', 'Not dispatch: call 911 or your local service.', 'Restricted cases never enter a dataset.'],
  walk: ['A prevention review', [['Recurring hazards', 'By category.'], ['Where', 'By building.'], ['Actions', 'Are they closing?'], ['Decide', 'Fix the cause, then watch.']]],
  second: ['Inspection catch-up', [['Overdue', 'By building.'], ['Sort', 'Oldest first.'], ['Assign', 'With a date.']]],
})
