import { describe, expect, it } from 'vitest'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { SITE_PAGES } from './content'
import { ASK_STEPS, COVERAGE, DUTIES, FAMILIES, MORE_TOUR, OVERVIEW_FAQ, TRY_THESE } from './sections'

describe('About site sections', () => {
  it('puts the technical pages after the tour', () => {
    expect(SITE_PAGES.map((p) => p.path)).toContain('status')
    const technical = SITE_PAGES.filter((p) => p.group === 'technical')
    expect(technical.map((p) => p.path)).toEqual(['architecture', 'entrata', 'trust', 'security', 'status'])
    expect(SITE_PAGES.slice(-technical.length)).toEqual(technical)
    // The tour, then the North Star (a vision), end the main menu.
    expect(SITE_PAGES.slice(-technical.length - 2, -technical.length).map((p) => p.path)).toEqual(['demo', 'north-star'])
  })

  it('tours only real demonstration accounts', () => {
    const names = new Set(DEMO_ACCOUNTS.map((a) => a.username))
    for (const s of MORE_TOUR) expect(names.has(s.username), s.username).toBe(true)
  })

  it('keeps the coverage figures adding up (the outcomes of those checked)', () => {
    const n = (label: string) => Number(COVERAGE.find((c) => c.label === label)?.value)
    expect(n('built') + n('partly built') + n('not built') + n('recorded decisions')).toBe(n('checked one by one'))
  })

  it('has real content in every list', () => {
    expect(FAMILIES.length).toBeGreaterThan(10)
    expect(new Set(FAMILIES.map((f) => f.code)).size).toBe(FAMILIES.length)
    expect(ASK_STEPS.length).toBe(6)
    expect(DUTIES.length).toBeGreaterThanOrEqual(6)
    expect(OVERVIEW_FAQ.length).toBeGreaterThanOrEqual(5)
    expect(TRY_THESE.length).toBeGreaterThanOrEqual(5)
  })
})
