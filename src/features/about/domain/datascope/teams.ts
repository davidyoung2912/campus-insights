import { cards, faqs, moments } from '../agents/types'
import { next, theme, walk, way, type Theme } from '../collaboration/types'
import { data, type ScopePlan } from './types'

/** What every team and partner screen does: the same shelf and pivot as Campus Insights, kept deliberately small (docs/datascope-plan.md, DS10 and DS11). */
const explore = (whose: string): readonly Theme[] => [
  theme('start', 'Start from a question', 'No blank grid.', [
    way('Ready questions', 'Built', 'Buttons on the screen, each opening a finished analysis of ' + whose + '.', ['A question you cannot run is not shown', 'One press to a result', 'Change anything from there']),
    way('Opened from Home', 'Built', '“Explore your data” sits on Home for the roles that have it.', ['No separate sign-in or tool', 'Works on a phone', 'Only offered to the roles it is meant for']),
    way('One definition each', 'Built', 'Every figure is named and defined once, and computed by the server.', ['A rate is a ratio of sums', 'A rate with no value is unavailable, never zero', 'Nothing is typed or edited by hand']),
  ]),
  theme('shape', 'Turn it round', 'The same data, any way you need it.', [
    way('Live pivot', 'Built', 'Fields on rows and columns, figures and filters.', ['Step into a row and back', 'Menus first, drag as an extra', 'Keyboard and phone friendly']),
    way('Charts', 'Built', 'The result as a chart, offering only views that read honestly.', ['Choose which figure it draws', 'The table stays beside it', 'Switch views without re-running the question']),
    way('Comparisons and lenses', 'Built', 'Where a dataset supports them: the year or period before, share of total, rank and running total.', ['Offered only where they make sense', 'Worked out by the server', 'Labelled beside the plain figure']),
  ]),
  theme('bounds', 'Kept to your side', 'Smaller on purpose.', [
    way('Only your own scope', 'Built', 'The same screen shows each person only what is theirs.', ['Checked on the server and again inside the database', 'A staff dataset cannot be named from this app', 'No rows about other organisations']),
    way('Totals, not records', 'Built', 'There is no drill-through, export or saving on these screens.', ['No list of the records behind a figure', 'Nothing to download and pass on', 'Nothing to share that could widen access']),
    way('Deeper methods', 'Proposed', 'Explain, X-ray, methods, ask in words and stories are in Campus Insights today.', ['Would need its own review for each audience', 'Not promised for any date', 'The same limits would apply']),
  ]),
]

const TEAM_NEXT = next([
  ['Explain, X-ray and methods here', 'Proposed', 'Built for Campus Insights only.'],
  ['Saving and sharing here', 'Proposed', 'Not built for team or partner screens.'],
  ['Alerts on a figure', 'Proposed', 'Watch this is a Campus Insights feature.'],
])

