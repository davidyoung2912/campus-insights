import type { MycroftAdminFinding, MycroftRuleSummary, MycroftWorkerState } from '../../../shared/api/types'

export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'
interface View { label: string; tone: Tone }

const AGENT: Record<string, View> = {
  RUNNING: { label: 'Running', tone: 'good' },
  PAUSED: { label: 'Paused', tone: 'watch' },
  STALLED: { label: 'Stalled', tone: 'bad' },
  UNKNOWN: { label: 'Not reported', tone: 'neutral' },
  NOT_INSTALLED: { label: 'Not installed', tone: 'bad' },
}
export const agentView = (state: string): View => AGENT[state] ?? { label: state, tone: 'neutral' }

const WORKER: Record<string, View> = {
  RUNNING: { label: 'Running', tone: 'good' },
  FAILING: { label: 'Failing', tone: 'bad' },
  STALE: { label: 'Stopped', tone: 'bad' },
}
export const workerView = (state: string): View => WORKER[state] ?? { label: state, tone: 'neutral' }

const SOURCE: Record<string, View> = {
  ACTIVE: { label: 'Active', tone: 'good' },
  PAUSED: { label: 'Paused', tone: 'watch' },
  HISTORY_INCOMPLETE: { label: 'History incomplete', tone: 'watch' },
  SCHEMA_DRIFT: { label: 'Schema changed', tone: 'bad' },
  RETIRED: { label: 'Retired', tone: 'neutral' },
}
export const sourceStateView = (code: string): View => SOURCE[code] ?? { label: code, tone: 'neutral' }

const PROCESSING: Record<string, View> = {
  PENDING: { label: 'Waiting', tone: 'info' },
  CLAIMED: { label: 'Being processed', tone: 'info' },
  PLANNED: { label: 'Planned', tone: 'good' },
  SKIPPED: { label: 'Skipped', tone: 'neutral' },
  FAILED: { label: 'Failed', tone: 'bad' },
  POISON: { label: 'Set aside', tone: 'bad' },
}
export const processingView = (code: string): View => PROCESSING[code] ?? { label: code, tone: 'neutral' }

export const QUARANTINE_REASONS: Readonly<Record<string, string>> = {
  SCHEMA_DRIFT: 'The captured columns no longer match the registry',
  MISSING_ENTITY_CODE: 'The row has no usable business code',
  MISSING_SCOPE: 'The row has no property',
  ORPHAN_UPDATE_ROW: 'Half of an update arrived without the other half',
  MALFORMED_ROW: 'The row could not be read',
  CHECKPOINT_GAP: 'Changes were cleaned up before they were read',
}
export const quarantineReason = (code: string): string => QUARANTINE_REASONS[code] ?? code

export const EVENT_CATEGORIES: readonly { value: string; label: string }[] = [
  { value: 'SourceRowChanged', label: 'A row changed' },
  { value: 'DomainOperationCompleted', label: 'An operation completed' },
  { value: 'SourceBatchCompleted', label: 'A batch completed' },
  { value: 'DataQualityEvaluated', label: 'Data quality evaluated' },
  { value: 'MetricDefinitionChanged', label: 'A metric definition changed' },
  { value: 'AuthorizationChanged', label: 'Access changed' },
  { value: 'ScheduledEvaluationDue', label: 'A scheduled check is due' },
  { value: 'MycroftOperationalStateChanged', label: 'Mycroft state changed' },
]

/** "WorkOrder.Updated" as "Work order updated". */
export function eventTypeLabel(typeCode: string): string {
  const [entity, verb] = typeCode.split('.')
  if (!entity) return typeCode
  const words = entity.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase()
  const head = words.charAt(0).toUpperCase() + words.slice(1)
  return verb ? `${head} ${verb.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase()}` : head
}

/** How long something has waited: "none waiting", "12 s", "3 min 4 s", "2 h 5 min". */
export function durationText(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined) return 'none waiting'
  const s = Math.max(0, Math.round(seconds))
  if (s < 60) return `${s} s`
  if (s < 3600) return `${Math.floor(s / 60)} min ${s % 60} s`
  return `${Math.floor(s / 3600)} h ${Math.floor((s % 3600) / 60)} min`
}

/** The last eight hex digits of an LSN, enough to tell two positions apart on a screen (the full value is in the title). */
export const shortLsn = (lsn: string): string => (lsn.length > 10 ? `0x…${lsn.slice(-8)}` : lsn)

export const changedText = (columns: readonly string[]): string => (columns.length === 0 ? '' : columns.join(', '))

// ---- Findings and rules (M3) ----

const FINDING_STATE: Record<string, View> = {
  ACTIVE: { label: 'Active', tone: 'bad' },
  REOPENED: { label: 'Came back', tone: 'bad' },
  ACKNOWLEDGED: { label: 'Acknowledged', tone: 'watch' },
  IN_PROGRESS: { label: 'In progress', tone: 'watch' },
  ESCALATED: { label: 'Escalated', tone: 'bad' },
  MONITORING_RECOVERY: { label: 'Checking recovery', tone: 'info' },
  RECOVERED: { label: 'Recovered', tone: 'good' },
  RESOLVED: { label: 'Resolved', tone: 'good' },
  QUALIFIED: { label: 'Qualified: data not current', tone: 'watch' },
  BASELINED: { label: 'There at go-live', tone: 'neutral' },
  SUPPRESSED: { label: 'Held back', tone: 'neutral' },
  INSUFFICIENT_DATA: { label: 'Not enough data', tone: 'neutral' },
}
export const findingStateView = (code: string): View => FINDING_STATE[code] ?? { label: code, tone: 'neutral' }

