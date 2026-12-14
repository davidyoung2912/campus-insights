import { describe, expect, it } from 'vitest'
import { constituentIntroSeen, markConstituentIntroSeen } from './constituentIntro'

const store = () => {
  const m = new Map<string, string>()
  return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => { m.set(k, v) } }
}

describe('constituent introductions', () => {
  it('remembers each app and profile separately', () => {
    const s = store()
    expect(constituentIntroSeen('family', 'guarantor', s)).toBe(false)
    markConstituentIntroSeen('family', 'guarantor', s)
    markConstituentIntroSeen('family', 'guarantor', s)
    expect(constituentIntroSeen('family', 'guarantor', s)).toBe(true)
    expect(constituentIntroSeen('family', 'payer', s)).toBe(false)
    expect(constituentIntroSeen('crew', 'guarantor', s)).toBe(false)
  })
  it('shows again, rather than failing, when storage is missing or broken', () => {
    expect(constituentIntroSeen('family', 'guarantor', null)).toBe(false)
    expect(() => markConstituentIntroSeen('family', 'guarantor', null)).not.toThrow()
    expect(constituentIntroSeen('family', 'guarantor', { getItem: () => '{nope' })).toBe(false)
  })
})
