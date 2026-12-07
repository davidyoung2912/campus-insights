import { describe, expect, it } from 'vitest'
import type { BriefingItemData } from '../api/types'
import { parseDismissed, pruneDismissed, safeBriefingRoute, split, summaryLine } from './briefing'

const item = (code: string): BriefingItemData => ({ code, severity: 'HIGH', text: code, rule: 'r' })

describe('briefing dismissals', () => {
  it('reads a stored list defensively', () => {
    expect(parseDismissed(null)).toEqual([])
    expect(parseDismissed('not json')).toEqual([])
    expect(parseDismissed('{"a":1}')).toEqual([])
    expect(parseDismissed('["a",3,"","b"]')).toEqual(['a', 'b'])
  })
  it('drops codes that are no longer in the briefing', () => {
    expect(pruneDismissed(['a', 'gone'], [item('a'), item('b')])).toEqual(['a'])
  })
  it('splits shown from hidden by code, so a changed code comes back', () => {
    const { shown, hidden } = split([item('ACTIONS_OVERDUE:2'), item('EXCEPTION:1')], ['ACTIONS_OVERDUE:1', 'EXCEPTION:1'])
    expect(shown.map((i) => i.code)).toEqual(['ACTIONS_OVERDUE:2'])
    expect(hidden.map((i) => i.code)).toEqual(['EXCEPTION:1'])
  })
})

describe('briefing text and routes', () => {
  it('says plainly when nothing needs the person', () => {
    expect(summaryLine(0)).toBe('Nothing needs you right now.')
    expect(summaryLine(1)).toBe('One thing needs you.')
    expect(summaryLine(3)).toBe('3 things need you.')
  })
  it('links only in-app routes', () => {
    expect(safeBriefingRoute('/work?tab=actions&view=mine')).toBe('/work?tab=actions&view=mine')
    expect(safeBriefingRoute('/work/exceptions/abc-123')).toBe('/work/exceptions/abc-123')
    expect(safeBriefingRoute('//evil.example')).toBeNull()
    expect(safeBriefingRoute('https://evil.example')).toBeNull()
    expect(safeBriefingRoute('javascript:alert(1)')).toBeNull()
    expect(safeBriefingRoute(undefined)).toBeNull()
  })
})
