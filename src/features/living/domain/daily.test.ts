import { describe, expect, it } from 'vitest'
import type { ChargeLineData } from '../../../shared/api/types'
import { balanceLine, descriptionProblem, guestNameProblem, money, nightsText, orderLines, packageLine, ratingLine, upcomingBookings, windowText, requestDetail } from './daily'

const line = (status: string, dueDate: string): ChargeLineData => ({ typeCode: 'RENT', label: 'Rent', dueDate, amount: 100, paid: 0, open: status === 'PAID' ? 0 : 100, status, explanation: '' })

describe('daily routine words', () => {
  it('says what is owed from the server figures, never zero when something is overdue', () => {
    expect(balanceLine(150, 100, 0)).toContain('overdue')
    expect(balanceLine(50, 0, 0)).toBe('$50.00 is due now.')
    expect(balanceLine(0, 0, 25)).toContain('comes due in the next 30 days')
    expect(balanceLine(0, 0, 0)).toContain('nothing is due')
    expect(money(1234.5)).toBe('$1,234.50')
  })

  it('lists open charges first by due date, then paid ones in the order sent', () => {
    const out = orderLines([line('PAID', '2026-11-01'), line('UPCOMING', '2026-12-30'), line('OVERDUE', '2026-12-01'), line('PAID', '2026-10-01')])
    expect(out.map((l) => l.status)).toEqual(['OVERDUE', 'UPCOMING', 'PAID', 'PAID'])
    expect(out[2]!.dueDate).toBe('2026-11-01')
  })

  it('mirrors the server on a report: ten to 300 characters, no address', () => {
    expect(descriptionProblem('short')).toMatch(/at least 10/)
    expect(descriptionProblem('x'.repeat(301))).toMatch(/300/)
    expect(descriptionProblem('Email me at a@b.c about the heater')).toMatch(/plain words/)
    expect(descriptionProblem('See www.example.com for the photo')).toMatch(/plain words/)
    expect(descriptionProblem('The heater clicks but stays cold')).toBeNull()
  })

  it('accepts a first name and nothing else', () => {
    expect(guestNameProblem("Dana")).toBeNull()
    expect(guestNameProblem("Anne-Marie O'Neil")).toBeNull()
    expect(guestNameProblem('')).not.toBeNull()
    expect(guestNameProblem('Dana99')).not.toBeNull()
    expect(guestNameProblem('x'.repeat(31))).not.toBeNull()
  })

  it('words parcels, nights, windows and ratings', () => {
    expect(packageLine(0)).toBe('Arrived today')
    expect(packageLine(1)).toBe('Waiting since yesterday')
    expect(packageLine(8)).toBe('Waiting 8 days')
    expect(nightsText(1)).toBe('1 night')
    expect(nightsText(2)).toBe('2 nights')
    expect(windowText('2026-12-16', '2026-12-18')).toBe('16 December 2026 to 18 December 2026')
    expect(ratingLine(2, true)).toContain('follow up')
    expect(ratingLine(5, false)).toBe('You rated this 5 of 5.')
  })

  it('counts only live bookings from today on against the limit', () => {
    const b = (status: string, date: string) => ({ id: status + date, amenityId: 'a', amenityLabel: 'Gym', date, startMinute: 600, endMinute: 660, status })
    expect(upcomingBookings([b('BOOKED', '2026-12-20'), b('CANCELLED', '2026-12-21'), b('CHECKED_IN', '2026-12-10'), b('RELEASED', '2026-12-22')], '2026-12-15')).toHaveLength(1)
  })
})

describe('request detail line', () => {
  it('lists what is known and leaves out what is not', () => {
    expect(requestDetail({ urgencyLabel: 'Urgent', contactLabel: 'By phone' })).toBe('Urgent · Reply by phone')
    expect(requestDetail({ urgencyLabel: 'Routine', locationLabel: 'Kitchen', contactLabel: 'In the app', updatedOn: '2026-12-20' })).toContain('Kitchen · Routine · Reply in the app · Last updated')
  })
})
