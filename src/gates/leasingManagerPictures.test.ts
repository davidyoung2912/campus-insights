import { describe, expect, it } from 'vitest'
import { findingTilesPicture, planBarsPicture, planRailPicture } from '../features/constituent/domain/leasingRecoveryPictures'
import { audienceSplitPicture, spendBarsPicture, versionStepsPicture } from '../features/constituent/domain/leasingMarketingPictures'
import type { ManagerFinding, ManagerPlan, MarketingAudience, MarketingCampaign, MarketingVersion } from '../shared/api/types'

// The VP9 mappings: each picture says only what the response said.

describe('leasing manager and marketing pictures', () => {
  it('puts the worst findings first, grouped by severity', () => {
    const f = (id: string, severity: string) => ({ id, severity, title: id, propertyName: 'P', openedAtUtc: '2026-12-01T00:00:00Z' }) as unknown as ManagerFinding
    expect(findingTilesPicture([f('a', 'LOW'), f('b', 'CRITICAL')]).marks.map((m) => [m.id, m.group, m.state])).toEqual([['b', 'Critical', 'bad'], ['a', 'Low', 'neutral']])
  })
  it('hatches a plan value the server does not have', () => {
    const plan = { baseline: 40, current: null, target: 60, verdict: 'NO_DATA' } as unknown as ManagerPlan
    expect(planBarsPicture(plan).marks[1]).toMatchObject({ hidden: true, value: null, valueText: 'Not available', target: 60 })
  })
  it('calls a milestone overdue only while the plan is open', () => {
    const plan = (status: string) => ({ status, reviewOn: '2027-01-10', milestones: [{ id: 'm', title: 'T', dueOn: '2026-12-01', done: false }] }) as unknown as ManagerPlan
    expect(planRailPicture(plan('OPEN'), '2026-12-22').marks[0]!.state).toBe('bad')
    expect(planRailPicture(plan('CANCELLED'), '2026-12-22').marks[0]!.state).toBe('later')
  })
  it('steps a version through draft, review and published', () => {
    const v = [{ id: 'v', propertyName: 'P', versionNo: 1, status: 'IN_REVIEW' }] as unknown as MarketingVersion[]
    expect(versionStepsPicture(v).marks.map((m) => m.state)).toEqual(['done', 'current', 'later'])
  })
  it('hatches spend that was never loaded', () => {
    const c = [{ id: 'c', name: 'C', pacing: 'NO_DATA', spent: 0, plannedToDate: 100, budget: 200, propertyName: 'P' }] as unknown as MarketingCampaign[]
    expect(spendBarsPicture(c).marks[0]).toMatchObject({ hidden: true, value: null, valueText: 'No spend loaded' })
  })
  it('splits an audience into the server’s three groups', () => {
    const a = { eligible: 3, noConsent: 2, atLimit: 1 } as unknown as MarketingAudience
    expect(audienceSplitPicture(a).marks.map((m) => m.value)).toEqual([3, 2, 1])
  })
})
