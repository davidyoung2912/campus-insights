import type { SitePage } from '../../domain/content'
import type { SiteConfig } from '../../domain/siteConfig'
import { PRODUCTS } from '../../../../shared/product/product'
import { intelligenceAppPage } from '../../domain/agents'
import { collaborationAppPage, COLLAB_PLANS } from '../../domain/collaboration'
import { dataScopeAppPage, SCOPE_PLANS } from '../../domain/datascope'
import { toolsAppPage, TOOL_PLANS } from '../../domain/tools'
import { LIVING_PLAN } from '../../domain/agents/living'
import { visionAppPage } from '../../suite/domain/vision'

/**
 * The words of the Campus Living About site (/living/about), as data so a gate (src/gates/livingAbout.test.ts) can keep the claims in step with the code. It describes only what
 * is built and labels everything else Preview or Planned (CLAUDE.md). Campus Living is a standalone demonstration: every resident, building and figure is fictional.
 */
export const LIVING_SITE_PAGES: readonly SitePage[] = [
  { path: '', label: 'Overview', title: 'Your place, simplified', summary: 'One app that follows you through your lease: what to do, what is happening and who to ask.' },
  intelligenceAppPage('Campus Living', LIVING_PLAN),
  dataScopeAppPage('Campus Living', SCOPE_PLANS.living),
  collaborationAppPage('Campus Living', COLLAB_PLANS.living),
  toolsAppPage('Campus Living', TOOL_PLANS.living),
  { path: 'campus-one', label: 'Campus One', title: 'Campus Living in Campus One', summary: 'The home: where the lease becomes a life, and every other app’s work becomes something a resident feels.' },
  { path: 'journey', label: 'Your journey', title: 'Six phases, one app that follows you', summary: 'From the weeks before you arrive to the day you hand back the keys, the app shows what matters now.' },
  { path: 'fix', label: 'Fix it fast', title: 'A repair you can follow like a delivery', summary: 'Ask once, see where it is and say how it went. This is planned; here is what it will do.' },
  { path: 'ask', label: 'Ask the office', title: 'One short form, and you can see where it stands', summary: 'Eight things you can ask the office from Me: arriving, cancelling, roommates, a room change, extras, an accommodation, a lockout or a lost fob.' },
  { path: 'access', label: 'Access and lockouts', title: 'Accessibility, lockouts and lost keys', summary: 'Ask for an accommodation without writing medical details, and report a lockout or a lost fob. A person handles each one.' },
  { path: 'loop', label: 'Always in the loop', title: 'Told what you need to know, when you need it', summary: 'Updates, requests and things to confirm, with limits on how often and when you are bothered.' },
  { path: 'community', label: 'Community', title: 'Find your people', summary: 'Events, roommates and neighbours. Planned; nothing is posted about you without your say.' },
  { path: 'renew', label: 'Renew and move out', title: 'Stay, switch or go, without surprises', summary: 'Your offer, your roommates\' answers, your self-audit and your deposit work in the demonstration. No money moves.' },
  { path: 'guarantors', label: 'Parents and guarantors', title: 'What a guarantor will be able to see', summary: 'Planned, and described here only as a plan.' },
  { path: 'next', label: "What's Next", title: 'What is built, and what comes after', summary: 'Every idea is labelled Built, Partly built or Proposed against what the demonstration does today.' },
  { path: 'try', label: 'Try it', title: 'Meet six residents', summary: 'One resident for each phase of a lease. Pick one and look around.' },
  visionAppPage('Campus Living'),
  { path: 'architecture', label: 'Architecture', title: 'How it is built', summary: 'One platform, one API and one database, with an address space, install and audience of its own.', group: 'technical' },
  { path: 'trust', label: 'Trust', title: 'Words you can rely on', summary: 'What each page says is what it does. A page that is not built says so, and a notice is never taken as agreement.', group: 'technical' },
  { path: 'privacy', label: 'Privacy', title: 'Your information is yours', summary: 'What is kept, who can see it and what never leaves the app.', group: 'technical' },
  { path: 'status', label: 'Status', title: 'Honest about where it stands', summary: 'What works today, what is a preview and what is planned.', group: 'technical' },
] as const

