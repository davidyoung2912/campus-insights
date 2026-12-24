import { TOOL_CATALOGUES } from './catalogue.gen'
import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type ToolPlan } from './types'

const N = TOOL_COUNTS.insights
const SHELVES = TOOL_CATALOGUES.insights
const S = SHELVES.length
/** How many tools one shelf of the catalogue holds. */
const on = (title: string): number => SHELVES.find((s) => s.title === title)?.tools.length ?? 0

const ANY = on('On any page, in the browser')
const DESK = on('Leasing, pricing, finance and operations')
const HOME = on('Home, performance and property pages')
const DESKS = on('Operations, commercial, resident, legal and data desks')
const RECORD = on('The record in view')
const REVIEWS = on('Leasing, residents and market reviews')
const MONEY = on('Money reviews')
const RISK = on('Buildings, people and risk reviews')
const ENGINES = on('Engines, planners and findings')
const WORK = on('The Work tab')
const ME = on('The Me pages, governance and Mycroft')

export const INSIGHTS_TOOLS: ToolPlan = {
  headline: 'From the number to the next step, without leaving the page',
  lead: `Campus Insights does not stop at showing the number. A Tools drawer sits beside every page with up to ${N} different instruments across ${S} shelves: calculators, what-ifs, checks, drafts and deadline clocks, started from the property and record you are already looking at.`,
  why: [
    'A dashboard says occupancy is behind. The next question is how many beds, at what weekly rate, and what a concession would cost. The drawer answers it beside the page that raised it.',
    'The usual way is to export, open a spreadsheet, retype the figures and hope the definition still matches. Here the tool reads the same governed figures as the screen.',
    `Every desk has its own sums. ${DESK} tools cover leasing, pricing, finance and operations, ${MONEY} work through money reviews and ${WORK} run the Work tab.`,
    'Answers arrive with their basis: how each was worked out, the as-of date, a data status and anything you should know before quoting it.',
    'Much of a working day is writing the same message again. Chase lists, briefs, minutes, status updates and reply skeletons are drafted from the facts, yours to edit and copy.',
    'A tool you do not have to look for gets used. The drawer lists what fits the row, the page and your role first, and search finds the rest.',
  ],
  principles: [
    card('Beside the page, not away from it', 'From wide screens the drawer docks next to the page and stays open as you move. On a phone it is a dialog. The page, your filters and your place are left alone.'),
    card('Starts where you are', 'A line at the top says what the tool is working for, such as a property and term. Inputs open with the page’s values, and you can type your own over them.'),
    card('Shows its working', 'Calculating results carry “How this was worked out”, the basis, the as-of date and a data status. A figure with no value says why, and is never shown as zero.'),
    card('Reads only what you may see', 'A tool is offered only when your permissions allow it, and the server applies the same scope as the screen.'),
    card('Changes nothing on its own', 'A what-if moves no record. The few things that are kept, such as a note, a saved scenario, an action or a pin, are ones you choose to save.'),
    card('Never sends for you', 'Drafts and chase lists are text to copy. Where they go, and whether they go, is your decision.'),
  ],
  moments: [
    { title: 'Leasing is behind pace', before: 'Export the funnel, rebuild the sum in a spreadsheet, then argue about which pace was used.', after: 'Open Beds to target and Funnel back-solver on the leasing page: beds still to lease, the weekly rate needed and the prospects that would take.' },
    { title: 'A concession is proposed', before: 'Somebody estimates the cost in their head during the call.', after: 'Rent and concession gives the net monthly rent and the extra beds that would pay for it, before the call ends.' },
    { title: 'A lender question arrives', before: 'Finance builds a one-off model and checks the covenant wording again.', after: 'Covenant headroom and Refinance check work from the figures on show, with the steps written out.' },
    { title: 'Two dozen items are waiting on you', before: 'Scroll the list and guess which to take first.', after: 'Clear my queue puts late first, then by date; Plan my week lays out the next seven days as a list to copy.' },
    { title: 'A figure is about to go in an email', before: 'Paste it and find out later that the data was stale.', after: 'Can I quote this? lists anything stale, missing or not certified on the page first.' },
    { title: 'An exception needs an owner', before: 'Ask around for who handles that property.', after: 'Who do I ask names who answers for each duty there, and the backup.' },
    { title: 'A meeting starts in ten minutes', before: 'Collect screenshots from several pages.', after: 'Meeting one-pager gathers figures from those pages into one text, and Pre-read lays out the agenda and open actions.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the pull tab on the right edge on wide screens, or Alt+T. The shortcut is ignored while you are typing.'),
    card('Ordered for the moment', 'For this row, On this page, Pinned, Recent, For your role, Everyday, then All other tools. A tool is listed once, in the first group that claims it.'),
    card('Follows your selection', 'Select a row or record and the tools that work on it move to the top: Row brief, Draft a message, Question for the owner, This record’s clock, Open items here.'),
    card('Find in a few letters', 'Search matches titles, descriptions and words such as draft, deadline or what-if. Chips narrow to Calculate, Check, Draft or Dates.'),
    card('Stays short', `A long group shows five tools until you ask for Show all, and groups fold. ${N} tools never means a list of ${N}.`),
    card('Pin your own', 'Pin up to eight from a tool’s header. Pins follow your account; what you type stays in memory and is cleared on sign-out or persona change.'),
    card('Results that lead on', 'Copy result keeps the working with the figures. Create an action opens the form filled in, Add a note and Ask Winston are a tap away, and Quick what-if can be saved as a scenario.'),
  ],
  themes: [
    theme('decide', 'Answer the next question', 'What-ifs and solvers that take you from a figure to a choice.', [
      way('Leasing and pricing', 'Built', 'From pace to the rate, rent and prospects needed.', ['Beds to target, Funnel back-solver and Quick what-if work from the term in view', 'Rent and concession, Rate change check and Renewal offer price test an offer before it is made', 'Offer break-even, Acceptance needed and Stars needed turn a target into a count', 'Concession burn and cap date shows when a running offer would use up its beds']),
      way('Finance and value', 'Built', 'Income, cover, cash and value, with the steps written out.', ['NOI sensitivity, Run-rate year end and Account what-if move one side and show the result', 'Covenant headroom, Refinance check, Rate rise cost and Loan maturity ladder look at debt', 'Thirteen-week cash, Cash stress and Collections what-if look at money coming in', 'Value at a cap rate, Price at a cap rate and Hold or sell look at what it is worth']),
      way('Operations and turns', 'Built', 'Whether the work can be done in time, and with whom.', ['Backlog burn-down, SLA recovery rate and Preventive catch-up size the weeks ahead', 'Turn capacity, Daily target by stage and Move-in readiness test the turn board', 'Overtime or hire, Move weekend staffing and Split open units across vendors share the load', 'Repair or replace and Replacement plan under a yearly cap weigh equipment choices']),
      way('Compare and find the gap', 'Built', 'Where a property stands and what would move it.', ['Compare properties puts two to four side by side on the same measures', 'Gap to yardstick, What would move it and Funnel stage leak show where the difference sits', 'Per bed against portfolio and Peer pick compare like with like', 'Ratio of sums checker shows why an average of ratios misleads']),
      way('Ranges, not false certainty', 'Built', 'Hypothetical results say so and are labelled as not a forecast.', ['Past-error band on the baseline shows how far past forecasts were out', 'Range from the miss record puts the typical miss on each side of a prediction', 'Saved scenarios side by side works your latest what-ifs again and lines them up']),
    ]),
    theme('check', 'Check before you say it', 'The tools that stop a wrong or early figure leaving the room.', [
      way('Trust the figure', 'Built', 'What is behind a headline and whether it is safe to use.', ['Show the working gives the sums, target, definition and standing', 'Can I quote this? names anything stale, missing or not certified', 'Does it tie out and Show the method check what DataScope made', 'Can I send this? reads every section of a pack before it goes']),
      way('Ready or not', 'Built', 'A list of what still stands in the way.', ['Close check names open months, unmapped accounts and close tasks', 'Gate readiness, Diligence readiness and Sign-off readiness list what is missing', 'Coverage gaps and concentration finds duties with nobody or no backup']),
      way('Catch what would slip through', 'Built', 'Quiet problems found before they are expensive.', ['Duplicate invoice check looks for alike invoices from one vendor', 'Unclaimed warranty sheet and Unreturned key charges find money left behind', 'Listing fee disclosure corrects a listing that leaves out a mandatory fee', 'Capacity reconcile and Target sanity check question the basics']),
      way('Watch the watchers', 'Built', 'Tools for the people who run monitors, access and data.', ['Noisy rules, Threshold what-if and Threshold finder test where a watch is set', 'Freshness headroom, Certification runway and Recovery order by screens affected order the data work', 'Reviews per week to finish and Delegations expiring keep access tidy', 'Delivery failure triage groups what did not arrive by channel and cause']),
    ]),
    theme('write', 'Write it once, quickly', 'Drafts built from the facts, always yours to edit.', [
      way('Messages that chase', 'Built', 'The follow-up is written before you think of the first sentence.', ['Chase list groups overdue rows by owner or property', 'Overdue chase, Late property chase and At-risk call list are ready to copy', 'Confirmation gap and Unanswered questions show who has not replied', 'Question for the owner carries the reference, one figure, the date and your question']),
      way('Briefs and notes', 'Built', 'Hand someone the picture in one paste.', ['Copy a briefing turns headline figures into plain text', 'Record brief gathers the facts, who answers and the open items', 'Shift brief, Weekly note draft and What changed since catch people up', 'Property visit sheet puts figures, exceptions and actions on one sheet']),
      way('Commentary and decisions', 'Built', 'The wording for the pack and the minute for the choice.', ['Variance commentary and Variance facts per slot start from what moved against budget', 'Minute draft sets out question, options, views and choice', 'Status update draft and Case summary say where things stand', 'Pre-read and Carried topics prepare the next meeting']),
      way('Outward wording, carefully', 'Built', 'Starting text for people outside the team.', ['Response skeleton for an unanswered review', 'Document request wording for what an application is missing', 'Resident notice draft and Plain reading check for notices', 'Nothing is sent: you copy it and use the usual approved route']),
    ]),
    theme('time', 'Never miss the date', 'Clocks, ladders and countdowns for everything with a deadline.', [
      way('Deadlines at a glance', 'Built', 'One place to see what is overdue or coming.', ['Deadline radar covers obligations, milestones, contracts, policies and inspections', 'This record’s clock gives age, due date and what blocks', 'Missed-date exposure lays late deposits, energy limits and expired licences side by side']),
      way('Countdowns by desk', 'Built', 'Each desk has its own clock.', ['Deposit deadline clock and Send date from due days protect resident timelines', 'Filing countdown orders open appeal windows', 'Notice date and fee at stake shows which agreements to act on first', 'Term clock counts to term start and move-in']),
      way('Look ahead', 'Built', 'See the crunch before it arrives.', ['Crunch weeks finds the busiest weeks ahead', 'Working days to each date counts Monday to Friday; holidays are not known', 'What slips if the date moves shows what waits on an action', 'Back-plan from a start date dates every step of a cycle']),
    ]),
    theme('work', 'Run your day and your team', 'The Work tab has its own toolbox.', [
      way('Your queue', 'Built', `${WORK} tools on the Work tab turn a long list into an order.`, ['Clear my queue and Sort my day order by date and urgency', 'Plan my week lays out seven days', 'What my absence would leave open checks what falls due while you are away', 'Will these finish compares open work with the recent completion rate']),
      way('Exceptions and cases', 'Built', 'Find what nobody owns and what has been seen before.', ['Exposure ranking and Nobody owns these point at the riskiest gaps', 'Repeat finder and Similar before and what worked use earlier records', 'Case ageing by stage, Stake at risk and Days in each stage show where cases sit', 'Did it work yet shows the measure being watched for an action']),
      way('Approvals, votes and incidents', 'Built', 'What waits on people, stated plainly.', ['Oldest and soonest needed orders your approvals', 'Votes in and days left and Weighted options support a decision', 'Report clock and overdue tasks, Unfilled roles and Incident handover summary support an incident; they are not an alarm or dispatch']),
      way('Places and handovers', 'Built', 'So the next person starts informed.', ['Place brief and Who do I ask say who and what for one place', 'Units not checked lately and Repeat findings cover walk-rounds', 'Weight per receiver shows what a handover would move to each person', 'Duties with no note finds knowledge not yet written down']),
    ]),
    theme('reviews', 'Go through the reviews row by row', 'Tools that sit on the review pages where the work is found.', [
      way('Leasing, residents and market', 'Built', `${REVIEWS} tools for the reviews of demand, service and supply.`, ['Lost-lead reasons, Reply cover by hour and Cost per tour and lease', 'No-show window, Who fits this unit and Units for the unplaced', 'Rent gap to surveys, Deliveries by distance and Projects against enrolment', 'Where to look first and My review queue say where to start']),
      way('Money', 'Built', `${MONEY} tools for billing, spend, debt, tax and contracts.`, ['Lease bridge and Back-bill or write off follow one lease', 'Who approves this purchase and Budget after a purchase check spend', 'Accrual gap, Transfer finder and Reserve draw room look after cash', 'Punch burn-down and Critical item float keep a delivery honest']),
      way('Buildings, people and risk', 'Built', `${RISK} tools for utilities, staffing, safety and controls.`, ['Tariff change trial, Intensity cut needed and Price, occupancy and use bridge', 'Coverage if vacancies fill and Queue rebalance trial for staffing', 'Score after a mitigation, Claims against premium and Relocation capacity for risk', 'Test plan for the untested and Sample size and pass threshold for controls']),
    ]),
  ],
  walkthroughs: [
    walk('A property behind on fall leasing', 'From a red figure to an agreed plan, without leaving the page. Fictional property and figures.', [
      ['Check the figure first', 'Open Can I quote this? and Show the working to see the sums, the target and how current they are.'],
      ['Size the gap', 'Beds to target shows the beds still to lease and the weekly rate it takes, against recent weeks.'],
      ['Find where it leaks', 'Funnel stage leak names the stage that loses more cases here than across the properties.'],
      ['Test a response', 'Rent and concession, then Quick what-if with pace, rent and offline beds. Save it as a scenario.'],
      ['Hand it on', 'Copy result carries the working, and Create an action opens the form for you to save.'],
    ]),
    walk('Month end without the spreadsheet', 'A finance morning in the drawer.', [
      ['See what holds results back', 'Close check lists open months, unmapped accounts and close tasks.'],
      ['Explain the difference', 'Explain this branch breaks one category of the NOI difference down by property and account.'],
      ['Draft the words', 'Variance commentary writes what moved against budget for you to edit.'],
      ['Test the room you have', 'Covenant headroom and Run-rate year end show how far income can move.'],
      ['Check the pack', 'Can I send this? flags stale data, warnings and uncertified figures in every section.'],
    ]),
    walk('Turn season under pressure', 'Operations tools used in order.', [
      ['See what is at risk', 'Turn capacity and Move-in readiness compare the board with each move-in date.'],
      ['Set the pace', 'Daily target by stage gives the units a day each stage must pass.'],
      ['Share the load', 'Split open units across vendors, then check Vendor quality sheet.'],
      ['Call the right people', 'At-risk call list puts late and at-risk units in move-in order.'],
      ['Warn about the fallback', 'Fallback cost of late units shows what housing signed beds elsewhere would cost.'],
      ['Record the follow-up', 'Create an action with the result already in the details, for you to review and save.'],
    ]),
    walk('Monday morning for a regional manager', 'Ten minutes to know the week.', [
      ['Open your queue', 'Clear my queue: late first, then by date.'],
      ['See the region', 'Open work by property shows open actions and exceptions with the oldest.'],
      ['Catch up', 'What changed since shows what became yours, was decided and moved.'],
      ['Spread the week', 'Plan my week, copied into your own calendar notes.'],
      ['Chase what is stuck', 'Overdue chase writes the message, and you choose where it goes.'],
    ]),
    walk('Preparing a renewal conversation with the owners', 'Asset questions answered from the same figures.', [
      ['Collect the headlines', 'Meeting one-pager gathers figures from performance, finance and property pages.'],
      ['Stress the debt', 'Refinance check, Rate rise cost and Cash stress.'],
      ['Weigh the choices', 'Payback on an improvement and Hold or sell, both marked hypothetical.'],
      ['State the standing', 'Past-error band on the baseline shows the range around the term forecast.'],
      ['Leave with a minute', 'Minute draft records the question, options, views and choice.'],
    ]),
    walk('A record lands in front of you', 'Any exception, action or finding, in under a minute.', [
      ['Select it', 'The drawer lists For this row at the top.'],
      ['Read the brief', 'Record brief gives the facts, who answers and the open items.'],
      ['Check the clock', 'This record’s clock shows age, due date, days left or late and what blocks.'],
      ['Ask the right person', 'Who do I ask names the duty holder and backup; Question for the owner drafts the message.'],
    ]),
  ],
  kits: [
    kit('Executives', 'A safe number, its range and the decision it asks for.', ['Can I quote this?', 'Copy a briefing', 'Gap to yardstick', 'Run-rate year end', 'Past-error band on the baseline', 'Weighted options']),
    kit('Operating officer', 'Where work is stuck and whose it is.', ['Open work by property', 'Exposure ranking', 'Nobody owns these', 'Coverage gaps and concentration', 'SLA recovery rate', 'Unfilled roles']),
    kit('Finance', 'Close, explain and protect the cash.', ['Close check', 'Variance commentary', 'Covenant headroom', 'Thirteen-week cash', 'Explain this branch', 'Accrual gap', 'Duplicate invoice check']),
    kit('Asset managers', 'Value, debt and the plan against underwriting.', ['NOI sensitivity', 'Value at a cap rate', 'Refinance check', 'Hold or sell', 'Underwriting variance with a change', 'DPI and unfunded trend']),
    kit('Regional managers', 'Compare, coach and carry the week.', ['Compare properties', 'Per bed against portfolio', 'Clear my queue', 'What changed since', 'Property visit sheet', 'Follow-up week plan']),
    kit('Property managers', 'Today’s list and the message that goes with it.', ['Sort my day', 'Beds to target', 'Shift brief', 'Chase list', 'Who do I ask', 'Draft a message']),
    kit('Leasing and marketing', 'Pace, price and spend.', ['Funnel back-solver', 'Rent and concession', 'Move marketing budget', 'Spend for N leases by channel', 'Lead follow-up plan', 'Offer deadline ladder']),
    kit('Facilities and procurement', 'Backlog, turns, vendors and stock.', ['Backlog burn-down', 'Turn capacity', 'Triage order', 'Repair or replace', 'Vendor review sheet', 'Order quantity and transfer source']),
  ],
  safeguards: [
    'A tool is offered only when your permissions allow it, and the server checks again when it runs. Listing by role or page is a convenience, not a security control.',
    'Calculations write nothing. A note, a scenario, an action or a pin is kept only when you choose to save it.',
    'Nothing is sent. Drafts, chase lists and results are text you copy.',
    'Hypothetical results are labelled as not a forecast or a commitment.',
    'A value that cannot be worked out is shown as unavailable with a reason, never as zero.',
    'Ask Winston from a result sends a fixed question only, with no typed input or result attached.',
    'What you type into a tool stays in memory and is cleared on sign-out or persona change.',
    'Small groups stay hidden: the small-group reading says why without saying what is inside.',
    'Every property, person and figure is fictional.',
  ],
  next: next([
    ['Figures in Show the working on more pages', 'Partly built', 'Review and operating pages report headline figures for quoting and briefings; the full working is for registry measures only.'],
    ['Ask Winston about more results', 'Partly built', 'A few leasing and finance tools offer a fixed question today. Every calculating tool could.'],
    ['Charts inside results', 'Proposed', 'A small bar or line under the figures, so a gap or a ladder is seen as well as read.'],
    ['Saved runs you can return to', 'Partly built', 'Quick what-if saves a scenario. Other tools keep inputs only until you sign out.'],
    ['Chains of tools', 'Proposed', 'Carry one result into the next tool, such as beds to target into funnel back-solver.'],
    ['Tools that open the matching page with filters set', 'Proposed', 'From a row in a result straight to that property, month or record.'],
    ['Draft then confirm from any result', 'Partly built', 'Create an action and Add a note exist; hand-offs, reminders and decisions from a result do not.'],
    ['A home-screen launch to a chosen tool', 'Proposed', 'Open your pinned tool from the installed app’s icon.'],
  ]),
  directions: [
    { ...theme('helper', 'Winston in the drawer', 'The owl helps you choose, fill and read a tool, and never presses the button for you.', [
      way('Say what you need', 'Proposed', 'Type or speak a plain question and Winston suggests the tool.', ['“How many beds are we short at Harborstone?” opens Beds to target', 'Offers two choices when the question could mean either, and says why', 'Lists only tools you may already use']),
      way('Fill it from a sentence', 'Proposed', 'Plain words become inputs you can see and correct.', ['“Try half a month free on 40 beds” fills Rent and concession', 'Each filled box is marked as filled by Winston until you accept it', 'Nothing runs on a guess: a missing value is asked for']),
      way('Read the result with you', 'Partly built', 'A fixed question can be asked today; a fuller explanation could follow the figures.', ['Explains which input moves the answer most', 'Points to the definition and the as-of date', 'Says what it cannot tell, and claims no cause and no outcome']),
      way('Draft the next step', 'Proposed', 'Turn a result into a note, an action or an agenda topic, ready for your review.', ['You edit before anything is saved', 'The draft carries the working with it', 'Approvals stay on their own screens']),
    ]), id: 'helper' },
    { ...theme('mycroft', 'Mycroft points at the right tool', 'Mycroft already watches for changes. It could also say which instrument would help.', [
      way('A nudge with a tool attached', 'Proposed', 'A finding arrives with “open Turn capacity” ready for that property.', ['One tool per finding, with inputs filled from its evidence', 'States what was observed, not why it happened', 'Dismissed suggestions are counted and shown less']),
      way('A mark on the Tools button', 'Proposed', 'A quiet count when something in view has a tool worth running.', ['For this page only, so it is never a second inbox', 'Can be switched off', 'No movement when reduced motion is set']),
      way('Re-run when the data moves', 'Proposed', 'Watch a result and hear when it crosses a line you set.', ['For example, when covenant headroom falls under a margin you type', 'The notice says which figure changed and when', 'A person decides what to do']),
      way('Prepared before you ask', 'Proposed', 'Before a meeting, the useful runs are already listed.', ['Pre-read, open actions and headline checks gathered by topic', 'Marked as prepared, with the time', 'Uses only what you may see']),
    ]), id: 'mycroft' },
    { ...theme('context', 'Know more about where you are', 'The more the drawer knows from the page, the less you type.', [
      way('Start from the chart point', 'Proposed', 'Select a month or bar and the tool opens on it.', ['Period, series and property filled in', 'Shown in the “For:” line so you can change it', 'Carried to the copied text']),
      way('Read the whole selection', 'Partly built', 'Row and ticked-row tools exist; calculating tools could take a set of rows too.', ['Run one what-if across ticked properties', 'Show totals and the spread', 'Say which rows were left out and why']),
      way('Remember the season', 'Proposed', 'Put last cycle’s result beside this one.', ['Same property, same week of the term', 'Labelled as a comparison, not a forecast', 'Built only from records the app already holds']),
      way('Suggested inputs with their source', 'Proposed', 'A typical range from your own data sits under each box.', ['For example, recent weekly pace or past cost per lease', 'The source and period are named', 'You choose whether to use it']),
    ]), id: 'context' },
    { ...theme('action', 'Act straight from the result', 'Draft, then confirm. The tool never changes a record on its own.', [
      way('Actions with an owner suggested', 'Partly built', 'Create an action opens a filled form today.', ['Suggest the duty holder from the responsibility map', 'Propose a due date you can change', 'Link the result so the reader sees the working']),
      way('Raise a heads-up or hand-off', 'Proposed', 'Send a finding to the team it affects, after a preview.', ['Shows exactly what the receiver will see', 'Access is never widened', 'Sent only when you confirm']),
      way('Ask for a decision', 'Proposed', 'Turn compared options into a decision request.', ['Options and figures filled from Weighted options or a what-if', 'A decider and date chosen by you', 'Views and choice recorded as usual']),
      way('Act on many at once', 'Proposed', 'From a chase list, open one reviewed batch.', ['Each item listed and able to be unticked', 'One confirmation, with a count', 'Nothing goes outside the company from here']),
    ]), id: 'action' },
    { ...theme('navigation', 'From answer to the right screen', 'A result should be a doorway, not a dead end.', [
      way('Every row is a link', 'Proposed', 'A property, account or order in a result opens its page.', ['Property, period and filters already applied', 'Back returns you to the same result', 'A page you may not open is not linked']),
      way('Where to go next', 'Proposed', 'Under a result, the two or three pages that explain it.', ['From a funnel leak to the leasing funnel for that property', 'From a late turn to the turn board', 'Chosen from the same page catalogue Winston uses']),
      way('A tool map', 'Proposed', 'Browse all the tools by question, not only by page.', ['Such as “Can we afford it?” or “Will we finish?”', 'Each with a one-line example', 'Shows which page a tool belongs to and takes you there']),
      way('Share the set-up, not the figures', 'Proposed', 'A link that opens the same tool with the same inputs.', ['The reader sees their own scope, never yours', 'Carries property, term and date', 'Says so when something is hidden from them']),
    ]), id: 'navigation' },
    { ...theme('interaction', 'Play with the answer', 'Faster exploring, without a spreadsheet.', [
      way('Sliders that move the figures', 'Partly built', 'Some inputs are sliders today; results update when you ask.', ['Update as you drag, with a steady layout', 'Mark the value that reaches the target', 'Keyboard steps for every slider']),
      way('Scenarios side by side', 'Partly built', 'Saved what-ifs can be compared today; other tools cannot.', ['Keep two or three runs of any calculator', 'Highlight only what differs', 'Copy the comparison as one text']),
      way('Charts in results', 'Proposed', 'Ladders, bridges and burn-downs drawn under the numbers.', ['The same figures also listed as text', 'Colour is never the only signal', 'Readable in light, dark and high contrast']),
      way('Voice and offline', 'Proposed', 'Use the everyday tools anywhere on a walk-round.', ['Speak a number into the calculator or a note', 'Calculator and term clock usable with no signal', 'Server figures wait for a connection and say so']),
    ]), id: 'interaction' },
  ],
  faq: [
    { q: `Will I see all ${N} tools?`, a: `No. ${N} is every different tool the app can offer across all the people who use it. You see what your permissions allow, with those for your row, page and role first.` },
    { q: 'Do I have to learn where they are?', a: 'No. Open the drawer on any page and the fitting ones are at the top. Search by what you want to do, and pin the ones you repeat.' },
    { q: 'Where are the tools listed?', a: `On ${S} shelves: ${ANY} that work in the browser on any page, ${DESK} for leasing, pricing, finance and operations, ${HOME} for home and property pages, ${DESKS} for desks, ${RECORD} for the record in view, ${REVIEWS + MONEY + RISK} for reviews, ${ENGINES} for engines and findings, ${WORK} for Work and ${ME} for the Me pages, governance and Mycroft.` },
    { q: 'Can a tool change my data?', a: 'No tool changes a record by calculating. Notes, scenarios and actions are saved only when you choose to, through the same forms and checks as elsewhere.' },
    { q: 'Are the results the same as the dashboard?', a: 'Calculating tools run on the server over the same scope, and say how they worked. Where a result is a what-if it is marked hypothetical.' },
    { q: 'Does it work on a phone?', a: 'Yes. The drawer opens as a dialog from the top-bar button, with the same tools and search.' },
    { q: 'Is this Winston?', a: 'No. The tools are fixed instruments with written-out workings. Winston is the helper you can ask about some of their results.' },
  ],
}
