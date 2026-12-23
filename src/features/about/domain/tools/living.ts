import { TOOL_CATALOGUES } from './catalogue.gen'
import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type ToolPlan } from './types'

/** Campus Living: residents, roommates and the community team. Counts come from the generated catalogue, never typed. */
const [residents, roommates, team, everyday] = TOOL_CATALOGUES.living.map((s) => s.tools.length)
const ALL = TOOL_COUNTS.living

export const LIVING_TOOLS: ToolPlan = {
  headline: `${ALL} tools beside every page of your home life`,
  lead: `Campus Living puts a drawer of ${ALL} different tools one tap from wherever you are: ${residents} for residents, ${roommates} for roommates, ${team} for the community team and ${everyday} everyday ones. What falls due, when to leave, what a charge is made of, what is waiting at the desk: ask the drawer instead of hunting through pages. You see the tools for your own account, and they only read what that account may already see.`,
  why: [
    'A resident’s questions are small, frequent and urgent: what do I owe, can I bring a guest, when do I leave, has my repair moved. Each one deserves a one-tap answer, not a tour of five pages.',
    `${residents} resident tools cover the whole lease, from the first move-in checklist to the deduction on your deposit, so the help is there at every stage and not only on the first day.`,
    'A shared home runs on small sums and small promises. Splits, chores, shared dates and gaps in the agreement are easier to talk about when the facts are on one screen.',
    `The community team works in shifts and interruptions. ${team} tools give the desk, assistants and managers their priorities, scripts and hand-over drafts while the page they are on stays in front of them.`,
    'Nothing has to be remembered or retyped: the drawer sits beside the page, keeps your pins and recent tools, and most answers can be copied with how they were worked out.',
    'It is safe to try anything. No tool writes, pays, books or sends, so a resident can ask a what-if without consequences.',
  ],
  principles: [
    card('Answer where you are', 'The tools that fit the open page are listed first under On this page, so the question and the answer stay together.'),
    card('Only your own view', 'Each tool reads through the same page services as the screens, as you. It cannot show anything you could not already open.'),
    card('Read, never write', 'Nothing is booked, paid, posted or sent from a tool. Where something needs doing, you are taken to the page that does it.'),
    card('Plain words over jargon', 'Charges, deadlines, rules and states are put into ordinary sentences you can read back or paste.'),
    card('Privacy inside the household', 'Settle-up messages name nobody, private tasks stay out of Task load, and Who has not answered shows no answers.'),
    card('Honest about limits', 'Deposit at risk is not the final charge, a suggested category is only a starting point, and the drawer says so.'),
  ],
  moments: [
    { title: 'What is this charge?', before: 'Scroll the balance, open the statement, then email the office to ask.', after: 'Explain this charge puts one charge into words: what was billed, what was paid and what is left.' },
    { title: 'Move-in morning', before: 'Dig through messages for the time, the parking note and the checklist.', after: 'Leave-by planner says when to set off and Arrival sheet puts the day on one page of text, with no pass code in it.' },
    { title: 'A friend wants to stay', before: 'Guess the rule, or ask at the desk and hope.', after: 'Guest allowance says whether you can add a guest pass for the day you pick.' },
    { title: 'Who owes whom', before: 'A long group chat and someone’s half-remembered total.', after: 'Split preview gives each person’s share and Settle-up message drafts a short note with no names in it.' },
    { title: 'Renewal decision', before: 'Two letters and a calculator on your phone.', after: 'Stay or go costs and Compare my options show monthly rent and term totals side by side.' },
    { title: 'Start of a desk shift', before: 'Read a paper log and ask who is still waiting.', after: 'Shift priorities lists what is waiting, high priority first, and Desk handoff draft starts the note for the next shift.' },
    { title: 'Before a notice goes out', before: 'Send it for approval and hear what was unclear later.', after: 'Announcement check points out things to look at before you ask for approval.' },
  ],
  drawer: [
    card('Open it from anywhere', 'The Tools button in the top bar, the tab on the right edge, or Alt+T. On a wide screen it docks beside the page; on a phone it opens as a dialog that closes on Escape.'),
    card('On this page first', 'Open Paying and you are offered Due by a date, Explain this charge and Month-by-month budget. Open Fixing and Category and urgency is there.'),
    card('For one row', 'On lists such as open charges, events, updates, open requests, waiting parcels and your bookings, Row brief, Draft a message and Question for the owner work on exactly the row you pick.'),
    card('Tools that follow a list', 'Where a page has a list, List summary, Chase list, Sort my day and Changed since I last looked work on what is on screen. Roommates get them on their open shared tasks.'),
    card('Find, pin and return', 'Search by name or by what you want to do, narrow by kind, pin the ones you use (kept on this device, as codes only) and find recent ones again.'),
    card('Small forms, plain answers', 'Pick a day, a charge, a request or an amount and get the answer. Sensible starting values are filled in, such as 14 days ahead for Due by a date.'),
    card('Copy, then go', 'Copy result takes the answer with how it was worked out. Many resident, roommate and team results also offer a button to the page where the step is done, only when that page exists for you.'),
    card('Calculator and Term clock', 'Sums, percent of and percent change with a memory and a tape, plus days and weeks to term start and date arithmetic.'),
  ],
  themes: [
    theme('week', 'Your week at a glance', 'What is coming, what is due and what to do first.', [
      way('The week ahead', 'Built', 'My week gathers what falls due, what is booked, events, guests and parcels over the next 7 days.', ['Do this first puts what is waiting for you in order of urgency', 'My key dates counts the days to lease, move-in, renewal and move-out', 'Offered on the front page, and Do this first on Updates, Get ready and Settle in too']),
      way('Catch clashes early', 'Built', 'Clash check finds events, bookings and move times of yours that overlap.', ['Calendar file turns your events and bookings into calendar text you can save', 'Can I still change this shows the rule and the deadline', 'Offered on events, amenities and arrival pages']),
      way('Find anything again', 'Built', 'Record finder searches your notices, requests, charges, events and bookings by a word.', ['Who and which page says where to go and who answers', 'Copy this page takes a page’s main list as text, without codes or roommates’ details', 'Copy this notice keeps a notice and its dates together']),
    ]),
    theme('move', 'Getting ready and moving in', 'Turn a long checklist into a calm morning.', [
      way('Know what is blocking you', 'Built', 'What blocks ready lists the required items still open and how many a day that is until move-in.', ['Offered on Get ready, documents, insurance and countdown', 'Do this first orders what is waiting', 'A button takes you to your readiness page when your stage has it']),
      way('Plan the day itself', 'Built', 'Leave-by planner takes your journey and spare time and says when to set off.', ['Arrival sheet puts move-in day on one page of text, with no pass code', 'Unclaimed packing items shows shared things nobody has said they will bring', 'Coverage check lists rooms not answered and defects with no note or photo']),
      way('Protect your deposit early', 'Built', 'What you record on arrival is what you compare at the end.', ['Deduction against move-in sets a deduction beside what you recorded', 'Deposit at risk shows what is held, on hold or open on your checklist, and is not the final charge', 'Wrap-up sheet lists move-out steps done and still open']),
    ]),
    theme('money', 'Money and renewal', 'Plain sums, no surprises.', [
      way('Understand what you owe', 'Built', 'Due by a date, Explain this charge and Month-by-month budget turn charges into a plan.', ['Pick any date, starting 14 days out', 'See one charge as billed, paid and left', 'Open amounts on charges raised so far, grouped by month due']),
      way('Weigh staying or going', 'Built', 'Stay or go costs shows your rent now, the rent if you stay and what the new term adds up to.', ['Compare my options lists monthly rent and term total for each', 'Who has not answered shows who in your home is still to reply, never what they answered', 'A button leads to Your offer when your lease stage has it']),
      way('Finish well', 'Built', 'Find a move-out time gives the next open inspection and key return times.', ['Deposit at risk keeps what is still open in view', 'Wrap-up sheet is your list to tick off', 'Nothing is signed, paid or booked by a tool']),
    ]),
    theme('living', 'Fixing, building and community', 'Repairs, parcels, guests, rooms and the board.', [
      way('Report and follow a repair', 'Built', 'Category and urgency suggests a starting point from your own words, which are not saved.', ['Visit window and next steps shows how long a request has been open, its estimate and what you can still do', 'Repair summary writes your requests with dates and states', 'Both link you to the report or tracking page']),
      way('Everyday building questions', 'Built', 'Collect-by days, Guest allowance and Find a free time answer the things people ask at the desk.', ['See when each waiting parcel should be collected', 'Check a guest pass for a given day', 'Find open times for a shared room or amenity']),
      way('Be a good neighbour', 'Built', 'Post check says whether a board post would be accepted before you send it.', ['Quiet-hours check says whether a message at a given hour would be held until morning', 'Who can see what lists family and others with access, what they see and until when', 'You change access on its own page, never from a tool']),
    ]),
    theme('household', 'For roommates', `${roommates} tools for sharing a home without the friction.`, [
      way('Share the work fairly', 'Built', 'Task load counts open shared tasks for each person, leaving private ones out.', ['My chores shows your chores this week, done and still to do', 'Shared calendar puts bookings, arrivals and task dates in order', 'Arrival overlap flags days when more than one person plans to arrive']),
      way('Agree and remember', 'Built', 'Agreement gaps lists topics the agreement leaves out and who has not confirmed it.', ['Areas not yet recorded shows rooms you have no condition for', 'Copy the guide takes the building guide with its review date', 'What leaving removes shows what you would stop seeing']),
      way('Settle up without awkwardness', 'Built', 'Split preview and Settle-up message make money talk short.', ['See each person’s share of an amount', 'Draft a short message for each payment to or from you', 'No names are written in the message and nothing is paid']),
    ]),
    theme('desk', 'For the community team', `${team} tools across the desk, assistants and managers, each shown only to the role that holds it.`, [
      way('Run the desk', 'Built', 'Shift priorities, Overdue shelf list, No-show release and Callback windows show what needs a hand now.', ['Guest rule check and Route this question give the approved answer', 'Outage script says what to say and who to call', 'Desk handoff draft starts the note for the next shift; desk results name no resident or guest']),
      way('Support your assistants', 'Built', 'My hours and rest gaps, Next duty and escalation and Event readiness and turnout keep a shift in order.', ['Announcement check reviews a notice before approval', 'Repeat inspection failures and Where a concern goes point to the next step', 'Training expiry and offboarding and Assistant handoff draft cover the ends of a role']),
      way('Lead the building', 'Built', 'Managers get directory reviews, calendar clashes, touchpoints, closures and recovery ageing.', ['Pattern compare and Pulse response surface recurring issues, with a small-group warning', 'Duty load shows staff tasks, overdue ones and shift requests', 'You said, we did draft turns a completed action into words, and Measure working explains a measure']),
      way('Keep promises visible', 'Built', 'Open items briefing and Unconfirmed announcements are shared by the staff roles.', ['What needs you and what you are waiting for, in one place', 'Announcements you were asked to confirm and have not', 'Copy the answer into a hand-over']),
    ]),
  ],
  walkthroughs: [
    walk('Move-in week, one drawer', 'From the checklist to the front door.', [
      ['See the gap', 'What blocks ready lists the required items still open and the pace needed to finish.'],
      ['Sort the order', 'Do this first puts the most pressing item on top, with a button to Paying when that page is yours.'],
      ['Split the packing', 'Unclaimed packing items shows what nobody has claimed yet.'],
      ['Plan the drive', 'Leave-by planner takes your journey minutes and spare time.'],
      ['Carry one page', 'Arrival sheet gives you the day as text, ready to copy.'],
    ]),
    walk('A broken tap', 'Report it and stay in the picture.', [
      ['Start in your words', 'Category and urgency suggests where it belongs.'],
      ['Report it', 'The button takes you to the report page, where you send it yourself.'],
      ['Check the visit', 'Visit window and next steps shows how long it has been open and what you can still do.'],
      ['Ask about the row', 'On Fixing, pick the request and use Question for the owner to draft your note.'],
      ['Keep a record', 'Repair summary writes your requests with dates and states.'],
    ]),
    walk('The end of the lease', 'Decide, move out and check the figures.', [
      ['Compare', 'Stay or go costs and Compare my options lay out rent and term totals.'],
      ['See the household', 'Who has not answered shows who is still to reply, with no answers shown.'],
      ['Book time on the right page', 'Find a move-out time shows the next open inspection and key return times.'],
      ['Check the list', 'Wrap-up sheet shows what is done and what is open.'],
      ['Read a deduction fairly', 'Deduction against move-in puts it beside what you recorded.'],
    ]),
    walk('A shift at the desk', 'Handed over, not handed off.', [
      ['Arrive', 'Shift priorities shows what is waiting, high priority first.'],
      ['Clear the shelf', 'Overdue shelf list gives parcels held too long, by shelf, without names.'],
      ['Answer a question', 'Route this question gives the approved answer and who it goes to.'],
      ['Handle an outage', 'Outage script says what to say and who to call. It is not emergency dispatch.'],
      ['Hand over', 'Desk handoff draft starts the note from what is still open; you edit it.'],
    ]),
  ],
  kits: [
    kit('A new resident', 'The first few weeks: what is left, when to arrive and what to bring.', ['My week', 'Do this first', 'What blocks ready', 'Leave-by planner', 'Arrival sheet', 'Unclaimed packing items']),
    kit('A resident watching money', 'What is owed, what it is for and what a term costs.', ['Due by a date', 'Explain this charge', 'Month-by-month budget', 'Stay or go costs', 'Compare my options', 'Calculator']),
    kit('A resident moving out', 'Finish cleanly and understand the deposit.', ['Find a move-out time', 'Deposit at risk', 'Deduction against move-in', 'Wrap-up sheet']),
    kit('A roommate', 'Shared tasks, shared dates and fair sums.', ['Task load', 'Shared calendar', 'Arrival overlap', 'Agreement gaps', 'Split preview', 'Settle-up message']),
    kit('Front desk', 'Queues, rules, scripts and hand-overs.', ['Shift priorities', 'Overdue shelf list', 'Guest rule check', 'Route this question', 'Outage script', 'Desk handoff draft']),
    kit('Community assistant', 'Duties, events, notices and concerns.', ['My hours and rest gaps', 'Next duty and escalation', 'Event readiness and turnout', 'Announcement check', 'Where a concern goes', 'Assistant handoff draft']),
    kit('Community manager', 'The building’s health and what to tell residents.', ['Directory reviews due', 'Calendar and comms clashes', 'Closure impact', 'Recovery ageing', 'Pulse response', 'You said, we did draft', 'Duty load']),
  ],
  safeguards: [
    'Residents reach only their own product’s tools, and the server decides what each account may run.',
    'Tools never write, book, pay, post or send; anything that changes a record happens on its own page.',
    'Arrival sheet and message drafts never carry pass, pickup or check-in codes.',
    'Settle-up and other drafts name no roommate, desk results name no resident or guest, and private tasks are left out of Task load.',
    'Who has not answered shows who is still to reply, never what anyone answered.',
    'Deposit at risk and Category and urgency are starting points, not a charge, a decision or a promise.',
    'Each team tool appears only to the role that holds it, and Pulse response warns about small groups.',
    'Pins stay on your device and hold tool codes only.',
    'Outage script and the rest are not emergency dispatch. In an emergency call emergency services or the building contacts.',
  ],
  next: next([
    ['Answers that fill the form', 'Proposed', 'Carry a chosen day, amount or request from a tool into the matching form, ready for you to check and send.'],
    ['Term clock with your own dates', 'Proposed', 'The term clock still takes typed dates. Feeding it your lease, move-in and move-out dates is the next step.'],
    ['More lists the drawer can follow', 'Proposed', 'The team’s queues and lists do not yet report their rows, so list tools do not work on them.'],
    ['Buttons to the right page from every result', 'Partly built', 'Many results link on; others only copy.'],
    ['Hudson inside the drawer', 'Proposed', 'Suggest the right tool from a plain question and explain its result.'],
    ['A nudge when a tool has news', 'Proposed', 'A quiet badge when a charge is near due or a parcel nears its collect-by day.'],
    ['Saved runs and scheduled reminders', 'Proposed', 'Keep a split or a comparison and come back to it.'],
  ]),
  directions: [
    theme('helper', 'Hudson in the drawer', 'Ask in your own words and Hudson finds the tool, fills it and explains it.', [
      way('Ask, and get the tool', 'Proposed', 'Type “can my friend stay Saturday?” and Hudson opens Guest allowance with the date filled.', ['Suggests from the question and the open page', 'Shows which tool it chose, so you can change it', 'Says plainly when no tool can answer and who can']),
      way('Explain the result', 'Proposed', 'Hudson puts a result in friendlier words and says what it was worked out from.', ['A follow-up such as “why is this different from last month?” opens the matching tool', 'States only what the records show and claims no cause', 'Never reads internal staff threads']),
      way('Fill inputs from plain words', 'Proposed', 'A sentence about a leak becomes Category and urgency, then a draft request.', ['You see every filled field before anything happens', 'Missing details are asked for, never guessed', 'Nothing is sent until you press send on the page']),
      way('Guide a whole stage', 'Proposed', 'Hudson strings tools into a move-in or move-out plan you can follow.', ['One step at a time with a short reason', 'Skips what you have already done', 'Stop or leave at any point']),
    ]),
    theme('mycroft', 'Mycroft keeping watch', 'Changes in your records are noticed, and the drawer says which tool to open.', [
      way('Due soon flags', 'Proposed', 'A badge on Due by a date when a charge is close, and on Collect-by days when a parcel is waiting.', ['Only your own records', 'You choose which flags you want', 'Quiet hours are respected']),
      way('A repair that has stalled', 'Proposed', 'When a request is past its estimate, Visit window and next steps is put first.', ['States the age and the estimate, not a reason', 'Offers a draft follow-up you can edit', 'Stops once the status moves']),
      way('Desk and building watch', 'Proposed', 'For staff, Mycroft suggests Shift priorities or Overdue shelf list when a queue grows.', ['Role-limited like the tools themselves', 'Says what changed since the shift began', 'No ranking of residents or staff']),
    ]),
    theme('context', 'More of your context, already filled', 'Less typing, better first answers.', [
      way('Your dates everywhere', 'Proposed', 'Term clock, Leave-by planner and Find a move-out time start from your own lease and move dates.', ['Shown as prefilled and editable', 'Journey time remembered on this device', 'Follows your stage, from arriving to leaving']),
      way('Start from the row', 'Proposed', 'Choose a charge, parcel or booking and every relevant tool starts on it.', ['One tap from the list to Explain this charge', 'Roommates start a split from a bill', 'Staff start a hand-off from a queue item']),
      way('Building context', 'Proposed', 'Show weather, outages and closures beside tools where they matter.', ['A closure beside Find a free time', 'An outage beside Category and urgency', 'Approved notices only, never rumour']),
    ]),
    theme('action', 'Act from the result', 'Draft, check, then confirm; you stay in charge.', [
      way('Draft then confirm', 'Proposed', 'Category and urgency becomes a filled repair request you review and send.', ['Every field visible before sending', 'One clear confirm button', 'Cancel leaves nothing behind']),
      way('Book from the answer', 'Proposed', 'Pick a time in Find a free time or Find a move-out time and confirm it there.', ['The same rules and limits as the booking page', 'Clash check runs before you confirm', 'Undo while the booking allows it']),
      way('Send to your household', 'Proposed', 'Post a split or a chore swap to shared tasks after you approve the wording.', ['Roommates see only what you chose to share', 'No payment is made', 'Silence is never taken as agreement']),
      way('Staff hand-overs in one step', 'Proposed', 'Turn Desk handoff draft into a hand-over entry the receiver acknowledges.', ['Edit before saving', 'Names stay out of the shared day book', 'The receiver must acknowledge']),
    ]),
    theme('navigation', 'Straight to the right place', 'A result should take you to the exact record.', [
      way('Open the record, not the page', 'Partly built', 'Results already link to a page; next they would land on the exact charge, request or booking.', ['The item highlighted on arrival', 'Back returns you to the tool', 'Only pages your stage has']),
      way('Guided routes', 'Proposed', 'Who and which page grows into a short route with the next two steps.', ['Who answers it and roughly when', 'Alternative contacts if closed', 'Works from any page']),
      way('One search for tools and pages', 'Proposed', 'Type a word and see tools, pages and your own records together.', ['Extends Record finder', 'Grouped by kind', 'Keyboard first, with Alt+T to open']),
    ]),
    theme('interaction', 'Play with it', 'Sliders, comparisons, chains and voice.', [
      way('Sliders and what-ifs', 'Proposed', 'Slide the split, the move-in pace or the spare time and watch the answer change.', ['Stay or go with options side by side', 'A small chart of the month-by-month budget', 'Reduced motion honoured']),
      way('Chain tools together', 'Proposed', 'Send a result into the next tool, such as What blocks ready into My week.', ['Keep a run and reopen it', 'See what changed since last time', 'Share the text only when you choose']),
      way('Voice and offline', 'Proposed', 'Ask aloud on move-in day and keep the last answers when signal drops.', ['Arrival sheet kept on your device', 'Clear label showing when it was worked out', 'Text always shown beside voice']),
      way('Reminders you control', 'Proposed', 'Turn a date from My key dates into a reminder.', ['You pick the timing', 'Quiet hours respected', 'Simulated sending in the demonstration']),
    ]),
  ] as ToolPlan['directions'],
  faq: [
    { q: 'How many tools are there?', a: `${ALL} different ones across Campus Living: ${residents} for residents, ${roommates} for roommates, ${team} for the community team and ${everyday} everyday ones. You see the ones for your account, so your own list is shorter.` },
    { q: 'Where do I find them?', a: 'The Tools button in the top bar, the tab on the right edge of the page, or Alt+T. Search, or look under On this page.' },
    { q: 'Can a tool change or send anything?', a: 'No. Tools only read what your account may see. Copy a result, or follow its button to the page where you do the thing yourself.' },
    { q: 'Will my roommates see what I look up?', a: 'No. Running a tool shares nothing. Drafts name no roommate and you choose whether to send them anywhere.' },
    { q: 'Why do some tools appear only on some pages?', a: 'List tools such as List summary need a list on screen, and a button to a page appears only when your stage has that page.' },
    { q: 'Is the Deposit at risk figure my final charge?', a: 'No. It shows what is held, on hold or still open on your own checklist.' },
    { q: 'Does it work on a phone?', a: 'Yes. On a phone the drawer opens as a dialog; on a wide screen it docks beside the page.' },
  ],
}
