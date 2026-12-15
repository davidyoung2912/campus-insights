import { describe, expect, it } from 'vitest'
import type { RecommendedStep } from '../../api/types'
import { RECOMMENDATION_METRICS, playbookWords, wordingNote, draftOf, hasOutcomeCheck, hasRecommendations, recommendationPermission, labelHelp, labelWord, orderedEvidence, roleWords } from './recommendation'

const step: RecommendedStep = {
  playbookCode: 'PACE-CONTRIBUTORS', title: 'Check the properties that contribute most to the pace gap', stepText: 'Compare.', ownerRoleCode: 'REGIONAL_MANAGER',
  dueDate: '2026-12-28', dueReason: 'Re-measure LEA-012.', expectedMetricCode: 'LEA-012', approvalRequired: true, draftDetails: 'Seen: x\nTo do: y',
}

describe('chart recommendations', () => {
  it('asks only for measures that have a playbook family', () => {
    expect(RECOMMENDATION_METRICS).toEqual(['LEA-004', 'LEA-005', 'LEA-010', 'LEA-011', 'LEA-012', 'FIN-007', 'MNT-002', 'OCC-010', 'MKT-002', 'EXP-010', 'CRW-004'])
    expect(recommendationPermission('MKT-002')).toBe('LEASING.READ')
    expect(recommendationPermission('EXP-010')).toBe('FINANCE.READ')
    expect(hasOutcomeCheck('MKT-002')).toBe(false)
    expect(hasOutcomeCheck('EXP-010')).toBe(false)
    expect(hasRecommendations('LEA-012')).toBe(true)
    expect(hasRecommendations('LEA-005')).toBe(true)
    expect(hasOutcomeCheck('LEA-005')).toBe(false)
    expect(hasRecommendations('OCC-010')).toBe(true)
    expect(hasOutcomeCheck('OCC-010')).toBe(false)
    expect(hasRecommendations('MNT-002')).toBe(true)
    expect(hasOutcomeCheck('MNT-002')).toBe(false)
    expect(hasOutcomeCheck('LEA-012')).toBe(true)
    expect(hasRecommendations('FIN-007')).toBe(true)
    expect(hasOutcomeCheck('FIN-007')).toBe(false)
    expect(recommendationPermission('FIN-007')).toBe('FINANCE.READ')
    expect(recommendationPermission('MNT-002')).toBe('OPERATIONS.READ')
    expect(recommendationPermission('LEA-012')).toBe('LEASING.READ')
    expect(hasRecommendations('FIN-001')).toBe(false)
    expect(hasRecommendations(undefined)).toBe(false)
  })
  it('words the four labels and keeps known evidence ahead of indicated', () => {
    expect(['KNOWN', 'INDICATED', 'POSSIBLE', 'UNKNOWN'].map(labelWord)).toEqual(['Known', 'Indicated', 'Possible', 'Unknown'])
    expect(labelHelp('INDICATED')).toMatch(/not proof of cause/)
    const ordered = orderedEvidence([{ label: 'INDICATED', text: 'b' }, { label: 'KNOWN', text: 'a' }, { label: 'KNOWN', text: 'c' }])
    expect(ordered.map((e) => e.text)).toEqual(['a', 'c', 'b'])
  })
  it('says who worded the steps and keeps the playbook words for a reworded one', () => {
    expect(wordingNote({ wording: 'PLAYBOOK', steps: [step] })).toMatch(/as written/)
    expect(wordingNote({ wording: 'MODEL', steps: [step] })).toMatch(/cannot add a step/)
    expect(wordingNote({ wording: 'MODEL', steps: [] })).toBe('')
    expect(playbookWords({ ...step, playbookText: 'Original.' })).toBe('Original.')
    expect(playbookWords({ ...step, playbookText: 'Compare.' })).toBeNull()
    expect(playbookWords(step)).toBeNull()
  })
  it('turns a role code into words', () => {
    expect(roleWords('REGIONAL_MANAGER')).toBe('Regional manager')
    expect(roleWords('ANALYST')).toBe('Analyst')
  })
  it('drafts an action from a step: title, details and due date, capped', () => {
    const d = draftOf({ ...step, title: 'x'.repeat(300), draftDetails: 'y'.repeat(3000) })
    expect(d.draftAction).toHaveLength(200)
    expect(d.draftDetails).toHaveLength(2000)
    expect(draftOf(step)).toEqual({ draftAction: step.title, draftDetails: step.draftDetails, draftDue: '2026-12-28', draftMetric: step.expectedMetricCode, draftPlaybook: step.playbookCode })
  })
})
