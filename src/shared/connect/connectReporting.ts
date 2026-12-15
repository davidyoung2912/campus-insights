import type { ConnectAgreementData, ConnectScorecardMeasureData, ConnectStaffPackageData } from '../api/types'

/**
 * Campus Connect scorecard and reporting packages (CON3): framework-free words. Whether a value is shown, hidden or missing, which packages a partner sees and who may approve are the
 * server's decisions (ConnectScorecard.cs, ConnectPackageRules.cs, ReportApproval.cs); this only says the result plainly.
 */

/** A measure's value for display: a whole number of beds, a whole percent, or the plain reason it is not shown. Never "0" for a hidden value. */
export function measureText(m: Pick<ConnectScorecardMeasureData, 'unit' | 'value' | 'hiddenReason'>, floor: number): string {
  if (m.value === null) return m.hiddenReason === 'NO_DATA' ? 'No snapshot yet' : `Hidden: a group of fewer than ${floor} could be identified`
  return m.unit === 'RATIO' ? `${Math.round(m.value * 100)}%` : Math.round(m.value).toLocaleString('en-US')
}

const permits = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>, product: string) =>
  a.inForce && a.entitlements.some((e) => e.productCode === product && e.actionCodes.includes('VIEW'))

/** Whether an agreement lets the person open the scorecard or the reporting packages (the server decides again when it is asked). */
export const canSeeScorecard = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>): boolean => permits(a, 'SCORECARD')
export const canSeePackages = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>): boolean => permits(a, 'REPORT_PACKAGE')

/** One sentence on when the figures were taken. */
export const refreshText = (refreshedOn: string | null, formatDay: (d: string) => string): string =>
  refreshedOn ? `From the operating snapshot of ${formatDay(refreshedOn)}.` : 'There is no operating snapshot yet.'

export type PackageTone = 'good' | 'watch' | 'bad'

export const packageTone = (status: ConnectStaffPackageData['status']): PackageTone => (status === 'APPROVED' ? 'good' : status === 'REJECTED' ? 'bad' : 'watch')

/** What a person can do with a package next: submit it, decide it, or nothing. Approving needs the permission and someone other than the author; the server checks both again. */
export function nextStep(p: Pick<ConnectStaffPackageData, 'status' | 'canSubmit' | 'createdByYou'>, mayApprove: boolean): 'SUBMIT' | 'DECIDE' | 'WAIT_FOR_OTHER' | 'NONE' {
  if (p.canSubmit) return 'SUBMIT'
  if (p.status !== 'PENDING_APPROVAL') return 'NONE'
  if (!mayApprove) return 'NONE'
  return p.createdByYou ? 'WAIT_FOR_OTHER' : 'DECIDE'
}
