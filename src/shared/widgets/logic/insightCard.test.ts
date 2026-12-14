import { describe, expect, it } from 'vitest'
import type { Recommendation, RecommendedStep } from '../../api/types'
import { CARD_ORDER, buildInsightCard, interpretationOf, monitorState, significanceText } from './insightCard'

const step: RecommendedStep = {
  playbookCode: 'PACE-CONTRIBUTORS', title: 'Check the contributors', stepText: 'Compare each property with last year.', ownerRoleCode: 'REGIONAL_MANAGER', dueDate: '2026-12-28',
  dueReason: 'Two weeks lets one more checkpoint land.', expectedMetricCode: 'LEA-012', approvalRequired: true, draftDetails: 'x',
}
const rec = (over: Partial<Recommendation> = {}): Recommendation => ({
  conditionKind: 'PACE_GAP', metricCode: 'LEA-012', observation: 'Pace is 10 beds behind last year.', significanceType: 'COMPARISON_GAP', significanceValue: -10, significanceUnit: 'BEDS', asOfDate: '2026-12-14',
  evidence: [{ label: 'KNOWN', text: 'a' }, { label: 'KNOWN', text: 'b' }], hypotheses: [], steps: [step], expectedOutcome: null, limitations: ['The chart alone does not establish the cause.'], status: 'READY_FOR_REVIEW', ...over,
} as Recommendation)

describe('insight card', () => {
  it('always answers the nine questions in the same order', () => {
    const c = buildInsightCard(rec(), [], true)
    expect(c.rows.map((r) => r.key)).toEqual([...CARD_ORDER])
    expect(c.rows).toHaveLength(9)
    expect(c.rows.every((r) => r.text.length > 0 && r.label.length > 0)).toBe(true)
  })

  it('never promises an improvement or names a cause', () => {
    const rows = buildInsightCard(rec(), [], true).rows
    expect(rows.find((r) => r.key === 'expectedOutcome')!.text).toContain('No improvement is estimated')
    expect(rows.find((r) => r.key === 'expectedOutcome')!.text).toContain('LEA-012 is re-measured by')
    expect(rows.find((r) => r.key === 'interpretation')!.text).toContain('does not say why')
    expect(rows.map((r) => r.text).join(' ')).not.toMatch(/confirmed cause|will (improve|recover)/i)
  })

  it('names a role and not a person, and says the action is not started', () => {
    const rows = buildInsightCard(rec(), [], true).rows
    expect(rows.find((r) => r.key === 'ownership')!.text).toContain('Regional manager (a role, not a named person')
    expect(rows.find((r) => r.key === 'actionState')!.text).toContain('Action: not started')
  })

  it('gives the size with its unit and sign and no verdict', () => {
    expect(significanceText('COMPARISON_GAP', -10, 'BEDS')).toContain('-10 beds')
    expect(significanceText('COMPARISON_GAP', 3.25, 'POINTS')).toContain('+3.3 points')
    expect(significanceText('COMPARISON_GAP', 3.25, 'POINTS')).toContain('good or bad depends on the measure')
    expect(significanceText('COMPARISON_GAP', null, 'POINTS')).toContain('unknown, not zero')
  })

  it('reads the interpretation from the labels and the hypotheses, never as a confirmed cause', () => {
    expect(interpretationOf(rec())).toBe('OBSERVED')
    expect(interpretationOf(rec({ evidence: [{ label: 'INDICATED', text: 'x' }] as Recommendation['evidence'] }))).toBe('INDICATED')
    expect(interpretationOf(rec({ hypotheses: [{ label: 'POSSIBLE', text: 'h' }] as Recommendation['hypotheses'] }))).toBe('POSSIBLE')
    expect(interpretationOf(rec({ status: 'NEEDS_DATA' }))).toBe('UNKNOWN')
  })

  it('says where Mycroft stands from the newest mark', () => {
    expect(monitorState(false, [])).toBe('NOT_MONITORED')
    expect(monitorState(true, [])).toBe('NONE')
    expect(monitorState(true, [{ kind: 'OPENED', atUtc: '2026-12-01T00:00:00Z' }, { kind: 'RECOVERED', atUtc: '2026-12-10T00:00:00Z' }])).toBe('RECOVERED')
    expect(monitorState(true, [{ kind: 'RECOVERED', atUtc: '2026-12-01T00:00:00Z' }, { kind: 'OPENED', atUtc: '2026-12-10T00:00:00Z' }])).toBe('OPEN')
    expect(buildInsightCard(rec(), [{ kind: 'OPENED', atUtc: '2026-12-10T00:00:00Z' }] as never, true).rows.find((r) => r.key === 'actionState')!.tone).toBe('attention')
  })

  it('with nothing to compare offers no step and says so', () => {
    const c = buildInsightCard(rec({ steps: [], status: 'NEEDS_DATA', significanceValue: null, evidence: [] }), null, false)
    expect(c.steps).toHaveLength(0)
    expect(c.rows.find((r) => r.key === 'nextStep')!.text).toContain('No step is offered')
    expect(c.rows.find((r) => r.key === 'actionState')!.text).toContain('No Mycroft monitor')
  })

  it('shows at most three steps', () => {
    expect(buildInsightCard(rec({ steps: [step, step, step, step] }), [], true).steps).toHaveLength(3)
  })
})
