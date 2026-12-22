import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const LIVING_PLAN: AppPlan = {
  headline: 'Hudson grows from a help page into a resident concierge',
  lead: 'Residents do not want a tool to manage. They want the sink fixed, the parcel found and move-in to go smoothly. The proposal lets Hudson understand what they mean and get them there.',
  why: [
    'Most resident effort is spent finding the right place to ask. A leak is reported as “the thing under the sink”, a parcel question arrives at the front desk and a move-out worry surfaces too late to fix. Each creates a second and third contact. Understanding plain language at the start, and asking the right follow-up, removes much of that.',
    'A home is also private. Residents must never feel watched. So the intelligence here works only on the resident’s own records and their property’s approved guidance, keeps resident data out of everything else, and treats anything urgent as a matter for people, immediately.',
  ],
  tailored: cards([
    ['Follows the lease', 'What Hudson offers changes with the phase: readiness before arrival, inspection at move-in, renewal and deposit later.'],
    ['Only your own', 'It can see your requests, your tasks and your building’s notices. Never a neighbour’s, never a roommate’s private items.'],
    ['Safety goes straight to people', 'Words suggesting danger show emergency instructions and the on-call path at once, without waiting for a tidy form.'],
    ['Warm, brief and plain', 'A friendly voice that says what happens next, and admits when it does not know.'],
    ['Aggregate only for trends', 'Feedback themes are summarized without names, and small groups are not reported.'],
  ]),
  moments: moments([
    ['A repair', 'A one-line request, then two calls to work out what and where.', 'Hudson asks two quick questions, fills the request properly, shows it for confirmation and lets the resident follow it.'],
    ['A repair that stalls', 'The resident chases, and each person they reach starts from zero.', 'Staff see the history and what was already promised, with a drafted, honest update.'],
    ['The week before arrival', 'A long checklist, mostly irrelevant, and a rush at the desk.', 'The three things that actually apply to this resident, in order, with help booking the arrival hour.'],
  ]),
  agents: [
    agent('hudson', 'Hudson, the Resident Concierge', 'Partly built', 'Answers everyday questions and takes you to the right place.', 'Residents', 'A question or a request for help.',
      ['Understands what you mean, even when you do not know the right words', 'Answers from your property’s approved guide', 'Starts the task or hands you to staff with the context'], 'An answer, a started task or a warm hand-off.', 'Handles routine steps', 'Speaks about another resident or invents a house rule.', 'Help at any hour and far fewer repeat questions.', 'Hudson offers fixed help text today. Understanding free questions is new.'),
    agent('intake', 'Repair Intake Helper', 'Proposed', 'Turns “it’s broken” into a request a technician can act on.', 'Residents and maintenance teams', 'A repair is started or described.',
      ['Asks short, specific follow-ups', 'Suggests a category and summarizes symptoms', 'Spots words that suggest urgency and escalates to a person'], 'A complete request for the resident to confirm.', 'Handles routine steps', 'Diagnoses a hazard or decides an emergency is safe.', 'Right technician, right part, fewer return visits.', 'Repair requests, tracking and rating work today with fixed fields.'),
    agent('recovery', 'Service Recovery Partner', 'Proposed', 'Notices a request that is stuck and helps put it right.', 'Residents and service managers', 'A request is late, reopened or repeatedly asked about.',
      ['Pulls together the timeline and what was said', 'Drafts an empathetic, factual update', 'Proposes an owner'], 'A recovery case and message draft.', 'Prepares for approval', 'Offers a credit or makes an exception.', 'Problems are recovered before they become complaints.', 'Requests carry status and history that this would build on.'),
    agent('moves', 'Move-In and Move-Out Guide', 'Partly built', 'Keeps arrivals and departures calm.', 'Residents and their households', 'A date approaches or a step changes.',
      ['Shows only the steps that apply', 'Explains the order and why it matters', 'Raises blockers to staff early'], 'A personal checklist and gentle reminders.', 'Handles routine steps', 'Promises a unit is ready before the record says so.', 'Smoother days for residents and shorter queues for staff.', 'Readiness, arrival booking, inspection, move-out checklist and deposit pages work today. Personal sequencing and reminders are new.'),
    agent('parcels', 'Parcel and Building Helper', 'Proposed', 'Answers “where is it?” and “why is the lift off?”', 'Residents', 'A parcel arrives, an outage starts or someone asks.',
      ['States current parcel, amenity and notice status', 'Explains what to do next', 'Opens a support case if something is wrong'], 'A short status and a next step.', 'Explains and drafts', 'Creates or shares an access code.', 'Fewer desk calls and less guesswork.', 'Parcels, amenity booking, guest passes and notices exist today.'),
    agent('themes', 'Community Experience Listener', 'Proposed', 'Finds what many residents are quietly telling you.', 'Community and property managers', 'A batch of feedback or a rising issue.',
      ['Groups comments into themes', 'Hides small groups and never profiles a person', 'Suggests one improvement to try'], 'A careful theme report with response rates.', 'Explains and drafts', 'Identifies or ranks individual residents.', 'Recurring annoyances get fixed before renewal time.', 'Pulse questions and ratings are collected today.'),
  ],
  connects: cards([
    ['From Leasing', 'Confirmed move-in details start the onboarding checklist.'],
    ['With Crew', 'A repair becomes a job, and verified completion comes back to the resident.'],
    ['With Family', 'Only what the resident shares, or the relationship allows, is visible to a parent or guarantor.'],
    ['To Insights', 'Anonymous service trends reach the property team.'],
  ]),
  never: ['Read or reveal another resident’s information', 'Take silence as agreement', 'Handle an emergency without sending people to real help', 'Decide money, compensation or lease matters', 'Profile behaviour, health or finances'],
  rollout: cards([
    ['1. Better answers', 'Hudson understands questions over approved guidance, with staff hand-off.'],
    ['2. Better requests', 'Repair intake with the urgent path tested first and hardest.'],
    ['3. Recovery and moves', 'Stalled-request recovery and personal move guidance.'],
    ['4. Listening', 'Aggregate themes, once enough feedback exists to protect anonymity.'],
  ]),
  measures: measures([
    ['Less effort', 'Contacts needed to resolve one issue', 'Wrong policy answers'],
    ['Faster repairs', 'Time to resolve and reopen rate', 'Missed urgent reports, which should be zero'],
    ['Happier stays', 'Resident ratings and renewal intent', 'Any disclosure of another person’s data'],
  ]),
  faq: faqs([
    ['Does Hudson listen to me?', 'Only to what you type to it, to answer you. It does not monitor your behaviour.'],
    ['Can I just talk to a person?', 'Always, and Hudson passes on what you said so you need not repeat it.'],
  ]),
}
