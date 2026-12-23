import { TOOL_CATALOGUES } from './catalogue.gen'
import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'
import type { Way } from '../collaboration/types'

const visitor = TOOL_CATALOGUES.leasing[0]!.tools.length
const applying = TOOL_CATALOGUES.leasing[1]!.tools.length
const team = TOOL_CATALOGUES.leasing[2]!.tools.length
const everyday = TOOL_CATALOGUES.leasing[3]!.tools.length
const dir = (id: DirectionKey, title: string, lead: string, ways: readonly Way[]) => ({ ...theme(id, title, lead, ways), id })

export const LEASING_TOOLS: ToolPlan = {
  headline: `${TOOL_COUNTS.leasing} tools, from first look to signed lease and the team behind it`,
  lead: `Choosing a home is sums, dates and open questions. Running a leasing office is the same, at volume. Campus Leasing puts a drawer beside its pages with ${visitor} tools a visitor can use without signing in, ${applying} for applicants and their families, ${team} for the leasing team and ${everyday} everyday ones.`,
  why: [
    'A prospect comparing rents needs every mandatory fee counted, not just the headline figure.',
    'A visitor should be able to work out a budget, a roommate split and a tour time before giving anyone their name.',
    'An applicant wants to know the one next step and who is holding the others.',
    'A consultant with a queue of leads needs to see who has waited longest and what to know before calling.',
    'A manager needs the number of leads and tours behind a lease target without building a spreadsheet.',
    'A marketer needs pacing, cost per lead and listing problems on the same screen as the work.',
  ],
  principles: [
    card('Useful before you sign in', 'The visitor tools read only public figures and what you type. No account, no name, no pressure.'),
    card('Every price is dated', 'Prices come from the published rate card, and Figure dates shows when each was last checked.'),
    card('An unknown is never zero', 'Where a figure is missing the tool says so, not a tidy guess.'),
    card('Each role, its own kit', 'Consultant, tour coordinator, leasing manager and marketing manager each get the tools their permission covers, on their own properties.'),
    card('People decide', 'No tool sends, books, offers or approves. It works things out, drafts words and links to the page where a person acts.'),
    card('Never a score of a person', 'Response bands and quality measures describe what happened. They do not say why, and they rank nobody.'),
  ],
  moments: [
    { title: 'What will this really cost?', before: 'Headline rent on one tab, fees buried on another.', after: 'Total monthly cost and Lease cost estimate count the mandatory fees, with parking and a pet if you say so.' },
    { title: 'Three of us, one flat', before: 'A group chat full of arithmetic.', after: 'Roommate split gives each person’s rent and share of the bills you type.' },
    { title: 'When can I see it?', before: 'Page through the calendar looking for a free afternoon.', after: 'Tour slot finder lists open times that fit your day and time of day, then links to Book a tour.' },
    { title: 'What happens next with my application?', before: 'Ring the office and wait.', after: 'My next step names the one thing to do, and Waiting on whom shows what is held by others.' },
    { title: 'Who has been waiting longest?', before: 'Sort an inbox by hand and hope.', after: 'Response clock lists leads with no reply and the hours each has waited, linking to the follow-up queue.' },
    { title: 'Can we offer that?', before: 'Search for the policy, then ask a manager.', after: 'Offer guardrail check compares the offer you type against the approved policy.' },
  ],
  drawer: [
    card('There from the first page', 'The Tools button, the right-edge tab on wide screens and Alt+T open it, including on the Leasing landing and sign-in pages. It docks beside the page on wide screens and is a dialog on phones.'),
    card('This page first', 'On this page lists what suits where you are: cost tools by pricing, tour tools by tours, desk tools by leads, marketing tools by spend.'),
    card('Pinned and Recent', 'Pin your regulars; they are kept on your device as tool codes only. Recent brings back the last ones you opened.'),
    card('Search and filters', 'Find a tool by word, or narrow by kind: Calculate, Check, Draft or Dates.'),
    card('Works as it opens', 'Where a tool needs a property, plan, lead, day or campaign it offers a picker. Values you type are marked as yours, and one button returns to the page values.'),
    card('Keeps your place', 'The open tool and your entries stay as you move between pages, and are gone when you sign out.'),
    card('Everyday helpers alongside', 'The Calculator and the Term clock’s date arithmetic are on every page. The tools that summarise and sort a list join where a page hands its rows to the drawer, which the Leasing lists do not yet do.'),
    card('Copy, then go', 'Copy a result with how it was worked out, edit a draft before you copy it, or press Go to for the page where the next step happens.'),
  ],
  themes: [
    theme('search', 'Find a home, with no account', 'Open to anyone on the public pages.', [
      way('Know the true cost', 'Built', 'Rent and published fees together.', ['Total monthly cost counts every mandatory fee', 'Lease cost estimate covers one plan over its lease', 'Total cost of up to three plans sets them side by side over the same months']),
      way('Shortlist with your own rules', 'Built', 'Filter by what matters to you.', ['Plans within a budget lists published rents at or under your amount', 'Must-have matcher shows which properties list everything you need', 'Walk and transit ranking orders properties by published minutes to a kind of place']),
      way('Ask sharper questions', 'Built', 'Know what the listing leaves open.', ['Figure dates shows when each figure was last checked', 'Question sheet gathers what the listing does not settle', 'Both lead on to asking a person']),
      way('Book the visit', 'Built', 'Find a time that suits you.', ['Tour slot finder filters open times by day and morning or afternoon', 'Lease length compare shows what each offered length comes to', 'Roommate split helps the group agree first']),
    ]),
    theme('apply', 'Apply without losing the thread', 'For applicants, co-applicants, guarantors and supporters.', [
      way('The next thing, plainly', 'Built', 'No hunting through the application.', ['My next step gives the one thing to do now', 'Document gaps lists what to send or replace', 'Waiting on whom shows open steps by who holds them']),
      way('Money and terms', 'Built', 'Understand before you pay.', ['Move-in money timeline orders fees, deposit and first rent', 'Terms glossary explains a term or step in plain words', 'Status summary gives a text to share yourself']),
      way('Apply as a party', 'Built', 'Co-applicants and family in step.', ['Party progress and nudge shows where each invited person stands, with a note to send', 'What a supporter will see previews a new share before you make it', 'Tour day sheet holds your next tour with arrival and parking']),
      way('Families helping', 'Built', 'Budget and plan the visit together.', ['Family budget split shows what the family puts in and what is left to the student', 'Once-only against monthly separates one-off fees from recurring ones', 'Trip planner and Callback draft cover the visit and the follow-up']),
    ]),
    theme('desk', 'The desk and tour day', 'Speed and care for consultants and tour coordinators.', [
      way('Answer in order', 'Built', 'Nobody waits unnoticed.', ['Response clock shows hours waited', 'Next-step dates lists overdue and due, soonest first', 'My week shows what you saved and your quality measures']),
      way('Call prepared', 'Built', 'The context before the dial tone.', ['Lead call brief gathers what to know', 'Channel and consent check shows how the lead may be contacted', 'Price answer card dates every figure it quotes']),
      way('Keep leads clean and helpful', 'Built', 'Two small jobs that save awkward moments.', ['Open alternatives when full lists other published properties with open beds', 'Possible duplicates side by side shows pairs still to decide', 'A person decides; nothing is merged by the tool']),
      way('Run the tour day', 'Built', 'From roster to closeout.', ['Run sheet by host and Capacity and host load shape the day', 'Route timer and Talking points prepare the walk, with points to check live flagged', 'Closeout blockers, Credentials to check and No-show rebook list finish it']),
    ]),
    theme('grow', 'Targets and marketing', 'For leasing and marketing managers.', [
      way('Work back from the target', 'Built', 'What it would take, at the property’s own rates.', ['Funnel back-solver gives leads and applications for a lease target', 'Tour capacity needed compares tours required with places offered', 'Target gap shows the step needed each week']),
      way('Check before you commit', 'Built', 'Policy, plans and peers.', ['Offer guardrail check tests an offer against approved policy', 'Overdue milestones and checks lists late recovery work', 'Property against peers sets one property beside the middle of the others', 'Conversion by response time describes what happened, without saying why']),
      way('Spend with eyes open', 'Built', 'Money against plan and results.', ['Spend pacing compares each campaign to plan to date', 'Cost per lead, tour and application divides spend by what arrived with each code', 'Budget move what-if shows leads at today’s cost, as a hypothetical']),
      way('Get the message right', 'Built', 'Catch problems before they are public.', ['Listing fix list puts blocking problems first', 'Copy checker points out words to fix', 'Audience reach applies consent and limits; Calendar clashes, Experiment sample check and Tracking link round it out']),
    ]),
  ],
  walkthroughs: [
    walk('A visitor narrows it down', 'No sign-in anywhere.', [
      ['Set the budget', 'Plans within a budget lists published rents to shortlist.'],
      ['Compare honestly', 'Total cost of up to three plans counts fees over the same months.'],
      ['Split it', 'Roommate split works out each share.'],
      ['Note the gaps', 'Question sheet lists what to ask a person.'],
      ['Find a time', 'Tour slot finder, then Go to Book a tour.'],
    ]),
    walk('An applicant gets to done', 'One step at a time.', [
      ['Start', 'My next step says what to do now.'],
      ['Fill the gaps', 'Document gaps lists what is missing, then links to Documents.'],
      ['Chase the party', 'Party progress and nudge drafts a note you send yourself.'],
      ['Plan the money', 'Move-in money timeline shows the order of fees and first rent.'],
    ]),
    walk('A consultant’s first half hour', 'From a queue to calls made well.', [
      ['See the wait', 'Response clock puts unanswered leads in view.'],
      ['Prepare', 'Lead call brief and Channel and consent check for the next one.'],
      ['Quote carefully', 'Price answer card with the date each figure was checked.'],
      ['Offer another home', 'Open alternatives when full, if the property has no bed.'],
      ['Plan follow-ups', 'Next-step dates shows what is due.'],
    ]),
    walk('A manager tests the plan', 'Target to weekly steps.', [
      ['Work backwards', 'Funnel back-solver turns a lease target into leads and applications.'],
      ['Check capacity', 'Tour capacity needed against places offered.'],
      ['Measure the gap', 'Target gap gives the weekly step.'],
      ['Test an offer', 'Offer guardrail check against the approved policy.'],
    ]),
    walk('A marketer before publishing', 'Words, spend and audience.', [
      ['Fix the listing', 'Listing fix list puts blocking problems first.'],
      ['Check the words', 'Copy checker points out what to change.'],
      ['Check the calendar', 'Calendar clashes finds campaigns overlapping at one property.'],
      ['Check the reach', 'Audience reach applies consent and limits.'],
    ]),
  ],
  kits: [
    kit('Visitors', 'Compare, budget and book without an account.', ['Total monthly cost', 'Total cost of up to three plans', 'Plans within a budget', 'Must-have matcher', 'Walk and transit ranking', 'Roommate split', 'Question sheet', 'Tour slot finder']),
    kit('Applicants', 'Know the next step, the gaps and the money.', ['My next step', 'Document gaps', 'Waiting on whom', 'Move-in money timeline', 'Party progress and nudge', 'What a supporter will see', 'Status summary']),
    kit('Families and supporters', 'Help with budget, visit and follow-up.', ['Family budget split', 'Once-only against monthly', 'Trip planner', 'Callback draft']),
    kit('Consultants', 'A queue answered with context.', ['Response clock', 'Lead call brief', 'Channel and consent check', 'Price answer card', 'Open alternatives when full', 'Next-step dates', 'Possible duplicates side by side', 'My week']),
    kit('Tour coordinators', 'The day from roster to closeout.', ['Run sheet by host', 'Capacity and host load', 'Route timer', 'Talking points', 'Closeout blockers', 'Credentials to check', 'No-show rebook list']),
    kit('Leasing managers', 'Targets, capacity and guardrails.', ['Funnel back-solver', 'Conversion by response time', 'Tour capacity needed', 'Offer guardrail check', 'Target gap', 'Overdue milestones and checks', 'Property against peers']),
    kit('Marketing managers', 'Spend, listings, words and reach.', ['Spend pacing', 'Cost per lead, tour and application', 'Budget move what-if', 'Listing fix list', 'Copy checker', 'Audience reach', 'Calendar clashes', 'Tracking link']),
  ],
  safeguards: [
    'The visitor’s route holds only tools that read public data and typed values.',
    'Signed-in tools follow your relationship or role, and another’s tool is not found.',
    'Team tools read through the pages’ own services, limited to the properties that person covers.',
    'No tool writes. Nothing is booked, offered, merged, published or sent from the drawer.',
    'Words you type into a question or the copy checker are not saved or sent.',
    'Lists of leads are lists of people, so they are never handed to the list tools.',
    'What-if results are marked hypothetical, and describing a pattern is not claiming its cause.',
    'Applications, payments, messages and all data here are simulated or fictional.',
  ],
  next: next([
    ['List tools on tour and campaign lists', 'Proposed', 'Summaries and sorting over lists that hold no people. Leasing lists do not feed the row tools today.'],
    ['A shortlist that travels with you', 'Proposed', 'Carry plans from a comparison into the tour booking and application.'],
    ['Tour route on a phone', 'Proposed', 'Talking points and timer together, ticked off as you walk.'],
    ['Hudson in the drawer', 'Proposed', 'Describe what you want to work out and get the tool, filled in.'],
    ['Draft to record with a confirmation', 'Proposed', 'Turn a price answer or callback note into a logged contact after you check it.'],
    ['Results that open the page ready filled', 'Partly built', 'Go to links exist. Carrying the plan, property or lead across is not built.'],
  ]),
  directions: [
    dir('helper', 'Hudson as your leasing companion', 'Plain words in, the right tool out.', [
      way('Ask for a calculation', 'Proposed', 'No need to know tool names.', ['“Under nine hundred, near the library, two of us” fills budget and split', 'Offers only tools your sign-in has', 'Shows what it filled before running']),
      way('Explain the answer', 'Proposed', 'Why a total is what it is.', ['Lists each fee included', 'Says which figure is oldest', 'Never promises a price or a place']),
      way('A call coach for the desk', 'Proposed', 'Beside Lead call brief.', ['Suggests questions from what the lead asked', 'Draws only on approved answers', 'The consultant decides what to say']),
      way('Help choosing a next tool', 'Proposed', 'One suggestion after each result.', ['After a budget, compare the plans', 'After a comparison, find a tour slot', 'Easy to ignore']),
    ]),
    dir('mycroft', 'Mycroft watching the queue', 'Flags that point to a tool, never acting alone.', [
      way('Waiting too long', 'Proposed', 'The drawer lights Response clock.', ['A stated, adjustable threshold', 'Says how many and at which property', 'No ranking of consultants']),
      way('Target drifting', 'Proposed', 'A prompt to open Target gap.', ['Shows the measure and date', 'Does not guess a cause', 'The manager chooses what to do']),
      way('Listing and price changes', 'Proposed', 'A nudge when published words and figures differ.', ['Opens Listing fix list or Figure dates', 'Names the listing', 'Nothing is edited automatically']),
      way('For a prospect, saved plans that changed', 'Proposed', 'Only if you asked to be told.', ['Opt-in and easy to stop', 'Shows old and new figure with dates', 'No urgency language']),
    ]),
    dir('context', 'Tools that know what you are looking at', 'Less picking, more answering.', [
      way('Start from the plan on screen', 'Proposed', 'Open a tool from a floor plan already chosen.', ['Property and plan carried in', 'A For this row group for the selected item', 'Change it any time']),
      way('Lead in hand', 'Proposed', 'Desk tools follow the lead you opened.', ['Call brief, consent and price for one person', 'Only within your properties', 'Cleared when you leave']),
      way('The tour day as it stands', 'Proposed', 'Tour load beside walk-ins and late changes.', ['Capacity updates as bookings move', 'Run sheet shows what changed since morning', 'Says when it was last read']),
    ]),
    dir('action', 'From answer to action', 'Draft, check, confirm, on the usual page.', [
      way('Book from the slot finder', 'Proposed', 'Choose a time and confirm.', ['Shows the booking before it is made', 'Same rules as the tour page', 'You receive the same reference']),
      way('Log a contact from the response clock', 'Proposed', 'Call, then record in one move.', ['A short pre-filled note', 'Saved only on confirm', 'Respects channel consent']),
      way('Send a draft after review', 'Partly built', 'Editable drafts exist; sending does not.', ['Callback draft and the nudge note can be copied now', 'Next, place them on the right thread', 'Sending stays simulated and needs a person']),
      way('Raise a plan from a gap', 'Proposed', 'Target gap opens a recovery plan form, filled.', ['Measure, target and weeks carried across', 'The manager edits and saves', 'Approval rules unchanged']),
    ]),
    dir('navigation', 'The shortest route to the work', 'Results that land you in the right place.', [
      way('Arrive filtered', 'Partly built', 'Go to links exist today.', ['Next, open the queue at those leads', 'Open the roster at that day', 'Back returns to the tool']),
      way('Open the record', 'Proposed', 'One tap from a line in a result.', ['A lead from Next-step dates', 'A campaign from Spend pacing', 'A tour from No-show rebook list']),
      way('Journey guide for applicants', 'Proposed', 'Where you are from first look to move-in.', ['Tools and pages in order', 'Carries on into Campus Living after a reported lease', 'Never shows another person’s part']),
    ]),
    dir('interaction', 'Play with the numbers, keep what matters', 'Make comparing feel easy.', [
      way('Sliders and live totals', 'Proposed', 'Move budget, months or bill estimates.', ['Updates as you go', 'Keyboard friendly', 'Hypothetical results marked']),
      way('Charts in results', 'Proposed', 'See plans and campaigns side by side.', ['Cost over the lease as bars', 'Pacing against plan as a line', 'A table version always there']),
      way('Saved comparisons', 'Proposed', 'Come back tomorrow.', ['Saved only when you ask', 'Shows dates of the figures', 'Shareable as text you copy']),
      way('Voice and offline on tour day', 'Proposed', 'Hands free on the walk.', ['Next talking point by voice', 'Route held on the phone', 'Points to check live still flagged']),
    ]),
  ],
  faq: [
    { q: 'Do I need an account to use the tools?', a: 'No. A visitor gets the search, plan and tour tools and the monthly cost calculator, using public figures and what you type.' },
    { q: 'Will I see all of them?', a: `No. The ${TOOL_COUNTS.leasing} cover visitors, applicants, families and four team roles. You see those for your sign-in or role.` },
    { q: 'Are the prices a quote?', a: 'No. They are published figures with the date they were checked. Ask a person for anything the listing does not settle.' },
    { q: 'Can a tool send or book something?', a: 'No. It works things out and drafts text, and you act on the page it links to.' },
    { q: 'Is what I type kept?', a: 'Entries are held only while you are using the app and are gone at sign-out. Questions and pasted words are not saved or sent.' },
    { q: 'Why can I not sum a list of leads?', a: 'Lead lists are lists of people, so they are not handed to the list tools. The desk tools answer the questions about them instead.' },
  ],
}
