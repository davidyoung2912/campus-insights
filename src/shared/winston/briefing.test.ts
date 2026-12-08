import { describe, expect, it } from 'vitest'
import type { BriefingItemData } from '../api/types'
import { NO_PREFS, addDays, digestLine, dismiss, itemText, kindLabel, mute, parseAlertPrefs, parseDigestDay, restore, safeBriefingRoute, shouldShowDigest, snooze, split, summaryLine, unmute } from './briefing'

const item = (code: string, severity: BriefingItemData['severity'] = 'HIGH'): BriefingItemData => ({ code, severity, text: code, rule: 'r' })
const today = '2026-12-07'
const shownCodes = (items: BriefingItemData[], prefs = NO_PREFS, day = today) => split(items, prefs, day).shown.map((i) => i.code)

describe('putting alerts aside', () => {
  it('reads a saved layout defensively', () => {
    expect(parseAlertPrefs(undefined)).toEqual(NO_PREFS)
    expect(parseAlertPrefs({ dismissed: 'a', snoozed: 3, muted: null })).toEqual(NO_PREFS)
    expect(parseAlertPrefs({ dismissed: ['a', 3, ''], snoozed: { b: '2026-12-09', c: 'soon' }, muted: ['K'] })).toEqual({ dismissed: ['a'], snoozed: { b: '2026-12-09' }, muted: ['K'] })
  })
  it('dismisses by code, so a changed situation comes back', () => {
    const prefs = dismiss(NO_PREFS, 'ACTIONS_OVERDUE:1')
    expect(shownCodes([item('ACTIONS_OVERDUE:1')], prefs)).toEqual([])
    expect(shownCodes([item('ACTIONS_OVERDUE:2')], prefs)).toEqual(['ACTIONS_OVERDUE:2'])
  })
  it('snoozes for the days given, even when the count moves', () => {
    const prefs = snooze(NO_PREFS, 'ACTIONS_OVERDUE:1', 7, today)
    expect(shownCodes([item('ACTIONS_OVERDUE:3')], prefs, '2026-12-13')).toEqual([])
    expect(shownCodes([item('ACTIONS_OVERDUE:3')], prefs, '2026-12-14')).toEqual(['ACTIONS_OVERDUE:3'])
  })
  it('snoozes one exception without hiding the others', () => {
    expect(shownCodes([item('EXCEPTION:1'), item('EXCEPTION:2')], snooze(NO_PREFS, 'EXCEPTION:1', 1, today))).toEqual(['EXCEPTION:2'])
  })
  it('never mutes a critical item', () => {
    const prefs = mute(NO_PREFS, 'EXCEPTION')
    expect(shownCodes([item('EXCEPTION:1'), item('EXCEPTION:2', 'CRITICAL')], prefs)).toEqual(['EXCEPTION:2'])
    expect(shownCodes([item('EXCEPTION:1')], unmute(prefs, 'EXCEPTION'))).toEqual(['EXCEPTION:1'])
  })
  it('brings a dismissed or snoozed item back, and drops snoozes that have run out', () => {
    const prefs = snooze(dismiss(NO_PREFS, 'PARTNER_DUE:2'), 'PARTNER_DUE:2', 1, today)
    expect(shownCodes([item('PARTNER_DUE:2')], restore(prefs, 'PARTNER_DUE:2'))).toEqual(['PARTNER_DUE:2'])
    expect(Object.keys(snooze(prefs, 'LEGAL_DUE:1', 1, '2027-01-01').snoozed)).toEqual(['LEGAL_DUE'])
  })
  it('counts days across a month end and names a kind it does not know', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01')
    expect(kindLabel('SOMETHING_NEW')).toBe('Something new')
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

describe('daily digest', () => {
  it('is shown once a day and only when something needs the person', () => {
    expect(shouldShowDigest(null, '2026-12-07', 2)).toBe(true)
    expect(shouldShowDigest('2026-12-06', '2026-12-07', 1)).toBe(true)
    expect(shouldShowDigest('2026-12-07', '2026-12-07', 2)).toBe(false)
    expect(shouldShowDigest(null, '2026-12-07', 0)).toBe(false)
  })
  it('reads the stored day defensively', () => {
    expect(parseDigestDay('2026-12-07')).toBe('2026-12-07')
    expect(parseDigestDay('yesterday')).toBeNull()
    expect(parseDigestDay(null)).toBeNull()
  })
  it('names the count and the most severe item', () => {
    const a: BriefingItemData = { code: 'a', severity: 'MEDIUM', text: 'Soon thing.', rule: 'r' }
    const b: BriefingItemData = { code: 'b', severity: 'CRITICAL', text: 'Critical thing.', rule: 'r' }
    expect(digestLine([a, b])).toBe('Today’s digest: 2 things need you. Most urgent: Critical thing.')
  })
})

describe('item text', () => {
  it('drops the severity the badge already says, and nothing else', () => {
    expect(itemText({ severity: 'HIGH', text: 'High: Pace below target at Alder Hall.' })).toBe('Pace below target at Alder Hall.')
    expect(itemText({ severity: 'HIGH', text: 'Net operating income is below budget.' })).toBe('Net operating income is below budget.')
  })
})