export const LEASING_SCOPE: ScopePlan = {
  headline: 'Which sources really fill beds, answered by the leasing team itself',
  lead: 'Leasing and marketing managers explore their own funnel and spend in Campus Leasing, without asking an analyst and without seeing anything outside their properties.',
  stats: [{ value: '2', label: 'team datasets' }, { value: '2', label: 'roles' }, { value: '3', label: 'ready questions' }, { value: '0', label: 'spreadsheets needed' }],
  why: [
    'A channel that brings many enquiries may bring few leases, and the totals do not show it.',
    'Spend is decided by month and the funnel is watched by day, and the two rarely meet.',
    'Tour format and outcome are recorded, but seldom compared.',
    'Waiting for a report means the term is further on by the time it arrives.',
  ],
  principles: cards([
    ['Your properties only', 'Assignment decides what a manager sees.'],
    ['Spend is for marketing', 'Marketing spend is offered to the marketing manager only.'],
    ['Prospects stay people', 'Results are counts; no prospect is named.'],
    ['Say what it cannot tell', 'A source that converts well is not proof it caused the lease.'],
  ]),
  moments: moments([
    ['Which channel to keep', 'A guess and last year’s budget.', 'Spend, cost per prospect and cost per lease by source.'],
    ['Do in-person tours matter', 'An opinion.', 'Kind of tour beside applied and leased rates.'],
    ['A source has gone quiet', 'Noticed at month end.', 'Prospects by source, any time you look.'],
  ]),
  questions: ['Which sources turn into leases?', 'How do the kinds of tour go?', 'What does a lease cost by source?'],
  demos: ['sources', 'spend'],
  themes: explore('your funnel and spend'),
  walkthroughs: [
    walk('Where the next dollar goes', 'A marketing manager, on fictional data.', [['Open Explore', 'From Home in Campus Leasing.'], ['Cost by source', 'Spend beside cost per lead and per lease.'], ['Funnel by source', 'See which sources carry on to a lease.'], ['Decide', 'Take the evidence to the budget conversation.']]),
    walk('Are tours working', 'A leasing manager.', [['Choose the question', 'How do the kinds of tour go?'], ['Break by property', 'Add property to columns.'], ['Act', 'Raise what you find with the team in the usual way.']]),
  ],
  datasets: data([
    ['Leasing funnel', 'Prospects, tours, applications, leases and rates.', 'Source, channel, tour format and outcome, place, month', 'Leasing and marketing managers'],
    ['Marketing spend', 'Spend and cost per prospect, application and lease.', 'Source, channel, place, month', 'Marketing manager'],
  ]),
  people: cards([['Leasing manager', 'Funnel and tour results for the properties they run.'], ['Marketing manager', 'The funnel and the spend, side by side.'], ['Prospects, families and applicants', 'Do not have DataScope. Nothing about them is shown by name.']]),
  safeguards: ['Team datasets are a separate catalogue: the staff routes cannot name them and these routes cannot name a staff one.', 'Scope is the manager’s assigned properties, checked inside the database.', 'No records, export or saving.', 'Fictional data; nothing is sent anywhere.'],
  next: TEAM_NEXT,
  faq: faqs([['Can consultants use it?', 'Not today: it is for the leasing and marketing managers.'], ['Can I see another property?', 'No, only those you are assigned to.'], ['Can a prospect see it?', 'No. Prospects and applicants have no DataScope.']]),
}

export const LIVING_SCOPE: ScopePlan = {
  headline: 'What residents ask, what they come to and which rooms sit empty',
  lead: 'The community manager explores service requests, events and amenity use for their own buildings, so the next term’s plan starts from what happened. Residents do not have DataScope.',
  stats: [{ value: '3', label: 'team datasets' }, { value: '5', label: 'smallest group in service figures' }, { value: '3', label: 'ready questions' }, { value: '0', label: 'residents named' }],
  why: [
    'The same question keeps arriving, and nobody has counted how often or how long the answer takes.',
    'An event calendar grows by habit, without knowing which kinds people turn up to.',
    'Rooms are booked out at some hours and empty at others.',
    'Residents deserve answers from evidence, without being watched as individuals.',
  ],
  principles: cards([
    ['Communities, not people', 'Every result is a total. No resident is listed or named.'],
    ['Small groups hidden', 'Service figures under five are hidden, with enough others that they cannot be worked out.'],
    ['Residents’ own view unchanged', 'DataScope is for the team. A resident’s pages are not affected.'],
    ['Plan, do not judge', 'Turnout informs the calendar; it does not rank anyone.'],
  ]),
  moments: moments([
    ['Planning next term', 'Run the events that felt popular.', 'Turnout and places taken by kind of event.'],
    ['Slow replies', 'A complaint brings it to light.', 'Topics beside hours to first reply.'],
    ['The study room is always full', 'Anecdote.', 'Open slots booked by room and time of day.'],
  ]),
  questions: ['What do residents ask about?', 'Which events do people come to?', 'When are the rooms busy?'],
  demos: ['service', 'rooms'],
  themes: explore('your community'),
  walkthroughs: [
    walk('A better calendar', 'A community manager, on fictional data.', [['Open Explore', 'From Home in the Campus Living team area.'], ['Turnout by kind', 'See which kinds bring the sign-ups through the door.'], ['By property', 'Each community differs.'], ['Plan', 'Choose the next term’s events with that in view.']]),
    walk('Fewer repeat questions', 'From topics to an answer.', [['What do residents ask?', 'Requests by topic.'], ['Where are replies slow?', 'Hours to first reply beside them.'], ['Fix the cause you can', 'Update guidance or cover, through the usual team tools.']]),
  ],
  datasets: data([
    ['Resident service requests', 'Volume, hours to first reply, replied and escalated.', 'Topic, channel, outcome, place, month', 'Community manager'],
    ['Community events', 'Events, attendance, places taken and turnout.', 'Kind of event, place, month', 'Community manager'],
    ['Amenity use', 'Slots booked, open slots booked and booked but unused.', 'Amenity, time of day, place, month', 'Community manager'],
  ]),
  people: cards([['Community manager', 'Service, events and rooms for the buildings they look after.'], ['Residents and households', 'Do not have DataScope. Their information appears only in totals.'], ['Campus Insights staff', 'See resident service and survey figures in their own workbench, under their own permissions.']]),
  safeguards: ['Events and amenity data are stored as totals with no resident in them.', 'Service results under five are hidden.', 'Scope is the manager’s assigned properties.', 'No records, export or saving.'],
  next: TEAM_NEXT,
  faq: faqs([['Can a resident see these figures?', 'No.'], ['Can I find out who did not turn up?', 'No. Only totals exist here.'], ['Why is a figure hidden?', 'The group is too small to show without identifying someone.']]),
}

