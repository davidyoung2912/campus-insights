import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'

const direction = (id: DirectionKey, ...rest: [title: string, lead: string, ways: Parameters<typeof theme>[3]]) => ({ ...theme(id, ...rest), id })

/**
 * Campus Safety is a preview with words only: the everyday browser tools are built into its drawer, and nothing made for safety work is. Every way and next item is Proposed.
 * The app is never emergency dispatch.
 */
export const SAFETY_TOOLS: ToolPlan = {
  headline: 'Calm tools for readiness and follow-up, never emergency dispatch',
  lead: `If anyone is in immediate danger, call 911 or your local emergency service. Campus Safety is not dispatch. Beside every page is a drawer with ${TOOL_COUNTS.safety} everyday tools on today’s preview pages: the calculator, the term clock and the meeting one-pager. List tools are ready for when pages show real lists. Tools made for reports, plans, drills and corrective actions are proposed, not built.`,
  why: [
    'Readiness is mostly dates: when a plan was last reviewed, when a contact was last verified, when a fix is due.',
    'Follow-up fails in the gaps between a report, an owner and a check. A tool that sorts and chases the list closes them.',
    'Under pressure people write poorly. Fixed wording that separates facts from unknowns helps.',
    'Leaders need one page that says where things stand, taken from the screens they are already reading.',
    'A tool beside the page keeps the record on screen while you work out what to do next.',
  ],
  principles: [
    card('Never emergency dispatch', 'No tool alerts, dispatches or calls anyone. In an emergency, call 911 first.'),
    card('Narrow by role', 'A tool reads only what your role already sees. A facilities responder gets the task, not the case.'),
    card('Nothing is sent', 'Tools draft and count. A person reviews, approves and sends through the proper route.'),
    card('Facts apart from opinion', 'Drafts keep what was seen, what was done and what is unknown in separate lines.'),
    card('No scoring of people', 'No tool ranks a person, tracks a location or watches anyone.'),
  ],
  moments: [
    { title: 'When is the fix due?', before: 'Count days on a calendar and argue about weekends.', after: 'Today: Term clock adds days to the date you type. Proposed: a make-safe due date from the approved rule.' },
    { title: 'Overdue corrective actions', before: 'Scroll the list and write reminders one by one.', after: 'Once actions are a real list, Chase list would group overdue ones by owner or property as message text.' },
    { title: 'A coordinator’s morning', before: 'Rebuild the day from memory and sticky notes.', after: 'Once the triage queue is real, Sort my day would give a checklist and Changed since I last looked would show what is new.' },
    { title: 'Briefing a regional manager', before: 'Retype figures into an email from several screens.', after: 'Today the Meeting one-pager is listed and waits for pages with figures or lists; then each page is added with one button.' },
    { title: 'Writing to residents', before: 'Draft from a blank page while facts are still moving.', after: 'Proposed: a verified-message template with facts, instructions, unknowns and the next update time, for an approver to check.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the pull tab on the right edge from wide screens, or Alt+T.'),
    card('Find a tool', 'Type any word and matching tools show at once. Groups fold, and the fold is remembered.'),
    card('What is listed first', 'For this row when a row is selected, then On this page, Pinned, Recent and Everyday.'),
    card('Pins and recents', 'Pin the few you use on every shift. Pins stay on this device.'),
    card('Follows the list', 'Row and list tools appear only where a page reports a list or a row. The preview pages report none yet, and lists about people are not reported to tools.'),
    card('Stays with you', 'What you typed is still there as you move from Triage to Actions and back, and is cleared at sign-out.'),
  ],
  themes: [
    theme('report', 'For residents and reporters', 'Be clear and be heard, after anyone in danger has called for help.', [
      way('My emergency card', 'Proposed', 'Your property’s emergency contacts and assembly place on one card.', ['911 line at the top', 'Approved text with its review date', 'Meant to open offline']),
      way('Room hazard self-check', 'Proposed', 'A short walk round your room with what to report.', ['A checklist from approved guidance', 'Ends with how to report', 'Nothing recorded unless you report it']),
      way('Fact organiser', 'Proposed', 'Where, when and what, set out before you write a report.', ['Says plainly that nothing is sent', 'Keeps what was seen apart from guesses', 'Copy into the report form']),
    ]),
    theme('coordinate', 'For coordinators and responders', 'Nothing waits unowned.', [
      way('Make-safe due date', 'Proposed', 'A due date from severity and the approved rule.', ['Term clock date arithmetic is the base and works today', 'Rule named in the result', 'Calendar and business days both shown']),
      way('Chase the open actions', 'Proposed', 'Overdue corrective actions grouped for follow-up.', ['Chase list is in the drawer and waits for an actions list', 'Grouped by owner or property', 'Copied, never sent']),
      way('Verified-message template', 'Proposed', 'Facts, instructions, unknowns and next update time.', ['Empty parts flagged', 'Approver named before use', 'Draft a message is the general form already built']),
      way('Redaction and timeline checklists', 'Proposed', 'Steps before a summary goes to a partner, and a clean order of events.', ['Names and places to check listed', 'A person does the redacting', 'No case text stored by the tool']),
    ]),
    theme('ready', 'For planners, managers and reviewers', 'Show that the property is ready before it has to be.', [
      way('Plan and contact review dates', 'Proposed', 'What is due for review or re-verification, soonest first.', ['Days left from today', 'Owner beside each', 'Missing date shown as unavailable']),
      way('Drill planner', 'Proposed', 'Dates that avoid move-in and exams, with roles to fill.', ['Term dates shown', 'Findings become checklist lines', 'Nothing is scheduled for you']),
      way('Small-group suppression', 'Proposed', 'A check that a trend figure is not about too few people.', ['Threshold shown', 'Hidden figures stay hidden', 'No subtracting to a hidden count']),
      way('Readiness one-pager', 'Proposed', 'Plans, drills and actions gathered for a review.', ['Built on the Meeting one-pager', 'Each section from a screen you may see', 'Restricted detail left out']),
    ]),
  ],
  walkthroughs: [
    walk('Setting follow-up dates', 'Uses tools that open today, on dates you type. Emergencies go to 911 first.', [
      ['Open the drawer', 'Press Alt+T and choose Term clock.'],
      ['Set the start', 'Enter the date the hazard was reported.'],
      ['Add the days', 'Add the days your procedure allows and read the date.'],
      ['Count what is left', 'Use Days until this date for a plan review.'],
      ['Work the sum', 'In Calculator, work out drill completion as a percentage of those invited.'],
    ]),
    walk('A coordinator’s morning', 'Illustrative: needs a triage or actions list, which the preview does not have yet.', [
      ['Sort my day', 'A checklist by due date, then priority.'],
      ['Changed since I last looked', 'New, changed and closed rows this session.'],
      ['Row brief', 'One row as text for a handover.'],
      ['Question for the owner', 'The reference, one figure, the date and your question.'],
      ['Chase list', 'Overdue actions grouped by owner.'],
    ]),
    walk('A monthly readiness review', 'Illustrative: collecting across pages works once they show figures or lists.', [
      ['Summarise actions', 'List summary gives count, oldest and totals of the rows shown.'],
      ['Tick the drills', 'Ticked rows totals the ones under review.'],
      ['Collect the pages', 'Meeting one-pager takes Add this page on Plans, Drills and Actions.'],
      ['Copy and check', 'Read it for anything restricted before you share it.'],
    ]),
  ],
  kits: [
    kit('Resident or emergency contact', 'Dates and a plain sum. In an emergency, call 911.', ['Term clock', 'Calculator', 'Row brief']),
    kit('Property safety coordinator', 'Order the day, pass it on and chase what is late.', ['Sort my day', 'Changed since I last looked', 'Chase list', 'Question for the owner', 'Draft a message']),
    kit('Facilities or security responder', 'The task in hand and what is due next.', ['Row brief', 'Sort my day', 'Question for the owner']),
    kit('Preparedness coordinator', 'Review dates, drill numbers and a page for the meeting.', ['Term clock', 'Calculator', 'List summary', 'Meeting one-pager']),
    kit('Manager, liaison or risk reviewer', 'Standing on one page, with totals you can check.', ['List summary', 'Ticked rows', 'Meeting one-pager', 'Question for the owner']),
  ],
  safeguards: [
    'Campus Safety is never emergency dispatch: not police, fire, medical, alarms or access control.',
    'Tools read only what your role may see and write nothing.',
    'No message, notice or task is sent by a tool.',
    'No facial recognition, no location tracking and no scoring of people.',
    'Lists about people and access are not handed to tools.',
    'What you type is held in memory only and cleared at sign-out or when you change persona.',
    'Copied text leaves the app’s protection, so check it for restricted detail before you share it.',
  ],
  next: next([
    ['Governance and accounts first', 'Proposed', 'Information and preparedness before any use near urgent work.'],
    ['Real queues and action lists', 'Proposed', 'The list tools already in the drawer would then appear where the role may use them.'],
    ['Preparedness tools', 'Proposed', 'Review dates, drill planner and the emergency card.'],
    ['Follow-up tools', 'Proposed', 'Make-safe due date, fact organiser and redaction checklists.'],
    ['Verified messaging aids', 'Proposed', 'Templates that keep two-person approval.'],
    ['Aggregate checks', 'Proposed', 'Small-group suppression and coverage notes on trends.'],
  ]),
  directions: [
    direction('helper', 'Winston in the drawer', 'Winston would help you pick the right tool and read its result.', [
      way('Suggest the tool', 'Proposed', 'Ask “what is overdue for review” and Winston would open the review dates tool.', ['Emergency words answered with 911 first', 'Offers only tools your role has', 'Never opens a case on its own']),
      way('Fill inputs from plain words', 'Proposed', 'Say what happened and the fact organiser would be filled for you to correct.', ['Guesses are not added', 'Each field marked', 'Nothing sent']),
      way('Explain a result', 'Proposed', 'Why a date fell where it did, or why a figure is hidden.', ['Rule quoted', 'No claim about cause', 'No promise about outcome']),
    ]),
    direction('mycroft', 'Mycroft on readiness', 'Quiet watching of dates and gaps, not of people.', [
      way('Reviews coming due', 'Proposed', 'Mycroft would flag a plan or contact due and offer the review dates tool.', ['Dates only', 'Owner named', 'Snooze with a reason']),
      way('Actions stalling', 'Proposed', 'An action past its date would be raised with the chase list ready.', ['Aggregated by property', 'A person sends any reminder', 'Not an alarm service']),
      way('Recurring hazards', 'Proposed', 'Similar reports in one place would suggest a checklist review.', ['Small groups hidden', 'Worded as worth a look', 'No claim about cause']),
    ]),
    direction('context', 'Prefilled with care', 'The page’s facts, never more than your role may see.', [
      way('Use this action', 'Proposed', 'A selected action would fill the due date tool and the message.', ['Only fields on screen', 'Editable', 'Sealed fields never read']),
      way('Property in view', 'Proposed', 'Contacts, assembly place and current plan version would be ready.', ['Approved version only', 'Review date shown', 'Stale items flagged']),
      way('Term and move-in dates', 'Proposed', 'The drill planner would see busy weeks.', ['Source shown', 'Typed dates allowed', 'Suggestion only']),
    ]),
    direction('action', 'Act from the result', 'Draft, approve, confirm.', [
      way('Create a corrective action', 'Proposed', 'A finding from a drill would draft an action with owner and date.', ['Read before confirm', 'Least-privilege task text', 'Verification still separate']),
      way('Send for approval', 'Proposed', 'A verified-message draft would go to the named approver.', ['Author cannot approve', 'Audience shown first', 'Delivery state stated honestly']),
      way('Ask to re-verify contacts', 'Proposed', 'Out-of-date rows would become requests.', ['Preview the list', 'Confirm once', 'Kept on record']),
    ]),
    direction('navigation', 'Get to the right page', 'Minutes matter less when nobody is hunting.', [
      way('Open the record', 'Proposed', 'Each line of a result would link to its plan, action or report.', ['Access checked again', 'Access recorded where policy asks', 'No internal numbers in the address']),
      way('Filtered queues', 'Proposed', 'A chase group would open Actions filtered to that owner.', ['Filter visible', 'Same rows as counted', 'Back returns to the tool']),
      way('Guidance beside the tool', 'Proposed', 'Each safety tool would link to the current approved guidance.', ['Current version only', 'Meant to work offline', '911 line kept in view']),
    ]),
    direction('interaction', 'Rehearse and compare', 'Practice tools that are plainly practice.', [
      way('What-if dates', 'Proposed', 'Slide a drill date or a review cycle and see what falls due.', ['Keyboard operable', 'Nothing saved', 'Labelled as a what-if']),
      way('Chained follow-up', 'Proposed', 'Fact organiser to due date to draft message, each passed on.', ['Edit at each step', 'Stop anywhere', 'Sensitive text not kept']),
      way('Charts, voice and offline', 'Proposed', 'Completion bars, spoken notes turned to text for review, and cards that open without a connection.', ['A table beside each chart', 'Speech checked before use', 'Offline copy shows its age']),
    ]),
  ],
  faq: [
    { q: 'Can a tool report an emergency or call for help?', a: 'No. Call 911 or your local emergency service. Campus Safety is not dispatch.' },
    { q: 'How many tools are there?', a: `${TOOL_COUNTS.safety} on today’s preview pages. More everyday tools are built into the drawer, but they work on a list or a row and these pages show none.` },
    { q: 'Are there safety-specific tools?', a: 'Not yet. The emergency card, drill planner and the rest are proposed.' },
    { q: 'Does anything I type become a report?', a: 'No. Tools record and send nothing. A report is only made through the report route, which the preview does not have yet.' },
    { q: 'Who can see what a tool shows?', a: 'A tool shows only what your own role already sees. Copying it to someone else is your choice, so check it first.' },
    { q: 'Does it work on a phone?', a: 'Yes. The drawer opens as a dialog on a phone and docks beside the page on a wide screen.' },
  ],
}