export const LIVING_SITE: SiteConfig = {
  product: 'living', name: PRODUCTS.living.name, basePath: '/living/about', tagline: PRODUCTS.living.tagline, slogan: PRODUCTS.living.slogan,
  pages: LIVING_SITE_PAGES, endPath: 'try', groupLabel: 'For technical readers',
  signIn: { to: PRODUCTS.living.signInPath, label: 'Sign in to the demo' }, signedIn: { to: PRODUCTS.living.homePath, label: 'Open the app' },
  footer: { title: 'See it for yourself', lead: 'Six fictional residents, one for each phase of a lease. Pick one and look around.', tourLabel: 'Meet the residents' },
  note: 'Campus Living is a standalone demonstration. Every resident, building, unit and figure in it is fictional and synthetic, and it connects to no real company or system.',
}

export const livingPageFor = (path: string): SitePage | undefined => LIVING_SITE_PAGES.find((p) => p.path === path)

export type Availability = 'Working' | 'Preview' | 'Planned'

export interface Item { title: string; text: string; status: Availability }

/** The phase pages that work end to end (all six phases, CL8 to CL12). A gate checks this against `LivingStageCatalog.LivePages`. */
export const LIVE_ROUTES: readonly string[] = [
  '/living/pre-arrival/get-ready', '/living/pre-arrival/get-ready/documents', '/living/pre-arrival/get-ready/insurance',
  '/living/pre-arrival/arrival', '/living/pre-arrival/arrival/fast-pass', '/living/pre-arrival/arrival/parking', '/living/pre-arrival/arrival/countdown',
  '/living/move-in/inspect', '/living/move-in/settle-in', '/living/move-in/settle-in/pulse', '/living/move-in/access', '/living/move-in/access/contacts',
  '/living/daily/pay', '/living/daily/fix', '/living/daily/fix/track', '/living/daily/fix/rate', '/living/daily/building', '/living/daily/building/guests', '/living/daily/building/amenities',
  '/living/pre-arrival/roommates', '/living/pre-arrival/roommates/packing', '/living/community/roommates', '/living/community/roommates/chores', '/living/community/roommates/bills',
  '/living/community/events', '/living/community/neighbours', '/living/community/neighbours/board', '/living/community/neighbours/clubs',
  '/living/renewal/offer', '/living/renewal/group', '/living/renewal/compare',
  '/living/move-out/checklist', '/living/move-out/deposit', '/living/move-out/deposit/forwarding',
  '/living/move-out/wrap-up', '/living/move-out/wrap-up/final-bills', '/living/move-out/wrap-up/farewell',
]

/** The pages drawn as read-only previews (none since CL12). A gate checks this against the server's catalogue. */
export const PREVIEW_ROUTES: readonly string[] = []

/** The counts quoted on the Status page; a gate checks them against LivingStageCatalog.cs. */
export const CATALOGUE_COUNTS = { phases: 6, tabs: 18, pages: 37, live: 37, previews: 0 } as const

