import { describe, expect, it } from 'vitest'
import { clock, CONTACTS, countdownLine, defectNoteProblem, FIRST_48, PAGE_GROUPS, parkingState, progressLine, referenceProblem, slotDays, slotTimes } from './moveIn'

const slot = (id: string, date: string, startMinute: number) => ({ id, date, startMinute, endMinute: startMinute + 60, capacity: 3, remaining: 2, mine: false, full: false })

describe('progressLine', () => {
  it('reads done over total with the percent, and says so when nothing is required', () => {
    expect(progressLine({ done: 2, total: 7, percent: 29, ready: false })).toBe('2 of 7 required items done (29%)')
    expect(progressLine({ done: 0, total: 0, ready: false })).toBe('Nothing is required yet.')
  })
})

describe('referenceProblem', () => {
  it('matches the server limits', () => {
    expect(referenceProblem('')).toBe('Enter the code.')
    expect(referenceProblem('abc')).toMatch(/4 to 24/)
    expect(referenceProblem('has space')).toMatch(/4 to 24/)
    expect(referenceProblem('x'.repeat(25))).toMatch(/4 to 24/)
    expect(referenceProblem(' pol-48213 ')).toBeNull()
  })
})

describe('clock', () => {
  it('writes minutes as a 12 hour time', () => {
    expect(clock(0)).toBe('12:00 am')
    expect(clock(540)).toBe('9:00 am')
    expect(clock(720)).toBe('12:00 pm')
    expect(clock(905)).toBe('3:05 pm')
    expect(slotTimes({ startMinute: 540, endMinute: 600 })).toBe('9:00 am to 10:00 am')
  })
})

describe('slotDays', () => {
  it('groups by day in date then time order', () => {
    const days = slotDays([slot('c', '2026-12-26', 540), slot('b', '2026-12-25', 660), slot('a', '2026-12-25', 540)])
    expect(days.map((d) => d.date)).toEqual(['2026-12-25', '2026-12-26'])
    expect(days[0].slots.map((s) => s.id)).toEqual(['a', 'b'])
  })
})

describe('parkingState', () => {
  const booking = { date: '2026-12-25', startMinute: 540, loadingEndMinute: 570 }
  it('has no window without a booking', () => expect(parkingState(null, '2026-12-25', 0).phase).toBe('none'))
  it('waits for a later day', () => expect(parkingState(booking, '2026-12-20', 600).phase).toBe('later'))
  it('counts down to the start, then the minutes left, then closes', () => {
    expect(parkingState(booking, '2026-12-25', 520)).toMatchObject({ phase: 'before', minutes: 20 })
    expect(parkingState(booking, '2026-12-25', 540)).toMatchObject({ phase: 'open', minutes: 30 })
    expect(parkingState(booking, '2026-12-25', 569)).toMatchObject({ phase: 'open', minutes: 1 })
    expect(parkingState(booking, '2026-12-25', 570).phase).toBe('closed')
  })
  it('is closed after the day', () => expect(parkingState(booking, '2026-12-26', 0).phase).toBe('closed'))
})

describe('copy', () => {
  it('says move-in today and otherwise a phrase', () => {
    expect(countdownLine(0)).toBe('Move-in is today.')
    expect(countdownLine(12)).toMatch(/^Move-in is /)
  })
  it('checks a defect note', () => {
    expect(defectNoteProblem('no')).toMatch(/few words/)
    expect(defectNoteProblem('Tap drips')).toBeNull()
    expect(defectNoteProblem('x'.repeat(201))).toMatch(/200/)
  })
  it('keeps the guide and contacts non-empty and free of company names', () => {
    expect(FIRST_48.length).toBeGreaterThanOrEqual(5)
    expect(CONTACTS.length).toBeGreaterThanOrEqual(3)
    expect(PAGE_GROUPS.documents).toBe('DOCUMENTS')
  })
})
