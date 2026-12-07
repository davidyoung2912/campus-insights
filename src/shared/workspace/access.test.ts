import { describe, expect, it } from 'vitest'
import { canAdministerData, canUseAssistant } from './access'

describe('canUseAssistant', () => {
  it('needs both permissions', () => {
    expect(canUseAssistant(['AI.USE', 'PORTFOLIO.READ'])).toBe(true)
    expect(canUseAssistant(['AI.USE'])).toBe(false)
    expect(canUseAssistant(['PORTFOLIO.READ'])).toBe(false)
  })
})

describe('canAdministerData', () => {
  it('needs ADMIN.DATA', () => {
    expect(canAdministerData(['ADMIN.DATA'])).toBe(true)
    expect(canAdministerData(['PORTFOLIO.READ'])).toBe(false)
  })
})
