import { beforeEach, describe, expect, it } from 'vitest'
import { chosenPersona, choosePersona, forgetPersonas, PERSONA_KEY } from './personaChoice'

const fake = () => {
  const data = new Map<string, string>()
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => { data.set(k, v) } }
}

beforeEach(() => forgetPersonas())

describe('the chosen persona', () => {
  it('is kept per app and can be cleared', () => {
    const s = fake()
    choosePersona('capital', 'investor', s)
    choosePersona('safety', 'resident', s)
    forgetPersonas()
    expect(chosenPersona('capital', s)).toBe('investor')
    choosePersona('capital', null, s)
    forgetPersonas()
    expect(chosenPersona('capital', s)).toBeNull()
    expect(chosenPersona('safety', s)).toBe('resident')
  })
  it('ignores a damaged entry', () => {
    const s = fake()
    s.setItem(PERSONA_KEY, 'not json')
    expect(chosenPersona('talent', s)).toBeNull()
  })
})
