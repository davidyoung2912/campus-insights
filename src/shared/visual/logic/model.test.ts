import { describe, expect, it } from 'vitest'
import { dayText, describePicture, markFacts, shouldDraw, valueWords, DEPTH_KINDS, PICTURE_KINDS, HIDDEN_TEXT, type Mark } from './model'
import { askQuestion } from './ask'
import { readFlag, writeFlag } from './prefs'

const m = (id: string, more: Partial<Mark> = {}): Mark => ({ id, label: id.toUpperCase(), ...more })

describe('pictures', () => {
  it('has the kit and the depth forms the plan names', () => {
    expect(PICTURE_KINDS).toHaveLength(14)
    expect(DEPTH_KINDS).toHaveLength(10)
  })
  it('is quiet when empty, and a rail or timeline needs two points', () => {
    expect(shouldDraw({ kind: 'bars', title: 't', marks: [] })).toBe(false)
    expect(shouldDraw({ kind: 'bars', title: 't', marks: [m('a')] })).toBe(true)
    expect(shouldDraw({ kind: 'rail', title: 't', marks: [m('a')] })).toBe(false)
    expect(shouldDraw({ kind: 'timeline', title: 't', marks: [m('a'), m('b')] })).toBe(true)
  })
  it('labels a picture in one sentence without counting', () => {
    const marks = ['a', 'b', 'c', 'd', 'e'].map((id) => m(id, { state: 'done' }))
    expect(describePicture({ kind: 'ring', title: 'Checks', marks })).toBe('Checks: A Done; B Done; C Done; D Done; and more.')
    expect(describePicture({ kind: 'bars', title: 'Rent', marks: [m('a', { valueText: '$500' })] })).toBe('Rent: A $500.')
  })
  it('says a hidden value is not shown, or in the words the server sent', () => {
    expect(valueWords(m('a', { hidden: true, value: 3 }))).toBe(HIDDEN_TEXT)
    expect(valueWords(m('a', { hidden: true, valueText: 'Fewer than 5' }))).toBe('Fewer than 5')
  })
  it('lists a mark from what it carries, the server state word first', () => {
    expect(markFacts(m('a', { date: '2026-12-01', end: '2026-12-05', state: 'bad', stateText: 'Overdue', valueText: '$10', projected: true }))).toEqual(['1 Dec to 5 Dec', 'Overdue', '$10', 'Projected'])
    expect(markFacts(m('a'))).toEqual([])
  })
  it('formats a date without the device zone, and leaves other text alone', () => {
    expect(dayText('2026-01-09T23:00:00Z')).toBe('9 Jan')
    expect(dayText('Week 3')).toBe('Week 3')
  })
  it('asks about a mark with its labels and no id', () => {
    const q = askQuestion('Work ahead', m('secret-id', { label: 'Turns', valueText: '12' }))
    expect(q).toContain('Turns')
    expect(q).toContain('Work ahead')
    expect(q).not.toContain('secret-id')
  })
  it('keeps a flag per device and reads a blocked store as off', () => {
    const map = new Map<string, string>()
    const store = { getItem: (k: string) => map.get(k) ?? null, setItem: (k: string, v: string) => { map.set(k, v) }, removeItem: (k: string) => { map.delete(k) } }
    writeFlag(store, 'x', true)
    expect(readFlag(store, 'x')).toBe(true)
    writeFlag(store, 'x', false)
    expect(readFlag(store, 'x')).toBe(false)
    expect(readFlag(null, 'x')).toBe(false)
    expect(readFlag({ ...store, getItem: () => { throw new Error('blocked') } }, 'x')).toBe(false)
  })
})
