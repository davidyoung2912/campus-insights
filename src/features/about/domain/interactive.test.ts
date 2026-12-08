import { describe, expect, it } from 'vitest'
import { SITE_PAGES } from './content'
import { AT_RISK_LIMIT, bedsToTarget, boardOrder, countOf, INTERESTS, moveOn, readInterest, riskOf, saveInterest, START_TURNS } from './interactive'

const memory = () => {
  const data = new Map<string, string>()
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => { data.set(k, v) }, removeItem: (k: string) => { data.delete(k) } }
}

describe('About things to play with', () => {
  it('points each interest at real pages and remembers only a listed one', () => {
    const paths = new Set(SITE_PAGES.map((p) => p.path))
    for (const i of INTERESTS) for (const p of i.pages) expect(paths.has(p), p).toBe(true)
    const store = memory()
    saveInterest(store, 'finance')
    expect(readInterest(store)?.label).toBe('Money and reporting')
    saveInterest(store, 'nonsense')
    expect(readInterest(store)).toBeNull()
    saveInterest(store, null)
    expect(readInterest(null)).toBeNull()
  })

  it('judges a turn as the server does', () => {
    expect(riskOf({ unit: 'a', stage: 6, daysLeft: -3 })).toBe('Ready')
    expect(riskOf({ unit: 'a', stage: 3, daysLeft: -1 })).toBe('Late')
    expect(riskOf({ unit: 'a', stage: 3, daysLeft: 5 })).toBe('At risk') // 3 stages left need 6 days
    expect(riskOf({ unit: 'a', stage: 3, daysLeft: 6 })).toBe('On track')
  })

  it('starts over the warning limit and can be brought under it', () => {
    let turns = [...START_TURNS]
    expect(countOf(turns, 'At risk', 'Late')).toBeGreaterThan(AT_RISK_LIMIT)
    for (let n = 0; n < 40 && countOf(turns, 'At risk', 'Late') > AT_RISK_LIMIT; n += 1) turns = moveOn(turns, boardOrder(turns)[0]!.unit)
    expect(countOf(turns, 'At risk', 'Late')).toBeLessThanOrEqual(AT_RISK_LIMIT)
  })

  it('spreads the beds still to lease over the weeks left', () => {
    expect(bedsToTarget(600, 468, 36)).toEqual({ remaining: 132, perWeek: 132 / 36 })
    expect(bedsToTarget(400, 468, 36).remaining).toBe(0)
    expect(bedsToTarget(600, 468, 0).perWeek).toBeNull()
  })
})
