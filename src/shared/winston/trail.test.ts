import { describe, expect, it } from 'vitest'
import { before, describeTrail, trailContext, withSection, withVisit, type TrailEntry } from './trail'

const visit = (e: readonly TrailEntry[], code: string) => withVisit(e, code, code.toUpperCase())

describe('trail', () => {
  it('adds a page once and ignores arriving again where the person already is', () => {
    const a = visit([], 'home')
    expect(visit(a, 'home')).toBe(a)
    expect(visit(a, 'kpi').map((e) => e.pageCode)).toEqual(['home', 'kpi'])
  })
  it('remembers the page the person is on plus five before it', () => {
    const e = ['a', 'b', 'c', 'd', 'e', 'f', 'g'].reduce<readonly TrailEntry[]>(visit, [])
    expect(e.map((x) => x.pageCode)).toEqual(['b', 'c', 'd', 'e', 'f', 'g'])
    expect(before(e, 'g').map((x) => x.pageCode)).toEqual(['b', 'c', 'd', 'e', 'f'])
  })
  it('sets the section on the page the person is on, not on another', () => {
    const e = visit(visit([], 'a'), 'b')
    expect(withSection(e, 'a', 'x', 'A › X')).toBe(e)
    const s = withSection(e, 'b', 'x', 'B › X')
    expect(s.at(-1)).toEqual({ pageCode: 'b', sectionId: 'x', label: 'B › X' })
    expect(withSection(s, 'b', null, 'B').at(-1)).toEqual({ pageCode: 'b', label: 'B' })
  })
  it('sends codes only and nothing when empty', () => {
    expect(trailContext([])).toBeUndefined()
    expect(trailContext([{ pageCode: 'a', sectionId: 's', label: 'Words' }])).toEqual([{ pageCode: 'a', sectionId: 's' }])
  })
  it('says the labels in order', () => {
    expect(describeTrail(visit(visit([], 'a'), 'b'))).toBe('A, B')
    expect(describeTrail([])).toBeNull()
  })
})
