import type { ProductId } from '../../../../shared/product/product'
import { EXTENDED_NEXT } from './extended'

/**
 * What's Next for Campus Living, Family, Crew, Leasing and Connect, as data (Campus Insights has its own in `about/domain/next.ts`). Each item carries a Build label that says what
 * the demonstration does today: Built (open it now), Partly built (part works; the note says which part and what is missing) or Proposed (an idea; nothing of it exists).
 * Sources are docs/campus-living-plan.md and docs/Campus_Ecosystem_Constituent_Audience_Expansion_Proposal.md, kept to what is public and generic. `next.test.ts` keeps the
 * labels honest. Never name a real company or person here.
 */

export type Build = 'Built' | 'Partly built' | 'Proposed'
export const BUILD_LABELS: readonly Build[] = ['Built', 'Partly built', 'Proposed']

export interface NextItem {
  title: string
  status: Build
  text: string
  /** What the demonstration does today (empty for Proposed). */
  today: string
  /** What is still missing (empty for Built). */
  missing: string
}

export interface Horizon { id: string; title: string; lead: string; items: readonly NextItem[] }

export interface NextPlan {
  /** The banner's one-line summary. */
  summary: string
  /** What shapes the order of the work. */
  principle: string
  horizons: readonly Horizon[]
  /** What the plan will not do, whatever the order. */
  boundaries: readonly string[]
}

export type NextProduct = Exclude<ProductId, 'insights'>

export const buildCounts = (plan: NextPlan): Record<Build, number> => {
  const n: Record<Build, number> = { Built: 0, 'Partly built': 0, Proposed: 0 }
  for (const h of plan.horizons) for (const i of h.items) n[i.status] += 1
  return n
}

const item = (title: string, status: Build, text: string, today: string, missing: string): NextItem => ({ title, status, text, today, missing })

