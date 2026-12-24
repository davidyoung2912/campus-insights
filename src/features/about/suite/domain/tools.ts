import { card, theme, walk, way, next } from '../../domain/tools/types'
import type { DirectionKey } from '../../domain/tools/types'
import type { Theme, Walkthrough } from '../../domain/collaboration/types'
import { TOOL_COUNTS, TOOL_TOTAL } from '../../domain/tools/counts.gen'

/**
 * The tool drawer told for the whole suite. Each app's own page is in features/about/domain/tools. Built means the demonstration does it today; counts are read from the code.
 * Kept honest by src/gates/aboutTools.test.ts.
 */
export const SUITE_TOOLS_LEAD = `${TOOL_TOTAL} different tools sit beside the pages of Campus One. You do not go looking for them: the drawer opens next to what you are reading, lists what suits this page and this person, and does the sum, the check or the draft there and then.`

export const SUITE_TOOLS_WHY: readonly string[] = [
  'The question usually arrives while you are looking at something else. The answer should be beside it, not three screens away.',
  'Small sums done by hand are where mistakes and second versions of the truth come from. A tool uses the same figures and definitions as the page.',
  'Writing the same message, sheet or list again is time nobody gets back. A tool drafts it from what is on screen, for you to edit and copy.',
  'A deadline, a gap or a stale figure is easier to fix when something checks for it before you send, sign or decide.',
  'One drawer, learned once, works the same way for a regional manager, a resident, a guarantor and a leasing consultant.',
]

export const SUITE_TOOLS_PRINCIPLES = [
  card('Beside, never instead', 'The page stays where it is. A tool reads what you are on and answers next to it.'),
  card('Read only', 'No tool changes a record, sends a message or approves anything. Where a result leads to a change, you make it on the page.'),
  card('Your access, checked again', 'A tool offers and returns only what your account may already see, and the server checks when it runs, not only when it lists.'),
  card('One set of numbers', 'A calculating tool uses the same definitions and services as the screens, so a drawer answer cannot argue with the page.'),
  card('Honest gaps', 'A figure that cannot be worked out says so. It is never shown as zero.'),
  card('No bidding for attention', 'The drawer opens when you ask. It does not pop up or nag.'),
]

export const SUITE_TOOLS_MOMENTS: readonly { title: string; before: string; after: string }[] = [
  { title: 'A property is behind pace', before: 'Export, open a spreadsheet, rebuild last year’s curve and hope the filters match.', after: 'Open Beds to target beside the page: beds still to lease, the weekly rate it takes, recent weeks and last year.' },
  { title: 'A resident asks what is due', before: 'Scroll through notices, messages and a lease to add it up.', after: 'My week and Do this first list what falls due and what is waiting, most pressing first.' },
  { title: 'A guarantor has a set amount to pay', before: 'Work out by hand which charges it covers.', after: 'Which charges this amount covers shows what it pays in full, earliest first.' },
  { title: 'A visitor is comparing homes', before: 'A notebook of rents and fees that may not count the same months.', after: 'Total cost of up to three plans sets them side by side over one number of months.' },
  { title: 'Before a pack goes out', before: 'Trust that somebody checked the dates on every page.', after: 'Can I send this? lists stale data, warnings and uncertified figures section by section.' },
  { title: 'You are away next week', before: 'Search your lists and memory for what will land.', after: 'What my absence would leave open lists it, and says whether cover is set.' },
]

export const SUITE_TOOLS_DRAWER = [
  card('One key from anywhere', 'The Tools button in the top bar or Alt+T, and in Campus Insights the Workbench. On a wide screen it docks beside the page and stays as you move; on a phone it opens as a panel.'),
  card('It knows the page', 'Tools for this page come first, then your pinned and recent ones, then the everyday set.'),
  card('It follows your row', 'Select a row and the tools for that row move to the top: brief it, draft a message, ask its owner a question.'),
  card('Find by what you want', 'Search by name or by intent: calculate, check, draft or dates.'),
  card('Pin what you use', 'Keep your own few at hand, on this device.'),
  card('Take the answer with you', 'Copy a result as plain text, or follow its link to the page where the work is done.'),
]

