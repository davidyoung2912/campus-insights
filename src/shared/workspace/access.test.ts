import { describe, expect, it } from 'vitest'
import { canUseAssistant } from './access'

describe('canUseAssistant', () => {
  it('needs both permissions', () => {
    expect(canUseAssistant(['AI.USE', 'PORTFOLIO.READ'])).toBe(true)
    expect(canUseAssistant(['AI.USE'])).toBe(false)
    expect(canUseAssistant(['PORTFOLIO.READ'])).toBe(false)
  })
})
