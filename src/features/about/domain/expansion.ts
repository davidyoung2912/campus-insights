/**
 * The words for the industry expansion (docs/industry-expansion-plan.md, V0 to V7), one page per part of the work. Same rule as content.ts: describe only what is built,
 * and never claim a cause or promise an outcome. What a row of a review offers is read from latest.ts (REVIEW_CARDS); gates/aboutExpansion.test.ts keeps the names,
 * planners, seasons, predictions and record kinds here in step with the server.
 */
import type { ChartKind } from '../../../shared/widgets/logic/chart'
import { REVIEW_CARDS } from './latest'
import type { IconName, Point } from './content'

export interface Area {
  id: string
  title: string
  icon: IconName
  /** Who the work is led by. */
  who: string
  /** How to get there in the app, as the menus name it. */
  where: string
  route?: string
  /** A made-up moment that shows why it matters. */
  scene: string
  see: readonly string[]
  act: readonly string[]
  /** What it will not do. */
  guard: string
  /** A sample from the chart gallery drawn live under the words. */
  chart?: ChartKind
  /** A second sample, where one shape does not say it all. */
  also?: ChartKind
}

export interface Topic {
  path: string
  label: string
  title: string
  summary: string
  kicker: string
  intro: string
  glance: readonly Point[]
  areas: readonly Area[]
}

/** An area that is one of the reviews: its title, what you see and what you can do come from the review's own card. */
function review(code: string, rest: { who: string; scene: string; more: readonly string[]; guard: string; chart?: ChartKind; also?: ChartKind }): Area {
  const card = REVIEW_CARDS.find((c) => c.code === code)
  if (!card) throw new Error(`no review card for ${code}`)
  return {
    id: code, title: card.title, icon: card.icon, where: `Me, then Reviews, then ${card.title}. It is also a quick task you can pin to Home.`, route: `/reviews/${code}`,
    who: rest.who, scene: rest.scene, see: [card.see, ...rest.more], act: card.act, guard: rest.guard, chart: rest.chart, also: rest.also,
  }
}

const WORK: Topic = {
  path: 'work-middle', label: 'Leasing Work', title: 'The work in the middle of the business', kicker: 'From first inquiry to the keys',
  summary: 'Seven places where leasing work is done, not only counted: leads, renewals, screening, changes, rooms, move days and summer.',
  intro: 'A dashboard can say a term is behind. These pages are where someone follows up the lead, makes the renewal offer, finds the bed and runs the arrival day.',
  glance: [
    { icon: 'marketing', title: 'Follow up', text: 'Who has waited longest for a reply, and why leads are lost.' },
    { icon: 'users', title: 'Keep residents', text: 'Offers, answers and the beds at risk before they are empty.' },
    { icon: 'shield', title: 'Sign safely', text: 'Checks and guarantors as codes, and leases that fall through.' },
    { icon: 'phone', title: 'Get them in', text: 'A bed for everyone signed and a move-in day that is planned.' },
  ],
  areas: [
    review('leads', { who: 'Leasing consultants and managers', scene: 'A property has a full inbox on Monday. The desk lists the inquiries that have waited longest, so the oldest is answered first.', more: ['Reply times and follow-up waiting, by property', 'Why leads are lost, as a reason code'], guard: 'It asks a property for follow-up. It does not send anything to a prospect.', chart: 'FUNNEL' }),
    review('renewals', { who: 'Leasing Operations, with property managers', scene: 'Weeks before the deadline, the desk shows the beds with no answer, so an offer can be sent or another price proposed while there is time.', more: ['Offer, answer and deadline for each expiring lease'], guard: 'A price outside the offer is proposed by one person and approved by another.', chart: 'SURVIVAL' }),
    review('screening', { who: 'Leasing, with Legal and Risk seeing escalations', scene: 'An application has sat for days waiting on one document. The list shows it, you ask for the document and record the result.', more: ['Checks still open, how long they have taken and what is flagged'], guard: 'Nobody is scored. Results are codes, and screening has its own permission.', chart: 'SANKEY' }),
    review('changes', { who: 'Leasing Manager before move-in, Property Manager for moves', scene: 'A signed resident asks to cancel. The case is recorded, a re-let is offered and the bed is reopened, with what was recovered kept beside it.', more: ['Cancellations, no-shows, transfers and early ends', 'Arrivals nobody has confirmed. Residents can confirm from their own app'], guard: 'A fee waiver is asked for by one person and decided by another.', chart: 'SURVIVAL' }),
    review('assignments', { who: 'Property managers, with Leasing Operations seeing fill', scene: 'Signed for fall but no bed yet: the list shows who, which units are part filled, and proposes one to accept.', more: ['Residents’ roommate preferences and room change requests'], guard: 'A proposed bed is only a proposal until you accept it.', chart: 'ROOMBOARD' }),
    review('movedays', { who: 'Property managers, with front desk and turn crews', scene: 'Saturday morning, 200 arrivals. You see the slots, the queue and the faults, open more slots and raise a fault to maintenance.', more: ['Arrivals against plan and readiness by property'], guard: 'Bookings made in Campus Living are not merged into this review.', chart: 'PUNCHCARD' }),
    review('shortstays', { who: 'Leasing, with partnership managers for partner blocks', scene: 'A summer programme wants a block of rooms in August. You quote it, ask for approval and flag it if it collides with the turn.', more: ['Revenue by source across summer and conference stays'], guard: 'A group block is approved by someone other than the person who asked.', chart: 'DONUT' }),
  ],
}

