import { describe, expect, it } from 'vitest'
import { canUpdate, drafts, keptAddress, openAddress, storyProblem, storySteps, updateRequest, visibilityChoices } from './saved'

const steps = [{ id: 1, parent: null, address: 'd=WORK&m=ORDERS&asof=2026-11-01', label: 'Started' }, { id: 2, parent: 1, address: 'd=WORK&m=DAYS', label: 'Days' }]

describe('saved analyses', () => {
  it('keeps an address without the as-of date or what was opened', () => {
    expect(keptAddress('d=WORK&m=ORDERS&asof=2026-11-01&saved=x')).toBe('d=WORK&m=ORDERS')
  })
  it('opens an analysis, or the first step of a story', () => {
    expect(openAddress({ analysisId: 'a', address: 'd=WORK&m=ORDERS', steps: [] })).toBe('d=WORK&m=ORDERS&saved=a')
    expect(openAddress({ analysisId: 'b', address: null, steps: [{ address: 'd=WORK&m=DAYS', caption: 'x' }] })).toBe('d=WORK&m=DAYS&saved=b')
  })
  it('builds a story from the chosen steps in order', () => {
    const picked = drafts(steps)
    expect(storyProblem(picked)).toBe('Choose at least one step.')
    picked[0]!.chosen = true
    expect(storySteps(steps, picked)).toEqual([{ address: 'd=WORK&m=ORDERS', caption: 'Started' }])
    picked[0]!.caption = ' '
    expect(storyProblem(picked)).toBe('Give every chosen step a caption.')
  })
  it('updates only an own analysis that has been rearranged', () => {
    const own = { mine: true, kind: 'ANALYSIS' as const, address: 'd=WORK&m=ORDERS', name: 'Orders', visibility: 'SHARED' as const }
    expect(canUpdate(own, 'd=WORK&m=ORDERS&asof=2026-11-01')).toBe(false)
    expect(canUpdate(own, 'd=WORK&m=DAYS')).toBe(true)
    expect(canUpdate({ ...own, mine: false }, 'd=WORK&m=DAYS')).toBe(false)
    expect(canUpdate({ ...own, kind: 'STORY' }, 'd=WORK&m=DAYS')).toBe(false)
    expect(updateRequest(own, 'd=WORK&m=DAYS&saved=x')).toEqual({ name: 'Orders', visibility: 'SHARED', kind: 'ANALYSIS', address: 'd=WORK&m=DAYS' })
  })
  it('offers a starter only to a publisher', () => {
    expect(visibilityChoices(false).map((v) => v.value)).toEqual(['PERSONAL', 'SHARED'])
    expect(visibilityChoices(true).map((v) => v.value)).toContain('STARTER')
  })
})
