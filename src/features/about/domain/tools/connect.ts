import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type DirectionKey, type ToolPlan } from './types'

const N = TOOL_COUNTS.connect
const direction = (id: DirectionKey, title: string, lead: string, ways: Parameters<typeof theme>[3]) => ({ ...theme(id, title, lead, ways), id })

export const CONNECT_TOOLS: ToolPlan = {
  headline: 'Partnership paperwork, with a toolbox at its side',
  lead: N + ' tools sit beside Campus Connect. Count what is due, chase what is late, draft a careful note and gather a one-page briefing for your committee, all from what your agreement already lets you see.',
  why: [
    'Partnership work is dates and follow-ups. The drawer turns the obligation register into a checklist and a chase note.',
    'A governance meeting needs one page, not five tabs. The one-pager collects it as you browse.',
    'Figures quoted across two organizations should be quoted exactly, with a date. Tools lift them from the page.',
    'Trust depends on limits: tools see only your agreement’s view, so they cannot widen it.',
  ],
  principles: [
    card('The agreement is the boundary', 'A tool works on what is already on your screen: your agreements, at the level they allow, with small groups hidden.'),
    card('Exact and dated', 'Briefs and questions carry the row’s own words and the date you set.'),
    card('Nothing crosses by accident', 'Results are text you copy. No tool publishes, submits, comments or sends.'),
    card('Beside the page', 'Docked on a wide screen, a dialog on a phone, so the register stays in view.'),
  ],
  moments: [
    { title: 'Before the quarterly meeting', before: 'Copy lines from several screens into a document and lose the dates.', after: 'Meeting one-pager gathers the sections you add into one text.' },
    { title: 'What is late?', before: 'Read the register line by line.', after: 'Chase list groups the overdue obligations as a note to edit.' },
    { title: 'What moved since this morning?', before: 'Compare from memory.', after: 'Changed since I last looked names new and changed rows.' },
    { title: 'A query on one commitment', before: 'An email that paraphrases it loosely.', after: 'Question for the owner quotes the obligation detail, the date and your question.' },
    { title: 'Counting back from a deadline', before: 'A wall calendar and fingers.', after: 'Term clock gives the days left, or the date so many days before.' },
  ],
  drawer: [
    card('Three ways in', 'The Tools button in the top bar, the tab on the right edge, or Alt+T.'),
    card('More on the register', 'Calculator, Term clock and Meeting one-pager are on every page. The obligation register brings the list tools under On this page.'),
    card('Find it fast', 'Search by name or purpose, or narrow with the kind chips when the list is long.'),
    card('Keep your favourites', 'Pin tools on this device; recent ones are listed too.'),
    card('Copy with care', 'Each result is plain text, many editable, for your own email or paper.'),
  ],
  themes: [
    theme('dates', 'Keep commitments on time', 'Obligations and deadlines.', [
      way('A deadline checklist', 'Built', 'Sort my day orders obligations by due date.', ['Overdue ones say so', 'Finished ones left out', 'Edit before copying']),
      way('A chase note', 'Built', 'Chase list gathers what is past due.', ['You choose the as-of date', 'Editable message text', 'Says plainly when nothing is overdue']),
      way('Count the days', 'Built', 'Term clock does date arithmetic for submissions and reviews.', ['Days until a date', 'Add or count back days', 'Works on any page']),
      way('See what changed', 'Built', 'Changed since I last looked compares the register with your first look this session.', ['New and removed rows', 'Changed states shown from and to', 'Restart when caught up']),
    ]),
    theme('words', 'Write to the other side', 'Careful wording from real rows.', [
      way('Brief one obligation', 'Built', 'Row brief sets out its name, due date, state and evidence.', ['With a link back', 'No retyping', 'Good for forwarding to a colleague with access']),
      way('Draft an update or request', 'Built', 'Draft a message offers fixed sentences to chase, update or ask for help.', ['Neutral wording', 'Edit before copying', 'Never sent for you']),
      way('Ask precisely', 'Built', 'Question for the owner carries one detail, the date and your question.', ['Choose the detail', 'Dated', 'Paste into your own channel']),
    ]),
    theme('report', 'Prepare to report', 'From pages to a paper.', [
      way('Register at a glance', 'Built', 'List summary counts the rows shown and the oldest due dates.', ['Follows your filter and order', 'States when rows are not all shown', 'Totals only what can be added']),
      way('Committee one-pager', 'Built', 'Meeting one-pager collects sections from several pages.', ['Add as you browse', 'One text at the end', 'Built only from what you can see']),
      way('Check the arithmetic', 'Built', 'Calculator handles percent change and points between two published figures.', ['A tape of sums', 'A memory', 'Percentages read as percentages']),
    ]),
  ],
  walkthroughs: [
    walk('Getting ready for a governance meeting', 'One page in a few minutes.', [
      ['Open the obligation register', 'List tools appear.'],
      ['List summary', 'Count the commitments and find the oldest date.'],
      ['Meeting one-pager', 'Add the register as a section.'],
      ['Visit the scorecard', 'Add it too.'],
      ['Copy the text', 'Paste it into your paper.'],
    ]),
    walk('Following up a late deliverable', 'Firm, clear and dated.', [
      ['Chase list', 'See what is past due.'],
      ['Row brief', 'Get the detail of the one that matters.'],
      ['Draft a message', 'Choose Chase it and edit.'],
      ['Send it yourself', 'Or comment in the evidence room; the drawer does not post.'],
    ]),
    walk('Planning a submission', 'Work back from the due date.', [
      ['Sort my day', 'Find the next obligations due.'],
      ['Term clock', 'Count back to an internal draft date.'],
      ['Question for the owner', 'Ask what evidence is expected.'],
      ['Submit on the evidence page', 'With a reference code, never a file.'],
    ]),
  ],
  kits: [
    kit('Partnership director', 'Walk into the meeting with one page.', ['Meeting one-pager', 'List summary', 'Calculator', 'Changed since I last looked']),
    kit('Facilities representative', 'Keep deliverables moving.', ['Sort my day', 'Chase list', 'Term clock', 'Row brief']),
    kit('Partner administrator', 'Write to colleagues and the other side accurately.', ['Draft a message', 'Question for the owner', 'Row brief', 'Changed since I last looked', 'Chase list']),
    kit('Committee secretary', 'Assemble the pack notes.', ['Meeting one-pager', 'Term clock', 'List summary']),
  ],
  safeguards: [
    'No resident-level records, in any tool.',
    'Groups too small to be anonymous stay hidden; a tool cannot work one out from the others.',
    'Tools use only what your access shows on screen.',
    'Nothing is published, submitted, commented or sent by a tool.',
    'What you type stays in memory and is gone at sign-out; only pinned tool codes are kept on the device.',
    'Evidence remains a reference code; there are no file uploads or links.',
  ],
  next: next([
    ['Show the working for scorecard measures', 'Proposed', 'Definition, source and last refresh behind each agreed measure.'],
    ['Which figure can I quote?', 'Proposed', 'Flags stale or unapproved figures before they reach a committee paper.'],
    ['Due radar with an evidence form', 'Proposed', 'Upcoming obligations leading straight to submitting a reference code.'],
    ['Whose move', 'Proposed', 'Each open item marked as waiting on you or on Campus.'],
    ['Compare two packs', 'Proposed', 'What changed between published packs, with reading still recorded.'],
    ['Why is this hidden?', 'Proposed', 'A plain explanation of suppression that reveals nothing about the hidden figure.'],
  ]),
  directions: [
    direction('helper', 'Hudson in the drawer', 'A guide through the agreement.', [
      way('Suggest the tool', 'Proposed', 'Hudson offers the tool that fits the page.', ['Due dates near bring up Sort my day', 'Says why', 'Dismiss with one tap']),
      way('Ask in plain words', 'Proposed', '“What is due this month?” opens the register tools with the dates set.', ['Inputs shown first', 'Your agreement only', 'Typed or spoken']),
      way('Explain a measure', 'Proposed', 'Hudson reads out the agreed definition beside a result.', ['Source and refresh date', 'No claim of cause', 'Says when a figure is hidden']),
    ]),
    direction('mycroft', 'Mycroft watching the agreement', 'Early notice, with a tool ready.', [
      way('Due soon without evidence', 'Proposed', 'A flag opens the obligation with a submission checklist.', ['Based on dates and evidence state', 'Owner named by role', 'Nothing is submitted']),
      way('Returned submissions', 'Proposed', 'A returned item opens a fix list.', ['The stated reason', 'What to change', 'Link to resubmit']),
      way('New publication', 'Proposed', 'A new approved pack prompts a comparison with the last.', ['Only after approval', 'Differences listed', 'Access recorded as usual']),
    ]),
    direction('context', 'Tools that know the agreement', 'Start from where you are.', [
      way('Agreement prefilled', 'Proposed', 'The chosen agreement and period carry into every tool.', ['Shown at the top', 'Change at any time', 'Never wider than your access']),
      way('Meeting and review dates', 'Proposed', 'Term clock lists your reporting calendar and access review date.', ['Days left for each', 'Your own dates too', 'Copy to your calendar as text']),
      way('Who handles this', 'Proposed', 'The right role on each side for the item in view.', ['Roles, not staff names, where that is the rule', 'From the agreement', 'A starting point for the message']),
    ]),
    direction('action', 'Act from the result', 'Draft first, confirm, then it happens.', [
      way('Comment from a draft', 'Proposed', 'A drafted note posts to the evidence room after you approve it.', ['Length limit shown', 'No links', 'Visible to both sides']),
      way('Submit from the radar', 'Proposed', 'Enter a reference code where the deadline is listed.', ['Checked before sending', 'Confirm step', 'Recorded']),
      way('Calendar hand-off', 'Proposed', 'Due dates copied as calendar text.', ['You import it', 'No connection to your systems', 'Dated']),
    ]),
    direction('navigation', 'Jump to the right place', 'From a line to its page.', [
      way('Open the obligation', 'Proposed', 'Each named row links to the register entry.', ['One tap', 'Back to the tool', 'Permitted pages only']),
      way('Decision finder', 'Proposed', 'Search decisions and jump to the linked milestone.', ['At the agreement’s level of detail', 'Who agreed', 'Dated']),
      way('Guided meeting path', 'Proposed', 'A tool walks summary, scorecard, register and packs in order.', ['Add to the one-pager at each stop', 'Skip any', 'Resume later in the session']),
    ]),
    direction('interaction', 'Explore together', 'Tools for a shared screen.', [
      way('Compare periods', 'Proposed', 'Choose two periods and see the measures side by side.', ['Small chart in the result', 'Hidden groups stay hidden', 'Keyboard friendly']),
      way('Milestone slider', 'Proposed', 'Move a date to see which obligations would fall before it.', ['A what-if only', 'Nothing changes', 'Labelled as such']),
      way('Saved meeting runs', 'Proposed', 'Keep the set of tools used for each quarter.', ['Same order each time', 'Fresh data each run', 'No figures stored on the device']),
    ]),
  ],
  faq: [
    { q: 'How many tools does Campus Connect have?', a: 'Today ' + N + '. Calculator, Term clock and Meeting one-pager open anywhere; the others work on a list and appear when one is shown.' },
    { q: 'Are they built for partnerships?', a: 'They are general tools that work on your lists. Partnership-specific tools are not built yet and are listed as Proposed.' },
    { q: 'Can a tool reveal more than the page?', a: 'No. It uses what your screen already shows.' },
    { q: 'Does a tool post to the evidence room?', a: 'No. Copy the text and post it yourself where the page allows.' },
    { q: 'Is anything sent to Slack?', a: 'No tool sends anything. The shared channel in the demonstration is simulated and carries publications only.' },
    { q: 'Where is Ticked rows?', a: 'It appears only on a list that can be ticked.' },
  ],
}