const MONEY: Topic = {
  path: 'money', label: 'Money', title: 'Money and protection', kicker: 'Earned, billed, held and at risk',
  summary: 'One ranked list of findings with money on them, then the pages that collect it: billing, deposits, payments, add-ons and fees.',
  intro: 'Revenue can be earned and never billed. A deposit can be held past its deadline. A fee can be missing from a listing. These pages find them, one line at a time, and keep the approval with a second person.',
  glance: [
    { icon: 'finance', title: 'Start at the board', text: 'The largest findings first, each with its basis. No total is taken across kinds.' },
    { icon: 'badge', title: 'Lease by lease', text: 'What each lease should have billed, and what it did.' },
    { icon: 'key', title: 'On the deadline', text: 'Deposits and returns with their dates in view.' },
    { icon: 'lock', title: 'Two people', text: 'Write-offs, waivers, prices and statements are approved by someone else.' },
  ],
  areas: [
    review('opportunities', { who: 'Executives and managers; you see only findings from reviews you may read', scene: 'You have an hour. The board puts the largest finding at the top, says whether it is owed once, missed monthly, an estimated saving or at risk, and opens the review that owns it.', more: ['What already has a record raised against it'], guard: 'A kind you may not read is absent, not zero. Overlapping kinds are never added together.', chart: 'PARETO' }),
    review('assurance', { who: 'Finance, with property managers correcting charges', scene: 'A concession was meant to end in August and is still running in October. The page shows the lease and offers to end it.', more: ['How many leases are clean, differ or are not yet checked'], guard: 'Back-billing and write-offs need approval. Nothing is charged by itself.', chart: 'WAFFLE' }),
    review('deposits', { who: 'Property managers, with Finance approving', scene: 'A move-out is four days from its return deadline. You build the statement from the charges, someone else approves it and the refund is recorded.', more: ['Late returns and open disputes. Residents can dispute a line from their app'], guard: 'Refunds are recorded, not paid: payments are simulated. Deadlines are tracked, not legal advice.', chart: 'HISTOGRAM' }),
    review('payments', { who: 'Finance, with property managers setting up plans', scene: 'Rent comes back on the first of the month around aid disbursement. You see the pattern, start an autopay drive and set a plan around the aid day.', more: ['Autopay take-up and returned payments'], guard: 'Payments are simulated. No card or bank details are held.', chart: 'CALENDAR' }),
    review('addons', { who: 'Property managers, with asset managers pricing', scene: 'Parking is full, one space is held by someone not being billed and four people wait. Send it for billing and offer the next space.', more: ['Revenue by property and kind, with what is held but unbilled'], guard: 'A new price is proposed by one person and approved by another.', chart: 'MARIMEKKO' }),
    review('fees', { who: 'Finance with Legal for the register, Marketing for listings', scene: 'A listing shows the rent but not a mandatory monthly fee. Record the check, and the public listing shows mandatory monthly fees beside the rent.', more: ['Advertised rent against total monthly cost'], guard: 'It tracks fees and checks; it does not give legal advice.' }),
  ],
}

