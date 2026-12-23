import { describe, expect, it } from 'vitest'
import {
  autopaySpanPicture, casesTimelinePicture, guarantySteps, historyTimelinePicture, proofSpanPicture, reminderTilesPicture, taskRailPicture,
} from '../features/constituent/domain/familyGuarantorPictures'
import type { FamilyAutopayViewData, FamilyCasesData, FamilyGuarantyHistoryData, FamilyRemindersData, FamilyTaskData } from '../shared/api/types'

// The VP4 mappings: each picture says only what the response said.

describe('family payer pictures', () => {
  it('draws the mandate and the day the authority ends, and nothing without a mandate', () => {
    const d = { mandate: { limitAmount: 500, endDate: '2027-05-31', startedAtUtc: '2026-12-01T10:00:00Z', lapsed: false }, authorityEnds: '2027-06-30' } as unknown as FamilyAutopayViewData
    expect(autopaySpanPicture(d).marks.map((m) => [m.id, m.date, m.end])).toEqual([['mandate', '2026-12-01', '2027-05-31'], ['authority', '2027-06-30', undefined]])
    expect(autopaySpanPicture({ ...d, mandate: null }).marks).toEqual([])
  })
  it('groups reminders by channel, with those off apart', () => {
    const d = { channels: [{ code: 'EMAIL', label: 'Email' }], categories: [{ code: 'A', title: 'Due', enabled: true, channel: 'EMAIL' }, { code: 'B', title: 'Late', enabled: false, channel: 'EMAIL' }] } as unknown as FamilyRemindersData
    expect(reminderTilesPicture(d).marks.map((m) => m.group)).toEqual(['Email', 'Off'])
  })
  it('puts a question and its answer each on its own day', () => {
    const c = [{ reference: 'Q1', topicLabel: 'Refund', createdAtUtc: '2026-12-01T09:00:00Z', answeredAtUtc: '2026-12-03T09:00:00Z' }] as unknown as FamilyCasesData['cases']
    expect(casesTimelinePicture(c, (r) => r).marks.map((m) => [m.date, m.stateText, m.row])).toEqual([['2026-12-01', 'Asked', 'Q1'], ['2026-12-03', 'Answered', 'Q1']])
  })
})

describe('family document pictures', () => {
  it('uses the as-of date on the deadline rail', () => {
    const t = [{ id: 't1', title: 'Sign', dueDate: '2026-12-20', state: 'OVERDUE' }] as unknown as FamilyTaskData[]
    expect(taskRailPicture(t, '2026-12-22')).toMatchObject({ today: '2026-12-22', marks: [{ state: 'bad' }] })
  })
  it('adds later guaranty steps only when the server reached them', () => {
    expect(guarantySteps({ status: 'SENT_FOR_SIGNATURE' }).marks.map((m) => m.state)).toEqual(['done', 'current'])
    expect(guarantySteps({ status: 'ACCEPTED' }).marks).toHaveLength(4)
  })
  it('runs cover from the as-of date, or shows only the day it ended', () => {
    expect(proofSpanPicture({ expiryDate: '2027-08-01' }, '2026-12-22').marks[0]).toMatchObject({ date: '2026-12-22', end: '2027-08-01', state: 'good' })
    expect(proofSpanPicture({ expiryDate: '2026-11-01' }, '2026-12-22').marks[0]).toMatchObject({ date: '2026-11-01', end: '2026-11-01', state: 'bad' })
    expect(proofSpanPicture({ expiryDate: null }, '2026-12-22').marks).toEqual([])
  })
  it('keeps each history mark on its own row after sorting by date', () => {
    const d = { items: [{ label: 'later', occurredAtUtc: '2026-12-05T00:00:00Z' }, { label: 'earlier', occurredAtUtc: '2026-12-01T00:00:00Z' }] } as unknown as FamilyGuarantyHistoryData
    expect(historyTimelinePicture(d).marks.map((m) => [m.label, m.row])).toEqual([['earlier', 'fam-history-1'], ['later', 'fam-history-0']])
  })
})
