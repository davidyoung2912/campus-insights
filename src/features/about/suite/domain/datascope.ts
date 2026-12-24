import { cards, faqs, moments } from '../../domain/agents/types'
import { links, next, walk } from '../../domain/collaboration/types'

/**
 * DataScope told for the whole suite. The detail of what is built is in features/about/domain/datascope/insights.ts, which this page reuses; each app's page is beside it.
 * Kept honest by src/gates/aboutDataScope.test.ts.
 */
export const SUITE_SCOPE_LEAD = 'Every app in Campus One produces figures. DataScope is the one way to take them apart: one engine, one set of definitions, and a door for each audience that shows only what is theirs.'

export const SUITE_SCOPE_STATS: readonly { value: string; label: string }[] = [
  { value: '22', label: 'governed datasets' }, { value: '11', label: 'analytical methods' }, { value: '5', label: 'apps with it built' }, { value: '0', label: 'lines of query to write' },
]

export const SUITE_SCOPE_WHY: readonly string[] = [
  'Dashboards answer planned questions; the valuable ones are usually unplanned.',
  'Every spreadsheet export is a new version of the truth.',
  'Teams and partners ask for another cut, and someone builds it by hand.',
  'Access rules are easy to lose once data leaves the system.',
  'A finding is only worth something when somebody can act on it.',
]

export const SUITE_SCOPE_MODEL: readonly { title: string; text: string }[] = [
  { title: '1. A question', text: 'From a ready list, a figure’s Break Down, or a sentence you type.' },
  { title: '2. A governed dataset', text: 'Named fields and figures. No query language, and nothing outside the list.' },
  { title: '3. Your scope', text: 'Applied on the server and again in the database, every time.' },
  { title: '4. An answer you can turn', text: 'Pivot, chart, compare, explain, and eleven methods.' },
  { title: '5. The evidence', text: 'Definition, parts, date and records behind a figure.' },
  { title: '6. A next step', text: 'A story, a saved view, an action or a watch.' },
]

export const SUITE_SCOPE_PRINCIPLES = cards([
  ['One engine, many doors', 'Staff, teams, vendors and partners use the same engine through separate routes and datasets.'],
  ['One definition', 'A figure agrees with the dashboards, and ties out where it can be checked.'],
  ['Scope follows the person', 'A link, a story or a starter never widens access.'],
  ['Where, not why', 'No claim of cause, no promise of an outcome.'],
  ['Protect people', 'Small groups hidden; no ranking of individuals.'],
  ['Governed, not locked down', 'Free to rearrange, within approved fields and figures.'],
])

export const SUITE_SCOPE_MOMENTS = moments([
  ['Over budget', 'A request to finance and a wait.', 'The gap located to a category, property and month while you watch.'],
  ['A vendor and a property team disagree', 'Two sets of numbers.', 'Each explores its own side of one definition.'],
  ['A university asks again', 'Another spreadsheet.', 'The partner explores the approved packages.'],
  ['A community plan', 'What felt popular.', 'Turnout and room use by kind and hour.'],
  ['Monday’s meeting', 'Screenshots in slides.', 'A story that runs live, under the presenter’s access.'],
])

export const SUITE_SCOPE_MATRIX = links([
  ['Campus Insights staff', 'Seventeen datasets, by permission', 'The full workbench', 'Anything outside their properties, projects or permissions'],
  ['Leasing team', 'Funnel and marketing spend', 'Explore in Campus Leasing', 'Other properties, records, export'],
  ['Community team', 'Service requests, events, amenity use', 'Explore in the Campus Living team area', 'Any resident by name'],
  ['Vendor managers', 'Their company’s jobs', 'Explore in Campus Crew', 'Other vendors, internal findings'],
  ['University partners', 'Approved packages and obligations', 'Explore in Campus Connect', 'Residents, amounts, unapproved figures'],
  ['Residents, families, prospects', 'Nothing', 'No DataScope', 'Everything'],
  ['Capital, Projects, Talent, Marketplace, Safety', 'Nothing yet', 'A preview page with two questions', 'No figures'],
])

export const SUITE_SCOPE_JOURNEYS = [
  walk('From a tower to a fix', 'One finding followed to action. Fictional data.', [
    ['Campus Insights', 'Break Down on a figure that looks wrong.'],
    ['Campus Insights', 'Explain this number, then step into the month.'],
    ['Campus Insights', 'Open the work orders behind a cell.'],
    ['Campus Insights', 'Create an action and watch the figure.'],
    ['Campus Crew', 'The vendor looks at rework in its own jobs.'],
  ]),
  walk('One question, three audiences', 'Occupancy, each through its own door.', [
    ['Campus Insights', 'Staff explore it by property and month against the year before.'],
    ['Campus Leasing', 'The leasing team explores the funnel that feeds it.'],
    ['Campus Connect', 'The partner sees the approved figures for its agreements only.'],
  ]),
]

export const SUITE_SCOPE_SAFEGUARDS: readonly string[] = [
  'Staff, team, vendor and partner datasets are separate catalogues with separate routes; one cannot name another’s.',
  'No person or model writes SQL; a request names fields and figures from a registry.',
  'Scope is applied inside the database as well as by the service.',
  'Small groups about people are hidden. Comparing two separate queries is a known gap.',
  'Saved views hold no figures, and records shown are audited.',
  'Nothing is sent outside the app. Everything on screen is fictional.',
]

export const SUITE_SCOPE_NEXT = next([
  ['The five proposed apps', 'Proposed', 'Preview pages only today.'],
  ['Explain, X-ray and methods for teams and partners', 'Proposed', 'Built for Campus Insights only.'],
  ['Summaries for methods, stories and teams', 'Proposed', 'Winston summary covers a Campus Insights pivot today.'],
  ['Joins across datasets', 'Proposed', 'The Trail carries filters between them for now.'],
])

export const SUITE_SCOPE_FAQ = faqs([
  ['Is it a business intelligence tool?', 'It is exploration built into the product, over its own governed datasets. It does not connect to other data sources.'],
  ['Who gets it?', 'Staff roles with the permission, team managers in Leasing and Living, vendor managers and housing directors. Not residents, families or prospects.'],
  ['Are the figures real?', 'No. The demonstration runs on fictional, synthetic data.'],
  ['Has it saved anyone time?', 'That has not been measured. It shows how it would work.'],
])
