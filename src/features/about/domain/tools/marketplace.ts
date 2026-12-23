import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'

const direction = (id: DirectionKey, ...rest: [title: string, lead: string, ways: Parameters<typeof theme>[3]]) => ({ ...theme(id, ...rest), id })

/**
 * Campus Marketplace is a preview with words only: the everyday browser tools are built into its drawer, and nothing made for orders or providers is. Every way and next item is Proposed.
 */
export const MARKETPLACE_TOOLS: ToolPlan = {
  headline: 'A tool drawer for every order, offer and problem',
  lead: `Campus Marketplace already carries a drawer beside every page, with ${TOOL_COUNTS.marketplace} everyday tools on today’s preview pages: the calculator, the term clock and the meeting one-pager. Tools that work on a list are ready to appear once a page shows one. Tools made for quotes, orders, refunds and settlement are proposed, not built.`,
  why: [
    'Buying a service is full of small sums: a price, a fee, a split between roommates, a share of a refund.',
    'Dates decide money. A cancellation window, a delivery day and a move-in date are easy to miscount in your head.',
    'A provider, a support specialist and a finance analyst work from long lists and need the same list turned into something they can send.',
    'A tool beside the page means no second app, no spreadsheet and no retyping what you are already looking at.',
    'The drawer keeps what you typed while you move between pages, so a half-worked comparison is still there when you come back.',
  ],
  principles: [
    card('Beside the page, not instead of it', 'On a wide screen the drawer docks next to the page. On a phone it opens as a dialog and closes back to where you were.'),
    card('You copy, you send', 'Tools make text and figures. Nothing is ordered, cancelled, paid or sent for you.'),
    card('Only what you may see', 'A tool reads what the page has already drawn for your role. A worker’s tools would see fulfilment and nothing more.'),
    card('Optional stays optional', 'No tool nudges a purchase or ties an offer to a lease.'),
    card('Honest about what is not there', 'When a page has no list, the list tools are not offered. Nothing is made up to fill them.'),
  ],
  moments: [
    { title: 'Splitting a cleaning booking', before: 'Open a phone calculator, work out thirds, round wrongly, explain it in chat.', after: 'Today: press Alt+T, work the sum in the calculator and keep it on the tape. Proposed: a split with roommates that shows each share.' },
    { title: 'Is it too late to cancel?', before: 'Find the policy, count days on a calendar, hope.', after: 'Today: the term clock counts the days from the date you type. Proposed: a cancellation deadline read from the terms on the order.' },
    { title: 'A provider’s morning', before: 'Scroll the orders and write the day out by hand.', after: 'Once fulfilment shows a real list, Sort my day would turn it into a checklist by due date and priority, ready to copy.' },
    { title: 'Month-end settlement', before: 'Export, filter and total in a spreadsheet to find what is unmatched.', after: 'Once settlement shows a real list, List summary would give the count, totals, oldest and largest, and Ticked rows would total a selection.' },
    { title: 'Telling someone a delivery is late', before: 'Write the message from nothing, forget the reference.', after: 'Once orders are listed, Draft a message would give fixed sentences about one row to edit and copy.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the pull tab on the right edge from wide screens, or Alt+T.'),
    card('Find a tool', 'Type any word and every group opens to show the matches. Groups can be folded, and the fold is remembered.'),
    card('What is listed first', 'For this row when a row is selected, then On this page, Pinned, Recent and Everyday.'),
    card('Pins and recents', 'Pin the tools you reach for. Pins are kept on this device, and your last few tools are listed again.'),
    card('Follows the list', 'Row and list tools appear only where the page reports a list or a row. The preview pages report none yet.'),
    card('Copy and go', 'Results are text and figures you can copy into an order note, a message or an agenda.'),
  ],
  themes: [
    theme('shop', 'For residents and supporters', 'Know the price and the date before you agree.', [
      way('Quote compare', 'Proposed', 'Two or three quotes typed side by side, with fees and terms in the same rows.', ['Would work on typed figures until orders exist', 'The Calculator already does percent of and percent change today', 'No winner is picked for you']),
      way('Split with roommates', 'Proposed', 'Shares of one booking, by head or by the weights you choose.', ['Rounding shown, so the shares add up', 'Copy as a message with Draft builder', 'Nobody is charged by the tool']),
      way('Cancellation deadline', 'Proposed', 'The last day to cancel, from the policy and the service date.', ['Term clock date arithmetic is the base and works today', 'Business days shown apart from calendar days', 'The order’s own terms stay the authority']),
      way('Box and storage estimate', 'Proposed', 'A rough count of boxes and storage size from what you list.', ['Labelled as an untuned estimate', 'Your list is kept nowhere', 'Meant for planning a move, not quoting a price']),
    ]),
    theme('provider', 'For providers and fulfilment workers', 'Turn the order list into the day.', [
      way('Run the day', 'Proposed', 'Orders ordered by due date for one worker.', ['Sort my day is in the drawer and needs a fulfilment list to work on', 'Chase list would group overdue orders by property', 'Changed since I last looked would show new and changed orders this session']),
      way('Delay and completion drafters', 'Proposed', 'Plain wording for a late order or a finished one.', ['A reason and a new time asked for', 'Draft a message is the general form already in the drawer', 'You send it yourself']),
      way('Credential expiry radar', 'Proposed', 'Insurance and licence dates typed or read from onboarding.', ['Days left worked from today', 'Soonest first', 'No provider is suspended by a tool']),
    ]),
    theme('team', 'For the Marketplace team', 'Support, quality and money with the sums shown.', [
      way('Refund estimate', 'Proposed', 'What the policy would return for a cancellation on a given date.', ['Shows the rule it applied', 'An estimate, never the refund itself', 'Authority limits shown beside it']),
      way('Rates and settlement check', 'Proposed', 'Commission and payout worked from versioned terms and typed amounts.', ['Difference from the provider’s figure shown', 'Ticked rows totals a selection once a list exists', 'No card or bank details anywhere']),
      way('Listing disclosure check and preview', 'Proposed', 'Whether price, fees, cancellation terms and sponsorship are all stated.', ['Each missing item named', 'Preview of how the listing would read', 'A second person still approves it']),
      way('Question for the provider', 'Proposed', 'A reference, one figure, the date and your question in one message.', ['Question for the owner is the built form, waiting on a list', 'Figure chosen from the row', 'Copied, not sent']),
    ]),
  ],
  walkthroughs: [
    walk('Weighing a move-in booking', 'Uses tools that open today, on figures you type.', [
      ['Open the drawer', 'Press Alt+T on Services and choose Calculator.'],
      ['Work each quote', 'Add fees to price; each sum stays on the tape.'],
      ['Compare them', 'Use Change between two figures to see the difference as an amount and a percentage.'],
      ['Count the days', 'Open Term clock and count from today to your move-in date.'],
      ['Decide', 'Book, or not, on the page. The tools have ordered nothing.'],
    ]),
    walk('A provider’s morning', 'Illustrative: needs a fulfilment list, which the preview does not have yet.', [
      ['Open Fulfilment', 'The drawer would list the row tools under On this page.'],
      ['Sort my day', 'A checklist by due date, then priority.'],
      ['Chase list', 'Overdue orders grouped by property as message text.'],
      ['Draft a message', 'One late order, edited and copied.'],
      ['Changed since I last looked', 'At midday, see what is new or gone.'],
    ]),
    walk('Preparing a quality review', 'Illustrative: the collecting works today once pages show figures or lists.', [
      ['Summarise the cases', 'List summary on Support cases gives count, oldest and largest.'],
      ['Tick the repeats', 'Ticked rows totals just the ones you mean.'],
      ['Collect pages', 'Meeting one-pager takes Add this page from each screen.'],
      ['Copy it', 'One text for the partner meeting, with the lists as you saw them.'],
    ]),
  ],
  kits: [
    kit('Resident shopper or supporter', 'Prices, shares and days until it matters.', ['Calculator', 'Term clock', 'Row brief', 'Draft a message']),
    kit('Provider owner or fulfilment worker', 'The day in order, and messages ready.', ['Sort my day', 'Chase list', 'Draft a message', 'Changed since I last looked']),
    kit('Operations and support specialist', 'Oldest first, with the question ready to ask.', ['List summary', 'Chase list', 'Row brief', 'Question for the owner']),
    kit('Partner manager and finance analyst', 'Totals, selections and a page for the meeting.', ['Calculator', 'Ticked rows', 'List summary', 'Meeting one-pager']),
    kit('University or community partner', 'Dates of an offer and a note to send with it.', ['Term clock', 'Row brief', 'Meeting one-pager']),
  ],
  safeguards: [
    'Tools read only what the account may see and write nothing.',
    'Nothing is ordered, cancelled, refunded, paid or sent by a tool.',
    'No card or bank details are asked for.',
    'Figures you type stay in the drawer’s memory and are cleared at sign-out or when you change persona.',
    'Pinned tools are stored as codes on your device and nothing else.',
    'No tool scores a resident or a worker, or uses purchases to judge anyone.',
    'Estimates say they are estimates; the provider’s terms and the order remain the record.',
  ],
  next: next([
    ['Real order and fulfilment lists', 'Proposed', 'Once pages report rows, the list and row tools already in the drawer would appear with no new tool to learn.'],
    ['Server, accounts and provider audience', 'Proposed', 'Needed before any tool can read an order.'],
    ['Typed-figure calculators', 'Proposed', 'Quote compare, split with roommates, cancellation deadline and refund estimate.'],
    ['Shared due-date and expiry tools', 'Proposed', 'Business days, expiry radar and a checklist runner built from a page’s own list.'],
    ['Team checks', 'Proposed', 'Listing disclosure check and settlement check with the terms version shown.'],
    ['Hand-offs to pages', 'Proposed', 'A result that opens the order, case or listing it is about.'],
  ]),
  directions: [
    direction('helper', 'Hudson in the drawer', 'Say what you are trying to do and Hudson would fetch the tool.', [
      way('Suggest the tool', 'Proposed', 'Type “can I still cancel” and Hudson would open the deadline tool.', ['Offers, never opens on its own', 'Says why that tool', 'Only tools your role has']),
      way('Fill the inputs from plain words', 'Proposed', 'Describe the booking and the fields would be filled for you to check.', ['Every filled field marked', 'Editable before the result', 'Missing values asked for, not guessed']),
      way('Explain a result', 'Proposed', 'Hudson would walk through a refund or a split line by line.', ['The rule quoted', 'No promise of an outcome', 'Point to a support case for disputes']),
    ]),
    direction('mycroft', 'Mycroft watching the orders', 'Point to the tool when something needs it.', [
      way('Window closing', 'Proposed', 'Mycroft would flag a cancellation window about to end and offer the deadline tool.', ['Your own orders only', 'Dismiss or snooze', 'Nothing cancelled for you']),
      way('Late against move-in', 'Proposed', 'A delivery that may affect a move-in date would be flagged to the desk.', ['Worded as may affect', 'Opens the draft delay message', 'A person decides']),
      way('Settlement oddities', 'Proposed', 'Unmatched items would be marked for the finance analyst with the check tool ready.', ['Reasons listed', 'No accusation of anyone', 'Review before payout']),
    ]),
    direction('context', 'Prefilled from where you are', 'Less typing, fewer copying slips.', [
      way('Use this order', 'Proposed', 'A selected order would fill price, dates, provider and terms.', ['The row is named in the tool', 'Change any value', 'Fields your role cannot see are never filled']),
      way('Move-in and term dates', 'Proposed', 'Term clock would know your move-in date and count to it.', ['Your own dates only', 'Source of each date shown', 'Typed dates still allowed']),
      way('Versioned terms', 'Proposed', 'Refund and commission tools would use the terms in force on the order date.', ['Version named in the result', 'Old orders keep old terms', 'No silent change']),
    ]),
    direction('action', 'Act from the result', 'Draft, review, then confirm.', [
      way('Open a support case from a result', 'Proposed', 'The refund estimate would start a case with the order attached.', ['You read the draft first', 'Confirm before it is filed', 'Only the context support needs']),
      way('Ask to reschedule', 'Proposed', 'A new date from the term clock would become a request to the provider.', ['Policy shown beside it', 'Confirm step', 'Provider still has to accept']),
      way('Send a listing for review', 'Proposed', 'A passed disclosure check would submit the draft listing.', ['Second person approves', 'Effective dates required', 'Withdrawal logged']),
    ]),
    direction('navigation', 'Jump to the right place', 'A result should lead somewhere.', [
      way('Open the order or case', 'Proposed', 'Each line of a result would link to its record.', ['Permission checked again on arrival', 'Back returns you to the drawer’s tool', 'No internal numbers in the address']),
      way('Filtered lists', 'Proposed', 'A chase list group would open Fulfilment filtered to that property.', ['Filters visible and removable', 'Same rows as counted', 'Works from a phone']),
      way('Related services', 'Proposed', 'A storage estimate would offer the storage listings for your property.', ['Eligible offers only', 'Sponsorship labelled', 'Easy to ignore']),
    ]),
    direction('interaction', 'Play with it', 'Try a change before you commit to it.', [
      way('Sliders and side by side', 'Proposed', 'Move roommates, weeks of storage or share weights and watch the price.', ['Keyboard operable', 'Values also typeable', 'Reduced motion respected']),
      way('Chained tools', 'Proposed', 'Estimate, then compare quotes, then split, with each result passed on.', ['Each step editable', 'Chain shown at the top', 'Stop anywhere']),
      way('Saved comparisons, charts and voice', 'Proposed', 'Keep a comparison, see costs as bars, or speak a figure.', ['Saved only when you ask', 'A table beside each chart', 'Offline sums on a phone']),
    ]),
  ],
  faq: [
    { q: 'How many tools does Campus Marketplace have?', a: `${TOOL_COUNTS.marketplace} on today’s preview pages. More everyday tools are built into the drawer, but they work on a list or a row and these pages show none.` },
    { q: 'Are there quote or refund tools?', a: 'Not yet. Tools made for Marketplace are proposed, and this page says so wherever it describes them.' },
    { q: 'Can a tool place or cancel an order?', a: 'No. Tools never write anything. A proposed action would always show a draft and ask you to confirm.' },
    { q: 'Will a provider see what I worked out?', a: 'No. What you type stays in your drawer unless you copy it and send it yourself.' },
    { q: 'Can I use it on my phone?', a: 'Yes. The drawer opens as a dialog on a phone and docks beside the page on a wide screen.' },
    { q: 'Is my typing kept?', a: 'While you move between pages, yes. It is held in memory only and cleared at sign-out or when you change persona.' },
  ],
}
