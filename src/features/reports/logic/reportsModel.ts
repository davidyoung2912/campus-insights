import type { ExportJob, ReportDefinition } from '../../../shared/api/types'

export const FORMATS = [{ value: 'CSV', label: 'CSV' }, { value: 'XLSX', label: 'Excel' }, { value: 'PDF', label: 'PDF' }] as const
export const FREQUENCIES = [{ value: 'DAILY', label: 'Daily' }, { value: 'WEEKLY', label: 'Weekly' }, { value: 'MONTHLY', label: 'Monthly' }, { value: 'QUARTERLY', label: 'Quarterly' }] as const

const STATUS_WORDS: Readonly<Record<string, string>> = {
  DRAFT: 'Draft', PENDING_APPROVAL: 'Waiting for approval', APPROVED: 'Approved', REJECTED: 'Rejected',
  QUEUED: 'Queued', RUNNING: 'Running', SUCCEEDED: 'Ready', FAILED: 'Failed', EXPIRED: 'Expired',
}
export const statusWord = (code: string): string => STATUS_WORDS[code] ?? code

const AUDIENCE_WORDS: Readonly<Record<string, string>> = { INTERNAL: 'Internal', PARTNER: 'Partner', INVESTOR: 'Investor' }
export const audienceWord = (code: string): string => AUDIENCE_WORDS[code] ?? code

const needsApproval = (r: ReportDefinition): boolean => (r.audienceCode ?? 'INTERNAL') !== 'INTERNAL'

/** An internal report can always be exported; an outside one only once approved. The server enforces the same rule. */
export const canExport = (r: ReportDefinition): boolean => !needsApproval(r) || r.approvalStatusCode === 'APPROVED'

/** An outside report waiting for a decision, or approved, cannot change; any other report can be renamed. The server enforces it. */
export const canEdit = (r: ReportDefinition): boolean => !needsApproval(r) || r.approvalStatusCode === 'DRAFT' || r.approvalStatusCode === 'REJECTED'

export const canSubmit = (r: ReportDefinition): boolean => needsApproval(r) && (r.approvalStatusCode === 'DRAFT' || r.approvalStatusCode === 'REJECTED')

/** Why a report cannot be exported yet, in words, or null. A disabled button always has this beside it. */
export function exportBlocker(r: ReportDefinition): string | null {
  if (canExport(r)) return null
  return r.approvalStatusCode === 'PENDING_APPROVAL' ? 'Waiting for approval before it can be exported.' : 'Submit it for approval before it can be exported.'
}

/** True while any job is still being made, so the list keeps refreshing. */
export const hasActiveJob = (jobs: readonly ExportJob[]): boolean => jobs.some((j) => j.status === 'QUEUED' || j.status === 'RUNNING')

export const jobFileName = (job: ExportJob): string => `campus-insights-export.${job.exportType === 'XLSX' ? 'xlsx' : job.exportType === 'PDF' ? 'pdf' : 'csv'}`

const FAILURE_WORDS: Readonly<Record<string, string>> = {
  FORBIDDEN: 'You no longer have access to this report.', NOT_FOUND: 'Its scope no longer matches anything you can see, or what it reports on has gone.', OWNER_INACTIVE: 'The owner is not active.',
  INVALID: 'The report definition is not valid.', PERIOD_FIXED: 'The analysis now has chosen dates. Schedule it again to confirm repeating them.', REFUSED: 'The export was refused.', ERROR: 'The export failed. Try again.',
}
export const failureWord = (code: string | undefined): string => (code ? FAILURE_WORDS[code] ?? 'The export failed.' : '')
