import { describe, expect, it } from 'vitest'
import { deliveryText, followUpProblems, recipientStatusText } from './sharingModel'

describe('sharing model', () => {
  it('words recipient status', () => {
    expect(recipientStatusText('APPROVED')).toBe('approved')
    expect(recipientStatusText('REQUESTED')).toBe('waiting for approval')
  })
  it('words delivery state and the reason for a failure', () => {
    expect(deliveryText('DELIVERED')).toBe('delivered')
    expect(deliveryText('QUEUED')).toBe('queued')
    expect(deliveryText('FAILED', 'FORBIDDEN')).toMatch(/lacks access/)
    expect(deliveryText('FAILED', 'WHAT')).toBe('failed, the run failed')
    expect(deliveryText('FAILED')).toBe('failed')
  })
  it('checks the follow-up form', () => {
    expect(followUpProblems({ title: 'Chase the budget variance', property: 'p', priority: 'HIGH' })).toEqual({})
    expect(Object.keys(followUpProblems({ title: ' ', property: '', priority: 'LOW' })).sort()).toEqual(['property', 'title'])
  })
})
