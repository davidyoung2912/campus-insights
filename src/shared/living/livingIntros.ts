import type { CompanionPose } from '../ui/companionPoses'

/**
 * The first-sign-in introduction for each lease phase, as data (framework-free). Shown once per phase on a device, and again whenever the resident replays it from Me.
 * Every feature names the page that holds it by route; whether that page is live, a preview or planned is read from the server's navigation when the page is drawn, so an
 * introduction can never claim more than is built. A gate (`src/gates/livingIntros.test.ts`) checks every route and label against `LivingStageCatalog.cs`.
 * Everything here is fictional and describes no real company.
 */
export interface LivingIntroFeature {
  title: string
  text: string
  /** The page's label in the navigation (checked against the catalogue). */
  page: string
  /** Where it lives. */
  route: string
}

export interface LivingIntro {
  /** The lease phase code the server uses. */
  stageCode: string
  /** The line under the title. */
  subtext: string
  pose: CompanionPose
  /** What this phase is about, in the resident's terms. */
  intro: readonly string[]
  /** What is happening in this phase. */
  happening: readonly string[]
  goals: readonly string[]
  /** What the resident needs, in their own voice. */
  needs: readonly string[]
  features: readonly LivingIntroFeature[]
}

/** Who the resident works with in each phase, and how (only what is built). */
export const LIVING_TOGETHER: Readonly<Record<string, readonly (readonly [string, string])[]>> = {
  PRE_ARRIVAL: [
    ['Your roommates', 'Those who choose to share a first name, an introduction and interests appear to you, and you to them if you choose.'],
    ['Your building team', 'Ask the office with a short form, such as arriving as planned or parking.'],
    ['Family', 'You choose what a supporter or delegate sees, and can end it.'],
  ],
  MOVE_IN: [
    ['Your building team', 'Report a problem and follow it on a shared thread; confirm notices that need you.'],
    ['Your roommates', 'Write a household agreement together that everyone confirms.'],
    ['Family', 'Give a move-in delegate the arrival appointment and tasks only.'],
  ],
  DAILY: [
    ['Your building team', 'Repairs you can follow, short asks to the office and plain updates on where things have got to.'],
    ['Your roommates', 'A chores rota, a packing list and a bill split.'],
    ['Maintenance vendors', 'Only the job itself reaches them, through the office.'],
  ],
  COMMUNITY: [
    ['Neighbours', 'Take a place at events, and use a moderated board and clubs.'],
    ['Your building team', 'Event places and building notices.'],
    ['Your roommates', 'Shared plans and household tasks.'],
  ],
  RENEWAL: [
    ['Your roommates', 'See who in your household has answered about renewal.'],
    ['Your building team', 'Ask about a room change or another option, and follow the reply.'],
    ['Family', 'Guarantor tasks are theirs; your day-to-day stays yours.'],
  ],
  MOVE_OUT: [
    ['Your building team', 'Questions and updates on a shared thread, with things to confirm by date.'],
    ['Your roommates', 'Household tasks and the shared packing list.'],
    ['Family', 'A delegate helps only with what you give them.'],
  ],
}

/** The one feature every phase has today: the Updates inbox (touchpoints). */
const UPDATES: LivingIntroFeature = {
  title: 'Updates from your building',
  text: 'Notices, status updates, requests and things to read and confirm, with the ones that need you first. Opening one never confirms it for you.',
  page: 'Updates', route: '/living/updates',
}

