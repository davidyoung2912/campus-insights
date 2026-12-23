/** The pictures of the simulated Slack pages (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { RAIL_ITEMS } from '../../../domain/pictures'
import type { SlackExternalShare, SlackHealth } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'

export function queueBars(q: SlackHealth['queue']): PictureData {
  const rows = [['pending', 'Waiting', q.pending], ['sent', 'Sent', q.sent], ['failed', 'Failed', q.failed], ['unconfirmed', 'No answer', q.unconfirmed]] as const
  return {
    kind: 'bars', title: 'The posting queue',
    marks: rows.map(([id, label, n]) => ({
      id, label, value: n, valueText: String(n), state: n > 0 && (id === 'failed' || id === 'unconfirmed') ? 'bad' : 'neutral',
      ...(id === 'pending' && q.oldestPendingSeconds != null ? { detail: [`Oldest wait ${q.oldestPendingSeconds} s`] } : {}),
    })),
  }
}

export function shareRail(shares: readonly SlackExternalShare[]): PictureData {
  return {
    kind: 'rail', title: `Shared channels by the day they end, up to ${RAIL_ITEMS}`,
    marks: [...shares].sort((a, b) => a.expiresOn.localeCompare(b.expiresOn)).slice(0, RAIL_ITEMS).map((s) => ({
      id: s.shareId, label: `${s.organisation} (#${s.channel})`, date: s.expiresOn.slice(0, 10),
      state: s.status === 'ACTIVE' ? 'good' : s.status === 'PROPOSED' ? 'watch' : 'neutral',
      stateText: s.status === 'PROPOSED' ? 'Waiting for approval' : s.status.charAt(0) + s.status.slice(1).toLowerCase(),
    })),
  }
}