/** What a visitor can do in the app today, apart from the phase pages. */
export const WORKING: readonly Item[] = [
  { title: 'Get ready for move-in', text: 'A checklist with progress, documents and signatures handed off to a stand-in portal, and insurance and guarantor status by reference code. Nothing is signed or paid here.', status: 'Working' },
  { title: 'Book your arrival', text: 'Pick a move-in hour with room left, get a fast-pass code for the front desk and a loading-zone window, and count the days.', status: 'Working' },
  { title: 'Inspect your home', text: 'Go room by room, mark what needs attention, pick a sample photo and submit. The photo picker is a short list of samples: nothing is uploaded.', status: 'Working' },
  { title: 'Your first 48 hours', text: 'A short guide, a simulated door-access status, building contacts and the Settled in? check-in.', status: 'Working' },
  { title: 'Your daily routine', text: 'See what you owe and each charge in plain words, report a problem and follow the repair, rate it, collect parcels with a pickup code, make guest passes and book the study room or gym. Nothing is paid, and a guest pass is a code, not a key.', status: 'Working' },
  { title: 'Your household', text: 'Meet the roommates who chose to share a first name, a short intro and a few interests, write a household agreement that everyone confirms, and see whose turn each chore is. It is your household\'s own understanding, not part of anyone\'s lease, and the chore rota is not checked or scored.', status: 'Working' },
  { title: 'Community life', text: 'See events at your building and take a place with any dietary needs, which only you and the host see; read building announcements; add to a board for lost and found, swaps and questions that the property team checks first and neighbours can report; join clubs; claim what to bring from a shared packing list; and keep track of shared bills with an equal split and a short list of who pays whom. Nothing is collected: the bill split is only a record, and neighbours are never named.', status: 'Working' },
  { title: 'Your renewal', text: 'See your offer with the date it closes and the lower early rate, compare staying, transferring, upgrading and moving out, say which you intend, and see who in your household has answered but never what they said. Nothing is signed or paid, and you can change your answer until the offer closes.', status: 'Working' },
  { title: 'Moving out', text: 'Work through a self-audit with estimated charges, book your inspection and key return, follow your deposit with each deduction explained and confirm or dispute it, save a forwarding address, and see drop-off points and the accounts to close. No money moves and no door is involved.', status: 'Working' },
  { title: 'Sign in as one of six residents', text: 'Each is at a different point of the lease, so each sees a different set of tabs.', status: 'Working' },
  { title: 'Navigation that follows your phase', text: 'The server decides which tabs and pages you have from where you are in your lease. A phone shows at most five tabs.', status: 'Working' },
  { title: 'Home and Me', text: 'Home shows where you are and what is next. Me holds your details, settings and a way to replay your introduction.', status: 'Working' },
  { title: 'A welcome for each phase', text: 'The first time you reach a phase, Hudson introduces it. Replay it from Me whenever you like.', status: 'Working' },
  { title: 'Ask the office', text: 'On Me, pick what you need, add an optional short note and send it. Arriving as planned, asking to cancel, roommate preferences, a room change, parking, pet, furniture or storage, an accommodation, a lockout or a lost fob. Each shows as Waiting or Handled.', status: 'Working' },
  { title: 'Updates', text: 'Notices, status updates, requests, things to confirm and short check-ins, with the ones that need you first.', status: 'Working' },
  { title: 'How you are told', text: 'Choose which kinds of message reach you and how, and when to be left alone. Nothing is actually sent; a log shows what would have been.', status: 'Working' },
  { title: 'Three themes, text size and reduced motion', text: 'Light, dark and high contrast, a text size you choose and motion you can switch off.', status: 'Working' },
  { title: 'Move to the next phase', text: 'A demonstration button that moves a resident on a phase, so you can see the whole journey without waiting for a calendar.', status: 'Working' },
]

export const PHASE_ITEMS = 'The pages of all six phases work in the demonstration, on fictional data. Nothing is paid, signed or unlocked, and keys and refunds are simulated.'

/* ---------- Overview ---------- */

export const OVERVIEW_POINTS: readonly { title: string; text: string }[] = [
  { title: 'Tap', text: 'The thing you came for is one tap from the front: what you owe, what is waiting, what to do next.' },
  { title: 'Solve', text: 'Report a problem, answer a request or confirm a notice, and see where it stands. No chasing.' },
  { title: 'Relax', text: 'The app tells you what matters and keeps the rest quiet, with limits on how often and when it bothers you.' },
]

