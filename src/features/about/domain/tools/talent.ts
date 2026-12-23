import { TOOL_COUNTS } from './counts.gen'
import { card, kit, next, theme, walk, way, type ToolPlan } from './types'

/** Proposed app: there are no accounts, records or endpoints. The everyday browser tools open in the preview; everything said about app-specific tools is a proposal. */
export const TALENT_TOOLS: ToolPlan = {
  headline: 'Ready for day one and ready for move-in, with help one key away',
  lead: `Campus Talent is proposed, and its drawer already opens in the preview with ${TOOL_COUNTS.talent} everyday tools. Count the days to a start date or work a few hours of cover today; eight list tools join when pages show lists. Beyond them sit proposed tools for preboarding, certifications, study time and coverage, built to support people and never to rank them.`,
  why: [
    'New starters ask when things are due, and the answer should not need a manager.',
    'Cover planning is small arithmetic done under pressure.',
    'Certificates lapse quietly unless the date is counted early.',
    'Managers and people teams write the same reminders again and again.',
    'Because this is about people, a tool must help without watching, scoring or widening who can see what.',
  ],
  principles: [
    card('Support, not surveillance', 'No tool ranks, scores or tracks a person.'),
    card('Always beside the page', 'Docked on wide screens, a dialog on phones, opened with Alt+T.'),
    card('Private by default', 'A tool reads only what your account may see, and what you type is not saved.'),
    card('A person decides', 'No tool judges readiness, approves cover or changes a record.'),
    card('You choose what leaves', 'Text is copied only when you copy it.'),
  ],
  moments: [
    { title: 'Days until I start', before: 'Count on a phone calendar.', after: 'Term clock gives days and weeks to the date you enter.' },
    { title: 'Hours short on a shift week', before: 'Add up on paper.', after: 'Calculator totals typed hours and keeps the working on its tape.' },
    { title: 'When to renew', before: 'Remember the month, roughly.', after: 'Term clock counts back a chosen number of days from expiry.' },
    { title: 'Reminding the team', before: 'Write a fresh message each time.', after: 'With a learning list, Draft a message and Chase list would prepare the wording.' },
    { title: 'Preparing a readiness meeting', before: 'Screenshots in a document.', after: 'With lists on the pages, Meeting one-pager would gather them into one text.' },
  ],
  drawer: [
    card('Opening it', 'The Tools button, the right-edge tab, or Alt+T.'),
    card('There today', 'Calculator, Term clock and Meeting one-pager. Preview pages hold plans rather than records, so there are no term dates and nothing yet for the one-pager to add.'),
    card('Joins with lists', 'Row brief, List summary, Ticked rows, Chase list, Sort my day, Draft a message, Changed since I last looked and Question for the owner appear where a page has rows.'),
    card('Find, pin, return', 'Search by words, pin what you use and find recent tools. Pins stay on your device.'),
    card('What a result does', 'It can be copied. There is no role list, Show the working or Can I quote this in this app today.'),
  ],
  themes: [
    theme('start', 'Joining', 'The weeks either side of day one.', [
      way('Countdown to start', 'Proposed', 'Term clock would count to a start date and to the first season peak.', ['Days and weeks', 'Count back for tasks due before day one', 'Season peak countdown is a proposed addition']),
      way('30/60/90 and preboarding plan', 'Proposed', 'A new tool to lay out milestones from a start date.', ['Dates worked for you', 'Owners named in the text', 'Copy to your own notes']),
      way('Ask for help clearly', 'Proposed', 'Draft a message and Question for the owner would word a request about one checklist item.', ['Ask for help is one of the draft kinds', 'Item and date included', 'You send it']),
    ]),
    theme('learn', 'Learning and certification', 'Current, without nagging.', [
      way('Certification renew-by', 'Proposed', 'The date to start renewing, from expiry and lead time.', ['Uses the term clock’s arithmetic', 'Shows days left', 'No judgement about the holder']),
      way('Study time', 'Proposed', 'Hours needed spread across the weeks available.', ['Calculator does this by hand today', 'Fits around typed shifts', 'A suggestion you can change']),
      way('Shadowing and observation sheets', 'Proposed', 'A sheet to use while showing someone a task.', ['Rubric lines from the role', 'Notes stay with those allowed', 'A manager still verifies']),
    ]),
    theme('cover', 'Coverage', 'Enough people, fairly asked.', [
      way('Coverage gap on typed hours', 'Proposed', 'Required against available, from numbers you enter.', ['Gap in hours, not names', 'Calculator covers the sum today', 'Keeps nothing']),
      way('Small-group check', 'Proposed', 'A warning when a count is small enough to point at a person.', ['Used before sharing a figure', 'Explains why it is held back', 'Never reveals the hidden value']),
      way('Learning follow-up by property', 'Proposed', 'Chase list would group overdue learning by property.', ['Sort my day orders what is due', 'List summary counts it', 'Ticked rows totals a selection']),
    ]),
    theme('grow', 'Development and conversations', 'Better preparation, kept private.', [
      way('Goal and coaching prep', 'Proposed', 'Prompts for a review conversation.', ['Your own words', 'Not stored unless you keep it elsewhere', 'No rating produced']),
      way('One-pager for readiness', 'Proposed', 'Meeting one-pager would gather aggregate views.', ['Add pages one by one', 'Edit before copying', 'Aggregates only where groups are large enough']),
    ]),
  ],
  walkthroughs: [
    walk('Plan the weeks before starting', 'Works today with dates you type. Illustrative.', [
      ['Open Term clock', 'Press Alt+T and choose it.'],
      ['Count to day one', 'Enter your start date and read the days and weeks.'],
      ['Count back', 'Add a negative number of days to find when to send documents.'],
      ['Note it yourself', 'Keep the dates wherever you keep your plan.'],
    ]),
    walk('Size a cover gap', 'Works today with hours you type. Illustrative.', [
      ['Open Calculator', 'It is under Everyday.'],
      ['Total what is needed', 'Add the required hours.'],
      ['Take away what you have', 'Subtract the available hours.'],
      ['See the share', 'Work the gap as a percent of the requirement.'],
      ['Read the tape', 'Check the lines before you ask anyone for cover.'],
    ]),
    walk('Bring learning up to date', 'How it would run once assignments are listed. Illustrative.', [
      ['Open Learning', 'The list tools appear.'],
      ['See what is due', 'Sort my day makes the checklist.'],
      ['Group by property', 'Chase list prepares reminder text.'],
      ['Ask one owner', 'Question for the owner words a specific query.'],
      ['Look again later', 'Changed since I last looked shows what moved.'],
    ]),
    walk('Prepare a coaching conversation', 'A proposed flow. Illustrative.', [
      ['Copy the goal', 'Row brief takes the agreed goal as text.'],
      ['Count to the review', 'Term clock shows the time left.'],
      ['Draft your note', 'Draft a message words an update.'],
      ['Keep it private', 'It goes only where you paste it.'],
    ]),
  ],
  kits: [
    kit('New hire', 'Know what is due and ask clearly.', ['Term clock', 'Sort my day', 'Draft a message', 'Question for the owner']),
    kit('Frontline employee', 'Quick sums and your own dates.', ['Calculator', 'Term clock', 'Row brief']),
    kit('Property or regional manager', 'See what is due across the team and prepare.', ['Chase list', 'List summary', 'Meeting one-pager', 'Changed since I last looked']),
    kit('Training administrator', 'Follow up assignments without retyping.', ['Chase list', 'Ticked rows', 'List summary', 'Draft a message']),
    kit('Workforce planning coordinator', 'Work coverage and count to season peaks.', ['Calculator', 'Term clock', 'Sort my day', 'Meeting one-pager']),
  ],
  safeguards: [
    'This app has no accounts or records; tools that open use only what you type.',
    'No tool ranks, scores or monitors any person.',
    'When built, the server limits each tool to what your role may see.',
    'Small groups are protected, and coaching notes stay with those entitled to them.',
    'No tool changes a record, assigns a duty or sends a message.',
    'What you type is held in memory only.',
  ],
  next: next([
    ['30/60/90 and preboarding plan', 'Proposed', 'Milestones from a start date.'],
    ['Certification renew-by and Study time', 'Proposed', 'Earlier warning and a realistic weekly load.'],
    ['Coverage gap on typed hours and Season peak countdown', 'Proposed', 'Plan leasing season, turns and move-in.'],
    ['Shadowing sheets, Goal and coaching prep, Small-group check', 'Proposed', 'Better conversations with privacy kept.'],
    ['Shared tools for all five proposed apps', 'Proposed', 'Business days and due date, Checklist runner, Draft builder, Expiry radar, Weighted options, What my role can open and Who handles this.'],
    ['List pages that feed the drawer', 'Proposed', 'Preboarding, learning and coverage as rows would bring the eight list tools to life.'],
  ]),
  directions: [
    theme('helper', 'Winston in the drawer', 'A patient guide for people new and old.', [
      way('Suggests the tool', 'Proposed', 'Winston would offer the tool that fits the page.', ['Preboarding brings the plan tool', 'Coverage brings the gap tool', 'Says why']),
      way('Explains a result', 'Proposed', 'Plain words on what a date or gap means.', ['Inputs listed', 'Limits stated', 'No comment on any person']),
      way('Fills inputs from plain words', 'Proposed', '“I start on the first Monday in June” fills the term clock.', ['Shown before running', 'Correct it freely', 'Asks when unsure']),
    ]),
    theme('mycroft', 'Mycroft flags what to open', 'Dates noticed early, people never watched.', [
      way('Expiring certificates', 'Proposed', 'The holder would be told and offered Certification renew-by.', ['Told to the holder first', 'Manager sees coverage', 'Snooze available']),
      way('Uncovered duties', 'Proposed', 'A coming gap would open the coverage tool.', ['Describes the property, not a person', 'Worded as may affect', 'No claim of cause']),
      way('Stuck checklist items', 'Proposed', 'An item past due would open Question for the owner.', ['Names the task owner', 'Gentle wording', 'No escalation without a person']),
    ]),
    theme('context', 'Prefilled with context', 'Your role already filled in.', [
      way('My dates', 'Proposed', 'Term clock would list start, training and season dates.', ['Only yours, or your scope', 'Days left beside each', 'Updated with the plan']),
      way('From a checklist item', 'Proposed', 'A draft would start with the item, owner and due date.', ['Use this row', 'Editable', 'Sensitive items take codes']),
      way('Role-based rubric', 'Proposed', 'Observation sheets would load the current version.', ['Version and date shown', 'Approved content only', 'Follows property']),
    ]),
    theme('action', 'Act from a result', 'Draft, then confirm.', [
      way('Add to my checklist', 'Proposed', 'A worked date would become a task.', ['Confirm first', 'Yours to remove', 'Owner clear']),
      way('Request cover', 'Proposed', 'A gap would become a request to one manager.', ['Preview the wording', 'Accept or decline stays with them', 'Recorded']),
      way('Ask to book training', 'Proposed', 'A renew-by date would prepare a request.', ['Course named', 'You send it', 'No automatic enrolment']),
    ]),
    theme('navigation', 'Jump to the right place', 'Answer, then the page.', [
      way('Open the course or article', 'Proposed', 'A result would link to the approved source.', ['Review date shown', 'Access checked', 'Back returns you']),
      way('Filtered lists', 'Proposed', 'Open Learning narrowed to what is due soon.', ['Filters visible', 'Scope carried', 'Easy to clear']),
      way('Who handles this', 'Proposed', 'Route a question to the right team page.', ['Sensitive questions to HR', 'No free text about health', 'Nothing shared to channels']),
    ]),
    theme('interaction', 'More to play with', 'Plan, compare and practise.', [
      way('Study slider', 'Proposed', 'Change hours a week and see the finish date.', ['Keyboard operable', 'Table beside any chart', 'A plan, not a promise']),
      way('Practice checks', 'Proposed', 'Short self-tests from approved content.', ['Private to you', 'Not a competency sign-off', 'Retake freely']),
      way('Voice and offline', 'Proposed', 'Speak a date or a sum while on your feet.', ['Read back first', 'Browser tools need no server', 'No personal records stored offline']),
    ]),
  ] as ToolPlan['directions'],
  faq: [
    { q: 'What can I use now?', a: 'Calculator and Term clock, on what you type. Meeting one-pager opens with nothing to collect on the preview pages yet.' },
    { q: `What makes up the ${TOOL_COUNTS.talent} tools?`, a: 'Calculator, Term clock and Meeting one-pager. Eight more follow lists and are shown once a page has rows.' },
    { q: 'Are the training and coverage tools built?', a: 'No. They are proposals.' },
    { q: 'Would a tool monitor or score me?', a: 'No, and none is designed to.' },
    { q: 'Can my manager see what I type?', a: 'What you type is held in memory in your own browser and is not sent anywhere by these tools.' },
    { q: 'How do I open the drawer?', a: 'Use the Tools button, the right-edge tab or Alt+T.' },
  ],
}
