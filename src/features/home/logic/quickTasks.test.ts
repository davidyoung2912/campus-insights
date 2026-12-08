import { describe, expect, it } from 'vitest'
import { MAX_TASKS, MY_PROPERTY, availableTasks, movePin, parsePins, pinsFor, setPinned, shownTasks } from './quickTasks'

const sources = { permissions: ['PORTFOLIO.READ', 'LEASING.READ', 'ACTIONS.WRITE'], tools: [{ code: 'compare', title: 'Compare properties' }], views: [{ savedViewId: 'v1', viewName: 'East fall', moduleCode: 'LEASING', filter: { termType: 'FALL' } }], properties: ['p1'] }
const all = availableTasks(sources)
const codes = (list: { code: string }[]) => list.map((t) => t.code)

describe('quick tasks', () => {
  it('offers pages by permission, tools and saved views', () => {
    expect(codes(all)).toEqual(expect.arrayContaining(['new-action', 'glossary', 'tool:compare', 'view:v1', MY_PROPERTY]))
    expect(codes(all)).not.toContain('finance')
    expect(all.find((t) => t.code === MY_PROPERTY)?.target).toEqual({ kind: 'route', to: '/performance/properties/p1', state: undefined })
  })
  it('offers "my property" only when there is one', () => {
    expect(codes(availableTasks({ ...sources, properties: ['p1', 'p2'] }))).not.toContain(MY_PROPERTY)
  })
  it('tells no choice from an empty one', () => {
    expect(parsePins({})).toBeNull()
    expect(parsePins({ pins: 'x' })).toBeNull()
    expect(parsePins({ pins: [] })).toEqual([])
    expect(parsePins({ pins: ['a', 'a', 3] })).toEqual(['a'])
    expect(pinsFor(null, 'LEASING_MANAGER')).toContain('performance')
    expect(pinsFor([], 'LEASING_MANAGER')).toEqual([])
    expect(pinsFor(null, 'NOBODY')).toContain('glossary')
  })
  it('keeps a pin it cannot show, and steps over it when moving', () => {
    const pins = ['new-action', 'finance', 'glossary']
    expect(codes(shownTasks(pins, all))).toEqual(['new-action', 'glossary'])
    expect(movePin(pins, all, 'glossary', -1)).toEqual(['glossary', 'finance', 'new-action'])
    expect(movePin(pins, all, 'glossary', 1)).toEqual(pins)
    expect(movePin(pins, all, 'finance', 1)).toEqual(pins)
  })
  it('pins at the end, unpins, and takes no more than the limit', () => {
    expect(setPinned(['glossary'], all, 'new-action', true)).toEqual(['glossary', 'new-action'])
    expect(setPinned(['glossary', 'new-action'], all, 'glossary', false)).toEqual(['new-action'])
    const full = codes(all).slice(0, MAX_TASKS)
    expect(full).toHaveLength(MAX_TASKS)
    expect(setPinned(full, all, codes(all)[MAX_TASKS]!, true)).toEqual(full)
  })
})
