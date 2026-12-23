import type { ProductId } from '../../../../shared/product/product'
import { future, type Future } from './types'

export const SUITE_COLLAB_FUTURE: Future = future('Today the suite gives every open item an owner and a conversation. These are the directions it could grow, keeping the same rules: access is never widened, a person decides, and audiences stay apart.', [
  ['NEXT', 'One timeline for one thing', 'A unit, a lease or a job shows every event from every app the viewer may see, on one line, with the internal and shared sides marked.', 'Ends the “what happened here” reconstruction across apps.', 'A rule for which events each audience may see on it.'],
  ['NEXT', 'Promises, not just tasks', 'When someone tells a resident, partner or colleague “by Friday”, it becomes a promise with its own clock and a visible state.', 'Fewer silent misses, and the person waiting can see it without asking.', 'Agreement on what counts as a promise and who may see it.'],
  ['LATER', 'Winston catches you up', 'A short account of what changed on a case since you last looked, with each sentence linked to the entry it came from.', 'Joining a problem late takes minutes, not an afternoon.', 'A decision on whether Winston may read what people wrote, and evaluation cases.'],
  ['LATER', 'A real Slack and calendar', 'The adapter behind today’s simulated Slack connects to a real workspace and calendar, with the same minimal cards and rechecked actions.', 'Teams stay where they already work.', 'Installation, approval, security review and a data agreement.'],
  ['LATER', 'Coordination that learns its timings', 'Response times and escalation steps are proposed from how long work of each kind actually takes, for a person to accept.', 'Targets that are fair rather than guessed.', 'Enough real history; measures must describe work, never rank people.'],
  ['BEYOND', 'Working across organisations', 'Vendors, universities and owners each run their own side of a shared case, with their own owners and clocks.', 'A problem that crosses companies has one record without either seeing inside the other.', 'Contract terms, identity for outside organisations and a much deeper review.'],
])

