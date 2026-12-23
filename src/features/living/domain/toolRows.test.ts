import { describe, expect, it } from 'vitest'
import type { ChargeLineData, PackageData } from '../../../shared/api/types'
import { chargeRows, PARCEL_COLUMNS, parcelRows } from './toolRows'

describe('the resident lists the tools work on', () => {
  it('lists only charges with something open', () => {
    const line = (open: number) => ({ typeCode: 'RENT', label: 'Rent', dueDate: '2026-03-01', amount: 800, paid: 800 - open, open, status: 'DUE', explanation: '' }) as ChargeLineData
    expect(chargeRows([line(0), line(20)]).map((r) => r.open)).toEqual([20])
  })

  it('leaves the pickup code and shelf out of a parcel', () => {
    const parcel = { id: 'x', carrier: 'Post', received: '2026-03-01', status: 'WAITING', pickupCode: 'ABC', shelf: 'B2', daysWaiting: 1 } as unknown as PackageData
    expect(Object.keys(parcelRows([parcel])[0]!)).toEqual(PARCEL_COLUMNS.map((c) => c.key))
  })
})
