import { describe, expect, it } from 'vitest'
import { INTRO_CODES } from './introCodes'
import { PERSONA_INTROS } from './personaIntros'

describe('the introduction codes', () => {
  it('lists exactly the personas that have an introduction', () => {
    expect([...INTRO_CODES].sort()).toEqual(PERSONA_INTROS.map((p) => p.code).sort())
  })
})