const COSTS: Topic = {
  path: 'costs', label: 'Costs & Compliance', title: 'Costs, capital and compliance', kicker: 'The large bills and the dates that cannot slip',
  summary: 'Property tax, cash, deals, management agreements, energy, licences, emergencies, controls, supplies and new-building openings.',
  intro: 'Insurance and tax stay heavy, rules change and a new building has to open on its date. These pages keep each date, amount and piece of evidence where the person who answers for it can act.',
  glance: [
    { icon: 'finance', title: 'Cash and tax', text: 'What is due, what is short and which appeal window closes.' },
    { icon: 'asset', title: 'Deals and openings', text: 'What the decision or the date rests on.' },
    { icon: 'badge', title: 'Evidence', text: 'Filings, drills and control tests recorded with references.' },
    { icon: 'facilities', title: 'Supplies', text: 'Parts, turn materials and warranties before they stop work.' },
  ],
  areas: [
    review('tax', { who: 'Finance, with asset managers on appeals', scene: 'A new assessment arrives above budget with an appeal window open. Log the notice, weigh the appeal and propose it.', more: ['The budget gap the bill opens, and the accrual to update'], guard: 'Estimates of an appeal are estimates. Appeals are approved by a second person.', chart: 'TORNADO' }),
    review('cash', { who: 'Finance, with asset managers for reserves and hedges', scene: 'The weeks ahead show a dip before rent lands. You see the reserves against requirement and record a transfer for someone else to approve.', more: ['A rate cap expiring, ready for renewal'], guard: 'Transfers and draws are records. Nothing moves money.', chart: 'AREA' }),
    review('deals', { who: 'Asset managers, with development, finance and executives', scene: 'A target looks good at one cap rate and poor at another. The page shows the price per bed, the alternatives and what is still unchecked.', more: ['Diligence items and comparable sales on the campus record page'], guard: 'A committee submission needs a second person. Deals have their own permission.', chart: 'BUBBLE' }),
    review('agreements', { who: 'The COO, with investor reporting answering owners', scene: 'A service measure was missed and a fee deduction is proposed. Accept it or contest it, and answer the owner’s request.', more: ['Onboarding progress for new management'], guard: 'Owner requests are answered inside the app. Nothing is sent outside it.' }),
    review('energy', { who: 'Facilities, with asset managers on limits', scene: 'One building sits above its local energy limit. Plan a project, send it to capital and record the saving you can verify.', more: ['Filings due and waste'], guard: 'Penalty figures are estimates from stated rules.', chart: 'CONTROL' }),
    review('licences', { who: 'Legal, Risk and Compliance', scene: 'A certificate expires in three weeks and a rule has changed. Start the renewal, assess the change and sign off the property.', more: ['Training coverage by role'], guard: 'It tracks dates and evidence. It does not decide what the law requires.', chart: 'STATUS' }),
    review('emergencies', { who: 'Operations and facilities, with risk watching exposure', scene: 'After a storm you open the incident checklist, mark the buildings affected and relocate the beds they held.', more: ['Whether plans and drills are current'], guard: 'Never emergency dispatch. In an emergency, call the emergency services.' }),
    review('controls', { who: 'Finance tests and fixes, Legal and Risk signs off', scene: 'A test finds a gap at one property. Raise the finding, agree a fix, retest and let someone else sign it off.', more: ['Findings by age and risk'], guard: 'The signer is not the person who did the work.' }),
    review('supplychain', { who: 'Procurement and facilities', scene: 'Turn season is weeks away and a part is below its reorder level. Reorder it, or transfer it from a property that has spares.', more: ['Work orders waiting on parts. A crew technician can record a part used on a job'], guard: 'Counts and adjustments need a second person.', chart: 'BULLET' }),
    review('openings', { who: 'Development, with property teams accepting units', scene: 'Fall signings are in and the fire certificate is late. The page shows what the date depends on, declares it at risk and proposes where residents would go.', more: ['Punch items, units ready and signed beds at stake'], guard: 'At risk is declared by one person and agreed by another.', chart: 'CRITICALPATH' }),
  ],
}

