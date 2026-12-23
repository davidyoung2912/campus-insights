import { describe, expect, it } from 'vitest'
import {
  billArrowsPicture, billBarsPicture, bookingCalendarPicture, choreTilesPicture, offerRailPicture, optionBarsPicture, packingRingPictures, syncRingPicture,
} from '../features/living/domain/residentLaterPictures'
import type { BillsData, ChoresData, LivingRenewalData, LivingRenewalGroupData, MoveOutData, PackingData } from '../shared/api/types'

// The VP3 mappings: each picture says only what the response said.

describe('resident household pictures', () => {
  it('marks your open chore apart from the rest', () => {
    const chore = (code: string, mine: boolean, done: boolean) => ({ code, label: code, assignee: 'Ana', mine, done })
    const c = { chores: [chore('a', true, false), chore('b', false, true), chore('c', false, false)] } as unknown as ChoresData
    expect(choreTilesPicture(c).marks.map((m) => m.state)).toEqual(['current', 'done', 'later'])
  })
  it('rings the packing list by group', () => {
    const d = { items: [{ code: 'A', label: 'Pan', group: 'Kitchen', claimedBy: 'Ana', mine: false }, { code: 'B', label: 'Mop', group: 'Cleaning', claimedBy: null, mine: false }] } as unknown as PackingData
    expect(packingRingPictures(d).map((p) => [p.title, p.marks[0]!.state])).toEqual([['Kitchen', 'done'], ['Cleaning', 'later']])
  })
  it('draws transfers and shares as the server sent them', () => {
    const d = { items: [{}], settle: [{ from: 'Me', to: 'Ana', amount: 20, fromMe: true, toMe: false }], people: [{ name: 'Me', isMe: true, paid: 10, share: 30, net: -20 }] } as unknown as BillsData
    expect(billArrowsPicture(d).marks[0]).toMatchObject({ lane: 'You', group: 'Ana', valueText: '$20.00', state: 'watch' })
    expect(billBarsPicture(d).marks[0]).toMatchObject({ value: 10, target: 30 })
  })
})

describe('resident renewal and move-out pictures', () => {
  const offer = { offeredOn: '2026-12-01', earlyBy: '2027-01-15', closesOn: '2027-02-15', newTermStarts: '2027-08-15', currentRent: 900 }
  it('marks the next offer date, and none as past without a date to compare', () => {
    const d = { offer } as unknown as LivingRenewalData
    expect(offerRailPicture(d, '2026-12-22').marks.map((m) => m.state)).toEqual(['done', 'next', 'later', 'later'])
    expect(offerRailPicture(d, '').marks.map((m) => m.state)).toEqual(['later', 'later', 'later', 'later'])
  })
  it('bars only the choices with a rent against today', () => {
    const d = { offer, decision: null, options: [{ code: 'STAY', label: 'Stay', monthlyRent: 925 }, { code: 'LEAVE', label: 'Leave', monthlyRent: null }] } as unknown as LivingRenewalData
    expect(optionBarsPicture(d).marks.map((m) => [m.id, m.value, m.target])).toEqual([['STAY', 925, 900]])
  })
  it('uses the server totals for who has answered', () => {
    const g = { answered: 1, total: 3, people: [] } as unknown as LivingRenewalGroupData
    expect(syncRingPicture(g)).toMatchObject({ limit: 3, limitText: '1 of 3' })
  })
  it('drops open booking days once the keys are back', () => {
    const d = { keysReturned: false, bookings: [{ kind: 'KEYS', date: '2027-08-01', startMinute: 600 }], days: [{ date: '2027-08-02', times: [{ startMinute: 600, remaining: 0 }] }] } as unknown as MoveOutData
    expect(bookingCalendarPicture(d, '2027-07-01').marks.map((m) => m.stateText)).toEqual(['Booked', 'Full'])
    expect(bookingCalendarPicture({ ...d, keysReturned: true }, '2027-07-01').marks.map((m) => m.id)).toEqual(['KEYS'])
  })
})