export const OVERVIEW_FAQ: readonly { q: string; a: string }[] = [
  { q: 'Is this a real building or a real company?', a: 'No. Campus Living is a demonstration. Every resident, building and figure is made up, and it connects to nothing real.' },
  { q: 'Can I pay rent or sign a document in it?', a: 'Not yet. Paying and signing are planned, and the plan is to hand you to the building\'s own payment and signing providers: the app never takes your card or replaces a signature.' },
  { q: 'How is it different from Campus Insights?', a: 'Campus Insights is for the people who run the portfolio. Campus Living is for the people who live in it. They share one app and one set of rules about who may see what, and a resident account cannot open the staff side.' },
  { q: 'Who is Hudson?', a: 'Hudson is the building\'s companion. Hudson appears in introductions, tips and empty pages, and answers questions about how the app works from its own help text, without looking at your account.' },
]

/* ---------- Always in the loop ---------- */

export const TOUCHPOINT_KINDS: readonly { kind: string; text: string }[] = [
  { kind: 'Notice', text: 'Something to know. Opening it never counts as agreeing to anything.' },
  { kind: 'Status update', text: 'Where something you asked for has got to.' },
  { kind: 'Request', text: 'The building needs something from you, such as a document or a time slot, by a date.' },
  { kind: 'Thing to confirm', text: 'A statement you read and agree to, or tell the building you do not.' },
  { kind: 'Check-in', text: 'A short question about how things are going. You can skip it.' },
]

export const ACK_RULES: readonly string[] = [
  'You confirm by ticking a box that says what you are confirming. Opening the item is never enough.',
  'The wording you confirmed is recorded with its version, so there is no doubt later about what you agreed to.',
  'If you do not agree you can say so and give a reason. The item stays open until the building has answered.',
  'Silence is never agreement: an item that is not answered expires and is shown as expired, not as accepted.',
]

export interface Channel { label: string; real: boolean }

export const NOTIFICATION_CATEGORIES: readonly { label: string; text: string }[] = [
  { label: 'Urgent', text: 'Safety and service interruptions. Always reach you, even in quiet hours, and cannot be switched off.' },
  { label: 'Service', text: 'Updates on repairs, packages and your deposit.' },
  { label: 'Things to do', text: 'Requests and confirmations with a due date.' },
  { label: 'Community', text: 'Events and building news. At most three a week reach your phone or email.' },
  { label: 'Offers', text: 'Offers from the building. Off until you turn them on, and at most one a week.' },
]

export const CHANNELS: readonly Channel[] = [
  { label: 'In the app', real: true }, { label: 'Push', real: false }, { label: 'Text message', real: false }, { label: 'Email', real: false },
]

export const QUIET_HOURS = { start: '22:00', end: '07:00' } as const

/* ---------- The deeper pages ---------- */

export const FIX_STEPS: readonly Item[] = [
  { title: 'Tell us what is wrong', text: 'Pick what it is, add a photo and say whether we may come in when you are out. The photo is a sample you pick.', status: 'Working' },
  { title: 'Follow it', text: 'See each step from received to done, like a delivery, with the time you can expect someone.', status: 'Working' },
  { title: 'Say how it went', text: 'A tap to rate the repair, with a private follow-up note when it went badly.', status: 'Working' },
]

export const COMMUNITY_ITEMS: readonly Item[] = [
  { title: 'Events and replies', text: 'Events in your building, answered with one tap and any dietary needs only you and the host can see. Events on campus are not shown yet.', status: 'Working' },
  { title: 'Roommate agreement, chores and bills', text: 'Written together, so the shared home runs without arguments. The bill split is only a record: nothing is collected.', status: 'Working' },
  { title: 'Announcements, noticeboard and clubs', text: 'News from the building, a board for lost and found, swaps and questions that the property team checks first, and clubs to join.', status: 'Working' },
  { title: 'Quiet-hours ping and mediation', text: 'An anonymous way to ask a neighbour for quiet or for help. Not built until the rule for who can be told is chosen.', status: 'Planned' },
]

