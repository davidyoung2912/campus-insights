import { TOOL_CATALOGUES } from './catalogue.gen'
import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'
import type { Way } from '../collaboration/types'

const own = TOOL_CATALOGUES.family[0]!.tools.length
const everyday = TOOL_CATALOGUES.family[1]!.tools.length
const dir = (id: DirectionKey, title: string, lead: string, ways: readonly Way[]) => ({ ...theme(id, title, lead, ways), id })

export const FAMILY_TOOLS: ToolPlan = {
  headline: `${TOOL_COUNTS.family} tools for the family, one tap from any page`,
  lead: `Families do not want to study a system. They want to know what is due, what an amount covers, when to set off and who to ask. Campus Family puts ${own} purpose-built tools and ${everyday} everyday ones in a drawer beside every page, each limited to what your relationship with the student allows.`,
  why: [
    'A guarantor wants the next deadline in working days, not a list to count through by hand.',
    'A payer wants to know what a given amount would clear before paying it.',
    'A delegate on arrival day is in a car or a corridor, and needs the time to leave and the thing to collect, fast.',
    'A supporter wants to help without asking the student to forward screenshots.',
    'Families sign in rarely, so the answer has to be quick to find without remembering which page holds it.',
    `${TOOL_COUNTS.family} tools across five relationships means the drawer meets each person with their own set, not a generic toolbox.`,
  ],
  principles: [
    card('Your relationship sets your tools', 'Guarantor, payer, emergency contact, supporter and delegate each get their own list. A tool that is not yours is not offered and is not found.'),
    card('Answers, not data entry', 'A tool starts from what your pages already hold and works as soon as it opens. You type only what is new, such as an amount or a day.'),
    card('Nothing is done for you', 'No tool pays, signs, sends or changes anything. It works things out, drafts text and points to the page where you act.'),
    card('The same view as the page', 'A tool reads through the same services as your pages, so what the student has not shared stays unshared.'),
    card('Honest about limits', 'The guaranty limit tool says it is not a statement of liability. Nothing is presented as legal or financial advice.'),
  ],
  moments: [
    { title: 'What is due before the 1st?', before: 'Scroll the charges, add them up, and hope nothing overdue was missed.', after: 'Due by a date takes your day and lists what falls due by then, overdue included, with a link to Pay.' },
    { title: 'I have this much to put in today', before: 'Work out by hand which charges it would clear.', after: 'Which charges this amount covers shows the open charges it pays in full, earliest first.' },
    { title: 'When do we need to leave?', before: 'Find the arrival time in a text thread and count backwards.', after: 'Leave-by planner takes your journey minutes and a spare margin and tells you when to set off.' },
    { title: 'We are running late', before: 'Guess whether it matters and ring around.', after: 'Delay check compares your new time with the booked one and links to Report a delay.' },
    { title: 'What can I actually see?', before: 'Assume, or ask the student and feel awkward.', after: 'What can I see and until when sets out what your relationship reaches and when it ends.' },
    { title: 'I need to ask about this', before: 'A blank message box and three attempts at wording.', after: 'Question builder gives a starting question to copy into your help form, yours to edit.' },
  ],
  drawer: [
    card('Always one move away', 'Open it from the Tools button in the top bar, the tab on the right edge of a wide screen, or Alt+T. It docks beside the page on a wide screen and opens as a dialog on a phone.'),
    card('This page first', 'The group On this page lists the tools that suit where you are: money tools on Money, document tools on Documents, arrival tools on Arrival.'),
    card('Pinned and Recent', 'Pin the two or three you lean on and they stay near the top, kept on your device as tool codes only. Recent brings back what you just used.'),
    card('Search and filters', 'Type a word to find a tool, or narrow a long list by kind: Calculate, Check, Draft or Dates.'),
    card('It remembers while you move', 'The open tool and what you typed stay as you change pages. That memory is gone when you sign out.'),
    card('From answer to action', 'Results can be copied with how they were worked out, and most lead straight on with a Go to button to Pay, Autopay, Tasks, Arrival or the right help page.'),
    card('Row tools on your task list', 'On the Tasks list the drawer adds tools that work on the rows in front of you, such as List summary, Sort my day and Changed since I last looked.'),
  ],
  themes: [
    theme('money', 'Money without the arithmetic', 'For guarantors and authorized payers, inside exactly what each is named for.', [
      way('See what is coming', 'Built', 'Pick a day and know what falls due.', ['Due by a date starts fourteen days ahead and includes anything overdue', 'Year paid summary sets out what has been paid this year, by charge', 'My dates puts the dates of your relationship in order']),
      way('Plan a payment', 'Built', 'Check an amount before you use it.', ['Which charges this amount covers fills open charges earliest first', 'Autopay limit and authority check compares your limit and end date with what is open', 'Both lead on to Pay or Autopay, where you decide']),
      way('Keep your authority in view', 'Built', 'A payer’s permission has an end date.', ['Authority runway shows the days left and what falls due after it ends', 'Payment reference finder finds one of your payments by reference, charge or amount', 'What you search for is not saved']),
      way('Raise a query well', 'Built', 'Start a message from the payment itself.', ['Dispute draft begins a message about one of your payments', 'The text is yours to edit and copy', 'Go to Payment support sends you where it is answered']),
    ]),
    theme('papers', 'Documents and the guaranty', 'For the guarantor who wants to be sure nothing is waiting.', [
      way('Tasks against the working week', 'Built', 'Deadlines counted the way offices work.', ['Do-by planner shows each open task with its working days left, Monday to Friday', 'Holidays are not known, and the tool does not pretend they are', 'Still to do gathers checklist items, tasks and charges before move-in']),
      way('Read the obligation side by side', 'Built', 'See what is different without hunting.', ['What changed in the obligation puts the current record beside the one before', 'Guaranty limit beside charges sets the recorded limit next to your open charges', 'It says plainly that this is not a statement of liability']),
      way('Cover and receipts', 'Built', 'The evidence in one place.', ['Insurance cover against lease dates checks the policy on file runs as long as the guaranty', 'Receipt pack puts your signing, proof and payment references in one text', 'Copy it into your own records']),
    ]),
    theme('arrival', 'Move-in and arrival day', 'For supporters and delegates when time is short.', [
      way('Get there on time', 'Built', 'The shared arrival time, turned into a plan.', ['Leave-by planner works back from the arrival time with your journey and spare minutes', 'Packing and trip list brings arrival instructions, the time and your tasks together', 'Countdown to tasks and access end shows the days to each']),
      way('Run the day', 'Built', 'What a delegate needs in order.', ['Arrival timeline lists the appointment, tasks and pickups by date', 'Pickup card says what you may collect and until when, with the code left on the pickup page', 'Delay check shows how late a new time would be']),
      way('Hand it back cleanly', 'Built', 'Finish so the student knows where things stand.', ['Handover note sets out what you did and what is left', 'Before my access ends lists what to finish and what stops', 'Copy the text and pass it on yourself']),
    ]),
    theme('clear', 'Knowing where you stand', 'Plain answers about access, notices and who to ask.', [
      way('Your access, stated', 'Built', 'No guessing about what you can reach.', ['What can I see and until when covers every relationship', 'My dates lists the dates that belong to yours', 'A shared read by a supporter’s or delegate’s tool is recorded for the student, as a page view is']),
      way('News you might have missed', 'Built', 'Catch up without reading everything.', ['New notices since a date shows building notices posted since your chosen day', 'Notification summary shows what you chose to hear and what would be sent', 'Nothing is actually sent in this demonstration']),
      way('The right person, first time', 'Built', 'Less bouncing between offices.', ['Who handles this answers who to ask about move-in, the building, money, repairs or access', 'Question builder drafts the opening question', 'Each leads to a contact or help page']),
      way('Everyday helpers', 'Built', `${everyday} tools that are the same across the suite.`, ['Calculator for sums, percent of and percent change, with a tape', 'Term clock for days between dates and date arithmetic', 'Row tools and Meeting one-pager where a page has a list to work on, today your Tasks']),
    ]),
  ],
  walkthroughs: [
    walk('A guarantor’s ten-minute check before move-in', 'From worry to a short list.', [
      ['Open the drawer on Home', 'Still to do gathers your open checklist items, tasks and charges.'],
      ['Order the work', 'Do-by planner shows working days left on each task.'],
      ['Check the policy', 'Insurance cover against lease dates says whether it runs long enough.'],
      ['Look for changes', 'What changed in the obligation shows the two records side by side.'],
      ['Keep the proof', 'Receipt pack collects the references into one text to copy.'],
    ]),
    walk('A payer deciding what to pay today', 'An amount, a plan, then the Pay page.', [
      ['See what is due', 'Due by a date lists what falls due by your chosen day.'],
      ['Try your amount', 'Which charges this amount covers shows what it clears in full.'],
      ['Check autopay', 'Autopay limit and authority check compares your limit and end date.'],
      ['Act yourself', 'Go to Pay takes you to the page. Nothing was paid by the tool.'],
    ]),
    walk('A delegate on arrival day', 'On a phone, between the car and the desk.', [
      ['Before setting off', 'Leave-by planner works back from the shared arrival time.'],
      ['On the way', 'Delay check shows how late a new time would be, with a link to report it.'],
      ['At the desk', 'Pickup card says what you may collect and until when.'],
      ['Afterwards', 'Handover note drafts what you did and what is left to pass back.'],
    ]),
    walk('A supporter who wants to help', 'Useful without overstepping.', [
      ['See your reach', 'What can I see and until when says what was shared and for how long.'],
      ['Plan the trip', 'Packing and trip list brings instructions, time and tasks together.'],
      ['Count the days', 'Countdown to tasks and access end keeps dates visible.'],
      ['Ask rather than guess', 'Who handles this and Question builder get the question to the right place.'],
    ]),
  ],
  kits: [
    kit('Guarantors', 'Deadlines, the obligation, cover and proof.', ['Do-by planner', 'Still to do', 'Insurance cover against lease dates', 'What changed in the obligation', 'Guaranty limit beside charges', 'Receipt pack', 'Due by a date']),
    kit('Authorized payers', 'What to pay, whether autopay and authority hold, and where a payment went.', ['Due by a date', 'Which charges this amount covers', 'Autopay limit and authority check', 'Year paid summary', 'Payment reference finder', 'Authority runway', 'Dispute draft']),
    kit('Supporters', 'Help with the move on the student’s terms.', ['Leave-by planner', 'Countdown to tasks and access end', 'Packing and trip list', 'Who handles this', 'Before my access ends', 'What can I see and until when']),
    kit('Delegates', 'Arrival day from start to hand-back.', ['Leave-by planner', 'Arrival timeline', 'Delay check', 'Pickup card', 'Handover note']),
    kit('Emergency contacts', 'A deliberately small set, to match a small relationship.', ['New notices since a date', 'What can I see and until when', 'Notification summary']),
  ],
  safeguards: [
    'The server decides which tools your relationship gets. A tool belonging to another relationship is not listed and is not found.',
    'Tools read through the same services as your pages and never write, so nothing the student has not shared appears.',
    'When a supporter’s or delegate’s tool reads something shared, the view is recorded for the student as a page view would be.',
    'Nothing is paid, signed, submitted or sent from the drawer. Drafts stay on your screen until you copy them.',
    'Pickup codes stay on the pickup page and are not put into a card you might forward.',
    'What you type into a search or a question is not saved.',
    'Payments, signing and sending in Campus Family are simulated, and all the data is fictional.',
  ],
  next: next([
    ['Tools that follow more family lists', 'Proposed', 'Charges, payments and notices would offer row tools, as the Tasks list does today.'],
    ['A family calendar file', 'Proposed', 'Take due dates and the arrival time from My dates into your own calendar.'],
    ['Reminders you set from a result', 'Proposed', 'From Due by a date, ask to be told a few days before, with a confirmation first. Delivery would stay simulated here.'],
    ['Large-print and read-aloud cards', 'Proposed', 'A pickup and arrival card made for a phone held at arm’s length.'],
    ['Hudson in the drawer', 'Proposed', 'Say what you need in plain words and be taken to the tool that does it.'],
    ['Results that open the page ready filled', 'Partly built', 'Results already link to the right page. Carrying the amount or the day across is not built.'],
  ]),
  directions: [
    dir('helper', 'Hudson beside your tools', 'A patient guide for people who sign in only now and then.', [
      way('Ask for the tool in your own words', 'Proposed', 'Type or say the worry and Hudson offers the tool.', ['“What do I owe before Friday?” opens Due by a date with the day filled', 'Offers only tools your relationship has', 'Says so when no tool covers the question']),
      way('Explain this result', 'Proposed', 'Plain words under any answer.', ['What was counted and what was left out', 'The as-of date and where the figure came from', 'No advice, and no statement of what anyone is liable for']),
      way('Fill the boxes from a sentence', 'Proposed', 'Fewer fields to hunt for.', ['“Two and a half hours, plus time for traffic” fills the Leave-by planner', 'Shows what it filled so you can correct it', 'Runs only when you agree']),
      way('A gentle first-visit tour', 'Proposed', 'Show the three tools that fit your relationship.', ['Offered once, easy to dismiss', 'Uses your own open items as the example', 'Never appears on top of an emergency notice']),
    ]),
    dir('mycroft', 'Mycroft watching the dates', 'Quiet flags that say which tool is worth opening, never acting on their own.', [
      way('A dot on the tool that matters today', 'Proposed', 'The drawer tells you where to look.', ['A charge near its date lights Due by a date', 'A policy that ends before the guaranty lights the insurance tool', 'Each flag says why it appeared']),
      way('Authority and access running out', 'Proposed', 'Notice the end before it arrives.', ['Flags Authority runway when few days remain', 'Flags Before my access ends for a supporter', 'Respects your notification choices']),
      way('Changed since your last visit', 'Proposed', 'A short note of what is new for you.', ['Obligation record updated, open the comparison', 'New building notice, open the notices tool', 'Only within what your relationship reaches']),
    ]),
    dir('context', 'Tools that already know the situation', 'Fill more from your pages, so less is typed.', [
      way('Start from the item you tapped', 'Proposed', 'Select a charge or task and the tool is about it.', ['Dispute draft opens on the selected payment', 'Question builder knows the topic of the page', 'A For this row group appears on family lists']),
      way('Remember your usual journey', 'Proposed', 'Keep the travel minutes if you ask for it.', ['Offered, never assumed', 'Kept on your device and easy to clear', 'Used by Leave-by planner and the trip list']),
      way('Term and move-in dates in Term clock', 'Proposed', 'The student’s term, where it was shared.', ['Days to move-in without typing a date', 'Only when your relationship covers it', 'Says when no date is shared']),
    ]),
    dir('action', 'Act from the answer, with a confirmation', 'Draft first, you confirm, then the usual page does the work.', [
      way('Prepare a payment', 'Proposed', 'Carry the covered charges to Pay.', ['The charges arrive ticked, the total shown', 'You review and confirm on the Pay page', 'Payment stays simulated']),
      way('Send the delay from the check', 'Proposed', 'One confirm instead of retyping the time.', ['Shows exactly what the property team will receive', 'Nothing goes until you confirm', 'Never available to someone without the delegate role']),
      way('Turn a draft into a case', 'Partly built', 'Drafts exist today; submitting from the drawer does not.', ['Dispute draft and Question builder give editable text now', 'Next, place it in the right help form for you to check', 'You press send on the form itself']),
    ]),
    dir('navigation', 'Straight to the right page', 'Every answer should lead somewhere useful.', [
      way('Arrive with the filter applied', 'Partly built', 'Go to buttons exist; filters do not travel yet.', ['Today a result links to Pay, Tasks, Arrival and more', 'Next, open with the same date or charge selected', 'Back returns you to the open tool']),
      way('Open the exact record', 'Proposed', 'Not just the list it sits in.', ['From Do-by planner to the one task', 'From New notices to the notice', 'From Receipt pack to each reference']),
      way('A guided path for move-in', 'Proposed', 'Tools and pages in the order you need them.', ['Still to do, then the checklist, then arrival', 'Shows where you are', 'Skips steps that are not yours']),
    ]),
    dir('interaction', 'More ways to work a result', 'Try, compare and keep.', [
      way('An amount slider', 'Proposed', 'Slide and watch which charges are covered.', ['Updates as you move', 'Keyboard friendly', 'Nothing is paid by sliding']),
      way('A move-in day timeline you can see', 'Proposed', 'Leave, arrive, collect, hand over.', ['A simple picture with a text version', 'Works on a phone', 'Shifts when you enter a delay']),
      way('Keep it for offline', 'Proposed', 'The arrival card when signal is poor.', ['Saved only when you choose', 'No codes and no money details', 'Shows the time it was saved']),
      way('Chain tools', 'Proposed', 'Pass one answer to the next.', ['Leave-by into the trip list', 'Due by a date into the amount check', 'Each step stays visible and editable']),
    ]),
  ],
  faq: [
    { q: 'How many tools will I see?', a: `Fewer than the ${TOOL_COUNTS.family} in all. That figure covers five relationships; you see the ones for yours, plus the everyday tools.` },
    { q: 'Can a tool pay, sign or send something?', a: 'No. Tools work things out and draft text. You act on the page yourself, and payments and sending are simulated.' },
    { q: 'Can a tool show me something the student has not shared?', a: 'No. It reads through the same services as your pages.' },
    { q: 'Will my student know I used a supporter tool?', a: 'Where the tool reads something shared, the view is recorded for them just as opening the page would be.' },
    { q: 'Why is an emergency contact’s list so short?', a: 'The relationship is small on purpose: notices, what you can see and your notification choices, plus the everyday tools.' },
    { q: 'Is the guaranty limit tool legal advice?', a: 'No. It puts the recorded limit beside your open charges and says it is not a statement of liability.' },
    { q: 'Why do some row tools not appear?', a: 'They need a list to work on. In Campus Family that is the Tasks list today.' },
  ],
}
