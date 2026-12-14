import { describe, expect, it } from 'vitest'
import { livingIntroSeen, markLivingIntroSeen } from './livingIntro'

const fake = () => { const m = new Map<string, string>(); return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => void m.set(k, v) } }

describe('Campus Living phase introduction flag', () => {
  it('is unseen until marked, then seen for that phase only', () => {
    const s = fake()
    expect(livingIntroSeen('PRE_ARRIVAL', s)).toBe(false)
    markLivingIntroSeen('PRE_ARRIVAL', s)
    expect(livingIntroSeen('PRE_ARRIVAL', s)).toBe(true)
    expect(livingIntroSeen('MOVE_IN', s)).toBe(false)
  })
  it('keeps earlier phases when another is marked, without duplicates', () => {
    const s = fake()
    markLivingIntroSeen('PRE_ARRIVAL', s); markLivingIntroSeen('MOVE_IN', s); markLivingIntroSeen('MOVE_IN', s)
    expect(JSON.parse(s.getItem('campus-living:phase-intro-seen') ?? '[]')).toEqual(['PRE_ARRIVAL', 'MOVE_IN'])
  })
  it('treats damaged or missing storage as unseen and never throws', () => {
    const bad = { getItem: () => '{not json', setItem: () => { throw new Error('blocked') } }
    expect(livingIntroSeen('DAILY', bad)).toBe(false)
    expect(() => markLivingIntroSeen('DAILY', bad)).not.toThrow()
    expect(livingIntroSeen('DAILY', null)).toBe(false)
  })
})