export const SUITE_TOOLS_THEMES: readonly Theme[] = [
  theme('calculate', 'Work it out', 'Sums on the figures already on screen, with the working shown.', [
    way('What-ifs without a spreadsheet', 'Built', 'Change a number and see what follows, against the current figures.', ['Beds to target, Rent and concession, Funnel back-solver', 'NOI sensitivity, Covenant headroom, Value at a cap rate', 'Lease cost estimate and Total cost of up to three plans for people choosing a home']),
    way('Splits, shares and schedules', 'Built', 'Who pays what, and when.', ['Instalments around the aid date', 'Roommate split and Family budget split', 'Overage split per account']),
    way('Every sum shows itself', 'Built', 'A result carries its inputs and method, so it can be repeated and challenged.', ['How it was worked out, on screen', 'A ratio is a ratio of sums', 'No value rather than a misleading zero']),
  ]),
  theme('check', 'Check before you act', 'The second pair of eyes, on demand.', [
    way('Is it safe to quote', 'Built', 'Staleness, gaps and certification before a figure leaves the room.', ['Can I quote this? and Can I send this?', 'Show the working on a headline figure', 'Does it tie out for a DataScope answer']),
    way('What is about to be late', 'Built', 'Dates counted for you, in every app.', ['Deadline radar, Record clock and Term clock', 'My key dates and Due by a date', 'Response clock for leads still waiting']),
    way('What is missing', 'Built', 'The gap found before somebody else finds it.', ['Document gaps and Waiting on whom', 'Missing cover message and Coverage gaps', 'Readiness checks before a gate or a move-in']),
  ]),
  theme('draft', 'Write it once', 'Text ready to read, edit and send yourself.', [
    way('Messages and briefings', 'Built', 'Fixed sentences from the record, never an invented claim.', ['Draft a message and Question for the owner', 'Copy a briefing and Meeting one-pager', 'Overdue chase and Chase list']),
    way('Sheets to carry', 'Built', 'The page you would have typed up, assembled.', ['Property visit sheet and Vendor review sheet', 'Tour day sheet and Question sheet', 'Pre-read for a meeting']),
  ]),
  theme('organise', 'Get through the list', 'Tools that follow the rows you are looking at.', [
    way('Order and count', 'Built', 'Turn any reporting list into a plan.', ['List summary and Ticked rows', 'Sort my day', 'Changed since I last looked']),
    way('One row, everything', 'Built', 'The row’s facts, history and next question without opening five pages.', ['Row brief and Row history', 'Record brief and Who do I ask', 'Open items here']),
  ]),
]

export const SUITE_TOOLS_JOURNEYS: readonly Walkthrough[] = [
  walk('From a late pace to a meeting', 'A regional manager, one property, about five tools.', [
    ['Open the property', 'The page shows leasing behind target.'],
    ['Beds to target', 'See the beds left and the weekly rate it would take.'],
    ['Open items here', 'Check what is already being done, and by whom.'],
    ['Who do I ask', 'Find the duty holder and backup.'],
    ['Meeting one-pager', 'Collect the figures into one text to carry in.'],
  ]),
  walk('A home chosen with open eyes', 'A prospect and their family, before and after signing in.', [
    ['Total cost of up to three plans', 'Compare the same months, fees included.'],
    ['Question sheet', 'List what the listing does not settle.'],
    ['Tour slot finder', 'Find a time that fits.'],
    ['My next step', 'After applying, see the one thing to do now.'],
  ]),
  walk('A resident’s first week', 'Hudson’s side of the building, without a phone call to the office.', [
    ['Do this first', 'What is waiting, most pressing first.'],
    ['My week', 'Due dates, bookings, events and parcels.'],
    ['Copy this notice', 'Send a flatmate the notice with its dates.'],
    ['Task load', 'See shared tasks spread across the household.'],
  ]),
]

export const SUITE_TOOLS_SAFEGUARDS: readonly string[] = [
  'Tools are read only. Nothing is written, sent, paid, signed or approved from the drawer.',
  'What a tool is listed for is convenience; what it may read is decided by the server when it runs.',
  'Each audience has its own tool routes, so a resident, a family member and a leasing team never share one.',
  'Words you type into a tool are used for that run only: not logged, stored or sent to a model.',
  'Figures come from the same services as the screens, limited to your scope.',
  'Drafts are yours to edit; no tool speaks for you.',
]

export const SUITE_TOOLS_NEXT = [
  ...next([
    ['Tools for Campus Crew', 'Proposed', 'Job-by-job tools for vendors and turn crews: what to do next, what to bring, what proof is missing.'],
    ['Tools for Campus Connect', 'Proposed', 'Partner tools for obligations, measures and what is due to whom.'],
    ['Tools for the proposed apps', 'Proposed', 'Capital, Projects, Talent, Marketplace and Safety would each get tools of their own.'],
    ['Pins, introductions and help for every tool', 'Partly built', 'Pins and search exist; a short how-to for each tool would follow.'],
    ['Keyboard and screen reader review', 'Partly built', 'The drawer is built to be used by keyboard; a full assisted-technology pass is still to do.'],
  ]),
]

