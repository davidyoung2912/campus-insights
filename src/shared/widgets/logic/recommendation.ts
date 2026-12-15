import type { Recommendation, RecommendationEvidence, RecommendedStep } from '../../api/types'

/**
 * Recommended next steps on a chart (Phase 27 C5), framework-free. The server chooses the steps from playbooks held as data; this module only decides which charts ask, how a label reads and what
 * a drafted action opens with. A step is an investigation to confirm or rule out, never a finding about cause, and no improvement is promised.
 */
export const RECOMMENDATION_METRICS: readonly string[] = ['LEA-004', 'LEA-005', 'LEA-010', 'LEA-011', 'LEA-012', 'FIN-007', 'MNT-002', 'OCC-010', 'MKT-002', 'EXP-010', 'CRW-004']

/** Measures whose drafted action can be re-measured after its review period (Phase 27 C6). A stage conversion has no outcome check yet, so its steps offer no watch. */
export const OUTCOME_METRICS: readonly string[] = ['LEA-010', 'LEA-011', 'LEA-012']
export const hasOutcomeCheck = (metricCode: string | undefined | null): boolean => !!metricCode && OUTCOME_METRICS.includes(metricCode)

/** The permission the server checks for a measure's steps (`ConditionKinds.PermissionFor`); the chart asks only when the person holds it. */
export const recommendationPermission = (metricCode: string): string =>
  metricCode === 'FIN-007' || metricCode === 'EXP-010' ? 'FINANCE.READ' : metricCode === 'MNT-002' || metricCode === 'OCC-010' || metricCode === 'CRW-004' ? 'OPERATIONS.READ' : 'LEASING.READ'

export const hasRecommendations = (metricCode: string | undefined | null): boolean => !!metricCode && RECOMMENDATION_METRICS.includes(metricCode)

export type EvidenceLabel = 'KNOWN' | 'INDICATED' | 'POSSIBLE' | 'UNKNOWN'

const LABEL_WORDS: Record<EvidenceLabel, string> = { KNOWN: 'Known', INDICATED: 'Indicated', POSSIBLE: 'Possible', UNKNOWN: 'Unknown' }
const LABEL_HELP: Record<EvidenceLabel, string> = {
  KNOWN: 'Calculated from source data.',
  INDICATED: 'A measured relationship that fits an explanation. It is not proof of cause.',
  POSSIBLE: 'A hypothesis to investigate.',
  UNKNOWN: 'The data does not answer it.',
}

export const labelWord = (label: string): string => LABEL_WORDS[label as EvidenceLabel] ?? label
export const labelHelp = (label: string): string => LABEL_HELP[label as EvidenceLabel] ?? ''

/** Known lines first, then indicated; the order inside each stays as the server sent it. */
export function orderedEvidence(evidence: readonly RecommendationEvidence[]): RecommendationEvidence[] {
  const rank = (l: string) => (l === 'KNOWN' ? 0 : l === 'INDICATED' ? 1 : 2)
  return evidence.map((e, i) => ({ e, i })).sort((a, b) => rank(a.e.label) - rank(b.e.label) || a.i - b.i).map((x) => x.e)
}

/** A role code as words: REGIONAL_MANAGER becomes "Regional manager". */
export function roleWords(code: string): string {
  const t = code.toLowerCase().replaceAll('_', ' ').trim()
  return t ? t[0].toUpperCase() + t.slice(1) : code
}

/** The router state that opens the New action dialog pre-filled. The person reviews and saves; nothing is created here. */
export interface ActionDraftState {
  draftAction: string
  draftDetails: string
  draftDue: string
  /** The measure to re-measure and the playbook it came from. The server reads the baseline itself when the action is saved with the watch on. */
  draftMetric: string
  draftPlaybook: string
}

export function draftOf(step: RecommendedStep): ActionDraftState {
  return { draftAction: step.title.slice(0, 200), draftDetails: step.draftDetails.slice(0, 2000), draftDue: step.dueDate, draftMetric: step.expectedMetricCode, draftPlaybook: step.playbookCode }
}

/** Says who worded the steps, so a person knows what they are reading. The steps themselves always come from the playbooks; Winston may only reorder and reword them. */
export function wordingNote(r: Pick<Recommendation, 'wording' | 'steps'>): string {
  if (r.steps.length === 0) return ''
  return r.wording === 'MODEL'
    ? 'Winston ordered and reworded these steps from the playbooks. It cannot add a step or say why; the playbook wording is under each reworded step.'
    : 'These steps are the playbooks as written.'
}

/** The playbook's own words for a step Winston reworded, else null. */
export const playbookWords = (s: Pick<RecommendedStep, 'playbookText' | 'stepText'>): string | null => (s.playbookText && s.playbookText !== s.stepText ? s.playbookText : null)

/** What a panel says when there is nothing to recommend, so an empty answer is never read as "all is well". */
export function emptyNote(r: Recommendation): string {
  return r.status === 'NEEDS_DATA' ? 'There is nothing to recommend yet: the figures do not give a comparison to act on. That is unknown, not fine.' : ''
}
