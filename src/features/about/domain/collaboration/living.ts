import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

export const LIVING_COLLAB: CollabPlan = {
  headline: 'You, your household and your building team, on the same page',
  lead: 'A resident should never have to chase. Campus Living keeps what you asked, what was said and where it stands in one place, and gives your building team one list to work from.',
  why: [
    'A request that goes quiet feels ignored, even when work is happening.',
    'Roommates share a home but not a calendar, and small things become big ones.',
    'The front desk, maintenance and community staff each hear part of the story.',
    'A building-wide notice is only useful if the team can tell who has seen it, without watching anyone.',
  ],
  principles: cards([
    ['Say it once', 'Your request carries its own thread and status, so you are not asked to repeat it.'],
    ['Silence is never agreement', 'Notices and confirmations wait for a deliberate answer.'],
    ['Privacy inside the household', 'You choose what roommates see about you.'],
    ['Staff talk stays with staff', 'You read what was written to you, never the internal discussion.'],
    ['Never emergency dispatch', 'In an emergency, call emergency services or the building contacts.'],
  ]),
  moments: moments([
    ['A repair', 'You email, wait and email again.', 'You follow it like a delivery, reply on its thread and rate it when it is done.'],
    ['Chores and bills', 'A group chat nobody reads back.', 'A shared rota, an agreement everyone confirms and a bill split.'],
    ['An outage', 'Rumour on a group chat.', 'An approved status line and notice in your app.'],
    ['A shift change at the desk', 'A sticky note.', 'A hand-over entry that the receiver acknowledges.'],
  ]),
  themes: [
    theme('you', 'Between you and the office', 'Clear requests and clear answers.', [
      way('Repairs you can follow', 'Built', 'Report a problem and follow where it stands, with a shared thread.', ['Reply on the thread when the office asks', 'Rate the repair, with a private follow-up note when it went badly', 'Only you and the staff answering see it']),
      way('Ask the office', 'Built', 'One short form for arriving as planned, cancelling, roommate preferences, a room change, parking, pets, furniture or storage, accommodation, a lockout or a lost fob.', ['Each shows as Waiting or Handled', 'It reaches the review where the work is done', 'No decision is made or promised for you']),
      way('Updates', 'Built', 'A plain list of where your own things have got to.', ['Made only from records you could already open', 'Names no member of staff', 'Household tasks that are yours appear here']),
      way('Notices and confirmations', 'Built', 'Building news and things to confirm, with due dates and the ones that need you first.', ['Choose which messages reach you and when to be left alone', 'A log shows what would have been sent', 'Nothing actually leaves the app']),
      way('Incident status and notices', 'Built', 'When something affects your building, an approved plain-language status line and notice appear.', ['A second person approves before you see it', 'Notices are aimed by place or lease phase, never by personal characteristics', 'Emergency notices cannot be turned off']),
    ]),
    theme('home', 'Between roommates', 'Sharing a home without the friction.', [
      way('Meet your roommates', 'Built', 'Roommates who choose to share a first name, an introduction and interests.', ['Nothing is shared unless you choose', 'Start the conversation before move-in', 'No other resident data is shown']),
      way('Household agreement', 'Built', 'Write one together, and everyone confirms it.', ['It is your own understanding, not part of a lease', 'Changes need confirming again', 'Silence is never agreement']),
      way('Chores, packing and bills', 'Built', 'A rota that says whose turn it is, a shared packing list and a bill split.', ['Your own open tasks show in Updates', 'Nothing is paid through the app', 'Everyone sees the same list']),
      way('Renewal with your household', 'Built', 'See who in your household has answered.', ['Never what they answered or why', 'Compare staying, transferring, upgrading and moving out', 'Nothing is signed or paid']),
    ]),
    theme('community', 'Across the building', 'Neighbours, events and the people who host them.', [
      way('Events', 'Built', 'Take a place at events in your building.', ['Dietary needs are seen only by you and the host', 'Staff check you in with a code', 'Programme results are for the property, not for ranking people']),
      way('A moderated board and clubs', 'Built', 'Lost and found, swaps, questions and clubs.', ['The property team checks posts first', 'Neighbours can report a post', 'Your own property only']),
      way('The building team’s shared picture', 'Built', 'A team inbox, duty hand-offs, a day board, a day book, promises and place pages.', ['Promises to residents carry a unit code, an owner and a date, never a name in the day book', 'A hand-over is acknowledged by the receiver', 'Maintenance hears what the desk was told']),
    ]),
  ],
  walkthroughs: [
    walk('A broken heater', 'From report to done.', [
      ['You report it', 'With a few words and where it is.'],
      ['It has an owner', 'The maintenance duty is told, with a time to respond.'],
      ['You follow it', 'The status changes and you can reply on the thread.'],
      ['A part is needed', 'The team records what it waits on, so your status stays honest.'],
      ['You confirm and rate', 'A private note if it went badly.'],
    ]),
    walk('Settling in with roommates', 'Before and after move-in.', [
      ['Choose what to share', 'A first name, a short introduction and interests.'],
      ['Agree the basics', 'Write the household agreement and confirm it.'],
      ['Split the work', 'Chores, packing and bills.'],
      ['Come to something', 'Join an event at your building.'],
    ]),
  ],
  links: links([
    ['Your building team', 'Requests, replies, confirmations, event places', 'Shared threads, asks and notices', 'Their internal notes and findings'],
    ['Your roommates', 'What you choose to share, household tasks', 'Household pages', 'Your requests, money and messages'],
    ['Campus Family', 'What you choose to give a supporter or delegate', 'Invitations you control', 'Maintenance, messages, community life'],
    ['Campus Crew', 'Only the job itself, through the office', 'A work order', 'Your name is not needed to do the job'],
    ['Campus Insights', 'Your request reaches the matching review', 'Records inside the property’s scope', 'Residents see none of the analysis'],
  ]),
  people: cards([
    ['Residents', 'Answers without chasing and a fair say over what is shared.'],
    ['Community assistants', 'Check-ins, concern routing and hand-offs that are not lost.'],
    ['Front desk', 'One place to pass something on and see it was received.'],
    ['Community managers', 'Notices approved, confirmations counted by property and a clear team inbox.'],
  ]),
  safeguards: [
    'Residents reach only their own product; the server decides.',
    'No internal thread is ever visible to a resident.',
    'Coverage of announcements is by property, never by person.',
    'A resident notice is never posted to Slack or asked to be confirmed by a roommate.',
    'Messages, email, text and push are simulated; nothing is sent.',
    'Campus Safety and notices are not an emergency service.',
  ],
  next: next([
    ['Real push, text and email', 'Partly built', 'Choices and a log exist; nothing is sent.'],
    ['Front desk lockout entry', 'Proposed', 'The desk recording a lockout for a resident who comes in is not built.'],
    ['Help from Winston or Hudson over your own questions', 'Proposed', 'Hudson offers fixed help today and never reads internal threads.'],
  ]),
  faq: faqs([
    ['Can staff read my household agreement or chats?', 'There are no private chats here, and what you share with roommates is limited to what you choose.'],
    ['Will my roommates see my requests?', 'No. Your requests are yours.'],
    ['Is anything sent to my phone?', 'No. The demonstration shows what would have been sent.'],
  ]),
}
