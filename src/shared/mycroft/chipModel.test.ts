import { describe, expect, it } from 'vitest'
import type { MycroftFindingSummary } from '../api/types'
import { chipFinding } from './chipModel'

const f = (over: Partial<MycroftFindingSummary>): MycroftFindingSummary => ({
  id: 'f0000000-0000-0000-0000-000000000001', ruleCode: 'OPS-001', ruleName: 'Critical work order aging', title: 'A work order', summary: 's', severity: 'HIGH', state: 'ACTIVE', propertyId: 'p1', propertyCode: 'P-1', propertyName: 'Hall',
  entityType: null, entityCode: null, openedAtUtc: '2026-12-14T08:00:00Z', lastEvaluatedAtUtc: '2026-12-14T09:00:00Z', occurrenceCount: 1, audienceClass: 'OWNER', qualifiedReason: null, ...over,
} as MycroftFindingSummary)

describe('the "Mycroft found this" chip', () => {
  it('names the most serious live finding for the property and counts the rest', () => {
    const hit = chipFinding([f({ id: 'a', severity: 'LOW' }), f({ id: 'b', severity: 'CRITICAL' }), f({ id: 'c', severity: 'HIGH' })], 'p1')
    expect(hit?.finding.id).toBe('b')
    expect(hit?.more).toBe(2)
  })
  it('ignores other properties, other monitors, and findings that are no longer live', () => {
    expect(chipFinding([f({ propertyId: 'p2' })], 'p1')).toBeNull()
    expect(chipFinding([f({ ruleCode: 'LEAS-001' })], 'p1', 'OPS-001')).toBeNull()
    expect(chipFinding([f({ state: 'RECOVERED' }), f({ state: 'BASELINED' })], 'p1')).toBeNull()
  })
  it('shows nothing without a property', () => expect(chipFinding([f({})], undefined)).toBeNull())
})
