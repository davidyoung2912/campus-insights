import { describe, expect, it } from 'vitest'
import type { VendorAdminData } from '../../../shared/api/types'
import { vendorAction, vendorSummary } from './vendorDirectory'

describe('the company and worker action', () => {
  it('reinstates a suspended row and suspends any other', () => {
    expect(vendorAction('SUSPENDED').next).toBe('ACTIVE')
    expect(vendorAction('ACTIVE').next).toBe('SUSPENDED')
    expect(vendorAction('EXPIRED').next).toBe('SUSPENDED')
  })
})

describe('the company summary', () => {
  const v = {
    id: 'a', name: 'Alpha', storedStatus: 'ACTIVE', state: 'ACTIVE', stateLabel: 'Active', categories: [],
    coverage: [{ propertyName: 'P', approved: true }, { propertyName: 'Q', approved: false }],
    workers: [{ canBeAssigned: true }, { canBeAssigned: false }],
    documents: [{ state: 'EXPIRED' }, { state: 'ACTIVE' }],
  } as unknown as VendorAdminData
  it('counts workers, approved properties, ended documents and workers who cannot take work', () =>
    expect(vendorSummary(v)).toBe('2 workers, 1 approved property, 1 document ended, 1 not assignable'))
})