const SEVERITY: Record<string, View> = {
  CRITICAL: { label: 'Critical', tone: 'bad' },
  HIGH: { label: 'High', tone: 'bad' },
  MODERATE: { label: 'Moderate', tone: 'watch' },
  LOW: { label: 'Low', tone: 'info' },
  INFORMATIONAL: { label: 'Informational', tone: 'neutral' },
}
export const severityView = (code: string): View => SEVERITY[code] ?? { label: code, tone: 'neutral' }

export const FINDING_SCOPES: readonly { value: string; label: string }[] = [
  { value: 'open', label: 'Open now' },
  { value: 'recovered', label: 'Recovered' },
  { value: 'all', label: 'All' },
]

export const SEVERITIES: readonly { value: string; label: string }[] = ['CRITICAL', 'HIGH', 'MODERATE', 'LOW', 'INFORMATIONAL'].map((value) => ({ value, label: severityView(value).label }))

const OUTCOME: Record<string, string> = {
  NO_CHANGE: 'Nothing changed',
  OPENED: 'Opened a finding',
  WORSENED: 'A finding got worse',
  RECOVERING: 'Checking recovery',
  RECOVERED: 'A finding recovered',
  SUPPRESSED: 'Held back: data not current',
  QUALIFIED: 'Opened, qualified',
  INSUFFICIENT_DATA: 'Waiting for current data',
  BASELINED: 'Baseline taken',
  ERROR: 'Failed',
}
export const outcomeText = (code: string | null | undefined): string => (code ? (OUTCOME[code] ?? code) : 'Not evaluated yet')

/** Whether a monitor is doing anything today, in words. A monitor with no evaluator built is on the plan, not running. */
export function ruleStateText(r: Pick<MycroftRuleSummary, 'evaluating' | 'buildPart' | 'stateCode'>): { text: string; tone: Tone } {
  if (r.evaluating) return { text: 'Evaluating', tone: 'good' }
  if (r.stateCode === 'PAUSED') return { text: 'Paused', tone: 'watch' }
  return { text: `Planned for ${r.buildPart}`, tone: 'neutral' }
}

/** How many findings are waiting on a person and how many reached nobody: the two things an administrator checks first. */
export function findingSentence(items: readonly MycroftAdminFinding[]): string {
  if (items.length === 0) return 'No findings in this view.'
  const unreached = items.filter((f) => f.audienceCount === 0 && f.finding.state !== 'BASELINED').length
  const base = `${items.length} finding${items.length === 1 ? '' : 's'}`
  return unreached > 0 ? `${base}, ${unreached} of them reached nobody (no one in scope holds the role and permission).` : `${base}.`
}

/** The workers worth a second look first: failing, then stopped, then running. */
export function sortWorkers(workers: readonly MycroftWorkerState[]): MycroftWorkerState[] {
  const rank = (w: MycroftWorkerState) => (w.stateCode === 'FAILING' ? 0 : w.stateCode === 'STALE' ? 1 : 2)
  return [...workers].sort((a, b) => rank(a) - rank(b) || a.stageCode.localeCompare(b.stageCode))
}

/** One sentence that answers "is Mycroft healthy?" from the overview. */
export function healthSentence(o: { enabled: boolean; capture: { agentState: string }; sourcesNeedingAttention: number; quarantined: number; workers: readonly MycroftWorkerState[] }): { text: string; tone: Tone } {
  if (!o.enabled) return { text: 'Mycroft is switched off in this environment.', tone: 'neutral' }
  if (o.capture.agentState === 'NOT_INSTALLED') return { text: 'The capture is not installed. Run db/mycroft-capture-sim.sql.', tone: 'bad' }
  const failing = o.workers.filter((w) => w.stateCode !== 'RUNNING').length
  if (o.workers.length === 0) return { text: 'No Mycroft worker has reported yet. The API may still be starting.', tone: 'watch' }
  if (failing > 0) return { text: `${failing} Mycroft worker${failing === 1 ? ' is' : 's are'} not running.`, tone: 'bad' }
  if (o.capture.agentState === 'PAUSED') return { text: 'Capture is paused: changes are made but Mycroft cannot see them yet.', tone: 'watch' }
  if (o.sourcesNeedingAttention > 0) return { text: `${o.sourcesNeedingAttention} source${o.sourcesNeedingAttention === 1 ? ' needs' : 's need'} attention.`, tone: 'watch' }
  if (o.quarantined > 0) return { text: `${o.quarantined} change${o.quarantined === 1 ? ' is' : 's are'} set aside for review.`, tone: 'watch' }
  return { text: 'Mycroft is watching: capture and every worker are running.', tone: 'good' }
}