export const RENEW_ITEMS: readonly Item[] = [
  { title: 'Your offer', text: 'In plain words, with the date it closes, the lower early rate and a way to say what you intend. It signs nothing.', status: 'Working' },
  { title: 'Your roommates\' answers', text: 'See who in your household has answered, never what they answered or why.', status: 'Working' },
  { title: 'Stay, transfer or upgrade', text: 'Compare staying, moving to another home, upgrading and leaving, side by side with today\'s rent.', status: 'Working' },
  { title: 'Checklist and deposit tracker', text: 'A self-audit before you leave, then your deposit followed from move-out to a simulated refund, with a way to dispute a deduction.', status: 'Working' },
]

export const GUARANTOR_ITEMS: readonly Item[] = [
  { title: 'Sign a guarantee', text: 'Sign through the building\'s own provider, without making an account you do not want.', status: 'Planned' },
  { title: 'See only what a guarantor needs', text: 'Whether the guarantee is in place and whether rent is up to date. Not messages, repairs or anything else about daily life.', status: 'Planned' },
  { title: 'The resident decides', text: 'A resident chooses whether a guarantor sees anything beyond the guarantee itself.', status: 'Planned' },
]

/* ---------- Privacy ---------- */

export const PRIVACY_POINTS: readonly { title: string; text: string }[] = [
  { title: 'What you ask is for the office', text: 'Something you ask from Me goes to the staff review that handles it, with your lease code and your note. The audit log keeps the kind of request only, never your note.' },
  { title: 'Accommodation requests are restricted', text: 'Only people with a separate accommodation permission can read them, nothing about them is posted to Slack, and the form asks you not to include medical details.' },
  { title: 'Your own page is yours alone', text: 'The server decides what you can see, from who you are signed in as. Changing an address in the browser shows you nothing more.' },
  { title: 'Two separate apps', text: 'A resident account cannot open Campus Insights, and a staff account cannot open Campus Living. The server turns each away, not just the screen.' },
  { title: 'No card numbers, no signatures', text: 'Campus Living will hand you to the building\'s payment and signing providers. It never takes your card details.' },
  { title: 'Names stay out of the numbers', text: 'The staff side of the demonstration shows residents as codes and units, never names.' },
  { title: 'Nothing is sent', text: 'Push, text message and email are simulated. A log shows what would have been sent, and nothing leaves the app.' },
  { title: 'Your copy', text: 'Privacy and my data, under Me, gives you your own record as a file the server builds. It leaves out codes that open things and says nothing about anyone else.' },
  { title: 'On this device', text: 'Only your display settings, which introductions and tips you have seen, your Home arrangement and your sign-in session are kept on the device. Reset Demonstration on the sign-in page clears them.' },
]

/* ---------- Ask the office (industry expansion) ---------- */

export interface AskOption { label: string; choices: readonly string[]; goesTo: string; note: string }

/** The eight things a resident can ask from Me. A gate checks the labels and their reviews against AskCatalog.cs. */
export const ASK_OPTIONS: readonly AskOption[] = [
  { label: 'I am arriving as planned', choices: [], goesTo: 'Lease changes', note: 'Tells the office you still plan to arrive.' },
  { label: 'Ask to cancel my lease', choices: ['Transferring school', 'Personal', 'Financial', 'Other'], goesTo: 'Lease changes', note: 'A request only. Your lease does not change until the office acts.' },
  { label: 'My roommate preferences', choices: ['Quiet', 'Social', 'Early riser', 'Night owl'], goesTo: 'Room assignment', note: 'A preference for matching, not a promise of a match.' },
  { label: 'Ask to change room', choices: ['Noise', 'Roommate', 'Accessibility', 'Other'], goesTo: 'Room assignment', note: 'Says why you would like to move.' },
  { label: 'Ask for parking, a pet, furniture or storage', choices: ['Parking', 'Pet', 'Furniture', 'Storage'], goesTo: 'Add-on revenue', note: 'A request or a place in line. Nothing is charged here.' },
  { label: 'Ask for an accommodation', choices: ['Ground floor', 'Accessible room', 'Assistance animal', 'Other'], goesTo: 'Accommodation requests', note: 'Do not include medical details. A person will contact you.' },
  { label: 'I am locked out', choices: [], goesTo: 'Access, keys and site security', note: 'Records the lockout. It does not send anyone or open a door.' },
  { label: 'I lost my key or fob', choices: [], goesTo: 'Access, keys and site security', note: 'Records the loss. It does not cancel or issue a fob.' },
]

