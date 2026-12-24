import { describe, expect, it } from 'vitest'
import { canUpdate, describeAddress, drafts, governanceLine, keptAddress, openAddress, requestOf, storyProblem, storySteps, updateRequest, visibilityChoices, visibilityText } from './saved'
import type { Dataset } from './types'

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
    const own = { mine: true, kind: 'ANALYSIS' as const, address: 'd=WORK&m=ORDERS', name: 'Orders', visibility: 'TEAM' as const, teamRoleCode: 'FACILITIES', notes: 'Read weekly', steps: [] }
    expect(canUpdate(own, 'd=WORK&m=ORDERS&asof=2026-11-01')).toBe(false)
    expect(canUpdate(own, 'd=WORK&m=DAYS')).toBe(true)
    expect(canUpdate({ ...own, mine: false }, 'd=WORK&m=DAYS')).toBe(false)
    expect(canUpdate({ ...own, kind: 'STORY' }, 'd=WORK&m=DAYS')).toBe(false)
    expect(updateRequest(own, 'd=WORK&m=DAYS&saved=x')).toMatchObject({ name: 'Orders', visibility: 'TEAM', teamRoleCode: 'FACILITIES', notes: 'Read weekly', kind: 'ANALYSIS', address: 'd=WORK&m=DAYS' })
  })
  it('restores a story with its steps and names the team it is shared with', () => {
    const story = { kind: 'STORY' as const, name: 'S', visibility: 'TEAM' as const, teamRoleCode: 'FINANCE', address: null, steps: [] }
    const earlier = [{ address: 'd=WORK&m=DAYS', caption: 'x' }]
    expect(requestOf(story, { address: null, steps: earlier })).toMatchObject({ address: null, steps: earlier })
    expect(visibilityText(story)).toBe('Shared with finance')
  })
  it('puts an arrangement and a figure owner into words', () => {
    const datasets = [{ code: 'WORK', label: 'Work orders', measures: [{ code: 'ORDERS', label: 'Work orders' }], dimensions: [{ code: 'VENDOR', label: 'Vendor' }] }] as unknown as Dataset[]
    expect(describeAddress('d=WORK&m=ORDERS&r=VENDOR', datasets)).toBe('Work orders: Work orders by Vendor')
    expect(governanceLine({ ownerRoleCode: 'LEGAL_RISK', certification: 'NOT_CERTIFIED', effectiveFrom: '2026-12-01', limitations: [] }, (d) => d))
      .toBe('Not certified. Owner: Legal and risk. Effective 2026-12-01.')
  })
  it('offers a starter only to a publisher', () => {
    expect(visibilityChoices(false).map((v) => v.value)).toEqual(['PERSONAL', 'TEAM', 'SHARED'])
    expect(visibilityChoices(true).map((v) => v.value)).toContain('STARTER')
  })
})
