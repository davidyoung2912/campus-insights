import type { MycroftFindingSummary } from '../api/types'

/** States a person can still act on; a baselined or recovered finding is not "found". */
const LIVE = new Set(['ACTIVE', 'REOPENED', 'ESCALATED', 'ACKNOWLEDGED', 'IN_PROGRESS', 'QUALIFIED', 'MONITORING_RECOVERY'])
const RANK: Record<string, number> = { CRITICAL: 4, HIGH: 3, MODERATE: 2, LOW: 1, INFORMATIONAL: 0 }

/** The most serious live finding for a property (and monitor, when given), and how many more there are. Null when there is none, or no property was named. */
export function chipFinding(findings: readonly MycroftFindingSummary[], propertyId: string | undefined, ruleCode?: string): { finding: MycroftFindingSummary; more: number } | null {
  if (!propertyId) return null
  const matches = findings.filter((f) => f.propertyId === propertyId && LIVE.has(f.state) && (!ruleCode || f.ruleCode === ruleCode)).sort((a, b) => (RANK[b.severity] ?? 0) - (RANK[a.severity] ?? 0))
  const [first] = matches
  return first ? { finding: first, more: matches.length - 1 } : null
}
