import type { SitePage } from './content'

/**
 * The words of the About "Workbench" page (docs/about-workbench-plan.md). Campus Insights alone has a Workbench. Winston and Tools in it are the real ones; the other drawers that exist
 * show sample content, so they are Partly built at most. Kept in step with the drawers in features/workbench by src/gates/aboutTools.test.ts.
 */
export const WORKBENCH_PATH = 'workbench'

export const workbenchPage = (title: string, summary: string): SitePage => ({ path: WORKBENCH_PATH, label: 'Workbench', title, summary })

export const WORKBENCH_LEAD = 'The Workbench is the drawer beside the page in Campus Insights. It brings together the help you reach for while you are reading: ask Winston, work something out with Tools, or open a view of your work and what came of it, the story behind a figure, what might change it or what to say about it.'

export interface AboutDrawer {
  id: string
  name: string
  group: 'My Work' | 'Understand' | 'Share'
  question: string
  status: 'Partly built' | 'Proposed'
  summary: string
  shows: readonly string[]
  helps: string
}

export const ABOUT_DRAWERS: readonly AboutDrawer[] = [
  { id: 'work', name: 'Work', group: 'My Work', question: 'What must I do?', status: 'Partly built', summary: 'Your day, beside whatever you are reading.',
    shows: ['What is open, due, overdue and waiting', 'One thing to start with, and why it comes first', 'What you are waiting on from others', 'The week ahead'],
    helps: 'Anyone who loses the thread of their day while looking into one property.' },
  { id: 'case', name: 'Case', group: 'My Work', question: 'Where have we got to?', status: 'Partly built', summary: 'One issue from the first finding to the decision.',
    shows: ['The finding, analysis, discussion, task and decision on one timeline', 'Who owns it and how far it has got', 'The next step and when it is due'],
    helps: 'The person picking something up after a few days away.' },
  { id: 'watch', name: 'Watch', group: 'My Work', question: 'What am I keeping an eye on?', status: 'Partly built', summary: 'The figures you chose to follow, against limits you set.',
    shows: ['Each limit, where the figure stands and its trend', 'Which limits have passed or are close', 'Things you are waiting for, such as a corrected invoice'],
    helps: 'Managers who would rather be told than keep checking.' },
  { id: 'outcomes', name: 'Outcomes', group: 'My Work', question: 'Did it work?', status: 'Partly built', summary: 'What was done, and what the figure did afterwards.',
    shows: ['Actions already taken, and who took them', 'Each figure before and now', 'What has moved, what has not and what is too early to judge', 'A plain warning that movement alone does not show the action caused it'],
    helps: 'Managers who want to follow an action through instead of closing it and forgetting it.' },
  { id: 'signals', name: 'Signals', group: 'Understand', question: 'What changed?', status: 'Partly built', summary: 'What is new and worth a look, with its evidence.',
    shows: ['What changed, where and why it matters', 'The trend and what is driving it', 'What is not yet known', 'Smaller things worth watching'],
    helps: 'Whoever opens a page and needs to know whether anything is different.' },
  { id: 'context', name: 'Context', group: 'Understand', question: 'What am I looking at?', status: 'Partly built', summary: 'The property behind the page, at a glance.',
    shows: ['Headline figures with their trends', 'What the other apps know about the same place', 'The people involved and recent activity'],
    helps: 'Regional staff who move between many properties.' },
  { id: 'explore', name: 'Explore', group: 'Understand', question: 'What else is in the data?', status: 'Partly built', summary: 'A first cut of the data behind a figure.',
    shows: ['A small breakdown by account and by building', 'Questions worth asking next', 'Saved explorations, yours and shared'],
    helps: 'Anyone with a follow-up question who does not want to build a report yet.' },
  { id: 'compare', name: 'Compare', group: 'Understand', question: 'Is this unusual?', status: 'Partly built', summary: 'The same figure beside similar places and last year.',
    shows: ['A property against others like it, saying what makes them alike', 'This year against last', 'Where it sits in the range'],
    helps: 'The person asked whether a number is a problem or just how things are.' },
  { id: 'trust', name: 'Trust', group: 'Understand', question: 'Can I rely on this?', status: 'Partly built', summary: 'How fresh and complete the figures are.',
    shows: ['When each figure was last updated', 'What is still missing', 'How it is defined and what is not recorded'],
    helps: 'Anyone about to quote a figure in a meeting.' },
  { id: 'whatif', name: 'What If', group: 'Understand', question: 'What would change it?', status: 'Partly built', summary: 'A few changes set side by side, with what they assume.',
    shows: ['The gap over a year if nothing changes', 'What would be left under each scenario', 'The assumptions behind the sums, which are not a forecast'],
    helps: 'Anyone weighing where to put effort before asking for a budget change.' },
  { id: 'brief', name: 'Brief', group: 'Share', question: 'What do I say about it?', status: 'Partly built', summary: 'A one-page brief for the meeting.',
    shows: ['The story in three lines', 'Talking points', 'Questions you are likely to be asked, with sourced answers', 'Decisions still open'],
    helps: 'The person presenting at a portfolio review.' },
  { id: 'collaborate', name: 'Collaborate', group: 'Share', question: 'Who else is in it?', status: 'Partly built', summary: 'The conversation about a figure, kept with it.',
    shows: ['A thread tied to the figure', 'Mentions and handoffs', 'Decisions marked apart from comments'],
    helps: 'Teams who would otherwise settle it in email and lose the reason.' },
]

/** The Workbench page of an app other than Campus Insights: Tools works there; no drawer does yet. */
export const appWorkbenchPage = (name: string): SitePage => workbenchPage('Workbench: the next step, beside the page', 'Tools beside every page of ' + name + ' today, and drawers proposed to join it.')

export const appWorkbenchLead = (name: string) => 'Tools already opens beside the page in ' + name + '. The Workbench is the idea of gathering more there: a view of your work and what came of it, the story behind a figure, what might change it and what to say about it. None of those drawers is in ' + name + ' yet.'

export const appDrawers: readonly AboutDrawer[] = ABOUT_DRAWERS.map((d) => ({ ...d, status: 'Proposed' }))

export const appDrawerNote = (name: string) => 'This drawer is an idea for ' + name + '. Nothing of it exists there yet.'

/** What a drawer's label means here, said on its section. */
export const DRAWER_NOTE: Readonly<Record<AboutDrawer['status'], string>> = {
  'Partly built': 'You can open this drawer in Campus Insights. It shows a sample story: nothing in it is read from your data or saved.',
  Proposed: 'This drawer is an idea. Nothing of it exists yet.',
}