const RESIDENTS: Topic = {
  path: 'residents', label: 'Residents & Buildings', title: 'Residents, buildings and how the company works', kicker: 'The resident’s year, and head office beside the sites',
  summary: 'Requests, condition, programmes, reputation, conduct, accommodations, networks, doors, shared services and the campus calendar.',
  intro: 'These pages sit between the resident, the building and head office. Restricted subjects stay restricted: counts above one property, no names in conduct and no suggestions on accommodations.',
  glance: [
    { icon: 'users', title: 'Hear residents', text: 'Requests claimed and answered, reviews replied to, programmes run.' },
    { icon: 'facilities', title: 'Keep buildings', text: 'Pests, water, networks, doors and fobs.' },
    { icon: 'lock', title: 'Handle with care', text: 'Conduct and accommodations have their own permissions.' },
    { icon: 'flow', title: 'Work across', text: 'Where work travels between head office and sites.' },
  ],
  areas: [
    review('requests', { who: 'Front desk and community managers, with facilities', scene: 'Questions arrive at night and pile up by morning. See when they come, claim one, escalate it or link it to a work order, and set after-hours cover.', more: ['First-reply time against target, by topic'], guard: 'Measures are about queues, not named people.', chart: 'HEATMAP' }),
    review('condition', { who: 'Facilities leaders, with procurement ordering', scene: 'The same leak keeps coming back in one unit. The page shows the repeat, holds the unit and records the clearance.', more: ['Furniture by unit and reports that are late'], guard: 'Field checks and reports use condition codes, not photos.', chart: 'STRIP' }),
    review('programmes', { who: 'Community managers and assistants', scene: 'A programme is well attended and over budget. Compare it with last year and decide to repeat or retire it.', more: ['Attendance by type and budget against spend'], guard: 'Attendance beside renewal is an association only, not a cause.' }),
    review('reputation', { who: 'Marketing and demand generation, with property managers', scene: 'A low public review about wifi is waiting. Assign a response, record it sent and open a recovery plan.', more: ['Themes and rating rank over time'], guard: 'Public review data is seeded and synthetic. Replies are recorded, not posted.', chart: 'BUMP' }),
    review('conduct', { who: 'Community managers, with Legal and property managers seeing counts', scene: 'Noise concerns cluster in one building on weekends. Log the code, record a notice and close with an outcome.', more: ['Quiet-hours timing and notice to outcome'], guard: 'No names. It never says why something happened.', chart: 'PUNCHCARD' }),
    review('accommodations', { who: 'Property managers, with Legal and Risk deciding', scene: 'A resident asks for a ground-floor room from their own app. It is acknowledged, its due date shows and a second person records the decision.', more: ['Days in each stage and what is due'], guard: 'It never suggests an outcome, and residents are asked to leave medical details out.', chart: 'BOXPLOT' }),
    review('network', { who: 'Facilities leaders, with procurement claiming credits', scene: 'The provider promises a speed the building does not get. Open a ticket, claim the service credit and plan the upgrade.', more: ['Uptime day by day and devices a bed'], guard: 'Figures are measured in the demonstration data, not from a real provider.', chart: 'UPTIME', also: 'HORIZON' }),
    review('access', { who: 'Property managers for keys, facilities for doors and patrols', scene: 'A resident reports a lost fob from their app. Deactivate the fob record, raise any fault and adjust patrol cover.', more: ['A plain site plan of faults and keys not returned'], guard: 'It records; it does not control real doors or cameras.', chart: 'SITEPLAN' }),
    review('sharedservices', { who: 'The COO, with regional managers', scene: 'One task type is done differently at every property. Move it to a central team on a few properties and set a service target.', more: ['Volume, time per step and cost to serve a bed'], guard: 'Teams, never people.', chart: 'SANKEY' }),
    review('campus', { who: 'Marketing analysts, partnership managers and property teams', scene: 'A football weekend and move-in fall together. Add the event, plan cover and check the university’s rule changes.', more: ['Admitted to housed, and shuttle and walk access'], guard: 'Area-level counts only, never individuals.', chart: 'TIMELINE' }),
  ],
}

const area = (a: Area): Area => a

const RECORDS: Topic = {
  path: 'records', label: 'Records & Why', title: 'One record, the whole story', kicker: 'Record pages, why NOI moved and benchmarks',
  summary: 'A page for a building, unit, lease or vendor, a tree that shows where NOI moved, and benchmarks across every property.',
  intro: 'Start from a figure or a name and follow it: what is held about one record, what is open on it, and where a budget difference sits.',
  glance: [
    { icon: 'layers', title: 'Nine kinds of page', text: 'Property, building, unit, lease, vendor, equipment, project, campus and deal.' },
    { icon: 'chart', title: 'Why NOI moved', text: 'Exact arithmetic from the total down to an account.' },
    { icon: 'finance', title: 'Benchmarks', text: 'One measure, every property, with last year beside it.' },
    { icon: 'bot', title: 'Search', text: 'Find these pages by name or code.' },
  ],
  areas: [
    area({ id: 'pages', title: 'Record pages', icon: 'layers', who: 'Anyone who may read that kind of record', where: 'Open a link in a list, or search a unit, lease, vendor, equipment, building, campus or deal.', route: '/search',
      scene: 'A resident reports a third leak in Unit 214. Its page shows the open work orders, past turns, field checks and leases on one screen, with a conversation at the foot.',
      see: ['Facts about the record and lists that link to more records', 'Open exceptions, actions and review records about it', 'Who handles it, from the duty holder of its property', 'A timeline and a conversation that stays with the record'],
      act: ['Jump from a building to its units, a unit to its leases, a property to its vendors', 'Put a question or a note where the next person will find it'],
      guard: 'A list you may not read is left out, so two people can see different pages. Addresses use public ids only.' }),
    area({ id: 'why', title: 'Why NOI moved', icon: 'finance', who: 'Finance, asset and regional managers', where: 'Finance, then Why NOI moved.', route: '/finance/why',
      scene: 'NOI is under budget. Open revenue, concessions or expenses, then the category, the property and the account, largest effect first.',
      see: ['A tree where the parts add up exactly to the part above', 'The role that owns each category', 'Related measures on a dashed line: related, not proven'],
      act: ['Ask at a property, so the question sits on the figure', 'Jump to the review that looks into that category'],
      guard: 'It states a measured difference from budget, never a cause. With no actual or no budget, the difference is unknown, not zero.', chart: 'METRICTREE', also: 'DIVERGING' }),
    area({ ...review('benchmarks', { who: 'Anyone with portfolio access', scene: 'Is one property’s NOI margin low, or is the region? Pick the measure and see the strip, the rank by month and the year before.', more: ['Physical occupancy, leased occupancy or NOI margin'], guard: 'Governed measures only, as ratios of sums.', chart: 'STRIP', also: 'DUMBBELL' }) }),
  ],
}