export const NEXT_PLANS: Readonly<Record<NextProduct, NextPlan>> = {
  ...EXTENDED_NEXT,
  living: {
    summary: 'What is built across the six phases of a lease, what you can now ask the office and what comes next.',
    principle: 'The order follows the lease, then closing the loop with the people who act on what residents say.',
    horizons: [
      { id: 'now', title: 'Closest: finishing the lease', lead: 'All six phases now work. This is what has joined them and what is still partial.', items: [
        item('Ask the office', 'Built', 'Confirm arrival, ask to cancel, set roommate preferences, ask to change room or for parking, a pet, furniture or storage, request an accommodation, or report a lockout or a lost fob.', 'One form on Me, with each request shown as Waiting or Handled and sent to the matching Campus Insights review.', ''),
        item('Renewal offer and answers', 'Built', 'See your offer, your roommates\' answers and what each choice means before you decide.', 'Your offer with its closing date, four choices side by side, your answer and who in your household has answered.', ''),
        item('Move-out checklist and deposit', 'Built', 'A checklist for handing back the keys and a plain explanation of the deposit.', 'A self-audit, booking the inspection and key return, and a deposit with each deduction explained, on simulated money.', ''),
        item('Staff side of community', 'Partly built', 'Property staff add events and announcements, and moderate the board.', 'Residents read events, post to a moderated board and join clubs; a community manager adds events and decides building announcements on the team pages; a demonstration control approves a resident\'s own post.', 'Staff moderation of the board and adding events from Campus Insights are not built.'),
      ] },
      { id: 'next', title: 'Next: closing the loop with staff', lead: 'Everything a resident tells the building should reach the people who can act on it.', items: [
        item('Updates and requests staff can answer', 'Partly built', 'What a resident asks and acknowledges reaches the right team, and replies come back.', 'Residents get updates, acknowledge with an explicit tick and track repairs; staff can send a template broadcast, and more than three residents needs a second person.', 'Reminder and expiry jobs and extension approval are not built.'),
        item('Front desk lockout entry', 'Proposed', 'The desk records a lockout for a resident who comes in person.', '', 'Residents report lockouts from Me today.'),
        item('Conduct notice to a resident', 'Proposed', 'Tell a resident about a conduct matter through a careful, private notice.', '', 'No conduct notice reaches a resident today.'),
        item('Mediation and quiet-hours ping', 'Proposed', 'An anonymous nudge about noise and a path to mediation between roommates.', '', 'Nothing of it exists. It needs privacy review before anything is built.'),
        item('Pass and key codes as QR', 'Proposed', 'Fast-pass and guest codes drawn as a QR code.', '', 'Today each is a plain code shown on screen.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Ideas with no phase of their own yet.', items: [
        item('Hudson as a conversation', 'Proposed', 'Ask in your own words and get a governed answer, with a person offered.', '', 'Hudson answers from fixed help text today; there is no open conversation.'),
        item('Real documents and photos', 'Proposed', 'Upload a photo or a document, not a sample code or a reference.', '', 'Everything is a code or a reference in the demonstration.'),
        item('Real connections to systems of record', 'Proposed', 'Pay, sign and book through the property\'s own systems.', '', 'Every connection is simulated, and nothing moves money.'),
      ] },
    ],
    boundaries: ['Silence is never taken as agreement.', 'Nothing is sent from the demonstration.', 'Mycroft and the Insights assistant are not part of Campus Living.'],
  },

  family: {
    summary: 'What a guarantor, payer or emergency contact can do today, and what is proposed next.',
    principle: 'The order follows the proposal: invitation and activation first, then tasks, then money and move-in, with deeper sharing last and only after a privacy review.',
    horizons: [
      { id: 'now', title: 'Closest: reviewing what you send', lead: 'The part of the loop where staff answer a guarantor.', items: [
        item('Review of proof', 'Proposed', 'A property employee accepts or returns the proof a guarantor sends.', '', 'A status and a reference code are shown, and nothing reviews them.'),
        item('Autopay', 'Partly built', 'Set up or manage autopay only where a payment mandate allows it.', 'An authorized payer sets up an autopay record with a limit and an end date, and can end it.', 'No mandate or payment system is connected, and nothing is collected.'),
        item('Plain-words statements', 'Proposed', 'Explain each line of a statement without making a second ledger.', '', 'A charge shows its status and due date only.'),
      ] },
      { id: 'next', title: 'Next', lead: 'Things the proposal puts after the first pilot.', items: [
        item('Real e-signature', 'Partly built', 'Sign a guaranty, addendum or renewal in the approved signing system, only as a named signer.', 'A simulated dialog records a signature for a named signer.', 'No signing service is connected.'),
        item('Separate notification channels', 'Partly built', 'Choose email, text or in-app for each kind.', 'You choose by kind, an emergency contact hears emergencies only, and a delivery log is worked out.', 'Nothing is sent on any channel.'),
        item('Moving between relationships', 'Proposed', 'One person who is a guarantor for one resident and a payer for another sees both in one place.', '', 'One sign-in has one relationship today.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Only after resident research and a privacy review.', items: [
        item('Resident-shared move-in status', 'Proposed', 'A resident chooses to share a move-in appointment or status with you.', '', 'This is a recorded decision: nothing about the resident is shared by default.'),
        item('Real payment and document systems', 'Proposed', 'Connect to the property\'s own payment and document systems.', '', 'Every connection is simulated.'),
      ] },
    ],
    boundaries: ['A relationship is the permission, enforced on the server.', 'No default access to the resident\'s maintenance, messages, community or settings.', 'No card or bank detail is ever entered in the app.'],
  },

  crew: {
    summary: 'What vendors and turn crews can do today, and what is proposed next.',
    principle: 'The order follows the proposal: identity and the queue first, then field work and review, with access and money last because they carry the most risk.',
    horizons: [
      { id: 'done', title: 'Just added', lead: 'What the crew can now tell the office.', items: [
        item('Unit records from a job', 'Built', 'Say a unit was treated, needs a replacement, had a part used or a door repaired.', 'A Record on unit button on an accepted job; the office sees it in the matching review and closes it.', ''),
        item('Unit checks on site', 'Built', 'Pest, water and unit inspection checks, answered item by item.', 'The assigned person records them on the visit page after arriving, as codes only.', ''),
        item('Punch items for openings', 'Proposed', 'Work a new building\'s punch items from Crew.', '', 'The opening programme holds weekly punch counts only, with no items to close.'),
      ] },
      { id: 'now', title: 'Closest: access and money', lead: 'The last two steps of the loop, held back on purpose.', items: [
        item('Door and access credentials', 'Proposed', 'A time-bound credential for one unit and one window that expires after the work.', '', 'No credential is issued; access is arranged outside the app.'),
        item('Invoices and payment status', 'Proposed', 'Submit an invoice against approved work and follow it to payment.', '', 'Nothing here authorizes a posting or a payment, and submitting an invoice would never approve it.'),
      ] },
      { id: 'next', title: 'Next', lead: 'Making the field work and review sturdier.', items: [
        item('Real photo evidence', 'Partly built', 'Before and after pictures with the visit.', 'Evidence is one of five sample picture codes and the page checks it is complete.', 'No file is uploaded or stored.'),
        item('Resident confirmation', 'Proposed', 'The resident confirms the work, separately from the property\'s review.', '', 'Only the property reviews today.'),
        item('Vendor categories and operating models', 'Partly built', 'Different categories (a trade, a turn crew, a specialist) with their own rules.', 'Companies carry categories and coverage, and turn crews have a batch model.', 'Category-specific rules and approval paths are not built.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Ideas that need an integration first.', items: [
        item('Hudson-assisted exception review', 'Proposed', 'A governed assistant helps a manager review exceptions in vendor work.', '', 'Hudson has no exception review today; Crew has a named slot for it.'),
        item('Connection to work-order and accounts payable systems', 'Proposed', 'Status flows through the systems that own it.', '', 'Every connection is simulated, and Crew holds an overlay on a work order, not the work order.'),
      ] },
    ],
    boundaries: ['A vendor sees only its own company and jobs.', 'Scorecards name no worker.', 'No vendor action authorizes an accounting posting or a payment.'],
  },

  leasing: {
    summary: 'What a visitor or prospect can do today, and what is proposed next.',
    principle: 'The order follows the proposal: discovery, honest pricing, tours and answers first, the application hand-off after, and anything that needs a real system last.',
    horizons: [
      { id: 'now', title: 'Closest: more ways to look', lead: 'Helping someone decide before they apply.', items: [
        item('Roommate exploration', 'Proposed', 'See how sharing works and find people to share with.', '', 'Nothing of it exists.'),
        item('Self-guided tours', 'Proposed', 'Visit a property on your own, with a person as the fallback.', '', 'Tours are staffed only.'),
        item('Availability accuracy', 'Proposed', 'Check what a page said against what turned out to be true.', '', 'Nothing records the truth to check against, so the page says how recent a count is instead.'),
      ] },
      { id: 'next', title: 'Next', lead: 'Joining up with the rest of the platform.', items: [
        item('Application hand-off', 'Partly built', 'Move from saved places to an application and on to a lease.', 'A simulated application reports its status, and a signed lease issues a Campus Living invitation code.', 'No real application, screening or lease system is connected.'),
        item('Group and summer stays', 'Built', 'Ask for many beds at once.', 'A verified prospect or applicant sends the property, organisation, bed count and arrival date to the leasing team.', ''),
        item('Fees on the listing', 'Built', 'See the monthly fees every lease carries.', 'Listed on the property page, on top of rent, when recorded.', ''),
        item('Why leads are lost', 'Built', 'Record why a lead did not go ahead.', 'Six reasons on the consultant\'s next step page, counted in the Lead desk review.', ''),
        item('Staff funnel and follow-up', 'Built', 'The property team sees lead response, tour and application conversion and works their own queue.', 'Seven funnel measures, a work queue and recording a tour outcome in Campus Insights.', ''),
        item('A prospect assistant', 'Proposed', 'Ask in your own words and get an approved answer, with a person offered.', '', 'It has a named slot and stays off. Fourteen approved answers serve today.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Ideas with no phase yet.', items: [
        item('Real availability and rent feeds', 'Proposed', 'Counts and prices from the systems that own them.', '', 'Everything is a synthetic count with an as-of date.'),
        item('Photos and virtual tours', 'Proposed', 'See a property before you visit.', '', 'Pages are words and amenities only.'),
      ] },
    ],
    boundaries: ['Rent is the rate card, never an all-in price.', 'An unknown count is shown as unknown, never as zero.', 'No answer promises a price, discount or lease term.'],
  },

  connect: {
    summary: 'What university and partnership representatives can do today, and what is proposed next.',
    principle: 'The order follows the proposal: the agreement and aggregate reporting first, then obligations and evidence, with resident-level coordination never a default.',
    horizons: [
      { id: 'now', title: 'Closest: linking to results', lead: 'Connecting what is agreed to what happens.', items: [
        item('Link to project and asset results', 'Proposed', 'Show partnership performance beside the project or asset it relates to.', '', 'The two are not linked today.'),
        item('Scheduled reports', 'Partly built', 'Reports that arrive on a rhythm, with the evidence behind them.', 'Approved packages are listed and frozen when made.', 'Nothing is scheduled to a partner, and delivery is in the app only.'),
      ] },
      { id: 'next', title: 'Next', lead: 'Selected coordination, one agreement at a time.', items: [
        item('University calendar and resource feeds', 'Partly built', 'Official links and calendars kept current.', 'Approved https links are listed once a second person approves them.', 'No feed is connected, so a link is only as current as its last review.'),
        item('Relayed emergency notices', 'Partly built', 'Mirror an approved notice from its source with its source, time and freshness.', 'Staff relay a notice in the source\'s own words, and it is labelled current or earlier.', 'No source system is connected, and nobody is told a notice was delivered or read.'),
        item('Project milestones and decision log', 'Partly built', 'The schedule of an approved project and decisions at an agreed level.', 'Capital projects and gates exist for the property team.', 'A partner view of milestones and decisions is not built.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Only when an agreement and an owner justify it.', items: [
        item('Separately approved data sharing', 'Proposed', 'A narrow, resident-level workflow with purpose, scope, retention and audit.', '', 'Not part of Connect by default, and not on any near plan.'),
        item('More partner types', 'Proposed', 'Other kinds of partner beyond a university.', '', 'Agreements today are between Campus and a university.'),
      ] },
    ],
    boundaries: ['Nothing resident-level ever reaches a partner by default.', 'A package is visible only after someone other than its author approved it.', 'A university\'s own systems stay the authority for its own records.'],
  },
}
