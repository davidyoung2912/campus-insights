import { describe, expect, it } from 'vitest'
import { markPersonaIntroSeen, personaIntroSeen } from './personaIntro'

const fake = () => { const m = new Map<string, string>(); return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => void m.set(k, v) } }

describe('persona introduction flag', () => {
  it('is unseen until marked, then seen for that persona only', () => {
    const s = fake()
    expect(personaIntroSeen('EXECUTIVE', s)).toBe(false)
    markPersonaIntroSeen('EXECUTIVE', s)
    expect(personaIntroSeen('EXECUTIVE', s)).toBe(true)
    expect(personaIntroSeen('COO', s)).toBe(false)
  })

  it('keeps earlier personas when another is marked, without duplicates', () => {
    const s = fake()
    markPersonaIntroSeen('EXECUTIVE', s); markPersonaIntroSeen('COO', s); markPersonaIntroSeen('COO', s)
    expect(JSON.parse(s.getItem('campus-insights:persona-intro-seen') ?? '[]')).toEqual(['EXECUTIVE', 'COO'])
  })

  it('treats damaged or missing storage as unseen and never throws', () => {
    const bad = { getItem: () => '{not json', setItem: () => { throw new Error('blocked') } }
    expect(personaIntroSeen('EXECUTIVE', bad)).toBe(false)
    expect(() => markPersonaIntroSeen('EXECUTIVE', bad)).not.toThrow()
    expect(personaIntroSeen('EXECUTIVE', null)).toBe(false)
  })
})
