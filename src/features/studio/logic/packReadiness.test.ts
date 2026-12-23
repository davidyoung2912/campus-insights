import { describe, expect, it } from 'vitest'
import { packReadiness } from './studioModel'

describe('pack readiness', () => {
  it('names each section and what is flagged on it', () => {
    const text = packReadiness([
      { title: 'Executive', dataStatus: 'CURRENT', asOfUtc: '2026-03-20T00:00:00Z' },
      { title: 'Finance', dataStatus: 'STALE', uncertified: 2 },
      { title: 'The capital page' },
    ])
    expect(text.split('\n')[0]).toBe('Check 2 of 3 sections before you send this.')
    expect(text).toContain('Executive: nothing flagged (as of 2026-03-20).')
    expect(text).toContain('Finance: data stale; 2 figures not certified.')
    expect(text).toContain('The capital page: not in the pack.')
  })
  it('says so when nothing is flagged', () => {
    expect(packReadiness([{ title: 'Investor', dataStatus: 'CURRENT' }])).toContain('Nothing is flagged on any section.')
  })
})