const PLANNERS: Topic = {
  path: 'planners', label: 'Planners & Field', title: 'Planners that propose, checks on the ground', kicker: 'A person edits and accepts',
  summary: 'Six planners draft a schedule or a choice, field mode records condition on a phone, and every exception suggests a plan.',
  intro: 'A planner is not an autopilot. It states its goal and limits, lists what it could not satisfy, lets you untick lines and saves only what you accept.',
  glance: [
    { icon: 'flow', title: 'Six planners', text: 'Rooms, turns, move weekend, technician day, capital and vendor award.' },
    { icon: 'phone', title: 'Field checks', text: 'Move-in, move-out, inspection, pest and water.' },
    { icon: 'actions', title: 'Suggested plans', text: 'One per kind of warning rule, for you to use or ignore.' },
    { icon: 'finance', title: 'Tools', text: 'Hold or sell, missed-date exposure, reorder point and total monthly cost.' },
  ],
  areas: [
    area({ id: 'rooms', title: 'Room assignment', icon: 'users', who: 'Property managers', where: 'Work, then Planners, then Room assignment.', route: '/planners', scene: 'Everyone signed for next fall needs a bed. The planner proposes one for each.', see: ['A proposed bed for each signed resident', 'Who could not be placed, listed above'], act: ['Untick lines you disagree with', 'Accept the rest'], guard: 'Nothing applies itself.', chart: 'ROOMBOARD' }),
    area({ id: 'turns', title: 'Turn schedule', icon: 'facilities', who: 'Facilities', where: 'Work, then Planners, then Turn schedule.', route: '/planners', scene: 'Say you have three crews. The planner orders unit turns against move-in dates and shows which cannot finish.', see: ['Turns in order across crews', 'What misses its date'], act: ['Change the number of crews and ask again', 'Accept the schedule'], guard: 'A proposal, not a promise that units will be ready.', chart: 'SCHEDULEBOARD' }),
    area({ id: 'movedays', title: 'Move weekend', icon: 'phone', who: 'Property managers', where: 'Work, then Planners, then Move weekend.', route: '/planners', scene: 'How many desk staff does each arrival slot need on the next move day?', see: ['Staff for each slot from the arrivals a person can take in an hour'], act: ['Change the arrivals a person can take', 'Accept the plan'], guard: 'The starting rate is untuned.' }),
    area({ id: 'technician', title: 'Technician day', icon: 'facilities', who: 'Facilities', where: 'Work, then Planners, then Technician day.', route: '/planners', scene: 'Open work, ordered by building so a technician is not crossing the site all day.', see: ['Open jobs grouped by building, with a limit a day'], act: ['Set jobs a day', 'Accept the order'], guard: 'Priority and safety calls remain a person’s judgement.' }),
    area({ id: 'capital', title: 'Capital allocation', icon: 'asset', who: 'Asset managers', where: 'Planners, from Finance or Work, then Capital allocation.', route: '/planners', scene: 'Set a budget and see which capital requests it would fund.', see: ['Requests funded and those left out'], act: ['Change the budget and ask again', 'Accept the choice'], guard: 'It does not approve any capital request. Approval stays in the capital review.' }),
    area({ id: 'vendor', title: 'Vendor award', icon: 'actions', who: 'Procurement', where: 'Work, then Planners, then Vendor award.', route: '/planners', scene: 'Several quotes sit against open work. The planner proposes a choice for you to check.', see: ['Quotes on open work and a proposed choice'], act: ['Untick a line', 'Accept the choice'], guard: 'Accepting saves a plan. It does not raise a purchase.' }),
    area({ id: 'field', title: 'Field mode', icon: 'phone', who: 'Property teams and crew technicians', where: 'Work, then Field checks. Crew technicians record pest, water and inspection checks on their own accepted job.', route: '/work/field',
      scene: 'A technician is in the unit. Answer each item Good, Worn, Damaged or Missing, or say Not checked, and the flagged items show on the unit’s record page and in Winston’s briefing.',
      see: ['Move-in, move-out, inspection, pest and water checklists', 'Which items were flagged'], act: ['Record a check on a phone', 'Raise the follow-up where it belongs'],
      guard: 'Codes only: no photos, files or free text, nothing about who lives there, and online only because nothing is cached.' }),
    area({ id: 'plans', title: 'Suggested plans on warnings', icon: 'actions', who: 'Whoever handles the exception', where: 'Work, then an exception.', route: '/work', scene: 'A warning opens with a suggested plan already written for its kind: steps, a likely owner and the measure to watch.', see: ['One plan per kind of warning rule'], act: ['Raise the action from the plan', 'Change anything before saving'], guard: 'A person confirms. Nothing is created on its own.' }),
  ],
}

