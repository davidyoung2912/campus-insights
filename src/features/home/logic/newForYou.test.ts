import { describe, expect, it } from 'vitest'
import { NEW_FOR_ROLE, newForYou } from './newForYou'
import { availableTasks, PAGE_TASKS, ROLE_TASKS } from './quickTasks'

describe('new for you', () => {
  it('covers every role that has quick tasks, except ownership reporting, which gained nothing', () => {
    expect(Object.keys(NEW_FOR_ROLE).sort()).toEqual(Object.keys(ROLE_TASKS).filter((r) => r !== 'INVESTOR_REPORTING').sort())
  })
  it('names only pages that are quick tasks', () => {
    const codes = new Set(PAGE_TASKS.map((t) => t.code))
    for (const items of Object.values(NEW_FOR_ROLE)) for (const i of items) expect(codes, i.code).toContain(i.code)
  })
  it('shows only what the permissions allow', () => {
    const available = availableTasks({ permissions: ['PORTFOLIO.READ'], tools: [], views: [], properties: [] })
    expect(newForYou('FINANCE', available)).toEqual([])
    expect(newForYou('EXECUTIVE', available).map((i) => i.task.code)).toEqual(['review-opportunities', 'value-record'])
    expect(newForYou(null, available)).toEqual([])
  })
})
