import { describe, expect, it } from 'vitest'
import {
  balanceBarsPicture, guestRingPicture, guestStaysPicture, itemStepsPicture, itemStepsPoints, ledgerPicture, ledgerPoints, parkingPicture, quietPicture,
  sharingSpanPicture, sharingTilesPicture, trackStepsPicture, updatesBarsPicture, updatesRailPicture, duePoints,
} from '../features/living/domain/residentPictures'
import type { ArrivalData, BalanceData, FamilySharingData, GuestsData, ReadinessItemData, RequestData, TouchpointItemData } from '../shared/api/types'
import { shouldDraw } from '../shared/visual/logic/model'

// The VP2 mappings: each picture says only what the response said.

describe('resident frame pictures', () => {
  it('draws the server counts as bars, and nothing for an empty list', () => {
    expect(updatesBarsPicture({ all: 7, needsYou: 2, unseen: 1, open: 3, done: 4 }).marks.map((m) => m.value)).toEqual([2, 3, 4])
    expect(shouldDraw(updatesBarsPicture({ all: 0, needsYou: 0, unseen: 0, open: 0, done: 0 }))).toBe(false)
  })
  it('rails only what waits and has a date, and points at the late one', () => {
    const item = (id: string, daysToDue: number, needsYou = true) => ({ id, title: id, dueOn: '2026-12-20', daysToDue, needsYou }) as unknown as TouchpointItemData
    const data = updatesRailPicture([item('a', 3), item('b', -2), item('c', 1, false)], '2026-12-22')
    expect(data.marks.map((m) => m.id)).toEqual(['a', 'b'])
    expect(duePoints(data)[0]).toEqual({ markId: 'b', text: 'b: 2 days overdue.' })
  })
  it('covers a whole day with quiet hours that run past midnight', () => {
    const marks = quietPicture({ quietStartMinute: 1320, quietEndMinute: 420 }).marks
    expect(marks.map((m) => [m.start, m.finish, m.label])).toEqual([[0, 420, 'Quiet'], [420, 1320, 'Can be sent'], [1320, 1440, 'Quiet']])
    expect(quietPicture({ quietStartMinute: 600, quietEndMinute: 600 }).marks).toEqual([])
  })
  it('shows each sharing window and every topic on offer', () => {
    const d = {
      today: '2026-12-22', moveInDate: '2027-08-15', topics: [{ code: 'MOVE_IN_TASKS', label: 'Move-in tasks', explanation: '', roles: ['SUPPORTER'] }],
      shares: [
        { id: 's', person: 'Ana', relationshipCode: 'SUPPORTER', status: 'ACTIVE', sinceUtc: '2026-12-01T09:00:00Z', lastDay: null, endsAtMoveIn: false, topics: [] },
        { id: 'x', person: 'Bo', relationshipCode: 'SUPPORTER', status: 'ENDED', sinceUtc: '2026-11-01T09:00:00Z', lastDay: null, endsAtMoveIn: false, topics: [] },
      ],
    } as unknown as FamilySharingData
    expect(sharingSpanPicture(d).marks.map((m) => [m.id, m.date, m.end])).toEqual([['s', '2026-12-01', '2026-12-22']])
    expect(sharingTilesPicture(d).marks.every((m) => m.stateText === 'Not shared')).toBe(true)
  })
})

describe('resident stage pictures', () => {
  const item = (code: string, kind: string, status: string) => ({ code, kind, status, label: code, required: true }) as unknown as ReadinessItemData
  it('gives each item its own stages and points at the first not done', () => {
    const items = [item('lease', 'DOCUMENT', 'STARTED'), item('policy', 'REFERENCE', 'VERIFIED')]
    const data = itemStepsPicture('Documents', items)
    expect(data.marks.filter((m) => m.group === 'lease').map((m) => m.state)).toEqual(['done', 'current', 'later', 'later'])
    expect(data.marks.filter((m) => m.group === 'policy').map((m) => m.state)).toEqual(['done', 'done', 'done'])
    expect(itemStepsPoints(items, data)).toEqual([{ markId: 'lease:STARTED', text: 'lease: In the portal.' }])
  })
  it('places the loading window inside the slot', () => {
    const d = { booking: { date: '2027-08-15', startMinute: 540, endMinute: 600, loadingEndMinute: 570 } } as unknown as ArrivalData
    expect(parkingPicture(d, false).marks.map((m) => [m.start, m.finish])).toEqual([[540, 600], [540, 570]])
    expect(parkingPicture({} as ArrivalData, false).marks).toEqual([])
  })
  it('keeps two requests alike apart', () => {
    const r = (id: string) => ({ id, categoryLabel: 'Plumbing', created: '2026-12-01', status: 'SCHEDULED', steps: [{ code: 'RECEIVED', label: 'Received', reached: true }, { code: 'SCHEDULED', label: 'Scheduled', reached: true }] }) as unknown as RequestData
    expect([...new Set(trackStepsPicture([r('a'), r('b')]).marks.map((m) => m.group))]).toEqual(['Plumbing, sent 1 Dec', 'Plumbing, sent 1 Dec (2)'])
  })
})

describe('resident money and guest pictures', () => {
  it('bars the three figures as sent', () => {
    const d = { due: 90, overdue: 40, upcoming: 500 } as BalanceData
    expect(balanceBarsPicture(d).marks.map((m) => m.value)).toEqual([90, 40, 500])
  })
  it('orders charges by date and points at the overdue one', () => {
    const line = (dueDate: string, status: string) => ({ typeCode: 'RENT', label: 'Rent', dueDate, amount: 100, status })
    const data = ledgerPicture([line('2026-12-01', 'OVERDUE'), line('2026-11-01', 'PAID')] as never)
    expect(data.marks.map((m) => m.date ?? m.label)).toEqual(['Rent, 1 Nov', 'Rent, 1 Dec'])
    expect(ledgerPoints(data)[0]!.text).toBe('Rent, 1 Dec: Overdue.')
  })
  it('spans a stay to the day after the last night and counts passes as the server does', () => {
    const d = { today: '2026-12-22', active: 1, maxActive: 3, items: [{ id: 'g', guestName: 'Sam', visitDate: '2026-12-31', nights: 2, status: 'ACTIVE' }, { id: 'h', guestName: 'Old', visitDate: '2026-12-01', nights: 1, status: 'EXPIRED' }] } as unknown as GuestsData
    expect(guestStaysPicture(d).marks.map((m) => [m.date, m.end])).toEqual([['2026-12-31', '2027-01-02']])
    expect(guestRingPicture(d)).toMatchObject({ limit: 3, limitText: '1 of 3' })
  })
})