const WORTH: Topic = {
  path: 'worth', label: 'Time & Worth', title: 'Where time goes, and what it was worth', kicker: 'Process and value, honestly',
  summary: 'Days by step and team, where work waits and comes back, and a record of what each finding came to in measured, estimated or not known.',
  intro: 'Two questions a reporting tool rarely answers: where does our time go, and did finding these things matter?',
  glance: [
    { icon: 'flow', title: 'Five paths', text: 'Lead to lease, unit turn, purchase, deposit return and approval.' },
    { icon: 'users', title: 'Teams, never people', text: 'No one is named or measured.' },
    { icon: 'finance', title: 'Three bases', text: 'Measured, estimated and not known, never added together.' },
    { icon: 'badge', title: 'Stated rules', text: 'Each figure says what it rests on.' },
  ],
  areas: [
    area({ id: 'process', title: 'Where time goes', icon: 'flow', who: 'Operations roles', where: 'Work, then Where time goes.', route: '/process', scene: 'Deposit returns take longer than anyone expects. The path shows the approval step waiting longest and how often it comes back.',
      see: ['Each step with its team and middle number of days', 'What is waiting now and the oldest of it', 'How often a step had to be done again', 'Before and after a recorded change, with case counts'],
      act: ['Choose one property to see its own paths', 'Read the step table behind the figures'],
      guard: 'Two figures with their counts, not the effect of the change. The history is synthetic.', chart: 'PROCESSMAP' }),
    area({ id: 'value', title: 'Value record', icon: 'finance', who: 'Executives and finance', where: 'Work, then Value record.', route: '/value', scene: 'A quarter later: of the findings on the board, which were acted on, and which stopped showing at the source?',
      see: ['Findings by the quarter they were first seen', 'Measured: no longer shown by the source after action', 'Estimated: a stated rule, written beside it', 'Not known: nothing is claimed'],
      act: ['Update the record to add new findings and judge changed ones', 'Open a finding to return to its review'],
      guard: 'Nothing is claimed for a finding nobody acted on, or that the source still shows.', chart: 'STACKED_BAR' }),
  ],
}

