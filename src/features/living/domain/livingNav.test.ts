import { describe, expect, it } from 'vitest'
import type { LivingMeData, LivingTabData } from '../../../shared/api/types'
import { activeTab, allSections, areaAttribute, findPage, landingOf, longDate, phaseLine, phaseTabs, whenPhrase } from './livingNav'

const tab = (key: string, route: string, area: string, pages: LivingTabData['pages'] = []): LivingTabData => ({ key, label: key, route, area, pages })
const pay = tab('daily-pay', '/living/daily/pay', 'gold', [{ key: 'balance', label: 'Balance', route: '/living/daily/pay', availability: 'PREVIEW' }])
const fix = tab('daily-fix', '/living/daily/fix', 'teal', [
  { key: 'report', label: 'Report', route: '/living/daily/fix', availability: 'PLANNED' },
  { key: 'track', label: 'Track', route: '/living/daily/fix/track', availability: 'PLANNED' },
])
const tabs = [tab('home', '/living', 'blue'), pay, fix, tab('me', '/living/me', 'plum')]

describe('activeTab', () => {
  it('matches the longest route, and Home only exactly', () => {
    expect(activeTab('/living', tabs)?.key).toBe('home')
    expect(activeTab('/living/daily/fix/track', tabs)?.key).toBe('daily-fix')
    expect(activeTab('/living/me/settings', tabs)?.key).toBe('me')
    expect(activeTab('/living/daily/nowhere', tabs)).toBeUndefined()
    expect(activeTab('/living/daily/pay/', tabs)?.key).toBe('daily-pay')
  })
})

describe('findPage', () => {
  it('finds a page by its exact route and ignores addresses outside the phase', () => {
    expect(findPage('/living/daily/fix/track', tabs)?.page.key).toBe('track')
    expect(findPage('/living/daily/pay', tabs)?.page.key).toBe('balance')
    expect(findPage('/living/move-out/checklist', tabs)).toBeNull()
  })
  it('names the landing page of a tab', () => {
    expect(landingOf(fix)?.key).toBe('report')
    expect(phaseTabs(tabs).map((t) => t.key)).toEqual(['daily-pay', 'daily-fix'])
  })
})

describe('area', () => {
  it('sets no data-area for blue or an unknown word', () => {
    expect(areaAttribute(tab('x', '/x', 'blue'))).toBeUndefined()
    expect(areaAttribute(tab('x', '/x', 'chartreuse'))).toBeUndefined()
    expect(areaAttribute(pay)).toBe('gold')
  })
})

describe('wording', () => {
  it('says when in plain words', () => {
    expect(whenPhrase(0)).toBe('today')
    expect(whenPhrase(1)).toBe('tomorrow')
    expect(whenPhrase(12)).toBe('in 12 days')
    expect(whenPhrase(-1)).toBe('yesterday')
    expect(whenPhrase(-3)).toBe('3 days ago')
  })
  it('reads a date by hand, so a time zone cannot move the day', () => {
    expect(longDate('2027-01-05')).toBe('5 January 2027')
    expect(longDate('2026-12-31T23:30:00Z')).toBe('31 December 2026')
    expect(longDate('nonsense')).toBe('nonsense')
  })
  const p = { daysToMoveIn: 12, daysToLeaseEnd: 300, moveInDate: '2026-12-25', leaseEnd: '2027-10-14' }
  it('speaks of the move-in date before moving in, and the lease end after', () => {
    expect(phaseLine('PRE_ARRIVAL', p)).toBe('You move in in 12 days, on 25 December 2026.')
    expect(phaseLine('MOVE_IN', { ...p, daysToMoveIn: -1 })).toBe('Day 2 in your new home.')
    expect(phaseLine('DAILY', p)).toBe('Your lease ends in 300 days, on 14 October 2027.')
    expect(phaseLine('MOVE_OUT', { ...p, daysToLeaseEnd: 0 })).toBe('Your lease ends today, on 14 October 2027.')
    expect(phaseLine('MOVE_OUT', { ...p, daysToLeaseEnd: -2 })).toBe('Your lease ended on 14 October 2027.')
  })
})

describe('allSections', () => {
  it('lists Home, each phase tab with its pages and Me, with each page status', () => {
    const groups = allSections({ tabs } as Pick<LivingMeData, 'tabs'>)
    expect(groups.map((g) => g.label)).toEqual(['Home', 'daily-pay', 'daily-fix', 'Me'])
    expect(groups[1].items[0]).toEqual({ key: expect.any(String), label: 'Balance', route: '/living/daily/pay', status: 'PREVIEW' })
    expect(groups[2].items.map((i) => i.status)).toEqual(['PLANNED', 'PLANNED'])
    expect(groups[3].items.map((i) => i.route)).toContain('/living/me/settings')
    expect(groups[3].items.map((i) => i.route)).toContain('/living/me/notifications')
    expect(groups[0].items.map((i) => i.route)).toEqual(['/living', '/living/updates'])
  })
})