export const ASK_STEPS: readonly { title: string; text: string }[] = [
  { title: 'Open Me', text: 'Choose Me in Campus Living and find Ask the office. The server says what can be asked.' },
  { title: 'Pick and send', text: 'Choose what you need and which kind, add up to 300 characters if it helps, then press Send.' },
  { title: 'See where it stands', text: 'Your list shows each request as Waiting or Handled, with what you chose.' },
  { title: 'A person acts', text: 'It appears in the matching Campus Insights review. Nothing changes until someone there does something about it.' },
]

export const ASK_SCENARIOS: readonly { who: string; steps: readonly string[] }[] = [
  { who: 'Before you move in', steps: ['Say you are arriving as planned, so the office knows to expect you.', 'Set a roommate preference such as Quiet or Early riser.', 'Ask for parking or a storage unit, or a place in line.', 'Need a ground-floor or accessible room? Ask for an accommodation.'] },
  { who: 'While you live here', steps: ['Locked out? Report it from Me, and use the building contacts if you need someone now.', 'Lost your fob? Report it so the office knows.', 'Ask to change room and say why: noise, a roommate or accessibility.', 'Ask to add a pet or furniture.'] },
  { who: 'If plans change', steps: ['Ask to cancel and pick a reason.', 'Watch the request: Waiting until the office has acted, then Handled.', 'Your lease is unchanged until the office tells you otherwise.'] },
]

export const ASK_RULES: readonly string[] = [
  'One open request of each kind at a time. A second one says you have already asked.',
  'Sending a request changes nothing by itself: not your lease, your room, your bill or a door.',
  'A note is optional and at most 300 characters.',
  'No payment is taken and no price is quoted here.',
]

export const ACCESS_ASKS: readonly Item[] = [
  { title: 'Ground floor, accessible room or assistance animal', text: 'Pick one, or Other. The office records where the request is and what is due. The demonstration makes no decision for you and does not promise one.', status: 'Working' },
  { title: 'Locked out', text: 'Tell the office from Me. It is a record in the access review, not a dispatch: for an emergency use the building contacts or emergency services.', status: 'Working' },
  { title: 'Lost key or fob', text: 'Report it from Me. No fob is cancelled or issued by the app, and no door credential exists here.', status: 'Working' },
  { title: 'Front desk records a lockout', text: 'The desk entering a lockout for a resident who comes in. Not built.', status: 'Planned' },
]

export const ACCESS_PRIVACY: readonly string[] = [
  'Do not put medical details in the form. A person will contact you.',
  'Accommodation records sit behind their own permission and send nothing to Slack.',
  'The audit log holds the kind of request, never your words.',
  'No automated rule reads the accommodation records.',
]

export const ACCESS_FAQ: readonly { q: string; a: string }[] = [
  { q: 'Does asking mean it is approved?', a: 'No. It records that you asked. A person looks at it, and the app promises no outcome or date.' },
  { q: 'Will someone come if I report a lockout?', a: 'The report does not send anyone. Use the building contacts, and in an emergency call emergency services.' },
  { q: 'Do I have to say why I need an accommodation?', a: 'No. Choose the kind and leave medical details out. A person follows up.' },
]