export const CREW_SCOPE: ScopePlan = {
  headline: 'Your company’s own jobs: win more, decline less, redo nothing',
  lead: 'A vendor’s administrator, dispatcher or supervisor explores the jobs offered to their company, by trade, property and time window. Nothing about any other vendor is there.',
  stats: [{ value: '1', label: 'company’s data: yours' }, { value: '3', label: 'manager roles' }, { value: '3', label: 'ready questions' }, { value: '0', label: 'other vendors shown' }],
  why: [
    'Offers are declined for a reason that nobody adds up.',
    'Work that comes back for rework costs twice, and clusters by trade or site.',
    'A small company has no analyst, and the answer lives in a dispatcher’s memory.',
    'A customer conversation goes better with your own figures.',
  ],
  principles: cards([
    ['Your company only', 'The company and the role are checked on the server and again inside the database.'],
    ['Managers, not crews', 'Field crews are not offered it, and no figure ranks a person.'],
    ['Plain measures', 'Offered, accepted, completed, declined and reworked.'],
    ['No customer analysis', 'Nothing the property team wrote or concluded internally is in it.'],
  ]),
  moments: moments([
    ['Why do we decline', 'A shrug.', 'Offers by decline reason.'],
    ['Where does work come back', 'The last complaint.', 'Rework rate by property and trade.'],
    ['How did the season go', 'A count from texts.', 'Jobs offered, accepted and completed, by trade.'],
  ]),
  questions: ['How do offers go, by trade?', 'Where does work come back?', 'Why are offers declined?'],
  demos: ['trades', 'declines'],
  themes: explore('your company’s jobs'),
  walkthroughs: [
    walk('Fewer declines', 'A dispatcher, on fictional data.', [['Explore your data', 'From Home in Campus Crew.'], ['Why declined', 'Offers by reason.'], ['By trade', 'Add trade to see where.'], ['Change the rota', 'Adjust availability so the right offers can be taken.']]),
    walk('Stop the rework', 'A company administrator.', [['Where does work come back?', 'Rework rate by property.'], ['Break by trade', 'Find the combination.'], ['Brief the crew', 'With evidence, not blame.']]),
  ],
  datasets: data([['Your company’s jobs', 'Jobs offered, accepted and completed, decline rate and rework rate.', 'Property, trade, job state, decline reason, review, time window', 'Administrator, dispatcher or supervisor']]),
  people: cards([['Company administrator', 'The whole company’s offers and reviews.'], ['Dispatcher', 'Declines and time windows, to plan the week.'], ['Supervisor', 'Rework by place and trade.']]),
  safeguards: ['Only your company’s jobs, by role.', 'No amounts from other vendors and no property analysis.', 'No records, export or saving on this screen.', 'The demonstration vendor’s jobs are all recent, so a month-by-month view is short.'],
  next: TEAM_NEXT,
  faq: faqs([['Can the property team see this view?', 'This screen is yours. The property team has its own figures about work it ordered.'], ['Can crew members use it?', 'No.'], ['Are other vendors compared with us?', 'No.']]),
}