export const LIVING_INTROS: readonly LivingIntro[] = [
  {
    stageCode: 'PRE_ARRIVAL', subtext: 'Almost home', pose: 'wave',
    intro: [
      'You have a place waiting and a list of things to do before you arrive. Hudson is here so that list is short, clear and always in the same place.',
      'This phase is about getting ready: one view of what is still needed and by when, who you are living with, and how you will arrive.',
    ],
    happening: ['Your move-in date is set and the days are counting down', 'Documents, insurance and your guarantor need to be in place', 'You can start meeting the people you will share with'],
    goals: ['Arrive with nothing left undone', 'Know your move-in time and where to park', 'Start on good terms with your roommates'],
    needs: ['One bar that says how ready I am', 'What is still needed, and by when', 'To know who I am living with', 'A time to collect my keys that suits me'],
    features: [
      { title: 'Readiness checklist', text: 'Everything to do before you move in, with your progress so far.', page: 'Readiness checklist', route: '/living/pre-arrival/get-ready' },
      { title: 'Documents and signatures', text: 'The documents to read and sign, and where each one stands. You sign with the building\'s own provider; Campus Living does not replace it.', page: 'Documents and signatures', route: '/living/pre-arrival/get-ready/documents' },
      { title: 'Roommate introductions', text: 'Meet the people you will share your home with.', page: 'Roommate introductions', route: '/living/pre-arrival/roommates' },
      { title: 'Shared packing list', text: 'Agree who brings what, so you do not buy two of everything.', page: 'Shared packing list', route: '/living/pre-arrival/roommates/packing' },
      { title: 'Move-in slot', text: 'Choose the time you collect your keys and move in.', page: 'Move-in slot', route: '/living/pre-arrival/arrival' },
      { title: 'Ask the office', text: 'Say you are arriving as planned, tell the office your roommate preferences or ask for an accommodation. A person answers, and you can see where each request stands.', page: 'Me', route: '/living/me' },
      UPDATES,
    ],
  },
  {
    stageCode: 'MOVE_IN', subtext: 'Welcome in', pose: 'checklist',
    intro: [
      'You have arrived, probably tired, with boxes everywhere. Nothing here asks you to think hard: do the inspection once, find the essentials, and get on with settling in.',
      'The photos you take on day one are the record of how your home looked when you arrived, which protects you when your deposit is settled.',
    ],
    happening: ['You have your keys or are about to', 'Your home needs a first inspection', 'You are finding your way around the building'],
    goals: ['Record the condition of your home once, properly', 'Know the first things to do in your first two days', 'Know who to call and how to get in'],
    needs: ['A simple way to record what is already wrong', 'The Wi-Fi, trash and mail answers in one place', 'My keys and door access, clearly', 'Someone to ask if something is not right'],
    features: [
      { title: 'Photo inspection', text: 'Walk through your home room by room and record how it looks on day one.', page: 'Photo inspection', route: '/living/move-in/inspect' },
      { title: 'First 48 hours', text: 'The things to know in your first two days: Wi-Fi, trash, mail and amenities.', page: 'First 48 hours', route: '/living/move-in/settle-in' },
      { title: 'Settled in?', text: 'A short check on how settling in is going, so the building can help if it is not.', page: 'Settled in?', route: '/living/move-in/settle-in/pulse' },
      { title: 'Keys and door access', text: 'Your keys and how you get in.', page: 'Keys and door access', route: '/living/move-in/access' },
      { title: 'Building contacts', text: 'Who to call in the building, and when.', page: 'Building contacts', route: '/living/move-in/access/contacts' },
      { title: 'Ask the office', text: 'Locked out or missing a key or fob? Report it in one short form and see where it stands. Nothing changes until a person at the office acts.', page: 'Me', route: '/living/me' },
      UPDATES,
    ],
  },
  {
    stageCode: 'DAILY', subtext: 'Tap. Solve. Relax.', pose: 'delivery',
    intro: [
      'You live here now, and the best version of this app is the one you barely notice. It is for the quick jobs: see what you owe, report a problem, check for a package.',
      'A repair should be as easy to follow as a delivery: you ask once, you see where it is, and you say how it went.',
    ],
    happening: ['Rent and charges come around each month', 'Things sometimes need fixing', 'Packages, guests and shared spaces are part of the week'],
    goals: ['Never be surprised by what is due', 'Get problems fixed without chasing anyone', 'Keep the small things off your mind'],
    needs: ['My balance and a way to pay without typing my card here', 'To report a problem with a photo and see where it stands', 'To know when a package arrives', 'To book the study room without a queue'],
    features: [
      { title: 'Balance and ledger', text: 'What you owe, what you paid and a hand-off to pay. Campus Living never takes your card.', page: 'Balance and ledger', route: '/living/daily/pay' },
      { title: 'Report a problem', text: 'Tell the building what is wrong, with a photo and your permission to enter.', page: 'Report a problem', route: '/living/daily/fix' },
      { title: 'Track a request', text: 'Follow a repair from request to done.', page: 'Track a request', route: '/living/daily/fix/track' },
      { title: 'Packages', text: 'Packages waiting for you at the front desk.', page: 'Packages', route: '/living/daily/building' },
      { title: 'Guest passes', text: 'Passes for visitors.', page: 'Guest passes', route: '/living/daily/building/guests' },
      { title: 'Amenity booking', text: 'Book a study room, the gym or the laundry.', page: 'Amenity booking', route: '/living/daily/building/amenities' },
      { title: 'Ask the office', text: 'Ask for parking, a pet, furniture or storage, ask to change room, or report a lost key or fob. You see what you asked and where it stands.', page: 'Me', route: '/living/me' },
      UPDATES,
    ],
  },
  {
    stageCode: 'COMMUNITY', subtext: 'Find your people', pose: 'idea',
    intro: [
      'A building becomes a home when you know the people in it. This phase is for the part of living here that is not paperwork: events, the people you share with, and what is going on in the building.',
      'Nothing here is compulsory, and nothing is posted about you without your say.',
    ],
    happening: ['The term is under way and the building is busy', 'You are settling into routines with your roommates', 'There are things to join if you want to'],
    goals: ['Find events worth going to', 'Agree how the shared home works', 'Know what is happening in your building'],
    needs: ['Events I can answer with one tap', 'A roommate agreement that is not a lawsuit', 'Chores and bills that do not cause arguments', 'News from the building in one place'],
    features: [
      { title: 'Events and RSVP', text: 'Events in your building and on campus, with one-tap replies.', page: 'Events and RSVP', route: '/living/community/events' },
      { title: 'Roommate agreement', text: 'Your agreement, written together.', page: 'Roommate agreement', route: '/living/community/roommates' },
      { title: 'Chores', text: 'Who does what, and when.', page: 'Chores', route: '/living/community/roommates/chores' },
      { title: 'Bill split', text: 'Splitting shared bills fairly.', page: 'Bill split', route: '/living/community/roommates/bills' },
      { title: 'Announcements', text: 'Notices from your building.', page: 'Announcements', route: '/living/community/neighbours' },
      { title: 'Clubs', text: 'Clubs and groups to join.', page: 'Clubs', route: '/living/community/neighbours/clubs' },
      UPDATES,
    ],
  },
  {
    stageCode: 'RENEWAL', subtext: 'Stay, switch or go', pose: 'thinking',
    intro: [
      'Your lease is coming to an end and you have a decision to make: stay where you are, move to another home, or leave. It deserves a calm, clear view.',
      'This phase shows your offer, the date it closes and what your roommates are thinking, and never pushes you towards an answer.',
    ],
    happening: ['Your renewal offer is, or will soon be, ready', 'There is a date after which the offer closes', 'Your roommates are deciding too'],
    goals: ['Make the choice before the deadline, not because of it', 'Compare staying with the hassle of moving', 'Decide together with your roommates if you want to'],
    needs: ['My offer in plain words', 'The date it closes', 'What my roommates chose', 'To say yes or no in one tap, and to ask a question first'],
    features: [
      { title: 'Your offer', text: 'Your renewal offer and the date it closes.', page: 'Your offer', route: '/living/renewal/offer' },
      { title: 'Roommate group sync', text: 'See what your roommates have decided.', page: 'Roommate group sync', route: '/living/renewal/group' },
      { title: 'Stay, transfer or upgrade', text: 'Compare staying, moving to another home or upgrading.', page: 'Stay, transfer or upgrade', route: '/living/renewal/compare' },
      { title: 'Ask the office', text: 'Ask to change room, ask for an add-on or ask to cancel your lease. Sending the request changes nothing by itself; a person answers.', page: 'Me', route: '/living/me' },
      UPDATES,
    ],
  },
  {
    stageCode: 'MOVE_OUT', subtext: 'Leave it right', pose: 'celebrate',
    intro: [
      'The end of a lease is busy, and it is natural to worry about charges. This phase is about leaving things right and knowing where your deposit stands.',
      'Every deduction should be explained and you should always have a way to say you do not agree.',
    ],
    happening: ['Your lease end date is close or has passed', 'Your home needs a last look before you hand back the keys', 'Your deposit is waiting to be settled'],
    goals: ['Leave your home in the condition you found it', 'Know what, if anything, will be deducted and why', 'Tell the building where to send what is yours'],
    needs: ['A checklist so nothing surprises me', 'To see what costs what before I leave', 'My deposit tracked from start to finish', 'A way to dispute a deduction'],
    features: [
      { title: 'Self-audit and key return', text: 'A checklist to leave your home right, with estimated charges, and times for your inspection and key return.', page: 'Self-audit and key return', route: '/living/move-out/checklist' },
      { title: 'Deposit tracker', text: 'Follow your deposit from move-out to refund.', page: 'Deposit tracker', route: '/living/move-out/deposit' },
      { title: 'Forwarding address', text: 'Where to send your deposit and any last post.', page: 'Forwarding address', route: '/living/move-out/deposit/forwarding' },
      { title: 'Donation drop-off', text: 'Drop off what you are not taking with you.', page: 'Donation drop-off', route: '/living/move-out/wrap-up' },
      { title: 'Farewell', text: 'A last word from your building.', page: 'Farewell', route: '/living/move-out/wrap-up/farewell' },
      UPDATES,
    ],
  },
]

export const livingIntroFor = (stageCode: string | null | undefined): LivingIntro | undefined => LIVING_INTROS.find((i) => i.stageCode === stageCode)
