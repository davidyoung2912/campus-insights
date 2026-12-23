import { describe, expect, it } from 'vitest'
import {
  accessSpanPicture, delaySpanPicture, pickupSteps, progressJourneyPicture, statusTilesPicture, verificationSteps,
} from '../features/constituent/domain/familySharedPictures'
import type { FamilyDelayViewData, FamilyPickupsData, FamilyProgressData, FamilyStatusData } from '../shared/api/types'

// The VP5 mappings: each picture says only what the response said, and nothing that was not shared.

describe('family supporter and delegate pictures', () => {
  it('puts the move at the first milestone not finished, and draws nothing unshared', () => {
    const d = { shared: true, milestones: [{ code: 'ARRIVAL', title: 'Arrival time', state: 'Booked' }, { code: 'CHECKLIST', title: 'Checklist', state: '2 of 5 steps done' }] } as FamilyProgressData
    expect(progressJourneyPicture(d).marks.map((m) => m.state)).toEqual(['done', 'current'])
    expect(progressJourneyPicture({ ...d, shared: false }).marks).toEqual([])
  })
  it('draws an access window only when it has a last day', () => {
    expect(accessSpanPicture({ sinceUtc: '2026-12-01T10:00:00Z', lastDay: null }).marks).toEqual([])
    expect(accessSpanPicture({ sinceUtc: '2026-12-01T10:00:00Z', lastDay: '2027-01-15' }).marks[0]).toMatchObject({ date: '2026-12-01', end: '2027-01-15' })
  })
  it('gives each pickup its own path', () => {
    const d = { pickups: [{ id: 'a', itemLabel: 'Key', state: 'RELEASED' }, { id: 'b', itemLabel: 'Parcel', state: 'EXPIRED' }] } as unknown as FamilyPickupsData
    expect(pickupSteps(d).marks.map((m) => [m.group, m.state])).toEqual([['Key', 'done'], ['Key', 'done'], ['Parcel', 'done'], ['Parcel', 'bad']])
  })
  it('waits on a new number even when an old one is confirmed', () => {
    expect(verificationSteps({ verifiedAtUtc: '2026-12-01T10:00:00Z', pendingPhone: '555-0100' }).marks.map((m) => m.state)).toEqual(['done', 'done', 'current'])
  })
  it('hides a fact that is not shared', () => {
    const d = { fields: [{ code: 'A', label: 'Room', shared: false, value: 'Not shared' }] } as unknown as FamilyStatusData
    expect(statusTilesPicture(d).marks[0]!.hidden).toBe(true)
  })
  it('runs the delay from the server’s today to the day now expected', () => {
    const d = { today: '2026-12-22', current: { reasonLabel: 'Traffic', expectedDate: '2026-12-23', expectedMinute: 545 } } as unknown as FamilyDelayViewData
    expect(delaySpanPicture(d).marks[0]).toMatchObject({ date: '2026-12-22', end: '2026-12-23', valueText: 'expected at 09:05' })
  })
})