const REHEARSE: Topic = {
  path: 'rehearse', label: 'Rehearse & Predict', title: 'Rehearse, decide, predict and automate', kicker: 'Try it before it counts',
  summary: 'A simulated season that answers your choices, a decision lab, predictions that show their record and automations that only draft.',
  intro: 'The demonstration world can now answer you. Play weeks of a season, put figures on a decision, read predictions with their track record and let a rule draft the next step.',
  glance: [
    { icon: 'forecast', title: 'Five seasons', text: 'Lease-up crunch, storm week, turn weekend, rate shock and enrolment fall.' },
    { icon: 'badge', title: 'Decision lab', text: 'Figures on each option, compared with what happened.' },
    { icon: 'chart', title: 'Five predictions', text: 'Each shows how far off it was, or is withheld.' },
    { icon: 'bot', title: 'Automations', text: 'Draft an action and tell a role. Nothing more.' },
  ],
  areas: [
    area({ id: 'season', title: 'Simulated season', icon: 'forecast', who: 'The COO or data administrator starts, plays and resets it; managers and executives record choices', where: 'Work, then Season. Or from an open decision, Rehearse in a season.', route: '/season',
      scene: 'Demand for fall drops. You raise follow-up speed, hold rent, try a concession, play a week and compare with the path where nothing fell and nothing was done.',
      see: ['Signings, or work orders and turns, week by week', 'A banner on every screen while a season is held', 'A reset check that the data is as it was'],
      act: ['Choose a season and its properties', 'Set rent change, concession, follow-up speed, staff hours or outside crews', 'Play a week, end the season, reset'],
      guard: 'Rules of a demonstration, not a forecast of any market. It changes figures everyone sees until it is reset.', chart: 'LINE' }),
    area({ id: 'lab', title: 'Decision lab', icon: 'badge', who: 'Whoever asks for and answers a decision', where: 'Work, then Decisions.', route: '/work/decision-requests',
      scene: 'Two options for a rent change. Each carries figures and what they rest on. Later the actual is entered against the chosen option.',
      see: ['Up to four figures on each option, each with a basis', 'How projected compared with actual by kind of decision, never by person'],
      act: ['Ask for a decision with figures', 'Choose, then review against what was expected'],
      guard: 'A kind with fewer than three reviewed figures shows its count and no median.' }),
    area({ id: 'predictions', title: 'Predictions with a record', icon: 'chart', who: 'Leasing, facilities and finance by subject', where: 'Work, then Predictions.', route: '/predictions',
      scene: 'Will signed beds cancel before fall? The card says how often the method was tried on past data and how far off it was, before it shows a figure.',
      see: ['Signed beds that cancel before fall', 'Turns that finish late next month', 'Equipment repairs next half year', 'Renewal acceptance next fall', 'Net cash next week'],
      act: ['Read the record first', 'Open a card to see properties, highest first'],
      guard: 'Each figure is the mean of past values, nothing more. A method that was too far off is withheld. Never about an individual applicant or resident.', chart: 'RANGE' }),
    area({ id: 'automations', title: 'Automation builder', icon: 'bot', who: 'Operations leader, regional managers and data administrator', where: 'Work, then Automations.', route: '/work/automations',
      scene: 'When past-due balances cross the limit, draft a collections action with three steps and tell Finance. Dry run it first, then ask a colleague to switch it on.',
      see: ['When it happens, chosen from a fixed list of warnings and knock-on events', 'How often it would have fired in the last 90 days', 'Drafts waiting for you to decide'],
      act: ['Compose it, then dry run', 'Another person switches it on or off', 'Create the action from a draft, or set it aside'],
      guard: 'It only drafts an action and tells a role. It never creates, sends or changes anything else.' }),
    area({ id: 'winston', title: 'Winston plans the day and the rehearsal', icon: 'bot', who: 'Everyone with Winston', where: 'Winston, from the top bar of any page.', route: '/me/winston',
      scene: 'Ask Winston to plan my day, or say rehearse. He lists what needs you, or takes you to the season.',
      see: ['A briefing that includes board items at risk and flagged field checks', 'Page help for every review'], act: ['Ask to plan the day', 'Follow a step, then confirm it yourself'],
      guard: 'He reads only what you can see, and changes nothing until you confirm.' }),
  ],
}

export const TOPICS: readonly Topic[] = [WORK, MONEY, COSTS, RESIDENTS, RECORDS, PLANNERS, WORTH, REHEARSE]

export interface WalkStep { who: string; username: string; where: string; do: string; see: string }
export interface Walkthrough { id: string; title: string; problem: string; steps: readonly WalkStep[]; takeaway: string }

