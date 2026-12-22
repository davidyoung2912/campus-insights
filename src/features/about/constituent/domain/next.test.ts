import { describe, expect, it } from 'vitest'
import { BUILD_LABELS, buildCounts, NEXT_PLANS } from './next'

describe('What\'s Next for the apps other than Campus Insights', () => {
  it('covers Living, Family, Crew, Leasing and Connect', () => {
    expect(Object.keys(NEXT_PLANS).sort()).toEqual(['capital', 'connect', 'crew', 'family', 'leasing', 'living', 'marketplace', 'projects', 'safety', 'talent'])
  })
  it('labels every item and keeps the label consistent with its notes', () => {
    for (const [id, plan] of Object.entries(NEXT_PLANS)) for (const h of plan.horizons) for (const i of h.items) {
      const where = `${id}/${i.title}`
      expect(BUILD_LABELS, where).toContain(i.status)
      if (i.status === 'Proposed') expect(i.today, where).toBe('')
      else expect(i.today.length, where).toBeGreaterThan(10)
      if (i.status === 'Built') expect(i.missing, where).toBe('')
      else expect(i.missing.length, where).toBeGreaterThan(10)
    }
  })
  it('has something proposed and a boundary for each app', () => {
    for (const [id, plan] of Object.entries(NEXT_PLANS)) {
      expect(buildCounts(plan).Proposed, id).toBeGreaterThan(0)
      expect(plan.boundaries.length, id).toBeGreaterThan(1)
    }
  })
  it('names no real company, university or person', () => {
    expect(JSON.stringify(NEXT_PLANS)).not.toMatch(/Entrata|Yardi|RealPage|University of|State University|FERPA/i)
  })
})