export const COLLAB_FUTURE: Readonly<Record<ProductId, Future>> = {
  insights: future('Where the staff workbench could take working together.', [
    ['NEXT', 'Morning brief for a role', 'What needs you, what is late and what changed overnight, assembled from the inbox and cases.', 'A regional manager starts the day knowing where to go first.', 'Rules for ordering, shown on the page.'],
    ['NEXT', 'Cases that start half-written', 'Opening a case from an exception pre-fills the related records, people and the closest earlier case.', 'Less typing, and lessons are reused.', 'Every suggestion shown as a suggestion, under the opener’s access.'],
    ['LATER', 'Decision follow-through', 'A decision carries the measure it expected to move, and returns at its review date with the figure beside it.', 'Leadership sees whether a choice did what was hoped, without claiming cause.', 'A named measure and date on each decision.'],
    ['LATER', 'Scenario rehearsals', 'Run an incident or turn season as a practice with made-up events against the real checklists.', 'Gaps in cover appear before the night they matter.', 'Clear separation from live records.'],
  ]),
  leasing: future('Where conversations with prospects and inside the leasing team could go.', [
    ['NEXT', 'A journey the whole party shares', 'Applicant, co-applicant and guarantor see what each is waiting on, each only their own details.', 'Applications stop stalling on a step nobody knew was theirs.', 'A clear view of what each may see of the others.'],
    ['NEXT', 'Reply promise on every question', 'A visitor is told when to expect an answer, and the team sees the clock.', 'Fewer prospects lost to silence.', 'Staffing that can keep the promise.'],
    ['LATER', 'Drafted replies', 'Winston drafts from approved answers and the property’s facts; a consultant edits and sends.', 'Faster replies in busy weeks, with a person responsible.', 'Approved content and evaluation for wording about price and availability.'],
    ['LATER', 'Lost-lead loop', 'Reasons for lost leads become a case with facilities, marketing or pricing when they cluster.', 'What prospects say reaches the team that can change it.', 'A threshold so single comments do not open cases.'],
  ]),
  living: future('Where residents and the building team could work together next.', [
    ['NEXT', 'Fix-it together', 'A resident picks visit windows, sees who is coming and confirms the repair worked.', 'Fewer missed visits and repeat calls.', 'Vendor windows that mean something.'],
    ['NEXT', 'Household board', 'Roommates share chores, a move-out checklist and who reported what, by consent.', 'Less friction at home and at move-out.', 'Opt in, with nothing visible to staff unless sent to them.'],
    ['LATER', 'Plain-language status in your words', 'A status is explained and translated on request, with the original beside it.', 'Residents understand what happens next.', 'This product is English only today; it would need a decision.'],
    ['LATER', 'You said, we did', 'Community feedback shows what changed because of it.', 'Surveys feel worth answering.', 'Totals only, and honest about what was not done.'],
  ]),
  family: future('Ways families could be helpful without seeing more than the student chooses.', [
    ['NEXT', 'Ask the student to share', 'A family member asks for one thing, the student says yes or no for how long.', 'Fewer awkward phone calls, and consent stays with the student.', 'Expiry and withdrawal that are obvious to both.'],
    ['NEXT', 'Move-in day together', 'A delegate sees the arrival hour, parking and checklist on one page that works offline.', 'A calmer arrival.', 'Only what the student granted.'],
    ['LATER', 'One question, one answer', 'A guarantor’s question goes to a named team with a reply date.', 'No forwarding of screenshots.', 'A staff duty for family questions.'],
    ['BEYOND', 'Year-to-year continuity', 'Permissions are offered again at renewal rather than carried silently.', 'Consent stays current.', 'A clear renewal step for the student.'],
  ]),
  crew: future('Where vendors and the property team could close the gaps between them.', [
    ['NEXT', 'Questions before the visit', 'A job lists what the crew needs to know; missing answers are chased before the window.', 'Fewer wasted trips.', 'Which details may be shared with a vendor.'],
    ['NEXT', 'Batch turn week', 'The property and the crew share a board for a whole turn season with swaps agreed on the record.', 'Move-in week stops living in text messages.', 'Both sides owning the same dates.'],
    ['LATER', 'Offline in the basement', 'Notes and condition codes queue on the phone and send when there is signal.', 'Field work is recorded where it happens.', 'Conflict rules and no cached resident data.'],
    ['BEYOND', 'Shared quality agreement', 'Both sides agree what rework means and review it together each quarter.', 'Fewer disputes, fairer scorecards.', 'Contract terms and a two-sided definition.'],
  ]),
  connect: future('Where a university partner and the operator could work from one page.', [
    ['NEXT', 'Joint action plan', 'Findings at a review become actions with an owner on each side and a date.', 'Reviews end in commitments both can see.', 'Which actions may be shown across organisations.'],
    ['NEXT', 'Questions with a clock', 'A partner question shows who is answering and by when.', 'Trust from visible follow-through.', 'A response standard in the agreement.'],
    ['LATER', 'Term-start readiness room', 'A shared checklist for move-in with each side’s items.', 'Arrival problems surface weeks early.', 'No resident details, only counts and tasks.'],
    ['BEYOND', 'Agreement renewal workspace', 'Evidence, scorecards and open points gathered for renewal talks.', 'Renewal starts from a shared record.', 'Legal review of what enters it.'],
  ]),
  capital: future('How investors and the operator could work together if Campus Capital is built.', [
    ['NEXT', 'Questions on a report', 'An investor asks about a figure in an approved report and the answer stays with it.', 'No email chains, and every investor entitled to it can read the same answer.', 'Approval of answers before they are shown.'],
    ['NEXT', 'Consent and vote room', 'A decision with documents, dates and recorded responses.', 'Approvals with a clear record.', 'Legal design; no signing in the demonstration.'],
    ['LATER', 'Covenant early warning', 'Asset managers see a covenant nearing its limit and open a case before reporting day.', 'Time to act.', 'Agreed covenant definitions.'],
    ['BEYOND', 'Capital call coordination', 'Notices, confirmations and follow-up on one timeline.', 'Less chasing.', 'No payment would move here; a real rail needs its own review.'],
  ]),
  projects: future('How a development team could work together if Campus Projects is built.', [
    ['NEXT', 'Change orders as conversations', 'Each change carries its reason, cost, schedule effect and approvers in one place.', 'No surprise at the end of the month.', 'An approval ladder.'],
    ['NEXT', 'Field issues with a photo code', 'An issue from site is owned at once and followed to close.', 'Punch lists that finish.', 'No file uploads today; evidence is a reference code.'],
    ['LATER', 'Opening countdown shared with leasing', 'Milestone slips reach leasing and operations with the beds affected.', 'Nobody promises a room that will not exist.', 'A tie between milestones and units.'],
    ['LATER', 'Handover room', 'Warranties, assets and open items passed to the property team with acceptance.', 'Operations starts day one informed.', 'A handover standard.'],
  ]),
  talent: future('How people and managers could work together if Campus Talent is built.', [
    ['NEXT', 'First-week plan', 'A new hire, manager and mentor each see their own steps.', 'Nobody waits on an unknown task.', 'What a mentor may see.'],
    ['NEXT', 'Cover request board', 'A gap in coverage is offered to qualified people who choose to take it.', 'Shifts filled without phone trees.', 'Labour rules and fairness review.'],
    ['LATER', 'Ask an expert', 'A question routes to a trained colleague and the answer joins the knowledge base.', 'Know-how survives turnover.', 'An owner and review date for each answer.'],
    ['BEYOND', 'Career conversations', 'Goals and notes shared only between the person and their manager.', 'Development that does not get lost.', 'Strict privacy; never an input to ranking.'],
  ]),
  marketplace: future('How residents, providers and staff could work together if Campus Marketplace is built.', [
    ['NEXT', 'Order thread', 'Resident and provider talk on the order, with staff joining only when asked.', 'Problems solved where the order is.', 'What a provider may see about a resident.'],
    ['NEXT', 'Issue with a clock', 'A complaint has an owner, a date and a stated outcome.', 'Fewer abandoned disputes.', 'A dispute policy.'],
    ['LATER', 'Provider quality circle', 'Staff and providers review themes each term.', 'Better partners, less churn.', 'Totals only.'],
    ['BEYOND', 'Move-in bundles planned together', 'Delivery slots coordinated with arrival bookings.', 'Fewer crowded lobbies.', 'Shared calendars across apps.'],
  ]),
  safety: future('How a campus safety programme could work together if Campus Safety is built. It would never be emergency dispatch.', [
    ['NEXT', 'Hazard to fix, visibly', 'A reported hazard shows its owner and state to the reporter.', 'People report again when they see it matters.', 'Anonymity choices that hold.'],
    ['NEXT', 'Drill and lesson log', 'Drills record what was learned and who will change what.', 'Practice turns into change.', 'Actions linked to facilities.'],
    ['LATER', 'Shared calm-after plan', 'After an incident, support and repairs are coordinated in one case.', 'Residents are not left to chase.', 'Sensitive detail kept out of the case.'],
    ['BEYOND', 'University coordination', 'Agreed information shared with a campus partner during a disruption.', 'One message rather than two.', 'A written agreement and legal review.'],
  ]),
}
