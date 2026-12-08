import type { ApiErrorCode } from '../../../shared/api/errors'
import type { DataOpsScenario } from '../../../shared/api/types'

export type StatusTone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

const STATUS: Record<string, { label: string; tone: StatusTone }> = {
  CURRENT: { label: 'Current', tone: 'good' },
  UNCERTIFIED: { label: 'Uncertified', tone: 'info' },
  PARTIAL: { label: 'Partial', tone: 'watch' },
  STALE: { label: 'Stale', tone: 'bad' },
  UNAVAILABLE: { label: 'Unavailable', tone: 'bad' },
  PASS: { label: 'Pass', tone: 'good' },
  WARN: { label: 'Warning', tone: 'watch' },
  FAIL: { label: 'Fail', tone: 'bad' },
  SUCCEEDED: { label: 'Succeeded', tone: 'good' },
  RUNNING: { label: 'Running', tone: 'info' },
  FAILED: { label: 'Failed', tone: 'bad' },
}

/** A status in words with a tone. An unknown status is shown as it came, in a neutral tone, never hidden. */
export const statusView = (code: string | null | undefined): { label: string; tone: StatusTone } =>
  code ? (STATUS[code] ?? { label: code, tone: 'neutral' }) : { label: 'Not run', tone: 'neutral' }

export const SCENARIOS: readonly { value: DataOpsScenario; label: string }[] = [
  { value: 'STALE', label: 'Stale: the feed does not arrive' },
  { value: 'PARTIAL', label: 'Partial: part of the feed is rejected' },
  { value: 'FAILED', label: 'Failed: the load fails' },
]

export const canRecover = (status: string): boolean => status !== 'CURRENT'
export const canSimulate = (status: string): boolean => status === 'CURRENT'

/** Whole numbers with thousands separators. */
export const formatRows = (n: number | null | undefined): string => (n === null || n === undefined ? 'not recorded' : new Intl.NumberFormat('en-US').format(n))

/** Metric codes look like OCC-004: two to four letters, a dash, three digits. The server checks again. */
export const isMetricCode = (text: string): boolean => /^[A-Za-z]{2,4}-\d{3}$/.test(text.trim())

export function actionErrorMessage(code: ApiErrorCode | undefined, message?: string): string {
  switch (code) {
    case 'conflict': return message && message.length > 0 ? message : 'That dataset is not in a state where this can run.'
    case 'forbidden': return 'Your role cannot change dataset status.'
    case 'notFound': return 'That dataset was not found.'
    case 'offline': return 'You are offline. Try again when you are connected.'
    default: return 'That did not work. Try again.'
  }
}

export function certificationSummary(c: { isCertified: boolean; implemented: boolean; registryAgrees: boolean }): string {
  if (!c.implemented) return 'Defined in the documents only. The API does not calculate it yet.'
  if (!c.registryAgrees) return 'The recorded certification or version differs from the code. Review before relying on it.'
  return c.isCertified ? 'Certified, and the record agrees with the code that calculates it.' : 'Calculated, but not certified.'
}

/** A rule's threshold in words, by its unit. */
export function thresholdText(value: number, unit: string): string {
  switch (unit) {
    case 'PERCENT': return `${value}%`
    case 'COUNT': return String(value)
    case 'RATIO': return `${value}x`
    case 'CURRENCY': return value.toLocaleString('en-US')
    case 'SCORE': return `${value} points`
    case 'STATUS_RANK': return ['current', 'uncertified', 'partial', 'stale', 'unavailable'][value] ? `${['current', 'uncertified', 'partial', 'stale', 'unavailable'][value]} or worse` : String(value)
    default: return String(value)
  }
}

/** A rule's trigger direction in words. */
export const triggerText = (kind: string): string => (['OCCUPANCY_BELOW', 'COVENANT_HEADROOM_BELOW', 'ENROLMENT_CHANGE_BELOW', 'COLLECTION_RATE_BELOW'].includes(kind) ? 'below' : kind === 'DATASET_STATUS_AT_LEAST' ? 'at least' : 'above')

/** What a run did, in one sentence. */
export const runSummary = (r: { rulesEvaluated: number; raised: number; alreadyRaised: number }): string =>
  `${r.rulesEvaluated} rules checked: ${r.raised} new exceptions raised, ${r.alreadyRaised} already raised this month.`
