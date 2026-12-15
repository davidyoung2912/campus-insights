import { describe, expect, it } from 'vitest'
import type { TourSlotData } from '../../../shared/api/types'
import { askAboutVisit, bookingTone, bookingWhen, changeNote, EMPTY_FIND, EMPTY_TOUR, findSchema, groupByDay, offerSummary, placesText, serverTourErrors, slotKey, splitSlotKey, tourSchema, TOUR_LIVE_PAGES } from './leasingTour'
import { isLivePage } from './familyTasks'

const s = (date: string, startTime: string, placesLeft = 1): TourSlotData => ({ date, dayLabel: date, startTime, timeLabel: startTime, placesLeft })
const valid = { ...EMPTY_TOUR, slot: '2027-02-02|10:00', givenName: 'Dana', email: 'dana@example.com', consent: true }

describe('slot keys', () => {
  it('round-trips a date and a start time and refuses anything else', () => {
    expect(slotKey({ date: '2027-02-02', startTime: '10:00' })).toBe('2027-02-02|10:00')
    expect(splitSlotKey('2027-02-02|10:00')).toEqual({ date: '2027-02-02', startTime: '10:00' })
    expect(splitSlotKey('')).toBeNull()
    expect(splitSlotKey('2027-02-02|9:00')).toBeNull()
    expect(splitSlotKey('2027-02-02')).toBeNull()
  })
})

describe('offered times', () => {
  const list = [s('2027-02-02', '10:00'), s('2027-02-02', '14:00', 2), s('2027-02-03', '10:00')]
  it('groups by day in the order sent', () => {
    const days = groupByDay(list)
    expect(days.map((d) => d.date)).toEqual(['2027-02-02', '2027-02-03'])
    expect(days[0]!.slots.map((x) => x.startTime)).toEqual(['10:00', '14:00'])
    expect(groupByDay([])).toEqual([])
  })
  it('says what is left and what to do when nothing is', () => {
    expect(placesText(1)).toBe('1 place left')
    expect(placesText(2)).toBe('2 places left')
    expect(offerSummary(list)).toBe('3 times on 2 days')
    expect(offerSummary([list[0]!])).toBe('1 time on 1 day')
    expect(offerSummary([])).toContain('Ask a person')
  })
})

describe('tourSchema', () => {
  it('accepts a complete booking and needs a time, a name, an email and consent', () => {
    expect(tourSchema.safeParse(valid).success).toBe(true)
    expect(tourSchema.safeParse({ ...valid, slot: '' }).success).toBe(false)
    expect(tourSchema.safeParse({ ...valid, consent: false }).success).toBe(false)
    expect(tourSchema.safeParse({ ...valid, email: 'nope' }).success).toBe(false)
    expect(tourSchema.safeParse({ ...valid, givenName: ' ' }).success).toBe(false)
  })
  it('needs a number when a call is chosen', () => {
    expect(tourSchema.safeParse({ ...valid, followUp: 'PHONE' }).success).toBe(false)
    expect(tourSchema.safeParse({ ...valid, followUp: 'PHONE', phone: '+1 (555) 010-2030' }).success).toBe(true)
    expect(tourSchema.safeParse({ ...valid, phone: '12' }).success).toBe(false)
  })
})

describe('findSchema', () => {
  it('needs a reference that looks like one and an email', () => {
    expect(findSchema.safeParse({ reference: '3f2b8c1e-7a4d-4e9b-9c11-5d6a7b8c9d0e', email: 'dana@example.com' }).success).toBe(true)
    expect(findSchema.safeParse({ ...EMPTY_FIND, email: 'dana@example.com' }).success).toBe(false)
    expect(findSchema.safeParse({ reference: 'abc', email: 'dana@example.com' }).success).toBe(false)
  })
})

describe('words', () => {
  it('reads a booking', () => {
    expect(bookingWhen({ dayLabel: 'Tue 2 Feb', timeLabel: '10:00 am' })).toBe('Tue 2 Feb at 10:00 am')
    expect(bookingTone('BOOKED')).toBe('success')
    expect(bookingTone('PAST')).toBe('info')
    expect(bookingTone('CANCELLED')).toBe('warning')
    expect(changeNote({ canChange: false, reschedulesLeft: 0 })).toContain('no longer')
    expect(changeNote({ canChange: true, reschedulesLeft: 1 })).toBe('You can move this tour once more.')
    expect(changeNote({ canChange: true, reschedulesLeft: 2 })).toBe('You can move this tour 2 more times.')
  })
  it('sends a visit question to the person form with the topic', () => {
    expect(askAboutVisit('abc')).toBe('/leasing/ask/person?topic=TOURS&property=abc')
    expect(askAboutVisit('')).toBe('/leasing/ask/person?topic=TOURS')
  })
})

describe('server messages and live pages', () => {
  it('takes the first message per known field', () => {
    expect(serverTourErrors({ slot: ['Choose a tour time.'], other: ['x'] })).toEqual({ slot: 'Choose a tour time.' })
    expect(serverTourErrors(undefined)).toEqual({})
  })
  it('lists the booking page as live and leaves the self-guided plan alone', () => {
    for (const id of TOUR_LIVE_PAGES) { const [app, tab, page] = id.split('/'); expect(isLivePage(app!, tab!, page!)).toBe(true) }
    expect(isLivePage('leasing', 'tour', 'self')).toBe(false)
  })
})
