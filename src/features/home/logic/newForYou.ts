/**
 * What each role has that is new (industry expansion V0 to V7), for the card on Home. Framework-free. Each entry is a quick task's code, so its permissions decide whether it shows;
 * the card never links a page the person cannot open.
 */
import type { QuickTask } from './quickTasks'

export interface NewItem { code: string; text: string }

const n = (code: string, text: string): NewItem => ({ code, text })

export const NEW_FOR_ROLE: Readonly<Record<string, readonly NewItem[]>> = {
  EXECUTIVE: [n('review-opportunities', 'Every finding with money on it, ranked.'), n('review-deals', 'Committee papers waiting for your decision.'), n('season', 'Rehearse a lease-up, a storm or a rate shock.'), n('value-record', 'What past findings came to.')],
  COO: [n('automation-builder', 'Draft actions that arrive on their own.'), n('season', 'Start a season for the team to rehearse.'), n('process-time', 'Where work waits, by step and team.'), n('review-sharedservices', 'What head office does, and what comes back.')],
  FINANCE: [n('noi-why', 'The budget difference, down to the accounts.'), n('review-assurance', 'Leases billed short of their contract.'), n('review-cash', 'Weekly cash, reserves and hedges.'), n('review-controls', 'Record tests and agree fixes.')],
  ASSET_MANAGER: [n('noi-why', 'Why NOI moved, by owner.'), n('review-deals', 'The pipeline and its diligence.'), n('review-tax', 'Appeal windows before they close.'), n('planners', 'Which capital requests a budget funds.')],
  REGIONAL_MANAGER: [n('review-renewals', 'Offers, deadlines and beds at risk.'), n('review-requests', 'How fast residents are answered.'), n('planners', 'Plans you untick and accept.'), n('predictions', 'Each with its track record.')],
  PROPERTY_MANAGER: [n('review-assignments', 'Beds to give out and room changes.'), n('review-movedays', 'Arrival slots, queues and readiness.'), n('field-checks', 'Unit checks from your phone.'), n('review-accommodations', 'Acknowledge, decide and schedule.')],
  LEASING_MANAGER: [n('review-leads', 'Who is still waiting for a reply.'), n('review-renewals', 'Offers to send and beds at risk.'), n('review-screening', 'Open checks and guarantor exceptions.'), n('review-shortstays', 'Summer blocks and the August turn.')],
  ANALYST: [n('review-benchmarks', 'One measure across every property.'), n('review-campus', 'Campus dates, rules and demand signals.'), n('predictions', 'Scored against past data.'), n('value-record', 'Measured, estimated or not known.')],
  MARKETING: [n('review-reputation', 'Public reviews waiting for a response.'), n('review-fees', 'Listings checked against real fees.'), n('review-campus', 'Admissions and campus events.'), n('predictions', 'Each with its track record.')],
  UNIVERSITY_PARTNERSHIP: [n('review-campus', 'Dates, housing rules and events by campus.'), n('review-market', 'Enrolment and new supply near each campus.'), n('review-openings', 'Whether the next building opens on time.'), n('value-record', 'What past findings came to.')],
  FACILITIES: [n('planners', 'Turn and move-weekend plans to edit.'), n('review-condition', 'Pests, water and furniture by unit.'), n('review-supplychain', 'Stock, turn kits and warranties.'), n('field-checks', 'Unit checks from your phone.')],
  PROCUREMENT: [n('review-supplychain', 'Stock, suppliers and warranties.'), n('review-network', 'Provider credits due.'), n('planners', 'A vendor choice among open quotes.'), n('process-time', 'Where purchases wait.')],
  DEVELOPMENT: [n('review-openings', 'What the opening date depends on.'), n('review-deals', 'Deals, diligence and committee.'), n('review-energy', 'Reduction projects and savings.'), n('decision-requests', 'Options with projected figures.')],
  DATA_ADMIN: [n('season', 'Start, move on and reset a simulated season.'), n('automation-builder', 'Compose drafts that others switch on.'), n('data-health', 'New feeds and the rules for them.')],
  LEGAL_RISK: [n('review-licences', 'Renewals, training and rule changes.'), n('review-accommodations', 'Decisions waiting for your approval.'), n('review-conduct', 'Coded cases by building.'), n('review-controls', 'Fixes waiting for your sign-off.')],
}

export interface NewForYouItem { task: QuickTask; text: string }

/** The role's new pages that this person can open, in order. */
export function newForYou(role: string | null | undefined, available: readonly QuickTask[]): NewForYouItem[] {
  const byCode = new Map(available.map((t) => [t.code, t]))
  return (role ? NEW_FOR_ROLE[role] ?? [] : []).flatMap((i) => {
    const task = byCode.get(i.code)
    return task && task.target.kind === 'route' ? [{ task, text: i.text }] : []
  })
}
