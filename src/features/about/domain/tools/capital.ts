import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type ToolPlan } from './types'

/** Proposed app: there are no accounts, records or endpoints. The everyday browser tools open in the preview; everything said about app-specific tools is a proposal. */
export const CAPITAL_TOOLS: ToolPlan = {
  headline: 'Partner questions, dates and figures, with the right tool at your elbow',
  lead: `Campus Capital is proposed, and its drawer is already there to open in the preview: ${TOOL_COUNTS.capital} everyday tools today, one key away on any page. Work a sum, count the days and collect a one-page note now; eight more that follow lists are ready for the day Capital pages show them. The tools made for partners, packs and covenants are proposed, and described here so you can judge them.`,
  why: [
    'Capital work is full of small sums and dates: a share of a distribution, the days to a notice date, the change between two quarters.',
    'An answer to a partner is only as good as the date, source and standing that travel with it.',
    'Switching to a spreadsheet or a phone calculator breaks the thread of the page you were reading.',
    'What one partner may see is narrow, so a tool that reads only what your account may see matters more here than almost anywhere.',
    'Nothing in the drawer moves money, approves a pack or sends a notice. It helps you prepare, and a person decides.',
  ],
  principles: [
    card('Beside the page, not instead of it', 'On a wide screen the drawer docks beside what you are reading; on a phone it opens as a dialog you can close with Escape.'),
    card('Your access, never more', 'A tool reads only what your account may see. It never widens what an investor or lender can reach.'),
    card('Nothing is written', 'No tool changes a record, books a figure or acknowledges a notice.'),
    card('Nothing is sent for you', 'Text is yours to copy, edit and send, or not.'),
    card('Say what is proposed', 'This app is a preview with no accounts or records, and the pages say so.'),
  ],
  moments: [
    { title: 'A partner asks for their share', before: 'Open a spreadsheet, find the percentage, type it again, lose your place.', after: 'Open Calculator beside the page, type the percent of the amount, and keep the line on the tape.' },
    { title: 'How long until the notice date', before: 'Count squares on a calendar.', after: 'Term clock gives the days and weeks between two dates, or the date a number of days ahead.' },
    { title: 'Quarter on quarter', before: 'Work out the change and then argue whether it is percent or points.', after: 'Calculator shows the change between two figures, and treats percentages as points when you say so.' },
    { title: 'A meeting in ten minutes', before: 'Copy from several screens into a note.', after: 'With lists on the pages, Meeting one-pager would collect them into one editable text.' },
    { title: 'Following up a reply', before: 'Rewrite the same chaser from memory.', after: 'With inquiry lists, Draft a message and Chase list would prepare the wording for you to send.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the tab on the right edge, or Alt+T.'),
    card('What opens today', 'Calculator, Term clock and Meeting one-pager. The preview pages show plans rather than records, so the one-pager has nothing to collect yet and the term clock does date arithmetic without term dates.'),
    card('What follows lists', 'Row brief, List summary, Ticked rows, Chase list, Sort my day, Draft a message, Changed since I last looked and Question for the owner appear where a page shows rows. No Capital page does yet.'),
    card('Find and keep', 'Type in Find a tool to search by words. Pin a tool to keep it near the top; recent ones are listed too. Pins are kept on your device.'),
    card('Where a result goes', 'Onto your clipboard, edited as you like. There is no role list, no Show the working and no Can I quote this here yet.'),
  ],
  themes: [
    theme('figures', 'Figures and dates', 'The arithmetic around a capital conversation.', [
      way('Shares, changes and points', 'Proposed', 'Calculator would sit beside performance measures and capital activity.', ['Percent of an amount for a partner share', 'Change between two periods, with points kept apart from percent', 'A tape and memory so a chain of sums can be checked']),
      way('Notice and reporting dates', 'Proposed', 'Term clock would count to the dates a notice or pack carries.', ['Days and weeks between two dates', 'Add or count back days', 'Business days and due date is a proposed addition']),
      way('Commitment position', 'Proposed', 'A new tool would set committed, called, distributed and unfunded side by side from typed values.', ['Calculator does the pieces by hand today', 'Missing inputs shown as missing, never as zero', 'Labelled as a view and not the ledger']),
    ]),
    theme('lists', 'Lists of questions and notices', 'When inquiries and notices appear as rows.', [
      way('Inquiry chasing', 'Proposed', 'Chase list would group overdue inquiries by owner.', ['Chase list writes the message text', 'Sort my day orders them by due date then priority', 'Question for the owner adds the reference, one figure and the date']),
      way('Acknowledgement follow-up', 'Proposed', 'Ticked rows and Row brief would summarise notices still waiting.', ['List summary counts and totals what is shown', 'Ticked rows totals before any bulk step', 'Row brief copies one notice with its link']),
      way('What moved since you looked', 'Proposed', 'Changed since I last looked would flag new, changed and gone items.', ['Kept for the session only', 'Start again from now when you have read it', 'Useful for a queue that several people work']),
    ]),
    theme('packs', 'Packs and covenants', 'Tools designed for the reporting cycle.', [
      way('Pack readiness', 'Proposed', 'A check of what a pack still lacks before it goes to approval.', ['Commentary locked or not', 'Figures changed after review flagged', 'Second-person approval stays outside the tool']),
      way('Covenant distance', 'Proposed', 'How far a measure sits from its threshold, from typed or approved values.', ['A confirmed breach told apart from an approaching threshold', 'An incomplete feed never called a breach', 'Source and as-of time beside the answer']),
      way('Actual, forecast or scenario check', 'Proposed', 'A guard against quoting a hypothetical as a result.', ['Labels each figure by its basis', 'Warns before mixed bases are copied', 'Keeps scenarios marked hypothetical']),
    ]),
    theme('meet', 'Preparing to meet', 'One text from many pages.', [
      way('Partner meeting one-pager', 'Proposed', 'Meeting one-pager would gather the lists you open for one entity.', ['Add this page, move on, add the next', 'Remove a section, edit the words, then copy', 'Only what your access shows']),
      way('Reporting calendar', 'Proposed', 'A dated view of what is due for one facility or venture.', ['Term clock arithmetic underneath', 'Copy the calendar as text', 'No invitations sent for you']),
    ]),
  ],
  walkthroughs: [
    walk('Check a distribution share', 'Works today with numbers you type. Illustrative.', [
      ['Open the drawer', 'Press Alt+T and choose Calculator.'],
      ['Work the share', 'Type a percentage of the total, such as 12.5% of an amount, and press Enter.'],
      ['Compare with last time', 'Put both amounts into Change between two figures.'],
      ['Keep the trail', 'Use the tape to check each line before you write to anyone.'],
    ]),
    walk('Count to a notice date', 'Works today with dates you type. Illustrative.', [
      ['Open Term clock', 'It is under Everyday.'],
      ['Set the start', 'Today is filled in; change it if the notice runs from another day.'],
      ['Set the end', 'Read the days and weeks between.'],
      ['Or count forward', 'Add a number of days to see the date a response would fall on.'],
    ]),
    walk('Clear the inquiry queue', 'How it would run once inquiries appear as a list. Illustrative.', [
      ['Open Inquiries', 'The list tools would appear in the drawer.'],
      ['See the shape', 'List summary gives the count and the oldest.'],
      ['Order the day', 'Sort my day makes a checklist by due date then priority.'],
      ['Prepare the chaser', 'Chase list groups the overdue ones by owner; you copy and send it yourself.'],
    ]),
    walk('Ready for a partner call', 'A proposed flow. Illustrative.', [
      ['Collect', 'Meeting one-pager adds the pages you choose.'],
      ['Check the dates', 'Term clock shows how old each as-of date is.'],
      ['Ask inside first', 'Question for the owner drafts what you need from the asset team.'],
      ['Copy and edit', 'You decide what reaches the partner.'],
    ]),
  ],
  kits: [
    kit('Investor or limited partner', 'Quick sums and dates on what has been published to you; row tools once your notices are listed.', ['Calculator', 'Term clock', 'Row brief', 'Changed since I last looked']),
    kit('Lender', 'Count to reporting dates and see changes between periods.', ['Term clock', 'Calculator', 'Sort my day', 'Question for the owner']),
    kit('Capital relations manager', 'Keep the queue moving and prepare for calls.', ['Chase list', 'Sort my day', 'Draft a message', 'Meeting one-pager', 'List summary']),
    kit('Capital accounting analyst', 'Check inputs before they go into a pack.', ['Calculator', 'Ticked rows', 'List summary', 'Question for the owner']),
    kit('Investment committee member', 'Read a brief with the arithmetic beside it.', ['Calculator', 'Term clock', 'Meeting one-pager']),
  ],
  safeguards: [
    'This app has no accounts or records; the tools that open work only on what you type.',
    'When built, access is by entity and enforced by the server, and a tool reads nothing beyond it.',
    'No tool moves money, records an acknowledgement, approves a pack or takes a decision.',
    'Nothing is sent. A copied text goes only where you paste it.',
    'A missing value stays missing; it is never shown as zero or called a breach.',
    'What you type into a tool is held in memory only, not saved to a server.',
  ],
  next: next([
    ['Business days and due date', 'Proposed', 'The term clock’s arithmetic applied to response and notice terms.'],
    ['Reporting calendar and Pack readiness', 'Proposed', 'What is due, what is missing and who holds it.'],
    ['Commitment position and Covenant distance', 'Proposed', 'Position and headroom with source and as-of time beside each.'],
    ['Rate and cap-rate sensitivity', 'Proposed', 'One assumption changed at a time, always labelled hypothetical.'],
    ['Status sorter and Grant expiry planner', 'Proposed', 'Sort items by state and see whose access is about to lapse.'],
    ['Checklist runner, Draft builder, Expiry radar and Weighted options', 'Proposed', 'Shared tools planned for all five proposed apps, with What my role can open and Who handles this.'],
    ['List pages that feed the drawer', 'Proposed', 'Inquiries, notices and obligations as rows would bring the eight list tools to life.'],
  ]),
  directions: [
    theme('helper', 'Hudson in the drawer', 'A friendly guide to the right tool.', [
      way('Suggests the tool', 'Proposed', 'Hudson would read the page and offer the one or two tools that fit.', ['On Covenants, offers Covenant distance', 'On Inquiries, offers Chase list', 'Says why it suggested each']),
      way('Explains a result', 'Proposed', 'Plain words under an answer.', ['What went in and from where', 'Percent against points', 'What the result does not tell you']),
      way('Fills inputs from plain words', 'Proposed', 'Type “45 days after 3 March” and the term clock is filled.', ['Shows the fields before running', 'You correct anything it misread', 'Never guesses a missing figure']),
    ]),
    theme('mycroft', 'Mycroft flags what to open', 'Watching published data so you need not.', [
      way('Date warnings with a tool', 'Proposed', 'A reporting date approaching would open Pack readiness.', ['Flag names the obligation and owner', 'Worded as may need attention', 'Dismiss or snooze it']),
      way('Changed inputs', 'Proposed', 'A figure that moved after review would be flagged.', ['Opens the actual, forecast or scenario check', 'Shows old and new with dates', 'No automatic correction']),
      way('Quiet queues', 'Proposed', 'An inquiry with no movement would be surfaced.', ['Opens Question for the owner', 'Only to people who may see it', 'No claim about why it stalled']),
    ]),
    theme('context', 'Prefilled with context', 'Less typing, fewer slips.', [
      way('Use this row', 'Proposed', 'Start any tool from a selected notice, inquiry or covenant.', ['Entity and dates carried in', 'Source shown', 'Edit before use']),
      way('Figures from the page', 'Proposed', 'Calculator would offer the published measures in view.', ['As Insights does with its figures', 'Definition and period carried along', 'Only approved snapshots']),
      way('My role’s dates', 'Proposed', 'Term clock would list the entity’s reporting and notice dates.', ['Days to each', 'Filtered by access', 'Updated when a date changes']),
    ]),
    theme('action', 'Act from a result', 'Draft, check, then confirm.', [
      way('Draft a reply', 'Proposed', 'A result would seed an inquiry reply.', ['You edit the draft', 'A second person approves', 'Nothing publishes without both']),
      way('Ask for a decision', 'Proposed', 'Weighted options would become a decision request.', ['Options and a needed-by date', 'Confirm screen before it is created', 'The decider still decides']),
      way('Set a reminder', 'Proposed', 'A counted date would become a task.', ['Owner named', 'Shown before saving', 'Removable at any time']),
    ]),
    theme('navigation', 'Jump to the right place', 'From answer to page.', [
      way('Open the record', 'Proposed', 'A result line would link to its notice or covenant.', ['Same access rules apply', 'Back returns to where you were', 'The drawer stays open on wide screens']),
      way('Filtered lists', 'Proposed', 'Open Inquiries already narrowed to overdue and yours.', ['Filters visible and removable', 'Entity carried across', 'No hidden filters']),
      way('Across apps', 'Proposed', 'Where an agreement allows, link to the Campus Projects milestone behind a note.', ['Approved summaries only', 'Refused plainly without access', 'No copy of the other record']),
    ]),
    theme('interaction', 'More to play with', 'Sliders, comparisons and chains.', [
      way('Sensitivity sliders', 'Proposed', 'Drag rate or cap rate and watch the hypothetical move.', ['Keyboard operable', 'Chart with a table beside it', 'Always labelled hypothetical']),
      way('Chain and save', 'Proposed', 'Feed Calculator into Commitment position into the one-pager.', ['Saved runs with their inputs', 'Compare two runs', 'Delete at will']),
      way('Voice and offline', 'Proposed', 'Speak a date sum; keep the browser tools working without a signal.', ['Spoken text shown to confirm', 'No server needed for the sums', 'No partner data stored offline']),
    ]),
  ] as ToolPlan['directions'],
  faq: [
    { q: 'What can I use today?', a: 'Calculator and Term clock work on what you type. Meeting one-pager opens but the preview pages have no lists or figures for it to collect yet.' },
    { q: `Why does it say ${TOOL_COUNTS.capital} tools?`, a: 'Those are the ones a Capital page can offer today. Eight more follow lists and appear once a page shows rows.' },
    { q: 'Are the capital tools built?', a: 'No. Pack readiness, Covenant distance and the rest are proposals.' },
    { q: 'Can a tool send a notice or move money?', a: 'No. Tools never write and nothing is sent for you.' },
    { q: 'Could one partner see another’s figures through a tool?', a: 'No. A tool reads only what the account may see, and the built app would enforce that on the server.' },
    { q: 'How do I open it?', a: 'The Tools button, the tab on the right edge, or Alt+T.' },
  ],
}
