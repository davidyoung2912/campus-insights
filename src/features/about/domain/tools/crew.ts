import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'

const N = TOOL_COUNTS.crew
const direction = (id: DirectionKey, title: string, lead: string, ways: Parameters<typeof theme>[3]) => ({ ...theme(id, title, lead, ways), id })

export const CREW_TOOLS: ToolPlan = {
  headline: 'A crew’s toolbox, one tap from every job',
  lead: N + ' tools sit beside Campus Crew: sums and dates on any page, and a set that works on your job list the moment it is on screen. Chase what is late, order the day, draft the message and hand it on without retyping a thing.',
  why: [
    'A dispatcher answers the same question ten times a day: what is late, what is next, what changed. The drawer answers from the list already on screen.',
    'Crews work on phones, in corridors and car parks. A tool that opens over the page beats switching to a notes app and back.',
    'Messages about jobs go wrong when the job number, window or property is retyped. The drawer lifts them from the row.',
    'A company’s own figures stay its own: every tool reads only what your account may see, and none of them writes anything.',
  ],
  principles: [
    card('Beside the work, not instead of it', 'The drawer docks next to the page on a wide screen and opens as a dialog on a phone, so the job list stays where you left it.'),
    card('Follows what is on screen', 'List tools appear where a page shows a list, and work on it filtered and ordered as you have it.'),
    card('You send, it only drafts', 'Results are text to copy and edit. Nothing is sent, saved to a job or changed.'),
    card('Only your own work', 'A technician’s tools see the technician’s jobs; a company administrator’s see the company’s.'),
  ],
  moments: [
    { title: 'Seven in the morning', before: 'Scroll the job list and write the order on the back of a delivery note.', after: 'Sort my day turns the assigned jobs into a checklist by due date, with overdue ones marked.' },
    { title: 'A job has slipped', before: 'Hunt for late jobs one at a time and type a message from memory.', after: 'Chase list gathers the overdue rows under their property as message text ready to edit.' },
    { title: 'Asking about one job', before: 'Retype the job number and window, and get one of them wrong.', after: 'Draft a message or Question for the owner carries the row’s own details.' },
    { title: 'Back from two hours on site', before: 'Read the whole list again looking for what moved.', after: 'Changed since I last looked names the new, changed and gone rows.' },
    { title: 'A price for parts and hours', before: 'A phone calculator with no record of the sum.', after: 'Calculator keeps a tape and a memory while you move around the app.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the tab on the right edge, or Alt+T.'),
    card('Right tools for the page', 'Calculator, Term clock and Meeting one-pager are on every page. On the Assigned jobs list the list tools join them under On this page.'),
    card('Search and narrow', 'Type in Find a tool, or use the kind chips once the list is long enough: calculate, check, draft and dates.'),
    card('Pinned and recent', 'Pin the ones you use; pins stay on this device. Recent tools are listed for you.'),
    card('Copy and go', 'Each result is plain text, many of them editable, marked as demonstration data where it is meant to travel.'),
  ],
  themes: [
    theme('day', 'Run the day', 'Order, watch and chase your jobs.', [
      way('Plan the morning', 'Built', 'Sort my day makes a tick list from the jobs on screen.', ['Ordered by due date', 'Finished rows left out', 'Editable before you copy it']),
      way('Chase what is late', 'Built', 'Chase list groups overdue rows as message text.', ['Choose the as-of date', 'Grouped by property where the list has one', 'Says when nothing is overdue']),
      way('Spot what moved', 'Built', 'Changed since I last looked compares the list with your first look this session.', ['New rows named', 'Changed columns shown from and to', 'Start again from now when you have caught up']),
    ]),
    theme('words', 'Say it clearly', 'Messages built from the job itself.', [
      way('One job, one brief', 'Built', 'Row brief puts a job’s columns and link into text.', ['Job, property, work, window and state', 'A link back to the page', 'Ready for a text or an email']),
      way('Ready-made messages', 'Built', 'Draft a message offers fixed sentences to chase, update or ask for help.', ['Pick the purpose', 'Edit before copying', 'Nothing is sent for you']),
      way('A precise question', 'Built', 'Question for the owner quotes one detail, the date and your question.', ['Choose which detail to quote', 'Your words, up to a short limit', 'Dated, so the answer matches']),
    ]),
    theme('sums', 'Count and report', 'Quick figures without leaving the app.', [
      way('Sum up the list', 'Built', 'List summary counts the rows shown and gives the oldest dates and any totals.', ['Follows your filters', 'Says when only some rows are shown', 'Never totals a rate or a price']),
      way('Sums and percentages', 'Built', 'Calculator handles percent of, percent change and points.', ['A memory and a tape', 'Change between two figures', 'Kept while the app stays open']),
      way('Dates and lead time', 'Built', 'Term clock does date arithmetic for windows and follow-ups.', ['Days until a date', 'Add or count back days', 'Useful for a parts delivery or a revisit']),
      way('A one-page hand-over', 'Built', 'Meeting one-pager collects what you add from several pages into one text.', ['Add the job list as a section', 'Build it up page by page', 'Copy it into the morning call notes']),
    ]),
  ],
  walkthroughs: [
    walk('Dispatcher’s morning round', 'From list to instructions in a few taps.', [
      ['Open Assigned jobs', 'The list tools appear in the drawer.'],
      ['List summary', 'See how many jobs and the oldest window.'],
      ['Sort my day', 'Get the order of work as a checklist.'],
      ['Chase list', 'Gather anything overdue by property.'],
      ['Copy and send it yourself', 'Paste into your own message to the crew.'],
    ]),
    walk('Stuck on site', 'Ask for help with the right details.', [
      ['Open the job list', 'On your phone.'],
      ['Row brief', 'Pick the job and copy its details.'],
      ['Draft a message', 'Choose Ask for help and add a line.'],
      ['Term clock', 'Work out a sensible revisit date.'],
      ['Record it on the job', 'Use the job’s own exception or question; the drawer does not do it for you.'],
    ]),
    walk('End of shift', 'A tidy hand-over.', [
      ['Changed since I last looked', 'See what moved since the morning.'],
      ['Calculator', 'Total the hours you will add on the job.'],
      ['Meeting one-pager', 'Add the job list as a section.'],
      ['Copy the text', 'Hand it to the next lead.'],
    ]),
  ],
  kits: [
    kit('Company administrator', 'Keep an eye on the whole company’s jobs and report on them.', ['List summary', 'Changed since I last looked', 'Meeting one-pager', 'Calculator', 'Chase list']),
    kit('Dispatcher', 'Order the work, chase what slips and tell crews what to do.', ['Sort my day', 'Chase list', 'Draft a message', 'Row brief', 'Question for the owner']),
    kit('Field technician', 'Quick help on a phone between jobs.', ['Sort my day', 'Row brief', 'Draft a message', 'Calculator', 'Term clock']),
    kit('Crew supervisor', 'Hand the day over cleanly.', ['Changed since I last looked', 'Meeting one-pager', 'Term clock', 'List summary']),
  ],
  safeguards: [
    'Tools read only the jobs and pages your account may see.',
    'No tool writes, sends, accepts, declines or assigns anything.',
    'No resident names or contact details are added to what a page already shows you.',
    'What you type in a tool stays in memory and is gone at sign-out; only pinned tool codes are kept on the device.',
    'No worker is ranked or scored by any tool.',
    'Figures and people are fictional demonstration data.',
  ],
  next: next([
    ['Can this company take the job?', 'Proposed', 'A check of documents against the job date, with a link to the one that needs renewing.'],
    ['Who can take this job', 'Proposed', 'Eligible workers for a window, leading to the assign step.'],
    ['Window clashes and week load', 'Proposed', 'Overlapping visits and heavy days shown before you accept.'],
    ['Can we make move-in?', 'Proposed', 'Turn batch capacity against units waiting, stated as capacity and not a promise.'],
    ['Visit summary and ready to hand over', 'Proposed', 'Checklist, hours and evidence gathered before you send work for review.'],
    ['Approved work ready to bill', 'Proposed', 'Hours and materials from accepted jobs, ahead of the planned invoices page.'],
  ]),
  directions: [
    direction('helper', 'Hudson in the drawer', 'A companion who knows which tool fits.', [
      way('Suggest the tool', 'Proposed', 'Hudson reads the page and offers the one or two tools worth opening.', ['Late jobs on screen bring up Chase list', 'Says why it suggests it', 'Easy to dismiss']),
      way('Ask in plain words', 'Proposed', '“What is late at this property?” opens the right tool with its inputs filled.', ['Shows the inputs before running', 'Works by typing or voice', 'Falls back to search when unsure']),
      way('Explain the result', 'Proposed', 'Hudson says what a result counts and what it leaves out.', ['Points to the rows behind it', 'Names rows not shown', 'Never guesses a cause']),
    ]),
    direction('mycroft', 'Mycroft watching the jobs', 'Flags that open the tool that helps.', [
      way('Window at risk', 'Proposed', 'An unanswered or unvisited job near its window raises a flag with a tool attached.', ['Based on dates on the job', 'Opens with that job chosen', 'A person decides what to do']),
      way('Documents about to lapse', 'Proposed', 'A flag opens a renewal planner listing what each lapse would block.', ['Ahead of the expiry date', 'Only your company’s documents', 'Links to the Me page']),
      way('Rework patterns', 'Proposed', 'Repeated send-backs for one reason prompt a checklist review.', ['Counts by reason and trade', 'Never names a worker as a cause', 'Sample size shown']),
    ]),
    direction('context', 'Tools that already know the job', 'Less typing, more doing.', [
      way('Selected job prefilled', 'Proposed', 'Open a job and every tool starts with it.', ['Window, property and checklist state carried', 'A For this row group', 'Change the choice at any time']),
      way('Term and move-in dates', 'Proposed', 'Term clock shows the dates of the properties you are cleared for.', ['Turn deadlines in view', 'Days left per property', 'Your own dates alongside']),
      way('Past visits to the unit', 'Proposed', 'A brief of earlier work on the same unit, within what your role may see.', ['Your company’s visits only', 'Parts used before', 'No resident details']),
    ]),
    direction('action', 'Act from the result', 'Draft, check, then confirm.', [
      way('Accept or assign from a tool', 'Proposed', 'A check result offers the step, shown in full before you confirm.', ['Same rules as the job page', 'Nothing happens without a tap', 'Recorded on the job']),
      way('Send the question to the job', 'Proposed', 'A drafted question goes on the job thread after you approve it.', ['Fixed topic chosen for you', 'No links or contacts allowed', 'Edit first']),
      way('Batch from a capacity check', 'Proposed', 'A suggested crew batch opens as a draft plan.', ['Lead and units listed', 'You adjust it', 'Saved only on confirm']),
    ]),
    direction('navigation', 'Jump to the right place', 'A result that takes you there.', [
      way('Open the job', 'Proposed', 'Every row named in a result links to its job detail.', ['One tap', 'Back returns to the tool', 'Only pages your role has']),
      way('Lists with filters on', 'Proposed', 'A count of overdue jobs opens the list filtered to them.', ['Filter shown and removable', 'Order kept', 'Works on a phone']),
      way('Next page for the task', 'Proposed', 'After a visit summary, a button to Evidence and exceptions.', ['Named clearly', 'Shows what is still missing', 'Never submits for you']),
    ]),
    direction('interaction', 'Play with the numbers', 'Tools you can steer.', [
      way('Week load slider', 'Proposed', 'Move jobs between days and see the load change.', ['A picture of each day', 'A what-if only', 'Keyboard friendly']),
      way('Walk order', 'Proposed', 'Drag units into the order you will walk them.', ['By building and floor', 'Tick as you go', 'Copy the route']),
      way('Offline and chained', 'Proposed', 'Keep the day’s checklist usable without signal, and pass one tool’s result into the next.', ['Sums and notes work offline', 'Stale data clearly dated', 'Saved runs for the morning routine']),
    ]),
  ],
  faq: [
    { q: 'How many tools does Campus Crew have?', a: 'Today ' + N + '. Calculator, Term clock and Meeting one-pager open anywhere; the rest work on a list and appear when one is on screen.' },
    { q: 'Why do I see only a few?', a: 'The page you are on has no list. Open Assigned jobs and more appear. Ticked rows needs a list that can be ticked.' },
    { q: 'Are there job-specific tools, such as compliance checks?', a: 'Not yet. Today’s tools are general ones that work on your lists; the job-specific ones are listed as Proposed.' },
    { q: 'Will a tool accept or decline a job?', a: 'No. Tools never change anything. Use the job page.' },
    { q: 'Does a draft get sent?', a: 'No. Copy it and send it yourself.' },
    { q: 'Do tools work on a phone?', a: 'Yes, the drawer opens as a dialog over the page.' },
  ],
}
