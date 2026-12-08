import { describe, expect, it } from 'vitest'
import { chosenAccount, chosenState } from './chosenAccount'

describe('the persona chosen before sign-in', () => {
  it('accepts a demonstration account', () => {
    expect(chosenAccount(chosenState('demo.cfo'))?.name).toBe('Finance')
  })

  it('ignores anything else', () => {
    for (const state of [null, undefined, 'demo.cfo', {}, { tryAs: 7 }, chosenState('someone@example.test')]) expect(chosenAccount(state)).toBeNull()
  })
})
