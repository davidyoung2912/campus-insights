import type { DeskHandoff, DeskPackage, DeskWorkspace } from '../../../shared/api/types'

/** Framework-free words and grouping for the front desk's pages (LVP4). */

export const queueSummary = (queue: DeskWorkspace['queue']): string => {
  if (queue.length === 0) return 'Nothing is waiting.'
  const high = queue.filter((q) => q.priority === 'High').length
  return `${queue.length} ${queue.length === 1 ? 'item is' : 'items are'} waiting${high ? `, ${high} high priority` : ''}.`
}

/** Parcels with a problem first, then the longest held. */
export const orderPackages = (packages: readonly DeskPackage[]): DeskPackage[] =>
  [...packages].sort((a, b) => Number(!a.issueId) - Number(!b.issueId) || b.daysHeld - a.daysHeld)

export const handoffState = (h: DeskHandoff): string =>
  h.acknowledgedBy ? `Acknowledged by ${h.acknowledgedBy}` : h.canAcknowledge ? 'Waiting for you' : 'Waiting for the next shift'
