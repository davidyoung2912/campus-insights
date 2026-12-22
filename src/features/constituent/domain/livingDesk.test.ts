import { describe, expect, it } from 'vitest'
import type { DeskHandoff, DeskPackage, DeskWorkspace } from '../../../shared/api/types'
import { handoffState, orderPackages, queueSummary } from './livingDesk'

const parcel = (id: string, daysHeld: number, issueId: string | null) => ({ id, daysHeld, issueId }) as DeskPackage

describe('front desk words and ordering', () => {
  it('counts the queue and its high priority items', () => {
    expect(queueSummary([])).toBe('Nothing is waiting.')
    expect(queueSummary([{ priority: 'High' }, { priority: 'Normal' }] as DeskWorkspace['queue'])).toBe('2 items are waiting, 1 high priority.')
  })

  it('puts parcels with a problem first, then the longest held', () => {
    expect(orderPackages([parcel('a', 1, null), parcel('b', 9, null), parcel('c', 0, 'x')]).map((p) => p.id)).toEqual(['c', 'b', 'a'])
  })

  it('says who a handoff is waiting for', () => {
    expect(handoffState({ acknowledgedBy: null, canAcknowledge: false } as DeskHandoff)).toBe('Waiting for the next shift')
    expect(handoffState({ acknowledgedBy: 'Avery', canAcknowledge: false } as DeskHandoff)).toBe('Acknowledged by Avery')
  })
})