export const SUITE_TOOLS_DIRECTIONS: readonly (Theme & { id: DirectionKey })[] = [
  { ...theme('helper', 'Ask, do not browse', 'Winston for the team and Hudson for residents and partners, working inside the drawer.', [
    way('Say what you need', 'Proposed', 'Type or speak a question and the helper picks the tool and fills what it can.', ['“Can I afford the two-bed with parking?” opens the cost tool filled in', 'Inputs are shown and editable before anything runs', 'Falls back to the list when unsure']),
    way('Explain this result', 'Proposed', 'A plain account of a result, each sentence tied to a number the tool returned.', ['Labelled as fact, interpretation or suggestion', 'No cause claimed, no outcome promised', 'Longer or simpler on request']),
    way('A next tool, offered', 'Proposed', 'After a result, the one or two tools that usually follow.', ['Beds to target, then Funnel back-solver', 'Carries the figures across', 'Easy to ignore']),
  ]), id: 'helper' },
  { ...theme('mycroft', 'Tools that know something changed', 'Mycroft already watches the data for the team. The drawer could carry that attention to the right tool.', [
    way('A quiet flag on the tool that matters', 'Proposed', 'When a monitor raises a finding, the matching tool shows a small mark on that page.', ['Opens with the finding’s figures', 'Shows the evidence and its age', 'Nothing pops up']),
    way('Before you quote', 'Proposed', 'A warning inside a result when the data behind it is late or a rule has since fired.', ['Names the dataset and its age', 'Links to the finding', 'Never hides the answer']),
    way('Watch this result', 'Proposed', 'Turn a sum you ran into a watch, confirmed by a second person where rules require it.', ['The limit starts at your answer', 'You see what would have fired', 'Off until approved']),
  ]), id: 'mycroft' },
  { ...theme('context', 'Less typing, more already there', 'The drawer could know more of what you are doing.', [
    way('Filled from the whole page', 'Proposed', 'Selection, filters, chart point and comparison carried into every tool.', ['Click a bar, open the tool on that bar', 'Shows what it assumed', 'One click to clear']),
    way('Your history, kept for you', 'Proposed', 'Last inputs and results for this record, on this device.', ['See what moved since last time', 'Compare two runs', 'Cleared when you sign out']),
    way('Figures beside figures', 'Proposed', 'Related facts next to a result: peers, last year, the open work.', ['Only what your scope allows', 'Small groups stay hidden', 'Each figure names its source']),
  ]), id: 'context' },
  { ...theme('action', 'From answer to done', 'Take the next step from the result, with the same confirmations as the page.', [
    way('Draft the action', 'Proposed', 'Turn a result into an action, case or request, pre-filled for you to review.', ['Nothing is created until you confirm', 'Runs through the same endpoint and permissions', 'The result is attached as evidence']),
    way('Send it where the work is', 'Proposed', 'Attach a result to a conversation or meeting pack instead of copying it.', ['Readers see it under their own access', 'Keeps its as-of date', 'Simulated sending only']),
    way('Work a whole list', 'Proposed', 'Act on ticked rows with a preview of every change.', ['A preview row for each', 'Untick any before confirming', 'One record of what was done']),
  ]), id: 'action' },
  { ...theme('navigation', 'Take me there', 'A result knows which page answers the next question.', [
    way('Every figure is a door', 'Proposed', 'Choose a number in a result and land on the page, filtered to it.', ['The filters you would have set are set', 'A Back step returns to the tool', 'Only pages you may open']),
    way('A route, not a page', 'Proposed', 'For a longer job, a short ordered list of pages with a tool at each.', ['Month-end, move-in week, a renewal round', 'Shows how far you have got', 'Skip any step']),
    way('Across apps, with consent', 'Proposed', 'Where a person has more than one app, a result points to the right one.', ['Signs nothing in for you', 'Keeps each audience’s wall', 'Says which app and why']),
  ]), id: 'navigation' },
  { ...theme('interaction', 'Tools you can play with', 'Richer than a form and a paragraph.', [
    way('Drag, compare, see', 'Proposed', 'Sliders with a live chart and two or three scenarios side by side.', ['Keyboard and reduced-motion friendly', 'A table behind every chart', 'Save the scenario you like']),
    way('Chain tools', 'Proposed', 'Feed one result into the next and keep the recipe.', ['Run it again next period', 'Share the recipe, not the figures', 'Each step visible']),
    way('Works on the move', 'Proposed', 'Voice entry, and calculators that work without a connection.', ['No stored server data', 'Says when it is offline', 'Large touch targets']),
  ]), id: 'interaction' },
]

export const SUITE_TOOLS_FAQ: readonly { q: string; a: string }[] = [
  { q: `Is it really ${TOOL_TOTAL} tools?`, a: `Yes, counting each tool once even where two apps share it. Campus Insights alone can offer ${TOOL_COUNTS.insights}. Nobody sees all of them: the page and your access narrow the list.` },
  { q: 'Will I be overwhelmed?', a: 'The drawer lists what suits the page first, shows a few per group and folds the rest away. Search finds anything by name or intent.' },
  { q: 'Can a tool change something by mistake?', a: 'No. Tools read and draft. A change is made on the page, by you.' },
  { q: 'Do they need Winston or Hudson?', a: 'No. Tools are ordinary software with fixed rules, and work the same without any helper.' },
  { q: 'Do all apps have the same tools?', a: 'They share a few everyday ones. Campus Insights, Living, Family and Leasing have many of their own; the others have the everyday set today.' },
]