/** Follow one problem through the new pages. Each step is something the demonstration does; accounts are the sign-in personas. */
export const WALKTHROUGHS: readonly Walkthrough[] = [
  { id: 'slipped', title: 'Money that slipped', problem: 'A concession should have ended and did not.', takeaway: 'Found, fixed with a second person, then checked at the source.', steps: [
    { who: 'Finance', username: 'demo.cfo', where: 'Opportunity board', do: 'Open the largest finding and read its basis.', see: 'It names the review that owns it.' },
    { who: 'Finance', username: 'demo.cfo', where: 'Revenue assurance', do: 'Open the lease and ask to end the concession or back-bill.', see: 'The request waits for someone else.' },
    { who: 'Second approver', username: 'demo.regional.east', where: 'Work, Waiting for my approval', do: 'Approve or reject with the record in view.', see: 'The history keeps both names and the time.' },
    { who: 'Finance', username: 'demo.cfo', where: 'Work, Value record', do: 'Update the record.', see: 'Measured only if the source no longer shows it.' },
  ] },
  { id: 'bed', title: 'From an inquiry to a key', problem: 'A prospect has been waiting and fall is filling.', takeaway: 'The same person moves from lead to bed to arrival without leaving the app.', steps: [
    { who: 'Leasing manager', username: 'demo.leasing', where: 'Lead desk', do: 'Find who has waited longest and ask for follow-up.', see: 'Mark it done when answered.' },
    { who: 'Leasing manager', username: 'demo.leasing', where: 'Screening and guarantors', do: 'Ask for a missing document and record a result.', see: 'Flagged ones can be escalated.' },
    { who: 'Property manager', username: 'demo.pm.e001', where: 'Room assignment', do: 'Accept a proposed bed, or hold a unit.', see: 'Part-filled units stand out.' },
    { who: 'Property manager', username: 'demo.pm.e001', where: 'Move-in days', do: 'Open arrival slots and plan staffing.', see: 'Faults raised here reach maintenance.' },
    { who: 'Property manager', username: 'demo.pm.e001', where: 'Work, Field checks', do: 'Record a move-in check of the unit.', see: 'Flagged items show on the unit’s page.' },
  ] },
  { id: 'deposit', title: 'A deposit returned on time', problem: 'A return deadline is close and the path is slow.', takeaway: 'One deadline, then the whole path, to stop the next one being close.', steps: [
    { who: 'Property manager', username: 'demo.pm.e001', where: 'Security deposits', do: 'Build the statement from the deductions.', see: 'It waits for approval by someone else.' },
    { who: 'Second approver', username: 'demo.regional.east', where: 'Work, Waiting for my approval', do: 'Approve the statement.', see: 'The refund is then recorded.' },
    { who: 'Property manager', username: 'demo.pm.e001', where: 'Security deposits', do: 'Open and resolve a disputed line.', see: 'A resident can dispute a line from their own app.' },
    { who: 'Operations leader', username: 'demo.coo', where: 'Work, Where time goes', do: 'Open the deposit return path.', see: 'The step that waits longest and how often it comes back.' },
  ] },
  { id: 'noi', title: 'NOI fell: where, then what', problem: 'A region is under budget.', takeaway: 'Exact arithmetic to find it, a person to say why.', steps: [
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Finance, Why NOI moved', do: 'Open the largest part, level by level.', see: 'Related measures are dashed: not proven.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'A record page', do: 'Search the unit or vendor that the account points to.', see: 'Open items, history and who handles it.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Planners', do: 'Ask for a turn schedule with more crews.', see: 'What still cannot be met is listed.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work', do: 'Raise an action and watch a measure.', see: 'It is read again at 30 and 90 days.' },
  ] },
  { id: 'rehearse', title: 'Rehearse a rent change', problem: 'Should rent hold when demand softens?', takeaway: 'Try it in a season, record the figures, then check them.', steps: [
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Decisions', do: 'Ask for a decision with figures for each option.', see: 'Each figure states what it rests on.' },
    { who: 'Operations leader', username: 'demo.coo', where: 'Work, Season', do: 'Start a lease-up crunch on two properties.', see: 'A banner says a season is held.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Season', do: 'Set the rent change and concession.', see: 'A choice holds from the coming week until changed.' },
    { who: 'Operations leader', username: 'demo.coo', where: 'Work, Season', do: 'Play a few weeks.', see: 'The comparison with the seeded path.' },
    { who: 'Operations leader', username: 'demo.coo', where: 'Work, Season', do: 'Reset.', see: 'The data is checked to be as it was.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Predictions', do: 'Read the record for renewal acceptance.', see: 'A figure only if the method has earned one.' },
  ] },
  { id: 'auto', title: 'A warning that drafts its own next step', problem: 'The same past-due warning keeps being turned into the same action by hand.', takeaway: 'The rule drafts; a person creates.', steps: [
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Automations', do: 'Compose the trigger, action, checklist and role. Dry run it.', see: 'How often it would have fired in 90 days.' },
    { who: 'Operations leader', username: 'demo.coo', where: 'Work, Automations', do: 'Switch it on. The author cannot.', see: 'Drafts start to appear when the rules run.' },
    { who: 'Regional manager', username: 'demo.regional.east', where: 'Work, Automations', do: 'Create the action from a draft, or set it aside.', see: 'Nothing was created until you did.' },
  ] },
]

export const WALK_PATH = 'walkthroughs'

/** What the residents, prospects and crews can now do from their own apps. */
export const OUTSIDE_STEPS: readonly Point[] = [
  { icon: 'phone', title: 'Residents: Ask the office', text: 'On the Campus Living Me page: confirm arrival, ask to cancel, give roommate preferences, ask to change room, ask for parking, a pet, furniture or storage, ask for an accommodation, report a lockout or a lost fob.' },
  { icon: 'finance', title: 'Prospects: the whole monthly cost', text: 'The public listing shows mandatory monthly fees beside the rent.' },
  { icon: 'facilities', title: 'Crews: record what was used and seen', text: 'A technician records a part used or a door repaired on a job, and pest, water and inspection checks on their own accepted job.' },
]

/** Honest limits of this expansion, from the plans' records of what changed. */
export const EXPANSION_GAPS: readonly string[] = [
  'The notice to a resident about conduct, front desk lockout entry and a leasing manager’s fee waiver proposal are not built',
  'Count-only Slack digests, restricted threads and the move-day temporary channel are not built',
  'Arrival slots booked in Campus Living are not yet in the Insights move-in review',
  'Season rules, prediction limits and planner starting values are untuned',
]
