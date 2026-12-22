import { describe, expect, it } from 'vitest'
import { byStep, filterSteps, lockedBlocks, missing, monthName, periodChoices } from './cycles'

describe('cycles', () => {
  const steps = [
    { code: 'A', title: 'First', late: false, state: 'DONE' },
    { code: 'B', title: 'Second', late: true, state: 'OPEN' },
    { code: 'B', title: 'Second', late: false, state: 'WAITING' },
  ]

  it('filters and groups steps', () => {
    expect(filterSteps(steps, 'late')).toHaveLength(1)
    expect(filterSteps(steps, 'open')).toHaveLength(2)
    expect(byStep(steps).map((g) => [g.code, g.steps.length])).toEqual([['A', 1], ['B', 2]])
  })

  it('offers periods that fit the rhythm', () => {
    expect(monthName('2026-11-01')).toBe('November 2026')
    expect(periodChoices('MONTHLY', '2026-12-22').map((p) => p.value)).toContain('2027-01-01')
    expect(periodChoices('QUARTERLY', '2026-12-22').map((p) => p.label)).toEqual(['Quarter 1 2027', 'Quarter 4 2026', 'Quarter 3 2026'])
    expect(periodChoices('ANNUAL', '2026-12-22')[0]).toEqual({ value: '2027-01-01', label: '2027' })
  })

  it('counts what is missing and keeps locked blocks', () => {
    expect(missing([{ required: true }, { required: true, status: 'DRAFT' }, { required: true, status: 'SUBMITTED' }, { required: false }])).toBe(2)
    expect(lockedBlocks([{ slots: [{ status: 'LOCKED' }, { status: 'DRAFT' }] }, { slots: [{}] }])).toEqual([{ slots: [{ status: 'LOCKED' }] }])
  })
})
