import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type ToolPlan } from './types'

/** Proposed app: there are no accounts, records or endpoints. The everyday browser tools open in the preview; everything said about app-specific tools is a proposal. */
export const PROJECTS_TOOLS: ToolPlan = {
  headline: 'From the site walk to the sponsor meeting, a toolbox that travels with the project',
  lead: `Campus Projects is proposed, and its drawer already opens in the preview with ${TOOL_COUNTS.projects} everyday tools: the calculator, the term clock and the meeting one-pager. Eight list tools wait for pages with lists. Then come the tools a project really wants, from gate evidence to change cost to warranty dates, all proposed and set out here.`,
  why: [
    'Project days are made of sums and dates: retainage on a pay application, days of float, weeks to opening.',
    'The person who needs the answer is often on site with a phone and no spreadsheet.',
    'A slip matters because of what waits on it, so dates should be a tap away from the page that shows them.',
    'Chasing an RFI, a submittal or a defect is the same message written again and again.',
    'Contractors, designers and owner staff must each get help without seeing more than their part.',
  ],
  principles: [
    card('At hand on any page', 'A button, a tab and Alt+T: the drawer docks beside wide screens and opens as a dialog on phones.'),
    card('Only your part', 'A tool reads only what your account may see, so a trade gets help with its scope and nothing else.'),
    card('Never changes the baseline', 'No tool writes. A change goes through approval, not through a calculator.'),
    card('You send it', 'Messages are drafted for you to edit and copy.'),
    card('Honest about the stage', 'There are no records yet, and the drawer does not pretend otherwise.'),
  ],
  moments: [
    { title: 'Retainage on a pay application', before: 'Scribble on the back of the form.', after: 'Calculator works the percentage and keeps each line on its tape.' },
    { title: 'Weeks to opening', before: 'Count on a wall calendar.', after: 'Term clock gives the days and weeks between today and the opening date you type.' },
    { title: 'A response term on a submittal', before: 'Add days in your head and miss a month end.', after: 'Term clock adds the days and names the date.' },
    { title: 'Ten open defects for one contractor', before: 'Retype each into an email.', after: 'With a deficiency list, Chase list would group them by owner as message text.' },
    { title: 'Monday’s update for the sponsor', before: 'An afternoon of copying.', after: 'With lists and figures on the pages, Meeting one-pager would collect them into one editable text.' },
  ],
  drawer: [
    card('Opening it', 'Tools in the top bar, the right-edge tab, or Alt+T from any page.'),
    card('There today', 'Calculator, Term clock and Meeting one-pager. Preview pages describe plans, so there are no term dates or figures yet and the one-pager has nothing to add.'),
    card('Arrives with lists', 'Row brief, List summary, Ticked rows, Chase list, Sort my day, Draft a message, Changed since I last looked and Question for the owner follow the rows on a page.'),
    card('Search and pins', 'Find a tool by any words in its name or summary, pin your favourites, and pick up recent ones.'),
    card('Results', 'Copy them. This app has no role list, Show the working or Can I quote this today.'),
  ],
  themes: [
    theme('site', 'On site', 'Quick answers where the work is.', [
      way('Sums on the walk', 'Proposed', 'Calculator would serve quantities, percentages complete and retainage.', ['Percent of a contract value', 'Change between two forecasts', 'Tape and memory for a running total']),
      way('Dates and terms', 'Proposed', 'Term clock would count response terms, lead times and days to opening.', ['Add or count back days', 'Days and weeks between dates', 'Review dates and workdays is a proposed addition']),
      way('Deficiency note and self-check', 'Proposed', 'A new tool to write a defect clearly the first time.', ['Location, severity and responsible party', 'Prompts for what is missing', 'Copy the note; raising it stays a separate step']),
    ]),
    theme('chase', 'Chasing and coordinating', 'When gates, RFIs and defects are rows.', [
      way('Who is holding it', 'Proposed', 'Chase list and Question for the owner would turn overdue rows into clear asks.', ['Grouped by owner or property', 'Reference, one figure and date included', 'Draft a message offers Chase it, Give an update or Ask for help']),
      way('Order the day', 'Proposed', 'Sort my day would make a checklist from inspections and actions.', ['By due date then priority', 'Editable before copying', 'List summary shows the oldest']),
      way('Before a bulk step', 'Proposed', 'Ticked rows would total selected pay items or defects.', ['Totals only what you ticked', 'Row brief copies any one with its link', 'Changed since I last looked shows movement']),
    ]),
    theme('control', 'Cost and change', 'Numbers that decide things.', [
      way('Change cost and days', 'Proposed', 'What one change adds in money and time, from typed values.', ['Before and after side by side', 'Contingency left', 'Approval still required']),
      way('Forecast final cost and retainage', 'Proposed', 'Committed, actual and pending change kept apart.', ['Never mixes the measures', 'Missing inputs shown as missing', 'Calculator does pieces by hand today']),
      way('Slip and recovery rate', 'Proposed', 'What pace would recover a late milestone.', ['Based on typed dates and quantities', 'No promise of an outcome', 'Saved for the next look']),
    ]),
    theme('gates', 'Gates and handover', 'Finishing with nothing missing.', [
      way('Gate evidence checklist', 'Proposed', 'What a gate asks for and what is still absent.', ['Approver from thresholds named', 'Gaps listed', 'The tool never passes a gate']),
      way('Handover acceptance list', 'Proposed', 'Accept, conditionally accept or reject, item by item.', ['Reasons captured in the text', 'Meeting one-pager gathers the open ones', 'Acceptance recorded only by the named person']),
      way('Warranty end dates', 'Proposed', 'When each warranty lapses, from install or completion.', ['Term clock arithmetic underneath', 'Upcoming ends listed first', 'Copy for the property team']),
    ]),
  ],
  walkthroughs: [
    walk('Check a pay application', 'Works today with numbers you type. Illustrative.', [
      ['Open Calculator', 'Alt+T, then Calculator.'],
      ['Work the retainage', 'Type the percentage of the amount claimed.'],
      ['Keep it in memory', 'Press M+ and add the next line.'],
      ['Compare with the last one', 'Use Change between two figures.'],
      ['Check the tape', 'Read back each line before you answer.'],
    ]),
    walk('Set a review date', 'Works today with dates you type. Illustrative.', [
      ['Open Term clock', 'It sits under Everyday.'],
      ['Start from receipt', 'Enter the date the submittal arrived.'],
      ['Add the term', 'Type the number of days and read the date.'],
      ['Check the distance', 'Put in the gate date to see the weeks left.'],
    ]),
    walk('Clear defects before acceptance', 'How it would run once deficiencies are listed. Illustrative.', [
      ['Open Deficiencies', 'The list tools join the drawer.'],
      ['Size it up', 'List summary counts them and finds the oldest.'],
      ['Group the asks', 'Chase list sorts them by who holds them.'],
      ['Tick the critical ones', 'Ticked rows totals the selection.'],
      ['Send it yourself', 'Copy, edit and send; nothing goes on its own.'],
    ]),
    walk('The sponsor update', 'A proposed flow. Illustrative.', [
      ['Add each page', 'Meeting one-pager gathers schedule, cost and changes.'],
      ['Count to opening', 'Term clock gives the weeks remaining.'],
      ['Ask what is unclear', 'Question for the owner drafts it.'],
      ['Edit and copy', 'You choose what the sponsor reads.'],
    ]),
  ],
  kits: [
    kit('Development manager', 'Keep gates and actions moving.', ['Chase list', 'Sort my day', 'Meeting one-pager', 'Term clock', 'Question for the owner']),
    kit('Owner’s representative', 'Answers on site, then notes to copy.', ['Calculator', 'Draft a message', 'Row brief', 'Changed since I last looked']),
    kit('General or specialty contractor', 'Your own dates and items, nothing else.', ['Term clock', 'Calculator', 'Sort my day', 'Row brief']),
    kit('Project controls analyst', 'Totals and changes before they are reported.', ['Calculator', 'Ticked rows', 'List summary', 'Changed since I last looked']),
    kit('Property operations representative', 'Take over with a clear list of what is open.', ['List summary', 'Question for the owner', 'Meeting one-pager', 'Term clock']),
  ],
  safeguards: [
    'This app is a preview with no accounts or records; the tools that open use only what you type.',
    'When built, the server limits every tool to the projects and packages your role can see.',
    'No tool approves a gate, changes a baseline, accepts work or releases payment.',
    'Nothing is sent to a contractor or anyone else for you.',
    'No tool states why something is late or promises that a date will be met.',
    'Missing inputs stay missing rather than counting as zero.',
  ],
  next: next([
    ['Gate evidence checklist and Approver from thresholds', 'Proposed', 'What is needed and who decides.'],
    ['RFI, change and daily-report drafters', 'Proposed', 'Consistent wording from a few fields, copied by you.'],
    ['Review dates and workdays, with Slip and recovery rate', 'Proposed', 'Term clock arithmetic extended to working days and pace.'],
    ['Change cost and days, Forecast final cost and retainage', 'Proposed', 'Money and time effects with measures kept apart.'],
    ['Deficiency note, Handover acceptance list and Warranty end dates', 'Proposed', 'The close-out kit.'],
    ['Shared tools for all five proposed apps', 'Proposed', 'Business days and due date, Checklist runner, Draft builder, Expiry radar, Weighted options, What my role can open and Who handles this.'],
    ['List pages that feed the drawer', 'Proposed', 'Gates, RFIs and deficiencies as rows would bring the eight list tools to life.'],
  ]),
  directions: [
    theme('helper', 'Winston in the drawer', 'The owl who knows which tool fits.', [
      way('Suggests the tool', 'Proposed', 'Winston would offer tools that suit the page and your role.', ['Stage gates brings the evidence checklist', 'Changes brings Change cost and days', 'Each suggestion says why']),
      way('Explains a result', 'Proposed', 'A short reading under the answer.', ['What was counted', 'What was left out', 'Which inputs were typed']),
      way('Fills inputs from plain words', 'Proposed', '“Fourteen working days from today” fills the term clock.', ['Fields shown before running', 'Easy to correct', 'Asks when unsure']),
    ]),
    theme('mycroft', 'Mycroft flags what to open', 'Early word, with the tool attached.', [
      way('Long lead watch', 'Proposed', 'An item close to its order-by date would open the date tool.', ['14, 30 and 90 day horizons', 'Worded as may affect', 'Snooze with a reason']),
      way('Stalled gate', 'Proposed', 'A gate waiting past its date would open Question for the owner.', ['Names who it waits on', 'Goes to people with access', 'No claim about cause']),
      way('Report against schedule', 'Proposed', 'Progress that disagrees with the schedule would be raised for a person to check.', ['Both sources shown', 'Opens Changed since I last looked', 'Nothing is overwritten']),
    ]),
    theme('context', 'Prefilled with context', 'Start from where you are.', [
      way('From the selected change', 'Proposed', 'Cost and days carried into the tool.', ['Project and package named', 'Baseline date included', 'Editable']),
      way('Project dates in the term clock', 'Proposed', 'Gates, milestones and opening listed with days left.', ['Like the term dates in Insights', 'Scoped to your projects', 'Baseline beside forecast']),
      way('From the drawing or location', 'Proposed', 'A deficiency note starts with building and system.', ['Fewer retypes', 'Photo reference as a code', 'Checked before copying']),
    ]),
    theme('action', 'Act from a result', 'Draft, review, confirm.', [
      way('Raise from the note', 'Proposed', 'A checked note would become a deficiency draft.', ['Preview before saving', 'Owner and date required', 'Self-verification still blocked']),
      way('Start a change request', 'Proposed', 'A change sum would open a filled draft.', ['Alternatives prompted', 'Thresholds shown', 'Approval unchanged']),
      way('Book a follow-up', 'Proposed', 'A counted date would become a task.', ['Confirm first', 'Owner named', 'Undo available']),
    ]),
    theme('navigation', 'Jump to the right place', 'One tap to the record.', [
      way('Open the blocker', 'Proposed', 'A result would link to the thing a task waits on.', ['Chain shown', 'Back keeps your place', 'Access checked']),
      way('Filtered registers', 'Proposed', 'Open Deficiencies narrowed to critical and yours.', ['Filters visible', 'Project carried across', 'Clear in one tap']),
      way('To leasing readiness', 'Proposed', 'From a slip to what Campus Leasing needs to know.', ['Approved summary only', 'No cost detail crosses', 'Refused plainly without access']),
    ]),
    theme('interaction', 'More to play with', 'Try a plan before asking for it.', [
      way('Recovery sliders', 'Proposed', 'Move crew days and watch the date.', ['Keyboard operable', 'Chart and table', 'Labelled a what-if']),
      way('Chained runs', 'Proposed', 'Change cost feeds the forecast, then the one-pager.', ['Saved with inputs', 'Compare options', 'Remove any time']),
      way('Voice and offline on site', 'Proposed', 'Dictate a note where signal is poor.', ['Read back before use', 'Browser sums need no server', 'No project records stored for offline']),
    ]),
  ] as ToolPlan['directions'],
  faq: [
    { q: 'What works today?', a: 'Calculator and Term clock on what you type. Meeting one-pager opens, with nothing to collect on the preview pages yet.' },
    { q: `What are the ${TOOL_COUNTS.projects} tools?`, a: 'Calculator, Term clock and Meeting one-pager. Eight more follow lists and appear once a page shows rows.' },
    { q: 'Are the project tools built?', a: 'No. Every one named under proposals is a design.' },
    { q: 'Would a contractor see our figures in a tool?', a: 'No. A tool reads only what the account may see.' },
    { q: 'Can a tool pass a gate or approve a change?', a: 'No. Tools never write, and approvals stay with approvers.' },
    { q: 'Does it replace a scheduling system?', a: 'No. It helps with the sums, dates and words around it.' },
  ],
}
