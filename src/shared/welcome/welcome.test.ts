import { describe, expect, it } from 'vitest'
import { markWelcomeSeen, welcomeSeen, WELCOME_KEY } from './welcome'

const memory = () => {
  const data = new Map<string, string>()
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => void data.set(k, v) }
}

describe('first-run welcome', () => {
  it('is unseen until marked, then seen', () => {
    const s = memory()
    expect(welcomeSeen(s)).toBe(false)
    markWelcomeSeen(s)
    expect(s.getItem(WELCOME_KEY)).toBe('1')
    expect(welcomeSeen(s)).toBe(true)
  })

  it('shows again when storage is missing or throws', () => {
    expect(welcomeSeen(null)).toBe(false)
    const broken = { getItem: () => { throw new Error('blocked') }, setItem: () => { throw new Error('blocked') } }
    expect(welcomeSeen(broken)).toBe(false)
    expect(() => markWelcomeSeen(broken)).not.toThrow()
  })
})
