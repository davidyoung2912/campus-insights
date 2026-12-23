import type { Step } from './content'

/**
 * How one event travels across Campus One (industry expansion V2 to V4). Each step says only what that app does today; a step a person takes is a person's, and nothing
 * changes until someone there acts. src/gates/aboutSuite.test.ts holds the shape.
 */

export interface Journey {
  id: string
  /** The tab's short name. */
  label: string
  title: string
  lead: string
  steps: readonly (Step & { app: string })[]
  /** What the journey deliberately does not do. */
  limits: readonly string[]
}

export const JOURNEYS: readonly Journey[] = [
  { id: 'arrival', label: 'An arrival', title: 'A resident says they are coming', lead: 'One tap in Campus Living becomes a row the leasing team can act on, and the resident sees when it has been handled.', steps: [
    { app: 'Campus Living', title: 'The resident says so', text: 'Under Me, then Ask the office, the resident picks I am arriving as planned. No long form, no email.' },
    { app: 'Campus Insights', title: 'It lands on Lease changes', text: 'The office sees it on the Lease changes review, with the lease code and the date, never a name in a headline.' },
    { app: 'Campus Insights', title: 'A person acts', text: 'The team records the arrival as confirmed. Unconfirmed arrivals near move-in are what a lease-changes warning rule counts.' },
    { app: 'Campus Living', title: 'The resident sees where it stands', text: 'The request reads Waiting until someone handles it, then Handled.' },
  ], limits: ['Arrival slots a resident books in Campus Living are not yet part of the Move-in days review.', 'Nothing is changed on the lease by asking.'] },
  { id: 'fee', label: 'A fee', title: 'A mandatory fee reaches the person looking at a listing', lead: 'The same fee record the team reviews is the one a prospect reads before they apply.', steps: [
    { app: 'Campus Insights', title: 'The fees are reviewed', text: 'Fees and price disclosure sets advertised rent beside total monthly cost, fee income and listings that leave a mandatory fee out, and records waivers, with a second person where money is concerned.' },
    { app: 'Campus Leasing', title: 'The public listing shows them', text: 'A property’s public page lists its mandatory monthly fees beside the rent, so a family compares what they would actually pay.' },
    { app: 'Campus Insights', title: 'A total for one question', text: 'The Total monthly cost tool adds rent and mandatory fees for a stated case, with its working shown.' },
  ], limits: ['The fee data is fictional, and the app does not give legal advice about what a listing must show.'] },
  { id: 'treatment', label: 'A treatment', title: 'A technician treats a unit', lead: 'What happens at the door becomes part of the building’s record, without a phone call or a spreadsheet.', steps: [
    { app: 'Campus Crew', title: 'The job is accepted', text: 'Only the assigned person, on an accepted job for a unit, can record on it.' },
    { app: 'Campus Crew', title: 'The work is recorded', text: 'Record on unit offers: the unit was treated, something needs replacing, a part was used, or a door was repaired. A technician on site can also fill a short unit, pest or water check with condition codes. No photos and no free files.' },
    { app: 'Campus Insights', title: 'It lands where it belongs', text: 'A treatment or replacement appears on Furniture, pests and water; a part used on Stores, turn materials and warranties; a door repair on Access, keys and site security.' },
    { app: 'Campus Insights', title: 'The team follows up', text: 'A flagged check can draft an action, and Winston’s briefing raises field checks flagged in the last week.' },
  ], limits: ['Turn punch items are not worked in Campus Crew: the opening programme holds weekly punch counts only.'] },
  { id: 'opening', label: 'An opening', title: 'A building is opening on a date that cannot move', lead: 'The same programme, seen by the people who plan it and the people who sold its beds.', steps: [
    { app: 'Campus Insights', title: 'The chain is in view', text: 'Opening a new building shows what the date depends on, units ready against plan and the signed beds in units forecast later than the opening.' },
    { app: 'Campus Insights', title: 'Warnings raise it early', text: 'A late opening is a condition the warning rules watch, so it surfaces while there is still time to plan.' },
    { app: 'Campus Leasing', title: 'The leasing manager hears', text: 'A card called Openings running late shows the planned date, the units forecast later and the signed beds they hold.' },
    { app: 'Campus Insights', title: 'People plan the fallback', text: 'The team records actions and decisions. The Opening slip tool sizes what a later date would touch.' },
  ], limits: ['The demonstration programme covers one second phase of one property.', 'No notices are sent to residents automatically.'] },
  { id: 'lockout', label: 'A lockout', title: 'A resident is locked out or loses a fob', lead: 'A small problem that should not need a phone tree.', steps: [
    { app: 'Campus Living', title: 'The resident reports it', text: 'Ask the office offers I am locked out and I lost my key or fob.' },
    { app: 'Campus Insights', title: 'It reaches Access', text: 'The Access, keys and site security review shows it beside door and camera faults, keys not returned and patrol cover.' },
    { app: 'Campus Crew', title: 'A repair is recorded', text: 'When the cause is a door, the technician records the repair on their unit job and it reaches the same review.' },
  ], limits: ['This is not emergency dispatch. Anyone in danger calls emergency services.', 'No door is opened or closed by the app.'] },
  { id: 'accommodation', label: 'An accommodation', title: 'A resident asks for an accommodation', lead: 'Handled with more care than anything else: a restricted review, no medical details and no automatic rule.', steps: [
    { app: 'Campus Living', title: 'The resident asks', text: 'They choose a ground floor, an accessible room, an assistance animal or other. The form says not to include medical details.' },
    { app: 'Campus Insights', title: 'A restricted review', text: 'Accommodation requests tracks stage, days in each stage and due dates, only for people with its own permission.' },
    { app: 'Campus Insights', title: 'A person handles it', text: 'The process is recorded. No warning rule reads these records, and nothing about health is collected.' },
  ], limits: ['The app tracks the process and dates; it does not decide the outcome or give legal advice.'] },
  { id: 'enquiry', label: 'Interest and loss', title: 'Demand arrives, and some of it leaves', lead: 'Both are recorded where the team can learn from them.', steps: [
    { app: 'Campus Leasing', title: 'A group or summer enquiry', text: 'A verified prospect or applicant sends who is asking, how many beds and from when, under Me.' },
    { app: 'Campus Insights', title: 'Summer and short stays', text: 'It joins the enquiries, held blocks and August turn conflicts the team weighs.' },
    { app: 'Campus Leasing', title: 'A lead does not go ahead', text: 'On the lead desk the team records why: price, location, no reply, chose elsewhere, plans changed or no availability.' },
    { app: 'Campus Insights', title: 'The reason adds up', text: 'The Lead desk review shows why leads are lost, as counts, using the same codes as the history.' },
  ], limits: ['An enquiry holds nothing and promises nothing.'] },
]

/** What did not change in the other apps in this round, said plainly. */
export const JOURNEYS_NOTE = 'Campus Family and Campus Connect have no new screens in this round. Family payers already set up autopay, and Connect already had its liaison dates. Some hand-offs that were planned are not built: a conduct notice to a resident, lockout entry at a front desk and a leasing manager proposing a fee waiver.'
