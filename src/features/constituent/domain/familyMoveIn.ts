import type { FamilyChecklistItemData, FamilyDeliveryLineData, FamilyMoveInData } from '../../../shared/api/types'

/**
 * Campus Family move-in support (FAM4): framework-free words. Which items a person may tick, which pages a relationship reaches and what would be sent are the server's decisions
 * (FamilyMoveInRules.cs); nothing here decides them.
 */

/** "2 of 4 done", or the empty case. */
export function checklistSummary(items: readonly Pick<FamilyChecklistItemData, 'status'>[]): string {
  if (items.length === 0) return 'There is no checklist for you.'
  const done = items.filter((i) => i.status === 'DONE').length
  return done === items.length ? 'Every item is done.' : `${done} of ${items.length} done.`
}

/** One sentence under the notices: how many are emergencies. */
export function noticeSummary(notices: readonly { kind: string }[]): string {
  if (notices.length === 0) return 'There are no notices for this property right now.'
  const emergencies = notices.filter((n) => n.kind === 'EMERGENCY').length
  const text = `${notices.length} notice${notices.length === 1 ? '' : 's'}`
  return emergencies > 0 ? `${text}, ${emergencies} of them ${emergencies === 1 ? 'an emergency' : 'emergencies'}.` : `${text}.`
}

/** What a person sees when the page has no content for their relationship. */
export function emptyArrivalText(d: Pick<FamilyMoveInData, 'showArrival' | 'arrival'>): string {
  if (!d.showArrival) return 'Arrival details are not part of your relationship.'
  return d.arrival.length === 0 ? 'The property has not posted arrival instructions yet.' : ''
}

/** "Would be sent: 2. Not sent: 1." */
export function logSummary(log: readonly Pick<FamilyDeliveryLineData, 'sent'>[]): string {
  if (log.length === 0) return 'Nothing would be sent right now.'
  const sent = log.filter((l) => l.sent).length
  return `Would be sent: ${sent}. Held back by your choices: ${log.length - sent}.`
}

/** The pages of the Move-in tab that draw real data. */
export const MOVE_IN_LIVE_PAGES: readonly string[] = ['family/move-in/arrival', 'family/move-in/checklist', 'family/move-in/notices']