export const CONNECT_SCOPE: ScopePlan = {
  headline: 'A university partner explores exactly what was agreed, and nothing more',
  lead: 'A housing director explores approved reporting packages and obligations that have fallen due, narrowed to the agreements in force that permit it.',
  stats: [{ value: '2', label: 'partner datasets' }, { value: '0', label: 'partner amounts shown' }, { value: '2', label: 'ready questions' }, { value: '0', label: 'residents visible' }],
  why: [
    'A partner receives a report, then asks the same figure another way.',
    'Occupancy is read from different spreadsheets on each side.',
    'Overdue obligations are found at the review, not before.',
    'Trust depends on showing what was agreed without showing what was not.',
  ],
  principles: cards([
    ['The agreement decides', 'A dataset is offered only where an agreement in force permits viewing it and the role may see it.'],
    ['Approved figures only', 'Occupancy comes from approved packages, the latest for each property.'],
    ['All or nothing', 'A package with any hidden figure is left out whole, so suppression is never undone.'],
    ['No partner amounts', 'Committed and delivered amounts are not offered.'],
  ]),
  moments: moments([
    ['Another cut of occupancy', 'An email and a wait.', 'By month or property, from the approved packages.'],
    ['What is overdue', 'Found at the quarterly review.', 'Obligations due, complete and overdue by agreement.'],
    ['Is this the same number you have', 'Two spreadsheets.', 'One definition and one approved source.'],
  ]),
  questions: ['How has leased occupancy moved?', 'Which agreement has overdue obligations?'],
  demos: ['occupancy', 'obligations'],
  themes: explore('the packages and obligations in your agreements'),
  walkthroughs: [
    walk('Ready for the review', 'A housing director, on fictional data.', [['Explore your data', 'From Home in Campus Connect.'], ['Leased occupancy', 'Month by month, approved figures only.'], ['Overdue obligations', 'By agreement and evidence status.'], ['Raise it', 'In the evidence room, where the team answers.']]),
    walk('An agreement ends', 'Access follows the agreement.', [['In force', 'The dataset is offered.'], ['Ended or not permitted', 'It is no longer offered.'], ['No leftovers', 'There was nothing saved or exported to carry on with.']]),
  ],
  datasets: data([
    ['Approved reporting packages', 'Rentable, leased and vacant beds and leased occupancy.', 'Property, agreement, month', 'Housing director, where permitted'],
    ['Obligations', 'Obligations due, complete and overdue.', 'Agreement, status, evidence', 'Housing director, where permitted'],
  ]),
  people: cards([['Housing director', 'Approved occupancy and obligations for their organisation.'], ['Facilities manager', 'Has no dataset: the role sees neither packages nor obligations.'], ['Partnership staff', 'Publish what partners may see; nothing else reaches them.']]),
  safeguards: ['Every query is narrowed to the permitted agreements.', 'No resident appears, and a package with a hidden figure is left out whole.', 'No amounts, records, export or saving.', 'Access ends when the agreement does.'],
  next: TEAM_NEXT,
  faq: faqs([['Can we see live occupancy?', 'No: approved packages only.'], ['Why is a property missing?', 'Its package has a figure that may not be shown, so it is left out whole.'], ['Can we see another university?', 'No.']]),
}
